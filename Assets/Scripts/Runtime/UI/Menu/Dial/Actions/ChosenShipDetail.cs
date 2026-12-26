using CylinderShooter.Core;
using CylinderShooter.Ship;
using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>Writes which ship is flown under a word.</summary>
    public sealed class ChosenShipDetail : MonoBehaviour, IDialDetail
    {
        [Tooltip("{0} is the ship's name.")]
        [SerializeField] private string _text = "Flying the {0}";

        public string Detail
        {
            get
            {
                var ship = ServiceLocator.TryGet<IShipChoice>(out var choice) ? choice.DesignOf(ShipChoiceBook.FirstPlayer) : null;
                return ship == null ? "" : string.Format(_text, ship.DisplayName);
            }
        }
    }
}
