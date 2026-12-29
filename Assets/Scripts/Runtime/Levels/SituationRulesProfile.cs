using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Levels
{
    /// <summary>
    /// How situations follow each other, once for the whole game: a stage only says which ones it uses and how hard it
    /// pushes.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Director/Situation Rules")]
    public sealed class SituationRulesProfile : ScriptableObject, ISituationRules
    {
        [Header("When the next one comes")]
        [Tooltip("The next situation comes when this share of the last one is still alive (0.4 = 60% destroyed), so it is on " +
                 "screen as the last one is cleared. Higher = they overlap more. The stage's pressure multiplies it, and the " +
                 "closer the credits are to the stage's Credit Cap, the less it waits.")]
        [SerializeField, Range(0f, 0.95f)] private float _handOver = 0.45f;
        [Tooltip("Seconds until the next one comes anyway, however much is left. Divided by the stage's pressure.")]
        [SerializeField, Min(1f)] private float _longestSeconds = 9f;
        [Tooltip("Seconds to wait for a situation that isn't affordable yet, before choosing again.")]
        [SerializeField, Min(0.1f)] private float _lookAgainSeconds = 1.5f;

        [Header("How it is built")]
        [Tooltip("Seconds between the groups of one situation.")]
        [SerializeField, Min(0f)] private float _groupGap = 0.25f;
        [Tooltip("Seconds a group looks for a free place before the other groups go first. After a second try the " +
                 "situation goes on without it.")]
        [SerializeField, Min(0f)] private float _groupPatience = 0.75f;
        [Tooltip("Most groups from one side in one situation.")]
        [SerializeField, Range(1, 8)] private int _maxGroupsPerSide = 4;
        [Tooltip("The share of the stronger side in a situation that leans to one side. 0.7 = 70% and 30%.")]
        [SerializeField, Range(0.5f, 0.95f)] private float _heavySide = 0.7f;
        [Tooltip("With credits for all of it, a situation is made between this strength and full, at random. 1 = always full.")]
        [SerializeField, Range(0f, 1f)] private float _weakestStrength = 0.6f;
        [Tooltip("Chance of the same situation twice in a row, compared with normal. 0 = only when there is no other.")]
        [SerializeField, Range(0f, 1f)] private float _repeatChance = 0.15f;

        public float HandOver => _handOver;
        public float LongestSeconds => _longestSeconds;
        public float LookAgainSeconds => _lookAgainSeconds;
        public float GroupGap => _groupGap;
        public float GroupPatience => _groupPatience;
        public int MaxGroupsPerSide => _maxGroupsPerSide;
        public float HeavySide => _heavySide;
        public float WeakestStrength => _weakestStrength;
        public float RepeatChance => _repeatChance;
    }
}
