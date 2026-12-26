using System;

namespace CylinderShooter.Core
{
    /// <summary>
    /// Anything that can take a hit and survive it. Hit feedback (a flash, a sound) listens here, so the enemy doesn't
    /// need to know about it.
    /// </summary>
    public interface IHitReporter
    {
        /// <summary>Raised for each hit it survives. The last hit raises <see cref="IDestructible.Destroyed"/> instead.</summary>
        event Action HitTaken;
    }
}
