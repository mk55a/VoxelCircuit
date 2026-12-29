using System;
using System.Collections.Generic;
using CylinderShooter.Core;
using CylinderShooter.Enemies;
using UnityEngine;

namespace CylinderShooter.Levels
{
    /// <summary>
    /// A situation to put the player in, for example "pressure from the left". Says what it does, not which enemies do it:
    /// the director fills it with the stage's enemies, as strong as the credits allow, differently every time.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Director/Situation")]
    public sealed class SituationDefinition : ScriptableObject, ISituation
    {
        [Tooltip("Shown in the debugger. Empty = the asset's name.")]
        [SerializeField] private string _displayName;
        [Tooltip("Where it comes from. Any = left, right or both, decided each time. Lean = both sides, but most of it from one.")]
        [SerializeField] private SituationSides _sides = SituationSides.Any;
        [Tooltip("Which enemies may take part, by what they do (the Jobs on each enemy). Everything = a mix of anything.")]
        [SerializeField] private EnemyJobs _jobs = EnemyJobs.Any;
        [Tooltip("Credits it needs to be worth sending. A Chaser costs 1, a Bomber 2.")]
        [SerializeField, Min(0f)] private float _smallestCredits = 6f;
        [Tooltip("Credits at full strength. How much of this comes depends on the credits saved and the stage's pressure.")]
        [SerializeField, Min(1f)] private float _fullCredits = 30f;
        [Tooltip("Optional: formations only for this situation. An enemy listed here uses only these; the others use the " +
                 "formations on their own asset.")]
        [SerializeField] private List<SituationShape> _shapes = new List<SituationShape>();

        public string DisplayName => string.IsNullOrEmpty(_displayName) ? name : _displayName;
        public SituationSides Sides => _sides;
        public EnemyJobs Jobs => _jobs;
        public float SmallestCredits => _smallestCredits;
        public float FullCredits => Mathf.Max(_smallestCredits, _fullCredits);
        public IReadOnlyList<ISituationShape> Shapes => _shapes;
    }

    /// <summary>A formation an enemy flies in only during this situation.</summary>
    [Serializable]
    public sealed class SituationShape : ISituationShape
    {
        [SerializeField] private EnemyDefinition _enemy;
        [SerializeField] private EnemyFormationOption _formation = new EnemyFormationOption();

        public IEnemyType Enemy => _enemy != null ? _enemy : null;
        public IFormationOption Formation => _formation;
    }
}
