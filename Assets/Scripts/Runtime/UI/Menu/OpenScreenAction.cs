using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>Opens another screen, e.g. Play opens the level list.</summary>
    public sealed class OpenScreenAction : MonoBehaviour, IMenuPanelAction
    {
        [Tooltip("The screen to open (a MenuScreen under the Menu Canvas).")]
        [SerializeField] private MenuScreen _screen;

        public MenuScreen Screen => _screen;

        void Awake()
        {
            if (_screen != null) return;
            Debug.LogError($"{nameof(OpenScreenAction)} on '{name}' has no Screen: drag a MenuScreen into it.", this);
            enabled = false;
        }

        public void Run(IMenuNavigator navigator)
        {
            if (enabled) navigator.Open(_screen);
        }
    }
}
