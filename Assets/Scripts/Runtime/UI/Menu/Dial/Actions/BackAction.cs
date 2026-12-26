using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>Goes back, the same as Backspace.</summary>
    public sealed class BackAction : MonoBehaviour, IDialAction
    {
        public void Run(IDialNavigator navigator) => navigator.Back();
    }
}
