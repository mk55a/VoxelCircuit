using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// How enemies materialise. While it lasts an enemy doesn't move, attack, hurt or get hurt: it only tells the
    /// player that something is about to be there. The look (glow, swirl, radius) is on the prefab's material.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Effects/Spawn In Profile")]
    public sealed class SpawnInProfile : ScriptableObject, ISpawnInSettings
    {
        [Header("An enemy that comes alone")]
        [Tooltip("Seconds it takes to form: the player's warning.")]
        [SerializeField, Min(0f)] private float _duration = 0.7f;

        [Header("A formation: one enemy after another, then all move together")]
        [Tooltip("Seconds each member takes to form.")]
        [SerializeField, Min(0f)] private float _formationMemberDuration = 0.4f;
        [Tooltip("Seconds between one member starting to form and the next.")]
        [SerializeField, Min(0f)] private float _formationInterval = 0.2f;
        [Tooltip("Longest time a whole formation takes. Big formations shorten the interval to fit, so they appear quicker " +
                 "one after another instead of taking longer.")]
        [SerializeField, Min(0f)] private float _formationMaxTime = 2f;

        [Header("Waking up")]
        [Tooltip("A formed group doesn't wake up while the ship is closer than this to one of its members, in metres.")]
        [SerializeField, Min(0f)] private float _safeDistance = 3.5f;
        [Tooltip("Longest time it waits for the ship to move away, in seconds.")]
        [SerializeField, Min(0f)] private float _maxWait = 1.5f;

        [Header("Effect")]
        [Tooltip("Draws one forming enemy (Assets/Prefabs/Enemies/SpawnIn).")]
        [SerializeField] private SpawnInEffect _prefab;
        [Tooltip("How many are created when the scene starts. Set it to the most enemies you expect to form at once.")]
        [SerializeField, Min(0)] private int _prewarm = 60;

        public float Duration => _duration;
        public float FormationMemberDuration => _formationMemberDuration;
        public float FormationInterval => _formationInterval;
        public float FormationMaxTime => _formationMaxTime;
        public float SafeDistance => _safeDistance;
        public float MaxWait => _maxWait;
        public SpawnInEffect Prefab => _prefab;
        public int Prewarm => _prewarm;
    }
}
