using System;

namespace CylinderShooter.Core
{
    public enum PlayerStatus
    {
        Alive,
        Respawning,
        Invulnerable,
        /// <summary>The last life was lost: no respawn (game over).</summary>
        Dead
    }

    /// <summary>What the HUD reads about the player's lives.</summary>
    public interface ILivesReadout
    {
        int Lives { get; }
        event Action<int> LivesChanged;
    }

    public sealed class PlayerLifeState
    {
        private readonly float _respawnDelay;
        private readonly float _invulnerabilityDuration;
        private readonly bool _endWhenOutOfLives;
        private float _remaining;

        /// <param name="endWhenOutOfLives">
        /// True: lives count the ships left, including the one flying (LIVES x3 = three ships). Losing the last one
        /// (lives reach 0) ends the run (<see cref="PlayerStatus.Dead"/>). False: the ship always respawns (the old
        /// behaviour, handy for test scenes).
        /// </param>
        public PlayerLifeState(int startingLives, float respawnDelay, float invulnerabilityDuration,
            bool endWhenOutOfLives = false)
        {
            if (startingLives < 0 || respawnDelay < 0f || invulnerabilityDuration < 0f
                || float.IsNaN(respawnDelay) || float.IsInfinity(respawnDelay)
                || float.IsNaN(invulnerabilityDuration) || float.IsInfinity(invulnerabilityDuration))
            {
                throw new ArgumentOutOfRangeException(nameof(startingLives), "Lives and durations must be finite and non-negative.");
            }

            Lives = startingLives;
            _respawnDelay = respawnDelay;
            _invulnerabilityDuration = invulnerabilityDuration;
            _endWhenOutOfLives = endWhenOutOfLives;
        }

        public event Action<int> OnLivesChanged;
        public event Action<PlayerStatus> OnStatusChanged;

        public int Lives { get; private set; }
        public PlayerStatus Status { get; private set; }

        public void AddLives(int count)
        {
            if (count < 0 || count > int.MaxValue - Lives)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            SetLives(Lives + count);
        }

        public void RemoveLives(int count)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            SetLives(Math.Max(0, Lives - count));
        }

        public bool TryDestroy()
        {
            if (Status != PlayerStatus.Alive)
            {
                return false;
            }

            RemoveLives(1);
            if (Lives == 0 && _endWhenOutOfLives)
            {
                _remaining = 0f;
                SetStatus(PlayerStatus.Dead);
                return true;
            }
            _remaining = _respawnDelay;
            SetStatus(PlayerStatus.Respawning);
            return true;
        }

        /// <summary>
        /// Ends the respawn wait now (the death sequence brings the ship back as its explosion fades). Returns false
        /// when the ship is not waiting to respawn.
        /// </summary>
        public bool CompleteRespawn()
        {
            if (Status != PlayerStatus.Respawning) return false;
            _remaining = _invulnerabilityDuration;
            SetStatus(_remaining > 0f ? PlayerStatus.Invulnerable : PlayerStatus.Alive);
            return true;
        }

        /// <summary>
        /// Makes a living ship untouchable for at least <paramref name="seconds"/> (e.g. while a shockwave builds up).
        /// Never shortens existing invulnerability and does nothing while respawning.
        /// </summary>
        public void GrantInvulnerability(float seconds)
        {
            if (seconds < 0f || float.IsNaN(seconds) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }
            if (Status == PlayerStatus.Respawning || Status == PlayerStatus.Dead || seconds == 0f)
            {
                return;
            }
            if (Status == PlayerStatus.Invulnerable)
            {
                _remaining = Math.Max(_remaining, seconds);
                return;
            }
            _remaining = seconds;
            SetStatus(PlayerStatus.Invulnerable);
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime < 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }
            if (Status == PlayerStatus.Alive || Status == PlayerStatus.Dead)
            {
                return;
            }

            _remaining -= deltaTime;
            if (_remaining > 0f)
            {
                return;
            }
            if (Status == PlayerStatus.Respawning)
            {
                _remaining = _invulnerabilityDuration;
                SetStatus(_remaining > 0f ? PlayerStatus.Invulnerable : PlayerStatus.Alive);
                return;
            }
            SetStatus(PlayerStatus.Alive);
        }

        private void SetLives(int value)
        {
            if (Lives == value)
            {
                return;
            }
            Lives = value;
            OnLivesChanged?.Invoke(value);
        }

        private void SetStatus(PlayerStatus value)
        {
            Status = value;
            OnStatusChanged?.Invoke(value);
        }
    }
}
