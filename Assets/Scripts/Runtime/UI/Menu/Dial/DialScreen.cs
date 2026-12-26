using System;
using System.Collections.Generic;
using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>One word on the dial: its element in the UXML and what Enter does on it.</summary>
    [Serializable]
    public sealed class DialItem
    {
        [Tooltip("Name of the word's element in DialMenu.uxml, inside this screen's element.")]
        [SerializeField] private string _elementName = "";
        [Tooltip("What the Enter button at the bottom right says, e.g. OPEN. Empty = no button: the word is only there to read.")]
        [SerializeField] private string _prompt = "";
        [Tooltip("What Enter does: a component with an action (Open Dial Screen Action, Launch Level Action ...). Empty = nothing.")]
        [SerializeField] private MonoBehaviour _action;
        [Tooltip("Optional: writes the line under the word. Empty = the action if it can, else the text in the UXML.")]
        [SerializeField] private MonoBehaviour _detail;

        public string ElementName => _elementName;
        public string Prompt => _prompt;
        public MonoBehaviour ActionField => _action;
        public MonoBehaviour DetailField => _detail;
        public IDialAction Action => _action as IDialAction;
        public IDialDetail Detail => (_detail != null ? _detail : _action) as IDialDetail;
        public IShipOffer ShipOffer => _action as IShipOffer;
    }

    /// <summary>
    /// The logic half of one menu screen: a list of words round the dial. How it looks is in DialMenu.uxml and .uss.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DialScreen : MonoBehaviour
    {
        [Tooltip("Name of the screen's element in DialMenu.uxml.")]
        [SerializeField] private string _elementName = "";
        [Tooltip("Shown under the logo. Empty on the home screen.")]
        [SerializeField] private string _title = "";
        [Tooltip("On: after the last word comes the first again. Off: the dial stops at the ends.")]
        [SerializeField] private bool _wraps;
        [Tooltip("The words, from top to bottom.")]
        [SerializeField] private List<DialItem> _items = new List<DialItem>();

        public string ElementName => _elementName;
        public string Title => _title;
        public bool Wraps => _wraps;
        public IReadOnlyList<DialItem> Items => _items;

        /// <summary>What is wrong with the setup, or null.</summary>
        public string Problem
        {
            get
            {
                if (string.IsNullOrEmpty(_elementName)) return "'Element Name' is empty";
                if (_items.Count == 0) return "'Items' is empty";
                foreach (var item in _items)
                {
                    if (string.IsNullOrEmpty(item.ElementName)) return "an item has no 'Element Name'";
                    if (item.ActionField != null && item.Action == null)
                        return $"the 'Action' of '{item.ElementName}' is a {item.ActionField.GetType().Name}, which is no menu action";
                    if (item.DetailField != null && !(item.DetailField is IDialDetail))
                        return $"the 'Detail' of '{item.ElementName}' is a {item.DetailField.GetType().Name}, which writes no line";
                }
                return null;
            }
        }
    }
}
