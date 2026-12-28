using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Levels
{
    /// <summary>
    /// A difficulty mode, e.g. Easy. Every number multiplies what the stages say, so one set of waves and stages serves
    /// every mode and a tuning change is made once. 1 everywhere = the level as designed.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Director/Difficulty")]
    public sealed class DifficultyProfile : ScriptableObject, IDifficultySettings
    {
        [Tooltip("Shown in the debugger. Empty = the asset's name.")]
        [SerializeField] private string _displayName;

        [Header("How much (times what each stage says)")]
        [Tooltip("Starting credits, credits per second and credit cap. 0.7 = about 30% fewer enemies.")]
        [SerializeField, Range(0.1f, 3f)] private float _income = 1f;
        [Tooltip("Most enemies alive at once in a stage. The level's own limit (150) and the limits per enemy type stay.")]
        [SerializeField, Range(0.1f, 3f)] private float _maxAlive = 1f;
        [Tooltip("Seconds between two groups. Above 1 = more time to breathe.")]
        [SerializeField, Range(0f, 3f)] private float _cooldown = 1f;

        [Header("How it comes at the player")]
        [Tooltip("How often groups are sent to the height the player uses most. Above 1 = the player has to move more.")]
        [SerializeField, Range(0f, 3f)] private float _laneFocus = 1f;
        [Tooltip("May groups close one height from both sides at once? As Designed = each stage decides, Never = one side " +
                 "is always left open for a while, Always = in every stage.")]
        [SerializeField] private PincerRule _pincers = PincerRule.AsDesigned;

        [Header("Player")]
        [Tooltip("Ships at the start of a run, including the one flying. 0 = as set on the Player Life Tuning.")]
        [SerializeField, Min(0)] private int _ships = 3;

        public string DisplayName => string.IsNullOrEmpty(_displayName) ? name : _displayName;
        public float Income => _income;
        public float MaxAlive => _maxAlive;
        public float Cooldown => _cooldown;
        public float LaneFocus => _laneFocus;
        public PincerRule Pincers => _pincers;
        public int Ships => _ships;
    }
}
