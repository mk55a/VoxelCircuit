using System.Collections.Generic;
using CylinderShooter.Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// The curved menu: a cylinder of glass slots, evenly round the full circle and always all drawn. The open screen's
    /// panels are placed in a run of slots; opening a screen puts its panels in the slots right after the current
    /// screen's and turns the ring to them (the old screen stays visible until the turn ends), Back turns back. Slots
    /// facing away show through the front glass as faint frames. Direction arrows say which way the ring can turn.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuRing : MonoBehaviour, IMenuNavigator
    {
        private const int HistoryCapacity = 8;
        /// <summary>The USS class every screen element in MainMenu.uxml has.</summary>
        public const string ScreenClass = "screen";

        /// <summary>A screen that was open before, where it sat on the ring and which panel was chosen.</summary>
        private readonly struct Visit
        {
            public Visit(MenuScreen screen, int first, int index)
            {
                Screen = screen;
                First = first;
                Index = index;
            }

            public MenuScreen Screen { get; }
            public int First { get; }
            public int Index { get; }
        }

        [SerializeField] private MenuRingProfile _profile;
        [Tooltip("Something that is menu input (Input System Menu Input). Dragging a GameObject picks it automatically.")]
        [SerializeField] private MonoBehaviour _input;
        [Tooltip("The Menu UI object: the UI Document that draws the menu image.")]
        [SerializeField] private MenuCapture _capture;
        [Tooltip("The glass slots round the ring, in order. Needs at least as many as the profile's Slot Count.")]
        [SerializeField] private List<MenuPanelSurface> _surfaces = new List<MenuPanelSurface>();
        [Tooltip("The screen shown first (Home).")]
        [SerializeField] private MenuScreen _firstScreen;
        [Tooltip("Optional: the key hints and direction arrows on the screen.")]
        [SerializeField] private MenuKeyHints _keyHints;
        [Tooltip("Optional: the menu camera. Placed in front of the ring at the profile's Camera Distance, so radius " +
                 "and distance can be tuned live. Empty = the camera stays where it is in the scene.")]
        [SerializeField] private Transform _camera;
        [Tooltip("Optional: the centrepiece (voxel helix and core column). It turns exactly with the ring, so each turn " +
                 "also shows it from another side, as if the whole cylinder turned.")]
        [SerializeField] private Transform _turntable;

        private readonly MenuRingState _state = new MenuRingState();
        private readonly Stack<Visit> _history = new Stack<Visit>(HistoryCapacity);
        private IMenuInput _menuInput;
        private MenuScreen _current;
        private MenuScreen _leaving;
        private bool _arrowLeft;
        private bool _arrowRight;
        private bool _arrowsKnown;
        private bool _backShown;

        public MenuScreen Current => _current;
        public MenuRingState State => _state;

        private int SlotCount => _profile.SlotCount;

        void Awake()
        {
            _menuInput = _input as IMenuInput;
            string problem =
                _profile == null ? "Profile is empty: use Tuning/UI/MenuRingProfile." :
                _menuInput == null ? "Input is empty: drag the object with Input System Menu Input." :
                _capture == null ? "Capture is empty: drag the Menu UI object." :
                _firstScreen == null ? "First Screen is empty: drag the Home screen." :
                _surfaces.Count == 0 || _surfaces.Contains(null) ? "Surfaces has empty entries: drag every Panel Slot." :
                _surfaces.Count < _profile.SlotCount
                    ? $"the profile has {_profile.SlotCount} slots but only {_surfaces.Count} Panel Slots are listed: " +
                      "run Cylinder Shooter > UI > Create Or Reset Main Menu Scene." :
                _capture.Slots != _profile.SlotCount
                    ? $"the menu image has {_capture.Slots} slots but the ring has {_profile.SlotCount}: set Menu UI's " +
                      "Slots to match, or run Cylinder Shooter > UI > Create Or Reset Main Menu Scene." :
                null;
            if (problem != null)
            {
                Debug.LogError($"{nameof(MenuRing)}: {problem}", this);
                enabled = false;
                return;
            }
            ApplyShape();
        }

        void OnValidate()
        {
            if (_input != null && !(_input is IMenuInput) && _input.TryGetComponent(out IMenuInput found))
                _input = found as MonoBehaviour;
        }

        void Start()
        {
            // Each glass slot always shows its own region of the menu image; screens are moved into those regions.
            for (int i = 0; i < _surfaces.Count; i++)
                _surfaces[i].ShowSlot(_capture.SlotRect(i % SlotCount), 1f / _capture.SlotAspect);
            // Every screen in the UXML starts hidden (so they don't overlap); the first one is shown at slot 0.
            _capture.Root.Query<VisualElement>(className: ScreenClass).ForEach(Hide);
            _current = _firstScreen;
            ShowScreen(_current, 0);
            _state.Reset(PanelCount(_current));
            UpdateHints();
            PlacePanels();
        }

        private static void Hide(VisualElement element) => element.style.display = DisplayStyle.None;

        public void Open(MenuScreen screen)
        {
            if (screen == null || screen == _current) return;
            _history.Push(new Visit(_current, _state.First, _state.Index));
            // The new screen goes in the slots right after the current screen's; the ring turns there.
            int first = _state.First + Mathf.Max(1, _state.Count);
            Switch(screen, first, first);
        }

        public void Back()
        {
            if (_history.Count == 0) return;
            var visit = _history.Pop();
            Switch(visit.Screen, visit.First, visit.Index);
        }

        void Update()
        {
#if UNITY_EDITOR
            ApplyShape();   // live tuning: the profile can be changed while playing
#endif
            if (_menuInput.ConsumePrevious()) _state.Move(-1);
            if (_menuInput.ConsumeNext()) _state.Move(1);
            if (_menuInput.ConsumeConfirm()) ActivateChosen();
            if (_menuInput.ConsumeBack()) Back();

            _state.Tick(Time.unscaledDeltaTime, _profile.TurnRate);
            if (_leaving != null && _state.IsSettled)
            {
                _leaving.Show(_capture.Root, false);   // the old screen has turned away: clear its slots
                _leaving = null;
            }
            UpdateHints();
            PlacePanels();
        }

        private void ActivateChosen()
        {
            if (!_state.IsSettled && _leaving != null) return;   // still turning to a new screen
            var panels = _current.Panels;
            int index = _state.PanelIndex;
            if (index >= 0 && index < panels.Count && panels[index] != null) panels[index].Activate(this);
        }

        /// <summary>Shows <paramref name="screen"/> from slot <paramref name="first"/>, keeping the old one until the turn ends.</summary>
        private void Switch(MenuScreen screen, int first, int select)
        {
            if (_leaving != null && _leaving != screen) _leaving.Show(_capture.Root, false);
            _leaving = _current != screen ? _current : null;
            _current = screen;
            ShowScreen(_current, first);
            _state.Show(first, PanelCount(_current), select);
            UpdateHints();
        }

        private void ShowScreen(MenuScreen screen, int first)
        {
            if (PanelCount(screen) < screen.Panels.Count)
                Debug.LogError($"{nameof(MenuRing)}: screen '{screen.name}' has {screen.Panels.Count} panels but the " +
                               $"ring has only {SlotCount} slots.", this);
            screen.Show(_capture.Root, true, first, SlotCount, _capture.SlotWidthPixels);
        }

        private int PanelCount(MenuScreen screen) => Mathf.Min(screen.Panels.Count, SlotCount);

        private void UpdateHints()
        {
            if (_keyHints == null) return;
            // Only touch the UI when something changed (looking elements up every frame would cost for nothing).
            bool back = _history.Count > 0, left = _state.CanTurnLeft, right = _state.CanTurnRight;
            if (_arrowsKnown && back == _backShown && left == _arrowLeft && right == _arrowRight) return;
            _arrowsKnown = true;
            _backShown = back;
            _arrowLeft = left;
            _arrowRight = right;
            _keyHints.SetBackVisible(back);
            _keyHints.SetArrows(left, right);
        }

        private void PlacePanels()
        {
            int slots = SlotCount;
            if (_turntable != null)
                _turntable.localRotation = Quaternion.Euler(0f, _state.Position * MenuRingState.SpacingFor(slots), 0f);
            for (int i = 0; i < _surfaces.Count; i++)
            {
                var surface = _surfaces[i];
                bool used = i < slots;
                surface.SetVisible(used);
                if (!used) continue;
                float angle = _state.AngleOfSurface(i, slots);
                surface.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
                // Slots behind the front panel stop drawing their inside, fading out as they turn past the limit.
                surface.SetBackVisible(1f - Mathf.Clamp01(
                    (Mathf.Abs(angle) - _profile.HideBackBeyondDegrees) / MenuRingProfile.BackFadeDegrees));
                // Full brightness in front, the neighbour setting one step away, dimmer still further round.
                float steps = _state.StepsFromFront(i, slots);
                surface.SetBrightness(steps <= 1f
                    ? Mathf.Lerp(1f, _profile.NeighbourBrightness, steps)
                    : _profile.NeighbourBrightness / steps);
            }
        }

        /// <summary>
        /// Gives every slot the same bend (its share of the circle minus the gap), centred on its own forward direction.
        /// Height follows from the image slot's shape (arc length / height = slot width / slot height), so the UI is
        /// never stretched.
        /// </summary>
        private void ApplyShape()
        {
            if (_camera != null && _surfaces.Count > 0)
            {
                // In front of the ring (+Z), looking at its centre, Camera Distance from the front panel.
                float front = _surfaces[0].Band.Radius + _profile.CameraDistance;
                _camera.SetPositionAndRotation(transform.TransformPoint(new Vector3(0f, 0f, front)),
                    transform.rotation * Quaternion.Euler(0f, 180f, 0f));
            }
            float bend = _profile.PanelBendDegrees;
            for (int i = 0; i < _surfaces.Count; i++)
            {
                var band = _surfaces[i].Band;
                float arcLength = band.Radius * bend * Mathf.Deg2Rad;
                float halfHeight = arcLength / _capture.SlotAspect * 0.5f;
                band.SetWall(-bend * 0.5f, bend, -halfHeight, halfHeight, arcLength);
            }
        }
    }
}
