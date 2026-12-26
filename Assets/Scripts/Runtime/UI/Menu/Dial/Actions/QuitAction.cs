using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>Closes the game. In the editor it stops Play Mode.</summary>
    public sealed class QuitAction : MonoBehaviour, IDialAction
    {
        public void Run(IDialNavigator navigator)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
