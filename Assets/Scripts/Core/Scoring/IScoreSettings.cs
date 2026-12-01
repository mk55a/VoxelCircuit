namespace CylinderShooter.Core.Scoring
{
    /// <summary>The scoring rules a level plays by (a ScoreProfile asset in the game, a stub in tests).</summary>
    public interface IScoreSettings
    {
        /// <summary>Bonus added per kill, e.g. 0.01 (1.00x to 1.01x).</summary>
        float BonusPerKill { get; }

        /// <summary>Points are rounded to a multiple of this, e.g. 10 (55 becomes 60).</summary>
        int RoundTo { get; }

        /// <summary>Seconds after the last kill that the bonus stays green.</summary>
        float GreenSeconds { get; }

        /// <summary>Seconds after the last kill that it stays yellow (from GreenSeconds to this).</summary>
        float YellowSeconds { get; }

        /// <summary>Seconds after the last kill that it is lost (red and blinking from YellowSeconds to this).</summary>
        float KeepSeconds { get; }
    }

    /// <summary>The bonus's colour phase, which the HUD shows. Idle = 1.00x in white.</summary>
    public enum BonusPhase
    {
        Idle,
        Building,
        Warning,
        Critical
    }
}
