using CylinderShooter.Ship;
using UnityEngine;

namespace CylinderShooter.PowerUps
{
    /// <summary>
    /// What a power-up does to the ship. A new power-up is a new asset (and, if it does something new, a new class here):
    /// the carrier that brings it doesn't change.
    /// </summary>
    public abstract class PowerUpEffect : ScriptableObject
    {
        /// <summary>What the scene must have for it to work, for error messages.</summary>
        public abstract string Needs { get; }

        /// <summary>Gives it to the ship. False when the ship can't use it.</summary>
        public abstract bool Apply(ShipController ship);

        /// <summary>Takes it away again, at the start of a new run.</summary>
        public abstract void Remove(ShipController ship);
    }
}
