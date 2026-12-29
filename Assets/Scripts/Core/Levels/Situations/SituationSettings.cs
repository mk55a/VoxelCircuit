using System;
using System.Collections.Generic;

namespace CylinderShooter.Core
{
    /// <summary>What an enemy does to the player. A situation asks for jobs, not for enemies, so a new enemy joins in by itself.</summary>
    [Flags]
    public enum EnemyJobs
    {
        None = 0,
        /// <summary>Comes after the player.</summary>
        Chase = 1,
        /// <summary>Takes away space to fly in.</summary>
        Block = 2,
        /// <summary>Fills the air with shots.</summary>
        Shoot = 4,
        Any = Chase | Block | Shoot
    }

    /// <summary>Which side of the screen a situation comes from.</summary>
    public enum SituationSides
    {
        /// <summary>Decided each time: left, right or both.</summary>
        Any,
        Left,
        Right,
        /// <summary>Both sides, equally strong.</summary>
        Both,
        /// <summary>Both sides, most of it from the left.</summary>
        LeanLeft,
        /// <summary>Both sides, most of it from the right.</summary>
        LeanRight
    }

    /// <summary>
    /// A short attack made of several groups, described by what it does to the player ("pressure from the left"), not by
    /// its enemies. The director fills it differently every time, so the same situation never has to look the same twice.
    /// </summary>
    public interface ISituation
    {
        string DisplayName { get; }
        SituationSides Sides { get; }

        /// <summary>Only enemies with one of these jobs take part.</summary>
        EnemyJobs Jobs { get; }

        /// <summary>Credits it needs to be worth sending. With less, the director waits or picks another.</summary>
        float SmallestCredits { get; }

        /// <summary>Credits at full strength.</summary>
        float FullCredits { get; }

        /// <summary>Formations of its own. An enemy listed here uses only these in this situation; others use their own.</summary>
        IReadOnlyList<ISituationShape> Shapes { get; }
    }

    /// <summary>A formation an enemy flies in only during one situation.</summary>
    public interface ISituationShape
    {
        IEnemyType Enemy { get; }
        IFormationOption Formation { get; }
    }

    /// <summary>One row of a stage's situation list.</summary>
    public interface IStageSituation
    {
        ISituation Situation { get; }

        /// <summary>Chance of being picked, compared with the other rows.</summary>
        float Weight { get; }
    }

    /// <summary>How situations follow each other. One set of rules for the whole game, so a stage doesn't have to repeat them.</summary>
    public interface ISituationRules
    {
        /// <summary>
        /// 0 to 1: the next situation comes when this share of the last one is still alive, so it reaches the screen as
        /// the last one is being cleared. Times the stage's pressure, and sooner when many credits are saved.
        /// </summary>
        float HandOver { get; }

        /// <summary>Seconds until the next situation comes anyway, however much is left. Shorter under more pressure.</summary>
        float LongestSeconds { get; }

        /// <summary>Seconds to wait for a situation that isn't affordable yet, before choosing again.</summary>
        float LookAgainSeconds { get; }

        /// <summary>Seconds between the groups of one situation.</summary>
        float GroupGap { get; }

        /// <summary>Seconds a group may look for a free place before the others go first. After a second try it is left out.</summary>
        float GroupPatience { get; }

        int MaxGroupsPerSide { get; }

        /// <summary>0.5 to 1: the share of the stronger side when a situation leans to one side.</summary>
        float HeavySide { get; }

        /// <summary>0 to 1: the weakest a situation is made when there are credits for all of it. Decided at random each time.</summary>
        float WeakestStrength { get; }

        /// <summary>0 to 1: chance of the same situation twice in a row, compared with normal.</summary>
        float RepeatChance { get; }
    }
}
