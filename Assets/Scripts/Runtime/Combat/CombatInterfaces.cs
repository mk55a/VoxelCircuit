using System.Collections.Generic;
using CylinderShooter.Core;

namespace CylinderShooter.Combat
{
    public interface IAimSource
    {
        CylinderPosition Position { get; }
        /// <summary>+1 facing screen-right, -1 facing screen-left.</summary>
        float FacingSign { get; }
        float HorizontalVelocity { get; }
    }

    public interface IFireInput
    {
        /// <summary>-1 fire screen-left, +1 fire screen-right, 0 not firing. Independent of where the ship faces.</summary>
        int FireDirection { get; }
    }

    public interface IWeapon
    {
        /// <param name="direction">Screen direction to fire in: negative = left, positive = right.</param>
        bool TryFire(float direction);
    }

    /// <summary>A weapon that can fire several bullets at a time, one per muzzle (e.g. with a power-up).</summary>
    public interface IMuzzles
    {
        int MuzzleCount { get; }

        /// <param name="heights">One bullet per entry: metres above (+) or below (-) the ship's centre.</param>
        void SetMuzzles(IReadOnlyList<float> heights);

        /// <summary>Back to one muzzle in the middle.</summary>
        void ResetMuzzles();
    }

    public interface IBulletPool
    {
        Bullet Get();
    }
}
