using System;

namespace CylinderShooter.Core
{
    public interface IBoostHeatSettings
    {
        /// <summary>Metres of boosting until the ship is at full heat.</summary>
        float BoostHeatDistance { get; }

        /// <summary>Seconds to cool down from full heat after a boost.</summary>
        float BoostCoolSeconds { get; }
    }

    /// <summary>
    /// How far a boost has built up, 0 to 1. It grows with the distance flown, not with time, so a boost that is stuck
    /// turning round doesn't build up. The flame and the shock cone both show this one number.
    /// </summary>
    public sealed class BoostHeat
    {
        private readonly IBoostHeatSettings _settings;

        public BoostHeat(IBoostHeatSettings settings) => _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        public float Value { get; private set; }

        /// <param name="metres">Distance flown along the ring in this step, either way.</param>
        public void Tick(bool boosting, float metres, float dt)
        {
            Value = boosting
                ? Math.Min(1f, Value + Math.Abs(metres) / Math.Max(0.01f, _settings.BoostHeatDistance))
                : Math.Max(0f, Value - dt / Math.Max(0.01f, _settings.BoostCoolSeconds));
        }

        public void Reset() => Value = 0f;
    }
}
