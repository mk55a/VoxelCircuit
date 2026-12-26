using CylinderShooter.Combat;
using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>Tuning for the Gunner: how tough it is, how it aims, and its bursts. How it flies is on its formation.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Enemies/Gunner Tuning")]
    public sealed class GunnerTuning : ScriptableObject, IVolleySettings
    {
        [Header("Body")]
        [Tooltip("Radius of the body for bullet hits and crashing into the player, in metres.")]
        [SerializeField, Min(0.01f)] private float _hitRadius = 0.9f;
        [Tooltip("Hits needed to destroy it. It flashes white on the ones it survives.")]
        [SerializeField, Min(1)] private int _health = 2;

        [Header("Aim")]
        [Tooltip("Degrees per second it can turn to face the player. Lower = easier to slip round it.")]
        [SerializeField, Min(0f)] private float _turnSpeed = 120f;
        [Tooltip("It fires while the player is this close, in metres round the ring. The screen edge is about 18 m away.")]
        [SerializeField, Min(0f)] private float _fireRange = 28f;
        [Tooltip("From its centre to the barrel tip, in metres. Must match the model.")]
        [SerializeField, Min(0f)] private float _barrelLength = 1.15f;

        [Header("Burst")]
        [Tooltip("Shots in a burst. It keeps turning while it fires, so a burst spreads out along the player's path.")]
        [SerializeField, Min(1)] private int _burstCount = 3;
        [Tooltip("Seconds between the shots of a burst. The gap in metres = this x (shot speed - how fast the Gunner itself drifts forward).")]
        [SerializeField, Min(0f)] private float _burstInterval = 0.8f;
        [Tooltip("Seconds the first shot grows at the barrel before it flies: the player's warning.")]
        [SerializeField, Min(0.01f)] private float _chargeDuration = 0.6f;
        [Tooltip("Seconds of rest after a burst.")]
        [SerializeField, Min(0f)] private float _cooldown = 1.6f;
        [Tooltip("Lamp blinks per second when it starts charging.")]
        [SerializeField, Min(0f)] private float _blinkRateStart = 6f;
        [Tooltip("Lamp blinks per second just before it fires.")]
        [SerializeField, Min(0f)] private float _blinkRateEnd = 14f;
        [Tooltip("How its shots fly (Assets/Tuning/Enemies/Shot_Gunner).")]
        [SerializeField] private EnemyShotProfile _shot;

        public float HitRadius => _hitRadius;
        public int Health => _health;
        public float TurnSpeed => _turnSpeed;
        public float TriggerRange => _fireRange;
        public float BarrelLength => _barrelLength;
        public int BurstCount => _burstCount;
        public float BurstInterval => _burstInterval;
        public float FuseDuration => _chargeDuration;
        public float Cooldown => _cooldown;
        public float BlinkRateStart => _blinkRateStart;
        public float BlinkRateEnd => _blinkRateEnd;
        public EnemyShotProfile Shot => _shot;
    }
}
