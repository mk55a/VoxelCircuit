using CylinderShooter.Combat;
using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>Tuning for the Spitter: how tough it is, its firing rhythm, and how many shots a volley has.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Enemies/Spitter Tuning")]
    public sealed class SpitterTuning : ScriptableObject, IVolleySettings
    {
        [Header("Body")]
        [Tooltip("Radius of the body for bullet hits and crashing into the player, in metres.")]
        [SerializeField, Min(0.01f)] private float _hitRadius = 1f;
        [Tooltip("Hits needed to destroy it.")]
        [SerializeField, Min(1)] private int _health = 1;
        [Tooltip("From its feet to the model's centre, in metres. Half the model's height.")]
        [SerializeField, Min(0f)] private float _heightAboveDeck = 0.95f;

        [Header("Volley")]
        [Tooltip("Fewest shots in a volley: 1 = the middle barrel.")]
        [SerializeField, Range(1, 3)] private int _minShots = 3;
        [Tooltip("Most shots in a volley: 2 = the two outer barrels, 3 = all. Each volley picks a number between the two.")]
        [SerializeField, Range(1, 3)] private int _maxShots = 3;
        [Tooltip("Seconds the shots grow at the barrels before they fly: the player's warning.")]
        [SerializeField, Min(0.01f)] private float _chargeDuration = 0.7f;
        [Tooltip("Seconds of rest after a volley. Warning + rest = the time between volleys.")]
        [SerializeField, Min(0f)] private float _cooldown = 1.4f;
        [Tooltip("Lamp blinks per second when it starts charging.")]
        [SerializeField, Min(0f)] private float _blinkRateStart = 6f;
        [Tooltip("Lamp blinks per second just before it fires.")]
        [SerializeField, Min(0f)] private float _blinkRateEnd = 14f;
        [Tooltip("How its shots fly (Assets/Tuning/Enemies/Shot_Spitter).")]
        [SerializeField] private EnemyShotProfile _shot;

        [Header("Barrels (must match the model)")]
        [Tooltip("Degrees between the middle barrel and each outer one.")]
        [SerializeField, Range(0f, 90f)] private float _spreadAngle = 38f;
        [Tooltip("Where the barrels meet, in metres below the model's centre.")]
        [SerializeField] private float _pivotBelowCentre = 0.65f;
        [Tooltip("From there to the barrel tips, in metres.")]
        [SerializeField, Min(0f)] private float _barrelLength = 1.65f;

        public float HitRadius => _hitRadius;
        public int Health => _health;
        public float HeightAboveDeck => _heightAboveDeck;
        /// <summary>It never waits for the player: it fires from the moment it spawns until it is destroyed.</summary>
        float IFuseSettings.TriggerRange => 0f;
        int IVolleySettings.BurstCount => 1;
        float IVolleySettings.BurstInterval => 0f;
        public int MinShots => Mathf.Min(_minShots, _maxShots);
        public int MaxShots => Mathf.Max(_minShots, _maxShots);
        public float FuseDuration => _chargeDuration;
        public float Cooldown => _cooldown;
        public float BlinkRateStart => _blinkRateStart;
        public float BlinkRateEnd => _blinkRateEnd;
        public EnemyShotProfile Shot => _shot;
        public float SpreadAngle => _spreadAngle;
        public float PivotBelowCentre => _pivotBelowCentre;
        public float BarrelLength => _barrelLength;
    }
}
