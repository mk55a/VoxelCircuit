using CylinderShooter.Core.PowerUps;
using CylinderShooter.Effects;
using UnityEngine;

namespace CylinderShooter.PowerUps
{
    /// <summary>When a power-up comes, how it flies in, and what it gives.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Power-Ups/Drop Profile")]
    public sealed class PowerUpDropProfile : ScriptableObject, IPowerUpDropSettings
    {
        [Tooltip("What the player gets (e.g. Tuning/Player/PowerUp_TwinShot).")]
        [SerializeField] private PowerUpEffect _effect;

        [Header("When")]
        [Tooltip("Enemies the player must destroy before it comes the first time. Set it to 1 to try it quickly.")]
        [SerializeField, Min(1)] private int _killsNeeded = 40;
        [Tooltip("Enemies the player must destroy, after taking it, before it comes again. 0 = only once per run.")]
        [SerializeField, Min(0)] private int _killsBetween;

        [Header("Where")]
        [Tooltip("Metres along the ring in front of the ship where it comes down. The screen edge is about 18 m away.")]
        [SerializeField, Range(0f, 17f)] private float _distanceAhead = 9f;
        [Tooltip("Height it hovers at. The ship can fly from -6 to 6.")]
        [SerializeField] private float _hoverHeight = 1f;
        [Tooltip("How close the ship's centre must come to take it, in metres.")]
        [SerializeField, Min(0.1f)] private float _pickupRadius = 1.6f;

        [Header("Flying in and out")]
        [Tooltip("Metres above its hovering place where it starts and leaves. 16 is above the screen wherever the ship is.")]
        [SerializeField, Min(0f)] private float _entryHeight = 16f;
        [Tooltip("Seconds from entering to hovering.")]
        [SerializeField, Min(0f)] private float _enterTime = 2f;
        [Tooltip("Seconds the empty drone takes to fly off after its load is taken.")]
        [SerializeField, Min(0f)] private float _leaveTime = 1.2f;

        [Header("Hovering")]
        [Tooltip("Metres it floats up and down.")]
        [SerializeField, Min(0f)] private float _bobHeight = 0.25f;
        [Tooltip("Seconds of one float up and down.")]
        [SerializeField, Min(0.1f)] private float _bobPeriod = 2.4f;
        [Tooltip("Rotor turns per second.")]
        [SerializeField, Min(0f)] private float _rotorSpeed = 5f;

        [Header("Taken")]
        [Tooltip("The pulse when it is taken (optional).")]
        [SerializeField] private PulseProfile _pulse;
        [Tooltip("Size the pulse is scaled from, in metres.")]
        [SerializeField, Min(0.1f)] private float _pulseRadius = 1.4f;

        public PowerUpEffect Effect => _effect;
        public int KillsNeeded => _killsNeeded;
        public int KillsBetween => _killsBetween;
        public float DistanceAhead => _distanceAhead;
        public float HoverHeight => _hoverHeight;
        public float PickupRadius => _pickupRadius;
        public float EntryHeight => _entryHeight;
        public float EnterTime => _enterTime;
        public float LeaveTime => _leaveTime;
        public float BobHeight => _bobHeight;
        public float BobPeriod => _bobPeriod;
        public float RotorSpeed => _rotorSpeed;
        public PulseProfile Pulse => _pulse;
        public float PulseRadius => _pulseRadius;
    }
}
