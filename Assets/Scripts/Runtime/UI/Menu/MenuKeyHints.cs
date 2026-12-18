using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// The key hints in the bottom-right corner of the screen and the two direction arrows beside the front panel
    /// (flat, not on the glass): a UI Toolkit document drawn straight to the screen. The Back hint only shows when
    /// there is somewhere to go back to; each arrow only when the ring can turn that way.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuKeyHints : MonoBehaviour
    {
        [Tooltip("Name of the Back hint's element in KeyHints.uxml.")]
        [SerializeField] private string _backHintName = "hint-back";
        [Tooltip("Names of the arrow elements in KeyHints.uxml.")]
        [SerializeField] private string _leftArrowName = "arrow-left";
        [SerializeField] private string _rightArrowName = "arrow-right";

        public void SetBackVisible(bool visible) => SetShown(_backHintName, visible);

        /// <summary>Shows the left / right arrow when the ring can turn that way.</summary>
        public void SetArrows(bool left, bool right)
        {
            SetShown(_leftArrowName, left);
            SetShown(_rightArrowName, right);
        }

        private void SetShown(string elementName, bool visible)
        {
            var element = GetComponent<UIDocument>().rootVisualElement?.Q(elementName);
            if (element == null) return;
            var display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != display) element.style.display = display;
        }
    }
}
