using System;

namespace CylinderShooter.Core
{
    /// <summary>How the gas of an explosion behaves (a DeathProfile asset in the game, a stub in tests).</summary>
    public interface IFireballSettings
    {
        /// <summary>Seconds after the burst until the fire has lost about two thirds of its heat.</summary>
        float CoolSeconds { get; }

        /// <summary>Seconds after the burst until the last glowing gas is gone.</summary>
        float AfterglowSeconds { get; }

        /// <summary>Speed hot gas ends up rising at, in metres per second.</summary>
        float RiseSpeed { get; }

        /// <summary>How empty the middle gets once the gas is thrown outward: 0 = stays full, 0.8 = a thin shell.</summary>
        float Hollow { get; }
    }

    /// <summary>
    /// The physics of a fireball after the burst: it cools the way everything hot cools (fast at first, then slower), what
    /// has cooled is a faint glow that thins out, hot gas rises, and the middle empties because the gas flies outward (which is also
    /// what keeps the ship visible when it comes back there). Runs in game time, so slow motion slows the fire too.
    /// The size is not in here: that is the blast's reach, and it decides which enemies die.
    /// </summary>
    public sealed class FireballGas
    {
        // Seconds before rising gas is up to speed, and before the middle has emptied.
        private const float RiseDelay = 0.4f, HollowDelay = 0.16f;

        private readonly IFireballSettings _settings;

        public FireballGas(IFireballSettings settings) =>
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        /// <summary>There is still fire or glowing gas to draw.</summary>
        public bool IsVisible { get; private set; }

        /// <summary>Game seconds since the impact: moves the pattern in the gas.</summary>
        public float Flow { get; private set; }

        /// <summary>Game seconds since the burst.</summary>
        public float Age { get; private set; }

        /// <summary>1 until the burst, then falling towards 0.</summary>
        public float Heat => (float)Math.Exp(-Age / Math.Max(0.01f, _settings.CoolSeconds));

        /// <summary>How much gas is left: 1 until the burst, 0 when the last gas is gone.</summary>
        public float Amount
        {
            get
            {
                float gone = Math.Min(1f, Age / Math.Max(0.01f, _settings.AfterglowSeconds));
                return 1f - gone * gone * (3f - 2f * gone);
            }
        }

        /// <summary>Radius of the empty middle, as a fraction of the fireball.</summary>
        public float Hollow => _settings.Hollow * (1f - (float)Math.Exp(-Age / HollowDelay));

        /// <summary>Metres the fireball has risen.</summary>
        public float Rise => _settings.RiseSpeed * (Age - RiseDelay * (1f - (float)Math.Exp(-Age / RiseDelay)));

        /// <summary>Impact: a new, fully hot fireball.</summary>
        public void Ignite()
        {
            IsVisible = true;
            Flow = 0f;
            Age = 0f;
        }

        /// <param name="deltaTime">Game seconds.</param>
        /// <param name="hasBurst">False while the fireball is still building up: it stays hot.</param>
        public void Tick(float deltaTime, bool hasBurst)
        {
            if (!IsVisible) return;
            deltaTime = Math.Max(0f, deltaTime);
            Flow += deltaTime;
            if (!hasBurst) return;
            Age += deltaTime;
            if (Age >= _settings.AfterglowSeconds) IsVisible = false;
        }
    }
}
