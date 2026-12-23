using System;
using UnityEngine;

namespace CylinderShooter.Core
{
    public interface IShieldSettings
    {
        /// <summary>Seconds it takes to swell to full size.</summary>
        float GrowTime { get; }

        /// <summary>Seconds before the end in which it blinks.</summary>
        float WarnTime { get; }

        /// <summary>Seconds of one blink, on and off.</summary>
        float BlinkPeriod { get; }

        /// <summary>Brightness in the dark half of a blink (0..1).</summary>
        float BlinkLow { get; }
    }

    /// <summary>
    /// How long a shield lasts and how it shows that: it swells up, stays, and blinks before it ends, so the player is
    /// never surprised by losing it. Knows nothing about Unity objects.
    /// </summary>
    public sealed class ShieldState
    {
        private readonly IShieldSettings _settings;
        private float _age;

        public ShieldState(IShieldSettings settings) => _settings = settings;

        public float Remaining { get; private set; }
        public bool IsUp => Remaining > 0f;
        public bool IsEnding => IsUp && Remaining <= _settings.WarnTime;

        /// <summary>Share of the full size, 0..1.</summary>
        public float Size
        {
            get
            {
                if (!IsUp) return 0f;
                if (_settings.GrowTime <= 0f) return 1f;
                float left = 1f - Mathf.Clamp01(_age / _settings.GrowTime);     // fast at first, then settling
                return 1f - left * left * left;
            }
        }

        /// <summary>0..1.</summary>
        public float Brightness
        {
            get
            {
                if (!IsUp) return 0f;
                if (!IsEnding || _settings.BlinkPeriod <= 0f) return 1f;
                float blink = (_settings.WarnTime - Remaining) / _settings.BlinkPeriod;
                return blink - Mathf.Floor(blink) < 0.5f ? _settings.BlinkLow : 1f;
            }
        }

        /// <summary>Puts it up. When it is up already it lasts at least this long, and does not swell again.</summary>
        public void Raise(float duration)
        {
            if (!(duration > 0f) || float.IsInfinity(duration)) throw new ArgumentOutOfRangeException(nameof(duration));
            if (!IsUp) _age = 0f;
            Remaining = Mathf.Max(Remaining, duration);
        }

        public void Lower() => Remaining = 0f;

        /// <summary>True in the tick in which it ends.</summary>
        public bool Tick(float deltaTime)
        {
            if (!IsUp) return false;
            _age += deltaTime;
            Remaining = Mathf.Max(0f, Remaining - deltaTime);
            return !IsUp;
        }
    }
}
