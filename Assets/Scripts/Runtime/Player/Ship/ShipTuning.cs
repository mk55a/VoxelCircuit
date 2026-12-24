using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Ship
{
    [CreateAssetMenu(menuName = "Cylinder Shooter/Ship Tuning")]
    public sealed class ShipTuning : ScriptableObject, IShipTuning, IBoostSettings, IBoostHeatSettings
    {
        [Header("Movement")]
        [SerializeField] private float _thrust = 70f;
        [SerializeField] private float _verticalThrust = 50f;
        [SerializeField] private float _drag = 3f;
        [SerializeField] private float _maxSpeed = 22f;
        [SerializeField] private float _maxVerticalSpeed = 12f;
        [SerializeField] private float _reverseThrustMultiplier = 2f;
        [SerializeField] private float _turnTime = 0.15f;

        [Header("Boost")]
        [SerializeField] private float _boostSpeedMultiplier = 1.8f;
        [SerializeField] private float _boostThrustMultiplier = 2f;
        [Tooltip("Minimum rate at which speed above the normal maximum returns to it after boosting.")]
        [SerializeField, Min(0.01f)] private float _boostRecoveryDeceleration = 30f;

        [Header("Boost Tank")]
        [Tooltip("Seconds of boost in a full tank. It can be spent in pieces.")]
        [SerializeField, Min(0.1f)] private float _boostFullSeconds = 4f;
        [Tooltip("A tap boosts at least this many seconds. With less than this left the tank counts as empty.")]
        [SerializeField, Min(0.02f)] private float _boostSmallestSeconds = 0.2f;
        [Tooltip("Seconds to refill an empty tank at a bonus of 1.00x. At 2.00x it takes half as long.")]
        [SerializeField, Min(1f)] private float _boostRefillSeconds = 360f;
        [Tooltip("The bonus from which it doesn't refill any faster. The bonus itself has no limit, so this needs one.")]
        [SerializeField, Min(1f)] private float _boostRefillBonusCap = 3f;
        [Tooltip("Share of a full tank that each rammed enemy gives back (0.005 = 0.5%). Keep it small: a boost through ten enemies takes about 0.5 s, which costs 12.5%.")]
        [SerializeField, Range(0f, 1f)] private float _boostRamRefund = 0.005f;
        [Tooltip("Most that ramming gives back in one boost, as a share of a full tank.")]
        [SerializeField, Range(0f, 1f)] private float _boostRamRefundLimit = 0.05f;
        [Tooltip("Bonus spent per second when boosting on an empty tank (0.3 = from 2.00x to 1.70x in one second).")]
        [SerializeField, Min(0.01f)] private float _boostCreditCost = 0.3f;

        [Header("Boost Build-up")]
        [Tooltip("Metres of boosting until the flame and the shock cone are at full strength. A full tank is about 160 m.")]
        [SerializeField, Min(1f)] private float _boostHeatDistance = 45f;
        [Tooltip("Seconds until they are gone again after a boost.")]
        [SerializeField, Min(0.05f)] private float _boostCoolSeconds = 0.35f;

        [Header("Visual")]
        [SerializeField] private float _maxBankAngle = 35f;
        [SerializeField] private float _bankSmoothing = 10f;
        [Tooltip("Number of full model rolls at the start of a boost. Set to zero to disable.")]
        [SerializeField, Min(0)] private int _boostRollCount = 1;
        [Tooltip("Seconds those rolls take. A roll is always finished, also when the boost is shorter.")]
        [SerializeField, Min(0.05f)] private float _boostRollSeconds = 0.6f;

        public float Thrust => _thrust;
        public float VerticalThrust => _verticalThrust;
        public float Drag => _drag;
        public float MaxSpeed => _maxSpeed;
        public float MaxVerticalSpeed => _maxVerticalSpeed;
        public float ReverseThrustMultiplier => _reverseThrustMultiplier;
        public float TurnTime => _turnTime;
        public float BoostSpeedMultiplier => _boostSpeedMultiplier;
        public float BoostThrustMultiplier => _boostThrustMultiplier;
        public float BoostRecoveryDeceleration => _boostRecoveryDeceleration;
        public float BoostFullSeconds => _boostFullSeconds;
        public float BoostSmallestSeconds => _boostSmallestSeconds;
        public float BoostRefillSeconds => _boostRefillSeconds;
        public float BoostRefillBonusCap => _boostRefillBonusCap;
        public float BoostRamRefund => _boostRamRefund;
        public float BoostRamRefundLimit => _boostRamRefundLimit;
        public float BoostCreditCost => _boostCreditCost;
        public float BoostHeatDistance => _boostHeatDistance;
        public float BoostCoolSeconds => _boostCoolSeconds;
        public float MaxBankAngle => _maxBankAngle;
        public float BankSmoothing => _bankSmoothing;
        public int BoostRollCount => Mathf.Max(0, _boostRollCount);
        public float BoostRollSeconds => _boostRollSeconds;
    }
}
