using CylinderShooter.Combat;
using CylinderShooter.Ship;
using UnityEngine;

namespace CylinderShooter.PowerUps
{
    /// <summary>Changes how many bullets the ship's cannon fires at a time, and from where.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Power-Ups/Muzzles")]
    public sealed class MuzzlePowerUp : PowerUpEffect
    {
        [Tooltip("One bullet per entry: how far above (+) or below (-) the ship's centre it starts, in metres. Two bullets " +
                 "cover a taller strip; further apart than about 1.2 m a small enemy fits between them.")]
        [SerializeField] private float[] _muzzleHeights = { 0.45f, -0.45f };

        public override string Needs => "a MainCannon on the ship and at least one Muzzle Height";

        public override bool Apply(ShipController ship)
        {
            var weapon = ship.GetComponentInChildren<IMuzzles>(true);
            if (weapon == null || _muzzleHeights == null || _muzzleHeights.Length == 0) return false;
            weapon.SetMuzzles(_muzzleHeights);
            return true;
        }

        public override void Remove(ShipController ship) => ship.GetComponentInChildren<IMuzzles>(true)?.ResetMuzzles();
    }
}
