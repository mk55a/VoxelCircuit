using System;
using System.Collections.Generic;
using CylinderShooter.Core.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// The main menu: which screen is open, which word is chosen, and what Enter and Backspace do. It only decides;
    /// <see cref="DialMenuView"/> draws the words, <see cref="MenuTunnel"/> the tunnel and <see cref="MenuShip"/> the ship.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-20)]    // moves first, so the parts that draw show this frame's state
    public sealed class DialMenu : MonoBehaviour, IDialNavigator
    {
        private const int DeepestMenu = 4;
        private const float LoadedShare = 0.9f;     // Unity stops here until the new scene may start

        [SerializeField] private DialMenuProfile _profile;
        [Tooltip("Something that is menu input (Input System Menu Input). Dragging a GameObject picks it automatically.")]
        [SerializeField] private MonoBehaviour _input;
        [Tooltip("The screen shown first.")]
        [SerializeField] private DialScreen _home;

        /// <summary>A screen that is open or was opened before, with its own dial.</summary>
        private readonly struct Visit
        {
            public Visit(DialScreen screen)
            {
                Screen = screen;
                Dial = new DialState(screen.Items.Count, screen.Wraps);
            }

            public DialScreen Screen { get; }
            public DialState Dial { get; }
        }

        private readonly Stack<Visit> _before = new Stack<Visit>(DeepestMenu);
        private IMenuInput _menuInput;
        private Visit _now;
        private TunnelMotion _tunnel;
        private AsyncOperation _loading;

        /// <summary>Another screen opened. True when going in, false when coming back.</summary>
        public event Action<bool> ScreenChanged;

        /// <summary>Enter was pressed on a word, so the lines under the words may have changed.</summary>
        public event Action Activated;

        public DialMenuProfile Profile => _profile;
        public DialScreen Screen => _now.Screen;
        public DialState Dial => _now.Dial;
        public DialItem Chosen => _now.Screen.Items[_now.Dial.Selected];
        public TunnelMotion Tunnel => _tunnel;
        public bool CanGoBack => _before.Count > 0 && !IsLaunching;
        public bool IsLaunching => _tunnel.IsLaunching;

        private void Awake()
        {
            _menuInput = _input as IMenuInput;
            string problem =
                _profile == null ? "'Profile' is empty: use Tuning/UI/DialMenuProfile" :
                _menuInput == null ? "'Input' is empty: drag in the object with Input System Menu Input" :
                _home == null ? "'Home' is empty: drag in 'Screen Home'" :
                _home.Problem != null ? $"{_home.Problem} on '{_home.name}'" : null;
            if (problem != null)
            {
                Debug.LogError($"{nameof(DialMenu)}: {problem}.", this);
                enabled = false;
                return;
            }
            _now = new Visit(_home);
            _tunnel = new TunnelMotion(_profile);
        }

        private void OnValidate()
        {
            if (_input != null && !(_input is IMenuInput) && _input.TryGetComponent(out IMenuInput found))
                _input = found as MonoBehaviour;
        }

        private void Update()
        {
            // Read every command each frame, or a press during the dive would be waiting for the next screen.
            bool previous = _menuInput.ConsumePrevious(), next = _menuInput.ConsumeNext();
            bool confirm = _menuInput.ConsumeConfirm(), back = _menuInput.ConsumeBack();
            if (!IsLaunching)
            {
                if (previous) _now.Dial.Move(-1);
                if (next) _now.Dial.Move(1);
                if (back) Back();
                else if (confirm) Activate();
            }
            _now.Dial.Tick(Time.unscaledDeltaTime, _profile.TurnRate);
            _tunnel.Tick(Time.unscaledDeltaTime, _before.Count, _now.Dial.Index);
            if (_loading != null && _tunnel.Launch >= 1f && _loading.progress >= LoadedShare)
                _loading.allowSceneActivation = true;
        }

        public void Open(DialScreen screen)
        {
            if (screen == null || screen == _now.Screen || IsLaunching) return;
            if (screen.Problem != null)
            {
                Debug.LogError($"{nameof(DialScreen)} on '{screen.name}': {screen.Problem}.", screen);
                return;
            }
            _before.Push(_now);
            _now = new Visit(screen);
            ScreenChanged?.Invoke(true);
        }

        public void Back()
        {
            if (!CanGoBack) return;
            _now = _before.Pop();
            ScreenChanged?.Invoke(false);
        }

        public void Launch(string sceneName)
        {
            if (IsLaunching) return;
            // Loaded in the background during the dive, so the wait is hidden behind it.
            _loading = SceneManager.LoadSceneAsync(sceneName);
            if (_loading == null) return;
            _loading.allowSceneActivation = false;
            _tunnel.StartLaunch();
        }

        private void Activate()
        {
            var action = Chosen.Action;
            if (action == null) return;
            action.Run(this);
            Activated?.Invoke();
        }
    }
}
