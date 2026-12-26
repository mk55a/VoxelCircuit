using UnityEngine;

namespace CylinderShooter.Core.PowerUps
{
    public interface IPowerUpDropSettings
    {
        /// <summary>Kills by the player before it comes.</summary>
        int KillsNeeded { get; }

        /// <summary>Kills after its load is taken before it comes again. 0 = it comes once per run.</summary>
        int KillsBetween { get; }

        /// <summary>Metres above its hovering place where it enters and leaves, out of the screen.</summary>
        float EntryHeight { get; }

        float EnterTime { get; }
        float LeaveTime { get; }

        /// <summary>Metres it floats up and down while it waits.</summary>
        float BobHeight { get; }

        /// <summary>Seconds of one float up and down.</summary>
        float BobPeriod { get; }
    }

    public enum PowerUpDropPhase
    {
        Waiting,        // not here yet
        Entering,       // flying in from above
        Hovering,       // waiting to be taken, for as long as it takes
        Leaving,        // taken: the carrier flies off
        Gone
    }

    /// <summary>
    /// The life of one power-up carrier: comes after enough kills, from above the screen, hovers until the player takes
    /// what it carries, and leaves, once per run or again after more kills. Only decides when and how high; it knows nothing about Unity objects.
    /// </summary>
    public sealed class PowerUpDropState
    {
        private readonly IPowerUpDropSettings _settings;
        private float _time;
        private bool _cameBefore;

        public PowerUpDropState(IPowerUpDropSettings settings) => _settings = settings;

        public PowerUpDropPhase Phase { get; private set; }

        /// <summary>Kills counted towards its next visit.</summary>
        public int Kills { get; private set; }
        public bool IsVisible => Phase != PowerUpDropPhase.Waiting && Phase != PowerUpDropPhase.Gone;
        public bool CanBeTaken => Phase == PowerUpDropPhase.Entering || Phase == PowerUpDropPhase.Hovering;

        /// <summary>Metres above (or, while floating, just below) its hovering place.</summary>
        public float HeightOffset
        {
            get
            {
                switch (Phase)
                {
                    case PowerUpDropPhase.Entering:
                    {
                        float left = 1f - Share(_settings.EnterTime);           // fast at first, then settling
                        return _settings.EntryHeight * left * left * left;
                    }
                    case PowerUpDropPhase.Hovering:
                        return _settings.BobPeriod > 0f
                            ? -_settings.BobHeight * Mathf.Sin(_time / _settings.BobPeriod * 2f * Mathf.PI) : 0f;
                    case PowerUpDropPhase.Leaving:
                    {
                        float gone = Share(_settings.LeaveTime);                // slow at first, then away
                        return _settings.EntryHeight * gone * gone;
                    }
                    default:
                        return _settings.EntryHeight;
                }
            }
        }

        /// <summary>Counts a kill. True when this one makes the carrier come.</summary>
        public bool AddKill()
        {
            Kills++;
            if (Phase != PowerUpDropPhase.Waiting || Kills < (_cameBefore ? _settings.KillsBetween : _settings.KillsNeeded))
                return false;
            Enter(PowerUpDropPhase.Entering);
            return true;
        }

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            if (Phase == PowerUpDropPhase.Entering && _time >= _settings.EnterTime) Enter(PowerUpDropPhase.Hovering);
            else if (Phase == PowerUpDropPhase.Leaving && _time >= _settings.LeaveTime) Finish();
        }

        /// <summary>The player takes it. False when there is nothing to take.</summary>
        public bool TryTake()
        {
            if (!CanBeTaken) return false;
            Enter(PowerUpDropPhase.Leaving);
            return true;
        }

        /// <summary>A new run: it may come again.</summary>
        public void Reset()
        {
            Kills = 0;
            _cameBefore = false;
            Enter(PowerUpDropPhase.Waiting);
        }

        private void Finish()
        {
            if (_settings.KillsBetween <= 0)
            {
                Enter(PowerUpDropPhase.Gone);
                return;
            }
            Kills = 0;          // kills made while it hovered don't count, so one drone never follows straight on another
            _cameBefore = true;
            Enter(PowerUpDropPhase.Waiting);
        }

        private float Share(float duration) => duration > 0f ? Mathf.Clamp01(_time / duration) : 1f;

        private void Enter(PowerUpDropPhase phase)
        {
            Phase = phase;
            _time = 0f;
        }
    }
}
