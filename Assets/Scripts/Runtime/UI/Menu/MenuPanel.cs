using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// One panel: the logic half of an element in MainMenu.uxml. It holds the one thing the panel does (an
    /// <see cref="IMenuPanelAction"/> component on this object) and whether it is locked. Locking only adds the USS
    /// class "locked" to the element; MainMenu.uss decides what a locked panel looks like.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuPanel : MonoBehaviour
    {
        /// <summary>The USS class a locked panel gets.</summary>
        public const string LockedClass = "locked";

        [Tooltip("Name of this panel's element in MainMenu.uxml, e.g. panel-play.")]
        [SerializeField] private string _elementName = "";
        [Tooltip("What Enter does on this panel: a component on this object such as Open Screen Action or Load Scene " +
                 "Action. Leave empty for a panel that only shows information (Controls).")]
        [SerializeField] private MonoBehaviour _action;
        [Tooltip("Locked panels get the USS class 'locked' and ignore Enter.")]
        [SerializeField] private bool _locked;

        private IMenuPanelAction _panelAction;
        private VisualElement _element;

        public string ElementName => _elementName;
        public bool IsLocked => _locked;
        public IMenuPanelAction Action => _panelAction ??= _action as IMenuPanelAction;

        void Awake()
        {
            _panelAction = _action as IMenuPanelAction;
            if (string.IsNullOrEmpty(_elementName))
                Debug.LogError($"{nameof(MenuPanel)} '{name}': Element Name is empty: type the panel's name from " +
                               "MainMenu.uxml (e.g. panel-play).", this);
            if (_action != null && _panelAction == null)
                Debug.LogError($"{nameof(MenuPanel)} '{name}': Action must be a component that is a menu action " +
                               "(Open Screen Action, Load Scene Action).", this);
        }

        void OnValidate()
        {
            // Dragging a GameObject picks its first component; swap in the action on it if there is one.
            if (_action != null && !(_action is IMenuPanelAction) && _action.TryGetComponent(out IMenuPanelAction found))
                _action = found as MonoBehaviour;
        }

        /// <summary>Finds this panel's element inside its screen's element and shows the lock state on it.</summary>
        public void Bind(VisualElement screen)
        {
            _element = screen?.Q(_elementName);
            if (_element == null)
            {
                Debug.LogError($"{nameof(MenuPanel)} '{name}': no element named '{_elementName}' in its screen.", this);
                return;
            }
            _element.EnableInClassList(LockedClass, _locked);
        }

        /// <summary>Moves the panel's element into ring slot <paramref name="slot"/>'s region of the menu image.</summary>
        public void PlaceInSlot(int slot, float slotWidth)
        {
            if (_element == null) return;
            _element.style.position = Position.Absolute;
            _element.style.left = slot * slotWidth;
            _element.style.top = 0f;
            _element.style.width = slotWidth;
            _element.style.height = Length.Percent(100f);
        }

        /// <summary>Runs the panel's action. Returns false when locked or when the panel has no action.</summary>
        public bool Activate(IMenuNavigator navigator)
        {
            if (_locked || Action == null) return false;
            Action.Run(navigator);
            return true;
        }

        /// <summary>For the future unlock rule. UI Toolkit redraws the image by itself when the class changes.</summary>
        public void SetLocked(bool locked)
        {
            _locked = locked;
            _element?.EnableInClassList(LockedClass, _locked);
        }
    }
}
