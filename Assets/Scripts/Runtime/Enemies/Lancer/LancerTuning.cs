using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>
    /// Tuning for the Lancer: how tough it is, when its beam wakes, how long it warns and how wide the deadly line is.
    /// How many may be alive and what they cost is set on its Enemy asset and the level.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Enemies/Lancer Tuning")]
    public sealed class LancerTuning : ScriptableObject, IBeamSettings
    {
        [Header("Body")]
        [Tooltip("Radius of the body for bullet hits and crashing into the player, in metres. Generous on purpose: the " +
                 "player can only fire sideways, so they must fly low to hit it.")]
        [SerializeField, Min(0.01f)] private float _hitRadius = 1f;
        [Tooltip("Hits needed to destroy it.")]
        [SerializeField, Min(1)] private int _health = 3;
        [Tooltip("How high the model's centre stands above the deck, in metres. Half the model's height.")]
        [SerializeField, Min(0f)] private float _heightAboveDeck = 1.05f;

        [Header("Warning")]
        [Tooltip("The beam starts to charge when the player is this close, in metres round the ring. The screen edge is " +
                 "about 18 m away and the ship cruises at 22 m/s.")]
        [SerializeField, Min(0f)] private float _wakeRange = 30f;
        [Tooltip("Seconds of harmless warning line before the beam fires.")]
        [SerializeField, Min(0.01f)] private float _warningDuration = 1f;
        [Tooltip("Warning blinks per second when it starts.")]
        [SerializeField, Min(0f)] private float _blinkRateStart = 5f;
        [Tooltip("Warning blinks per second just before the beam fires.")]
        [SerializeField, Min(0f)] private float _blinkRateEnd = 16f;

        [Header("Beam")]
        [Tooltip("Half the width of the deadly line, in metres. The effect is drawn at this size.")]
        [SerializeField, Min(0.01f)] private float _beamHalfWidth = 0.25f;
        [Tooltip("Seconds the beam takes to shoot up to the top.")]
        [SerializeField, Min(0f)] private float _growDuration = 0.12f;
        [Tooltip("Where the beam starts, in metres above the model's centre (the glowing lens).")]
        [SerializeField] private float _muzzleHeight = 0.25f;
        [Tooltip("How far past the player's highest position the beam reaches, in metres. 0.9 ends it at the border line.")]
        [SerializeField, Min(0f)] private float _reachAboveLimit = 0.9f;

        public float HitRadius => _hitRadius;
        public int Health => _health;
        public float HeightAboveDeck => _heightAboveDeck;
        public float TriggerRange => _wakeRange;
        public float FuseDuration => _warningDuration;
        public float BlinkRateStart => _blinkRateStart;
        public float BlinkRateEnd => _blinkRateEnd;
        public float BeamHalfWidth => _beamHalfWidth;
        public float GrowDuration => _growDuration;
        public float MuzzleHeight => _muzzleHeight;
        public float ReachAboveLimit => _reachAboveLimit;
    }
}
