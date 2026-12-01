using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// The key hints in the bottom-right corner of the screen (flat, not on the glass): a UI Toolkit document drawn
    /// straight to the screen. The Back hint only shows when there is somewhere to go back to.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuKeyHints : MonoBehaviour
    {
        [Tooltip("Name of the Back hint's element in KeyHints.uxml.")]
        [SerializeField] private string _backHintName = "hint-back";

        public void SetBackVisible(bool visible)
        {
            var hint = GetComponent<UIDocument>().rootVisualElement?.Q(_backHintName);
            if (hint != null) hint.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
