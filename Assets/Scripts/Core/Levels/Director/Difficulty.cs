using System;
using System.Collections.Generic;
using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>When groups may close one height lane from both sides at once.</summary>
    public enum PincerRule
    {
        /// <summary>Each stage decides.</summary>
        AsDesigned,
        Never,
        Always
    }

    /// <summary>
    /// A difficulty mode: how it changes the numbers of every stage. Stage order, lengths and enemies are not here on
    /// purpose: a mode changes how much comes at the player, never the flow that was designed.
    /// </summary>
    public interface IDifficultySettings
    {
        string DisplayName { get; }

        /// <summary>Times the credits a stage starts with, earns per second and can hold.</summary>
        float Income { get; }

        /// <summary>Times the most enemies alive at once in a stage. The level's own limit stays.</summary>
        float MaxAlive { get; }

        /// <summary>Times the seconds between two groups.</summary>
        float Cooldown { get; }

        /// <summary>Times how often a group is sent to the height the player uses most.</summary>
        float LaneFocus { get; }

        PincerRule Pincers { get; }
    }

    /// <summary>
    /// A stage as it is played in a difficulty mode: the designed stage with the mode's changes on top. Lets one set of
    /// stages serve every mode, and keeps every rule of the director free of "if hard". One object is reused for every stage.
    /// </summary>
    public sealed class DifficultyStage : IStageSettings
    {
        private IStageSettings _stage;
        private IDifficultySettings _mode;

        /// <summary>The stage in this mode. Without a mode it is the stage itself.</summary>
        public IStageSettings View(IStageSettings stage, IDifficultySettings mode)
        {
            if (stage == null || mode == null) return stage;
            _stage = stage;
            _mode = mode;
            return this;
        }

        public string DisplayName => _stage.DisplayName;
        public StageEndMode EndMode => _stage.EndMode;
        public float Duration => _stage.Duration;
        public float MaxDuration => _stage.MaxDuration;
        public float StartingCredits => _stage.StartingCredits * Mathf.Max(0f, _mode.Income);
        public float CreditsPerSecond => _stage.CreditsPerSecond * Mathf.Max(0f, _mode.Income);
        public float PressureAtStart => _stage.PressureAtStart;
        public float PressureAtEnd => _stage.PressureAtEnd;
        public float CreditCap => _stage.CreditCap * Mathf.Max(0f, _mode.Income);
        public float GroupSize => _stage.GroupSize;
        public float Patience => _stage.Patience;
        public float Cooldown => _stage.Cooldown * Mathf.Max(0f, _mode.Cooldown);

        // 0 means "no limit of its own", so it must stay 0, and a small limit must never round down to it.
        public int MaxAlive => _stage.MaxAlive <= 0
            ? 0
            : Math.Max(1, Mathf.RoundToInt(_stage.MaxAlive * Mathf.Max(0f, _mode.MaxAlive)));

        public IReadOnlyList<IStageEnemy> Enemies => _stage.Enemies;
        public IReadOnlyList<IStageSituation> Situations => _stage.Situations;
        public SpawnSides Sides => _stage.Sides;
        public float LaneFocus => Mathf.Clamp01(_stage.LaneFocus * Mathf.Max(0f, _mode.LaneFocus));
        public bool AllowPincer => _mode.Pincers == PincerRule.AsDesigned
            ? _stage.AllowPincer
            : _mode.Pincers == PincerRule.Always;
        public bool StreakCounts => _stage.StreakCounts;
    }

    public static class StagePressure
    {
        /// <summary>Credits per second at this point of the stage (0 = start, 1 = end), without a streak bonus.</summary>
        public static float Income(IStageSettings stage, float progress) =>
            Mathf.Max(0f, stage.CreditsPerSecond) * At(stage, progress);

        /// <summary>How hard the stage pushes at this point: 1 = normal.</summary>
        public static float At(IStageSettings stage, float progress) =>
            Mathf.Max(0f, Mathf.Lerp(stage.PressureAtStart, stage.PressureAtEnd, progress));
    }
}
