using System.Collections.Generic;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>The ships a player can choose from.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Player/Ship Roster")]
    public sealed class ShipRoster : ScriptableObject
    {
        [Tooltip("All ships (Tuning/Player/Ships). The first one is flown until the player chooses another. A choice is " +
                 "saved under the asset's name: after renaming a design, players who chose it start with the first again.")]
        [SerializeField] private List<ShipDesign> _ships = new List<ShipDesign>();

        public IReadOnlyList<ShipDesign> Ships => _ships;

        /// <summary>The ship with this asset name, or the first one.</summary>
        public ShipDesign Find(string designName)
        {
            foreach (var ship in _ships)
                if (ship != null && ship.name == designName) return ship;
            return _ships.Count > 0 ? _ships[0] : null;
        }
    }
}
