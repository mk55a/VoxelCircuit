using System;
using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Levels
{
    /// <summary>
    /// Counts and removes enemies through the contact hazard registry, which every enemy registers in. Works with
    /// whatever spawned them. The enemy pool's own registry will replace this.
    /// </summary>
    public sealed class HazardBattlefield : IBattlefield
    {
        private readonly ContactHazardRegistry _hazards;
        private readonly IFormingEnemies _forming;

        /// <param name="forming">Optional: enemies still materialising. They count as alive and are cleared too.</param>
        public HazardBattlefield(ContactHazardRegistry hazards, IFormingEnemies forming = null)
        {
            _forming = forming;
            _hazards = hazards ?? throw new ArgumentNullException(nameof(hazards));
        }

        /// <summary>Shots in the air are hazards too, but a stage shouldn't wait for them.</summary>
        public int AliveEnemies
        {
            get
            {
                int count = _forming?.FormingCount ?? 0;
                var hazards = _hazards.Hazards;
                for (int i = 0; i < hazards.Count; i++)
                    if (!(hazards[i] is IProjectileHazard)) count++;
                return count;
            }
        }

        public void RemoveAllEnemies()
        {
            _forming?.CancelForming();
            // Backwards: deactivating an enemy removes it from the registry.
            for (int i = _hazards.Hazards.Count - 1; i >= 0; i--)
            {
                if (i < _hazards.Hazards.Count && _hazards.Hazards[i] is Component enemy && enemy != null)
                    enemy.gameObject.SetActive(false);
            }
        }
    }
}
