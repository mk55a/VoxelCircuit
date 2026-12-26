using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>Changes between full screen and a window. Unity itself remembers it for the next start.</summary>
    public sealed class ScreenModeAction : MonoBehaviour, IDialAction, IDialDetail
    {
        [SerializeField] private string _fullScreenText = "Full screen";
        [SerializeField] private string _windowText = "In a window";
        [Tooltip("Size of the window, as a share of the monitor's height. It has the monitor's shape.")]
        [SerializeField, Range(0.3f, 1f)] private float _windowSize = 0.75f;

        // The real change comes at the end of the frame, so the line can't be read back from Unity right away.
        private bool _fullScreen;

        public string Detail => _fullScreen ? _fullScreenText : _windowText;

        private void Awake() => _fullScreen = Screen.fullScreen;

        public void Run(IDialNavigator navigator)
        {
            _fullScreen = !_fullScreen;
            var monitor = Screen.currentResolution;
            float size = _fullScreen ? 1f : _windowSize;
            Screen.SetResolution(Mathf.RoundToInt(monitor.width * size), Mathf.RoundToInt(monitor.height * size),
                _fullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
