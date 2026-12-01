using System.Collections.Generic;
using CylinderShooter.Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// The curved menu. It keeps which screen is open (with a history for Back), turns the ring of glass panels
    /// toward the chosen panel, and shows the open screen in the UI Toolkit menu image. Only the chosen panel and the
    /// one turning in are drawn; the rest wait round the back of the ring.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuRing : MonoBehaviour, IMenuNavigator
    {
        private const int HistoryCapacity = 8;
        /// <summary>The USS class every screen element in MainMenu.uxml has.</summary>
        public const string ScreenClass = "screen";

        [SerializeField] private MenuRingProfile _profile;
        [Tooltip("Something that is menu input (Input System Menu Input). Dragging a GameObject picks it automatically.")]
        [SerializeField] private MonoBehaviour _input;
        [Tooltip("The Menu UI object: the UI Document that draws the menu image.")]
        [SerializeField] private MenuCapture _capture;
        [Tooltip("The glass panels, left to right. Panel N of a screen is shown on surface N, so there must be at " +
                 "least as many surfaces as the biggest screen has panels.")]
        [SerializeField] private List<MenuPanelSurface> _surfaces = new List<MenuPanelSurface>();
        [Tooltip("The screen shown first (Home).")]
        [SerializeField] private MenuScreen _firstScreen;
        [Tooltip("Optional: the key hints in the screen corner.")]
        [SerializeField] private MenuKeyHints _keyHints;

        private readonly MenuRingState _state = new MenuRingState();
        private readonly Stack<MenuScreen> _history = new Stack<MenuScreen>(HistoryCapacity);
        private IMenuInput _menuInput;
        private MenuScreen _current;

        public MenuScreen Current => _current;
        public MenuRingState State => _state;

        void Awake()
        {
            _menuInput = _input as IMenuInput;
            string problem =
                _profile == null ? "Profile is empty: use Tuning/UI/MenuRingProfile." :
                _menuInput == null ? "Input is empty: drag the object with Input System Menu Input." :
                _capture == null ? "Capture is empty: drag the Menu UI object." :
                _firstScreen == null ? "First Screen is empty: drag the Home screen." :
                _surfaces.Count == 0 || _surfaces.Contains(null) ? "Surfaces has empty entries: drag every Panel Slot." :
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
            for (int i = 0; i < _surfaces.Count; i++)
                _surfaces[i].ShowSlot(_capture.SlotRect(i), 1f / _capture.SlotAspect);
            // Every screen in the UXML starts hidden (so they don't overlap); Show turns the first one on.
            _capture.Root.Query<VisualElement>(className: ScreenClass).ForEach(Hide);
            Show(_firstScreen);
        }

        private static void Hide(VisualElement element) => element.style.display = DisplayStyle.None;

        public void Open(MenuScreen screen)
        {
            if (screen == null || screen == _current) return;
            if (_current != null) _history.Push(_current);
            Show(screen);
        }

        public void Back()
        {
            if (_history.Count > 0) Show(_history.Pop());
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
            PlacePanels();
        }

        private void ActivateChosen()
        {
            var panels = _current.Panels;
            if (_state.Index < panels.Count && panels[_state.Index] != null) panels[_state.Index].Activate(this);
        }

        private void Show(MenuScreen screen)
        {
            if (_current != null) _current.Show(_capture.Root, false);
            _current = screen;
            _current.Show(_capture.Root, true);

            int count = _current.Panels.Count;
            if (count > _surfaces.Count || count > _capture.Slots)
                Debug.LogError($"{nameof(MenuRing)}: screen '{_current.name}' has {count} panels but there are only " +
                               $"{_surfaces.Count} surfaces and {_capture.Slots} image slots.", this);
            _state.Reset(Mathf.Min(count, _surfaces.Count, _capture.Slots));
            if (_keyHints != null) _keyHints.SetBackVisible(_history.Count > 0);
            PlacePanels();
        }

        private void PlacePanels()
        {
            float spacing = MenuRingState.SpacingFor(_profile.PanelBendDegrees, _profile.GapDegrees);
            for (int i = 0; i < _surfaces.Count; i++)
            {
                var surface = _surfaces[i];
                bool visible = _state.IsInView(i);
                surface.SetVisible(visible);
                if (visible) surface.transform.localRotation = Quaternion.Euler(0f, _state.AngleOf(i, spacing), 0f);
            }
        }

        /// <summary>
        /// Gives every surface the profile's bend, centred on its own forward direction. Height follows from the
        /// image slot's shape (arc length / height = slot width / slot height), so the UI is never stretched.
        /// </summary>
        private void ApplyShape()
        {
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
