using System;

namespace CylinderShooter.Core
{
    /// <summary>How shockwaves are earned (a ShockwaveSupplyProfile asset in the game, a stub in tests).</summary>
    public interface IShockwaveSupplySettings
    {
        /// <summary>Shockwaves at the start of a run.</summary>
        int StartCount { get; }

        /// <summary>The most the player can hold.</summary>
        int MaxCount { get; }

        /// <summary>Kills that earn one more. 0 = none are earned.</summary>
        int KillsPerShockwave { get; }
    }

    /// <summary>What the HUD reads about the player's shockwaves.</summary>
    public interface IShockwaveReadout
    {
        int Count { get; }

        /// <summary>One was used.</summary>
        event Action Used;

        /// <summary>One was earned.</summary>
        event Action Gained;

        /// <summary>The player pressed the button with none left.</summary>
        event Action Refused;
    }

    /// <summary>The shockwaves the player can use up.</summary>
    public interface IShockwaveStock : IShockwaveReadout
    {
        /// <summary>Takes one. False when there are none.</summary>
        bool TryUse();
    }

    /// <summary>
    /// The shockwaves the player has: a few at the start, and one more for every so many kills. While the player is full,
    /// kills don't count, so holding on to them has a price and a used one is never replaced at once.
    /// </summary>
    public sealed class ShockwaveSupply : IShockwaveStock
    {
        private readonly IShockwaveSupplySettings _settings;

        public ShockwaveSupply(IShockwaveSupplySettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Count = Math.Max(0, Math.Min(settings.StartCount, settings.MaxCount));
        }

        public int Count { get; private set; }

        /// <summary>Kills counted toward the next one.</summary>
        public int Kills { get; private set; }

        public event Action Used;
        public event Action Gained;
        public event Action Refused;

        public void AddKill()
        {
            if (_settings.KillsPerShockwave <= 0 || Count >= _settings.MaxCount) return;
            if (++Kills < _settings.KillsPerShockwave) return;
            Kills = 0;
            Count++;
            Gained?.Invoke();
        }

        /// <summary>Takes one. False (and <see cref="Refused"/>) when there are none.</summary>
        public bool TryUse()
        {
            if (Count == 0)
            {
                Refused?.Invoke();
                return false;
            }
            Count--;
            Used?.Invoke();
            return true;
        }
    }
}
