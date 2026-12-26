using System;

namespace CylinderShooter.Core
{
    /// <summary>How many burning pieces an explosion throws, and how they fly (a DeathProfile in the game).</summary>
    public interface IFragmentSettings
    {
        int FewestFragments { get; }
        int MostFragments { get; }
        /// <summary>One more piece for every this much bonus above 1.00x. 0 = always the fewest.</summary>
        float BonusPerFragment { get; }
        /// <summary>Metres per second at the burst.</summary>
        float FragmentSpeed { get; }
        /// <summary>How quickly the air stops a piece, per second.</summary>
        float FragmentDrag { get; }
        /// <summary>Metres per second, per second.</summary>
        float FragmentGravity { get; }
        float FragmentBurnSeconds { get; }
    }

    /// <summary>
    /// One burning piece of the ship's energy core, thrown out of the explosion. It flies along the cylinder (metres along it
    /// and up), not in a straight line, so it stays in the plane the game is played in. Air stops it, gravity bends its path,
    /// and it burns out.
    /// </summary>
    public sealed class BlastFragment
    {
        private readonly IFragmentSettings _settings;
        private float _speedAlong, _speedUp, _age;

        public BlastFragment(IFragmentSettings settings) =>
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        /// <summary>Metres from the middle of the explosion.</summary>
        public float Along { get; private set; }
        public float Up { get; private set; }
        public bool IsBurning { get; private set; }

        /// <summary>1 when thrown, 0 when burned out. Stays bright for most of the flight.</summary>
        public float Heat
        {
            get
            {
                if (!IsBurning) return 0f;
                float burned = _age / Math.Max(0.01f, _settings.FragmentBurnSeconds);
                return 1f - burned * burned;
            }
        }

        /// <summary>How many pieces a ship with this bonus throws.</summary>
        public static int CountFor(double bonus, IFragmentSettings settings)
        {
            int fewest = Math.Max(0, settings.FewestFragments);
            int extra = settings.BonusPerFragment > 0f
                ? (int)Math.Min(1000.0, Math.Floor(Math.Max(0.0, bonus - 1.0) / settings.BonusPerFragment + 1e-4)) : 0;
            return Math.Max(fewest, Math.Min(settings.MostFragments, fewest + extra));
        }

        /// <param name="index">Which of the <paramref name="count"/> pieces: they are spread evenly round.</param>
        /// <param name="turn">0 to 1: turns and mirrors the whole pattern, so no two explosions throw the same way.</param>
        /// <param name="wobble">-1 to 1: this piece's own share of chance.</param>
        public void Throw(int index, int count, float turn, float wobble)
        {
            // The first piece always goes to one side, never straight up: with two pieces, both would leave the screen unseen.
            double mirror = turn < 0.5f ? -1.0 : 1.0;
            double turned = (turn * 2.0 % 1.0 - 0.5) * 0.4;
            double angle = 2.0 * Math.PI * (index + turned + wobble * 0.1) / Math.Max(1, count);
            double along = Math.Cos(angle) * mirror;
            // Flatter than a circle and a little upward: the screen is wide, and straight down is the deck.
            double up = Math.Sin(angle) * 0.55 + 0.2;
            double length = Math.Max(1e-4, Math.Sqrt(along * along + up * up));
            float speed = _settings.FragmentSpeed * (1f + 0.15f * wobble);
            _speedAlong = (float)(along / length) * speed;
            _speedUp = (float)(up / length) * speed;
            Along = Up = _age = 0f;
            IsBurning = true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsBurning || deltaTime <= 0f) return;
            _age += deltaTime;
            if (_age >= _settings.FragmentBurnSeconds)
            {
                IsBurning = false;
                return;
            }
            // Worked out exactly, so the path is the same at 30 and at 120 frames per second.
            float drag = Math.Max(0.01f, _settings.FragmentDrag);
            float left = (float)Math.Exp(-drag * deltaTime);
            float metresPerSpeed = (1f - left) / drag;
            float falling = -_settings.FragmentGravity / drag;      // the speed at which air and gravity balance
            Along += _speedAlong * metresPerSpeed;
            Up += falling * deltaTime + (_speedUp - falling) * metresPerSpeed;
            _speedAlong *= left;
            _speedUp = falling + (_speedUp - falling) * left;
        }
    }
}
