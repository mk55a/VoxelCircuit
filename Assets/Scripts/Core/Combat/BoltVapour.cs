using System;

namespace CylinderShooter.Core
{
    /// <summary>How long the gas of a bolt lasts (a BoltVapourProfile asset in the game, a stub in tests).</summary>
    public interface IBoltVapourSettings
    {
        /// <summary>Seconds until gas that boiled off the flying bolt is gone.</summary>
        float TrailSeconds { get; }

        /// <summary>Seconds the bolt takes to turn into vapour and disappear once it has ended.</summary>
        float VaporiseSeconds { get; }
    }

    /// <summary>
    /// One plasma bolt: gas boils off it while it flies, and where it ends all of it turns into vapour. A bolt flies straight
    /// at one speed, so the age of its gas follows from the distance behind it and nothing has to be stored per puff.
    /// Only the look: hits and range are the bullet's business.
    /// </summary>
    public sealed class BoltVapour
    {
        private IBoltVapourSettings _settings;

        public BoltVapour(IBoltVapourSettings settings) => Use(settings);

        /// <summary>Another kind of bolt from now on. Pooled bolts are shared by every ship.</summary>
        public void Use(IBoltVapourSettings settings) =>
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        public float Speed { get; private set; }

        /// <summary>Metres flown. The pattern in the gas is counted in it, so it stays where it is in the air.</summary>
        public float Flown { get; private set; }

        public bool IsVaporising { get; private set; }

        /// <summary>Seconds since the bolt ended.</summary>
        public float SinceEnd { get; private set; }

        /// <summary>0 while it flies, 1 when it is all gone.</summary>
        public float Vaporised => !IsVaporising ? 0f : Duration <= 0f ? 1f : Math.Min(1f, SinceEnd / Duration);

        public bool IsGone => IsVaporising && SinceEnd >= Duration;

        /// <summary>Metres of gas behind the bolt. It starts at the muzzle, so a fresh bolt has almost none.</summary>
        public float TrailLength => Math.Min(Flown, Speed * Math.Max(0f, _settings.TrailSeconds));

        // The gas of the last metre flown must be gone too before the bolt goes back to its pool.
        private float Duration => Math.Max(_settings.VaporiseSeconds, _settings.TrailSeconds);

        /// <param name="speed">Metres per second.</param>
        public void Launch(float speed)
        {
            Speed = Math.Max(0f, speed);
            Flown = 0f;
            SinceEnd = 0f;
            IsVaporising = false;
        }

        /// <summary>It hit something or reached the end of its range.</summary>
        public void Vaporise() => IsVaporising = true;

        public void Tick(float deltaTime)
        {
            deltaTime = Math.Max(0f, deltaTime);
            if (IsVaporising) SinceEnd += deltaTime;
            else Flown += Speed * deltaTime;
        }
    }
}
