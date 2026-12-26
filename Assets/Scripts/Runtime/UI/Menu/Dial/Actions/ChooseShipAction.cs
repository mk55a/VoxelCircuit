using CylinderShooter.Core;
using CylinderShooter.Ship;
using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>Makes a ship the player's ship and goes back.</summary>
    public sealed class ChooseShipAction : MonoBehaviour, IDialAction, IShipOffer
    {
        [Tooltip("The ship (Tuning/Player/Ships). It has to be in the Ship Roster too, or it can't be found again.")]
        [SerializeField] private ShipDesign _design;

        public ShipDesign Design => _design;

        private void Awake()
        {
            if (_design != null) return;
            Debug.LogError($"{nameof(ChooseShipAction)} on '{name}': 'Design' is empty: use one of Tuning/Player/Ships.", this);
            enabled = false;
        }

        public void Run(IDialNavigator navigator)
        {
            if (!enabled || !ServiceLocator.TryGet<IShipChoice>(out var choice)) return;
            choice.Choose(ShipChoiceBook.FirstPlayer, _design);
            navigator.Back();
        }
    }
}
