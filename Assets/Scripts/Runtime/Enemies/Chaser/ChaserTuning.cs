using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    [CreateAssetMenu(menuName = "Cylinder Shooter/Chaser Tuning")]
    public sealed class ChaserTuning : ScriptableObject, IPilotSettings
    {
        [Header("Pilot (x to y: every Chaser gets its own value in between)")]
        [Tooltip("How fast it chases, in metres per second. The ship flies up to 22.")]
        [SerializeField, Min(0f)] private float _speed = 8.2f;
        [Tooltip("How much faster or slower one Chaser can be than another. 0.12 = 12%.")]
        [SerializeField, Range(0f, 0.5f)] private float _speedVariation = 0.12f;
        [Tooltip("How many times its speed it flies when it has a clear run at the ship. 1 = never sprints.")]
        [SerializeField, Min(1f)] private float _sprint = 1.45f;
        [Tooltip("The share of its speed that is left while it turns back. 1 = never brakes for a turn.")]
        [SerializeField, Range(0f, 1f)] private float _turningSpeed = 0.35f;
        [Tooltip("Seconds between what the ship does and what the pilot sees. Longer = easier to trick.")]
        [SerializeField] private Vector2 _reaction = new(0.14f, 0.34f);
        [Tooltip("How quickly it gets the speed it wants, per second. Lower = drifts further past you.")]
        [SerializeField] private Vector2 _grip = new(2.4f, 3.8f);
        [Tooltip("The engines' limit, in metres per second, per second.")]
        [SerializeField, Min(0.1f)] private float _acceleration = 26f;
        [Tooltip("How many seconds ahead of the ship it aims from far away. 0 = at where the ship is.")]
        [SerializeField, Min(0f)] private float _lookAhead = 0.45f;
        [Tooltip("How far to one side it comes in from far away, in metres, so that a group spreads out.")]
        [SerializeField] private Vector2 _sideStep = new(1.5f, 4f);
        [Tooltip("How much it wanders, in metres per second. 0 = perfectly steady hands.")]
        [SerializeField, Min(0f)] private float _unsteadiness = 1.2f;
        [Tooltip("How quickly the nose turns to the ship. 11 = in about a quarter of a second.")]
        [SerializeField, Min(0.1f)] private float _noseStiffness = 11f;
        [Tooltip("1 = the nose stops exactly on the ship, 0.5 = it swings past a little first.")]
        [SerializeField, Range(0f, 1f)] private float _noseDamping = 0.5f;

        [Header("Lunge")]
        [Tooltip("It lunges when the ship is nearer than this, in metres. 0 = it never lunges.")]
        [SerializeField, Min(0f)] private float _lungeRange = 9f;
        [Tooltip("It doesn't start a lunge when the ship is nearer than this, in metres.")]
        [SerializeField, Min(0f)] private float _lungeNearest = 3f;
        [Tooltip("The player's warning: seconds it pulls back and trembles first.")]
        [SerializeField, Min(0f)] private float _lungeWarning = 0.4f;
        [Tooltip("How fast it darts, in metres per second. It flies straight and can't correct.")]
        [SerializeField, Min(0f)] private float _lungeSpeed = 17f;
        [Tooltip("How long it darts, in seconds.")]
        [SerializeField, Min(0f)] private float _lungeSeconds = 0.5f;
        [Tooltip("How long it needs to find you again after a miss, in seconds.")]
        [SerializeField, Min(0f)] private float _lungeRecovery = 0.6f;
        [Tooltip("Seconds of normal chasing before it lunges again.")]
        [SerializeField] private Vector2 _lungeRest = new(1.4f, 3f);
        [Tooltip("How many Chasers may pull back or dart at the same moment; the others wait for their turn.")]
        [SerializeField, Min(1)] private int _lungesAtOnce = 2;

        [Header("Distance to each other")]
        [Tooltip("Chasers closer to each other than this drift apart, in metres between their centres. Smaller than their " +
                 "length (1.2 m), so they may overlap a little. Keep it below the formations' spacing (1.8). 0 = off.")]
        [SerializeField, Min(0f)] private float _keepApart = 1.1f;
        [Tooltip("How fast they drift apart at most, in metres per second. Too low and they still bunch up in front of the ship.")]
        [SerializeField, Min(0f)] private float _keepApartSpeed = 5f;

        [Header("Combat")]
        [SerializeField, Min(0.01f)] private float _hitRadius = 1f;
        [Tooltip("How close the ship has to come to crash into it, in metres. The model is long but slim, so this is smaller " +
                 "than the hit radius, which only helps bullets. 0 = the hit radius.")]
        [SerializeField, Min(0f)] private float _contactRadius = 0.57f;
        [SerializeField, Min(1)] private int _health = 2;

        public float Speed => _speed;
        public float SpeedVariation => _speedVariation;
        public float Sprint => _sprint;
        public float TurningSpeed => _turningSpeed;
        public Vector2 Reaction => _reaction;
        public Vector2 Grip => _grip;
        public float Acceleration => _acceleration;
        public float LookAhead => _lookAhead;
        public Vector2 SideStep => _sideStep;
        public float Unsteadiness => _unsteadiness;
        public float NoseStiffness => _noseStiffness;
        public float NoseDamping => _noseDamping;
        public float LungeRange => _lungeRange;
        public float LungeNearest => _lungeNearest;
        public float LungeWarning => _lungeWarning;
        public float LungeSpeed => _lungeSpeed;
        public float LungeSeconds => _lungeSeconds;
        public float LungeRecovery => _lungeRecovery;
        public Vector2 LungeRest => _lungeRest;
        public int LungesAtOnce => _lungesAtOnce;
        public float KeepApart => _keepApart;
        public float KeepApartSpeed => _keepApartSpeed;
        public float HitRadius => _hitRadius;
        public float ContactRadius => _contactRadius > 0f ? _contactRadius : _hitRadius;
        public int Health => _health;
    }
}
