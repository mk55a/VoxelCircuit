using CylinderShooter.Ship;
using UnityEngine;

namespace CylinderShooter.PowerUps
{
    /// <summary>Health: gives the player more ships (LIVES on the HUD).</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Power-Ups/Extra Ship")]
    public sealed class ExtraShipPowerUp : PowerUpEffect
    {
        [Tooltip("Ships added each time it is taken.")]
        [SerializeField, Min(1)] private int _ships = 1;

        public override string Needs => "a PlayerLife on the ship";

        public override bool Apply(ShipController ship)
        {
            var life = ship.GetComponentInChildren<PlayerLife>(true);
            if (life == null) return false;
            life.AddLives(_ships);
            return true;
        }

        // Ships already won are not taken back: lives are not refilled by a new run either.
        public override void Remove(ShipController ship) { }
    }
}
