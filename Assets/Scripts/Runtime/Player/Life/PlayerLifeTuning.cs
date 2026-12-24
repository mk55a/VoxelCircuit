using UnityEngine;

namespace CylinderShooter.Ship
{
    [CreateAssetMenu(menuName = "Cylinder Shooter/Player Life Tuning")]
    public sealed class PlayerLifeTuning : ScriptableObject
    {
        [SerializeField, Min(0)] private int _startingLives = 3;
        [Tooltip("Seconds from the hit until the next ship can be flown. No enemies spawn in that time. The ship forms " +
                 "out of its cubes in the last part of it (Form Seconds on the Death Profile).")]
        [SerializeField, Min(0f)] private float _respawnDelay = 5f;
        [Tooltip("Seconds the next ship can't be hurt, counted from the moment it can be flown.")]
        [SerializeField, Min(0f)] private float _invulnerabilityDuration = 5f;
        [SerializeField, Min(0.01f)] private float _contactRadius = 0.8f;
        [Tooltip("On: lives are the ships left, including the one flying (LIVES x3 = three ships); losing the last " +
                 "one (on LIVES x1) ends the run. Off: the ship always respawns, e.g. for test scenes.")]
        [SerializeField] private bool _endRunWhenOutOfLives = true;

        public int StartingLives => _startingLives;
        public float RespawnDelay => _respawnDelay;
        public float InvulnerabilityDuration => _invulnerabilityDuration;
        public float ContactRadius => _contactRadius;
        public bool EndRunWhenOutOfLives => _endRunWhenOutOfLives;
    }
}
