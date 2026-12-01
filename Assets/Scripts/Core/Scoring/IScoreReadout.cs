using System;

namespace CylinderShooter.Core.Scoring
{
    /// <summary>
    /// What the HUD (or anything else) reads about the score. The HUD only listens; it never changes the score.
    /// </summary>
    public interface IScoreReadout
    {
        long Score { get; }
        double Bonus { get; }
        BonusPhase Phase { get; }

        /// <summary>The bonus rose by this many steps this frame (for the bounce).</summary>
        event Action<int> BonusRaised;

        /// <summary>The bonus dropped back to 1.00x (keep time ran out, or the player was hit).</summary>
        event Action BonusLost;
    }

    /// <summary>Kills that can score: the enemy's kill score and why it died. The enemy pool raises these.</summary>
    public interface IKillReport
    {
        event Action<int, DestructionCause> EnemyKilled;
    }
}
