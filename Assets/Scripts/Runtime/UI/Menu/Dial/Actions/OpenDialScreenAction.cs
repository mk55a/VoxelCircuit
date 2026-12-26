using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>Opens another screen.</summary>
    public sealed class OpenDialScreenAction : MonoBehaviour, IDialAction
    {
        [SerializeField] private DialScreen _screen;

        private void Awake()
        {
            if (_screen != null) return;
            Debug.LogError($"{nameof(OpenDialScreenAction)} on '{name}': 'Screen' is empty: drag in a Dial Screen.", this);
            enabled = false;
        }

        public void Run(IDialNavigator navigator)
        {
            if (enabled) navigator.Open(_screen);
        }
    }
}
