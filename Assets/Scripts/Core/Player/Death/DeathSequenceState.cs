using System;

namespace CylinderShooter.Core
{
    /// <summary>Timing of the player's death sequence (a DeathProfile asset in the game, a stub in tests).</summary>
    public interface IDeathSettings
    {
        /// <summary>Game speed while the explosion builds up, e.g. 0.15 (15%).</summary>
        float SlowScale { get; }

        /// <summary>Real seconds the explosion builds up (in slow motion) before it bursts outward.</summary>
        float ChargeSeconds { get; }

        /// <summary>Real seconds the burst takes to reach full size and fade away.</summary>
        float ReleaseSeconds { get; }

        /// <summary>How fast the game speed returns to normal at the burst (per second; higher = snappier).</summary>
        float RecoverRate { get; }

        /// <summary>When the ship reappears, as a fraction of the burst (0.7 = while the explosion is fading).</summary>
        float RespawnAt { get; }
    }

    public enum DeathPhase
    {
        Idle,
        /// <summary>Impact: slow motion, the explosion swells.</summary>
        Charging,
        /// <summary>The explosion bursts outward and the game speed snaps back.</summary>
        Releasing
    }

    /// <summary>
    /// The player's death as a timeline, in real seconds (so slow motion does not stretch it): impact, a short
    /// build-up in slow motion, then the burst, when the game speed snaps back so the explosion feels heavy, and the
    /// ship reappearing while the explosion fades. It only reports; the runtime side moves time, effects and the ship.
    /// </summary>
    public sealed class DeathSequenceState
    {
        private readonly IDeathSettings _settings;
        private float _time;
        private bool _respawned;

        public DeathSequenceState(IDeathSettings settings) =>
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        public DeathPhase Phase { get; private set; }
        public bool IsActive => Phase != DeathPhase.Idle;

        /// <summary>0..1 through the build-up (1 during the burst).</summary>
        public float ChargeProgress { get; private set; }

        /// <summary>0..1 through the burst (0 during the build-up).</summary>
        public float ReleaseProgress { get; private set; }

        /// <summary>The game speed to use now, as a fraction of normal (1 when idle).</summary>
        public float TimeScale
        {
            get
            {
                float slow = Clamp01(_settings.SlowScale);
                switch (Phase)
                {
                    case DeathPhase.Charging: return slow;
                    case DeathPhase.Releasing:
                        float elapsed = ReleaseProgress * Math.Max(0.0001f, _settings.ReleaseSeconds);
                        return 1f - (1f - slow) * (float)Math.Exp(-Math.Max(0f, _settings.RecoverRate) * elapsed);
                    default: return 1f;
                }
            }
        }

        /// <summary>Starts a new sequence (impact).</summary>
        public void Begin()
        {
            Phase = DeathPhase.Charging;
            _time = 0f;
            ChargeProgress = 0f;
            ReleaseProgress = 0f;
            _respawned = false;
        }

        /// <summary>
        /// Advances by <paramref name="realDeltaTime"/>. Reports, for this step only, whether the burst started, the
        /// ship should reappear, or the sequence finished.
        /// </summary>
        public void Tick(float realDeltaTime, out bool released, out bool respawn, out bool finished)
        {
            released = respawn = finished = false;
            if (Phase == DeathPhase.Idle) return;
            _time += Math.Max(0f, realDeltaTime);

            float charge = Math.Max(0f, _settings.ChargeSeconds);
            if (Phase == DeathPhase.Charging)
            {
                ChargeProgress = charge <= 0f ? 1f : Clamp01(_time / charge);
                if (_time < charge) return;
                Phase = DeathPhase.Releasing;
                ChargeProgress = 1f;
                released = true;
            }

            ReleaseProgress = Clamp01((_time - charge) / Math.Max(0.0001f, _settings.ReleaseSeconds));
            if (!_respawned && ReleaseProgress >= Clamp01(_settings.RespawnAt))
            {
                _respawned = true;
                respawn = true;
            }
            if (ReleaseProgress < 1f) return;
            finished = true;
            Phase = DeathPhase.Idle;
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
