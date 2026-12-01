using System;

namespace CylinderShooter.Core.Scoring
{
    /// <summary>
    /// The score: each kill adds its kill score times the current bonus, rounded to the nearest multiple of RoundTo
    /// (so the last digit is always 0). Kills that happen together (a shockwave) are scored at the bonus they found,
    /// then all raise the bonus at once.
    /// </summary>
    public sealed class ScoreKeeper
    {
        private readonly IScoreSettings _settings;

        public ScoreKeeper(IScoreSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Bonus = new BonusMultiplier(settings);
        }

        public long Score { get; private set; }
        public BonusMultiplier Bonus { get; }

        /// <summary>What one kill worth <paramref name="killScore"/> gives at the current bonus.</summary>
        public long PointsFor(int killScore) => RoundToStep(killScore * Bonus.Value, _settings.RoundTo);

        /// <summary>Adds points for a kill without raising the bonus yet (call <see cref="EndBatch"/> after a group).</summary>
        public long AddKill(int killScore)
        {
            if (killScore <= 0) return 0;
            long points = PointsFor(killScore);
            Score += points;
            return points;
        }

        /// <summary>Raises the bonus by the kills of this batch (one frame).</summary>
        public void EndBatch(int kills) => Bonus.AddKills(kills);

        public void Reset()
        {
            Score = 0;
            Bonus.Reset();
        }

        /// <summary>Rounds to the nearest multiple of <paramref name="step"/>; halves round up (55 to 60).</summary>
        public static long RoundToStep(double value, int step)
        {
            if (step <= 1) return (long)Math.Round(value, MidpointRounding.AwayFromZero);
            return (long)Math.Round(value / step, MidpointRounding.AwayFromZero) * step;
        }
    }
}
