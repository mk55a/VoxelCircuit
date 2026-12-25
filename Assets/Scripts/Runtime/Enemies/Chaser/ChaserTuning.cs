using UnityEngine;

namespace CylinderShooter.Enemies
{
    [CreateAssetMenu(menuName = "Cylinder Shooter/Chaser Tuning")]
    public sealed class ChaserTuning : ScriptableObject
    {
        [Header("Movement")]
        [SerializeField, Min(0f)] private float _speed = 7f;
        [SerializeField, Min(0f)] private float _turnSpeed = 100f;

        [Header("Combat")]
        [SerializeField, Min(0.01f)] private float _hitRadius = 1f;
        [Tooltip("How close the ship has to come to crash into it, in metres. The model is long but low, so this is smaller " +
                 "than the hit radius, which only helps bullets. 0 = the hit radius.")]
        [SerializeField, Min(0f)] private float _contactRadius = 0.57f;
        [SerializeField, Min(1)] private int _health = 2;

        [Header("Look")]
        [Tooltip("How far it leans in flight, in degrees, so the camera sees its roof. 0 = exactly side-on.")]
        [SerializeField, Range(0f, 60f)] private float _lean = 20f;
        [Tooltip("How quickly it rolls over when it turns back, per second. 9 = nearly done after a third of a second.")]
        [SerializeField, Min(0.1f)] private float _rollRate = 9f;

        public float Speed => _speed;
        public float TurnSpeed => _turnSpeed;
        public float HitRadius => _hitRadius;
        public float ContactRadius => _contactRadius > 0f ? _contactRadius : _hitRadius;
        public int Health => _health;
        public float Lean => _lean;
        public float RollRate => _rollRate;
    }
}
