using System;

namespace CylinderShooter.Core.Scoring
{
    /// <summary>
    /// The bonus multiplier: 1.00x plus one step per kill, with no cap. Every kill refills a keep timer; when the timer
    /// runs out, or the player is hit, the bonus drops back to 1.00x. The time since the last kill decides the colour
    /// phase (green, yellow, red). Steps are counted as a whole number, so 100 kills is exactly 2.00x, never 1.9999x.
    /// </summary>
    public sealed class BonusMultiplier
    {
        private readonly IScoreSettings _settings;
        private double _owed;       // spent, but still less than one step

        public BonusMultiplier(IScoreSettings settings) => _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        /// <summary>Kills counted into the bonus since it was last at 1.00x.</summary>
        public int Steps { get; private set; }

        /// <summary>
        /// 1 + steps x bonus per kill, rounded to 4 decimals: 0.01 has no exact binary form, and without the rounding
        /// 1.10x could be 1.0999999 and turn 55 points into 50.
        /// </summary>
        public double Value => Math.Round(1.0 + Steps * (double)_settings.BonusPerKill, 4);

        /// <summary>Seconds since the last kill (0 while the bonus is idle).</summary>
        public float SinceLastKill { get; private set; }

        public BonusPhase Phase
        {
            get
            {
                if (Steps == 0) return BonusPhase.Idle;
                if (SinceLastKill < _settings.GreenSeconds) return BonusPhase.Building;
                if (SinceLastKill < _settings.YellowSeconds) return BonusPhase.Warning;
                return BonusPhase.Critical;
            }
        }

        /// <summary>Adds <paramref name="kills"/> steps and refills the keep timer.</summary>
        public void AddKills(int kills)
        {
            if (kills <= 0) return;
            Steps += kills;
            SinceLastKill = 0f;
        }

        /// <summary>Back to 1.00x (the player was hit, or the keep time ran out).</summary>
        public void Reset()
        {
            Steps = 0;
            SinceLastKill = 0f;
            _owed = 0;
        }

        /// <summary>
        /// Takes <paramref name="amount"/> off the bonus, in whole steps: what doesn't fill a step yet is remembered for the
        /// next call, so small amounts every frame add up exactly. Doesn't refill the keep timer. Returns the steps taken.
        /// </summary>
        public int Spend(double amount)
        {
            if (Steps == 0 || !(amount > 0) || _settings.BonusPerKill <= 0f) return 0;
            _owed += amount;
            int steps = Math.Min(Steps, (int)Math.Floor(_owed / _settings.BonusPerKill + 1e-6));
            _owed = Math.Max(0, _owed - steps * (double)_settings.BonusPerKill);
            Steps -= steps;
            if (Steps == 0) Reset();
            return steps;
        }

        /// <summary>Runs the keep timer. Returns true on the frame the bonus is lost.</summary>
        public bool Tick(float deltaTime)
        {
            if (Steps == 0) return false;
            SinceLastKill += Math.Max(0f, deltaTime);
            if (SinceLastKill < _settings.KeepSeconds) return false;
            Reset();
            return true;
        }
    }
}
