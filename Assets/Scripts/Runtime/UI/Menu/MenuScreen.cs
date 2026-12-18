using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// A group of panels shown together on the ring (Home: Play, Controls; Play: Level 1, 2, 3). The look lives in
    /// UXML (an element named <see cref="ElementName"/> in MainMenu.uxml); this object holds the logic: which panels,
    /// in which order, and what each does. Opening a screen only switches its element's display on, so nothing is
    /// created while the game runs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuScreen : MonoBehaviour
    {
        [Tooltip("Name of this screen's element in MainMenu.uxml, e.g. screen-home.")]
        [SerializeField] private string _elementName = "";
        [Tooltip("Panels from left to right, in the same order as in the UXML (panel 1 = image slot 1).")]
        [SerializeField] private List<MenuPanel> _panels = new List<MenuPanel>();

        public string ElementName => _elementName;
        public IReadOnlyList<MenuPanel> Panels => _panels;

        void Awake()
        {
            if (!string.IsNullOrEmpty(_elementName)) return;
            Debug.LogError($"{nameof(MenuScreen)} '{name}': Element Name is empty: type the screen's name from " +
                           "MainMenu.uxml (e.g. screen-home).", this);
            enabled = false;
        }

        /// <summary>Hides this screen's element under <paramref name="root"/>.</summary>
        public void Show(VisualElement root, bool visible) => Show(root, visible, 0, 1, 0f);

        /// <summary>
        /// Shows or hides this screen's element under <paramref name="root"/>. When shown, its panels are bound to their
        /// elements and moved into the menu image's slot regions: panel i into ring slot <paramref name="firstSlot"/> + i
        /// (wrapped round <paramref name="slotCount"/>), each region <paramref name="slotWidth"/> pixels wide.
        /// </summary>
        public void Show(VisualElement root, bool visible, int firstSlot, int slotCount, float slotWidth)
        {
            var element = root?.Q(_elementName);
            if (element == null)
            {
                Debug.LogError($"{nameof(MenuScreen)} '{name}': no element named '{_elementName}' in the menu UXML.", this);
                return;
            }
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) return;
            for (int i = 0; i < _panels.Count; i++)
            {
                if (_panels[i] == null) continue;
                _panels[i].Bind(element);
                if (slotWidth > 0f)
                    _panels[i].PlaceInSlot(Core.UI.MenuRingState.WrapSlot(firstSlot + i, slotCount), slotWidth);
            }
        }
    }
}
