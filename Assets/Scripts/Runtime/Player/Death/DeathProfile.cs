using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// Tuning for the player's death: slow motion at impact, the explosion's build-up and burst, the radius it clears,
    /// and when the ship reappears.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Player Death Profile")]
    public sealed class DeathProfile : ScriptableObject, IDeathSettings
    {
        [Header("Time")]
        [Tooltip("Game speed while the explosion builds up. 0.15 = 15% speed.")]
        [SerializeField, Range(0.01f, 1f)] private float _slowScale = 0.15f;
        [Tooltip("Real seconds the explosion builds up in slow motion before it bursts outward.")]
        [SerializeField, Min(0f)] private float _chargeSeconds = 0.35f;
        [Tooltip("Real seconds the burst takes to reach full size and fade away.")]
        [SerializeField, Min(0.05f)] private float _releaseSeconds = 0.7f;
        [Tooltip("How fast the game speed returns to normal at the burst, per second. 12 = almost back after 0.25 s.")]
        [SerializeField, Min(0f)] private float _recoverRate = 12f;
        [Tooltip("When the ship reappears, as a fraction of the burst. 0.7 = while the explosion is fading.")]
        [SerializeField, Range(0f, 1f)] private float _respawnAt = 0.7f;

        [Header("Blast")]
        [Tooltip("Enemies within this many metres of the ship are destroyed as the explosion reaches them " +
                 "(debris only, no score).")]
        [SerializeField, Min(0f)] private float _blastRadius = 9f;
        [Tooltip("Size of the fireball at impact, in metres across.")]
        [SerializeField, Min(0f)] private float _startSize = 0.8f;
        [Tooltip("Size it swells to during the build-up, in metres across.")]
        [SerializeField, Min(0f)] private float _chargeSize = 3f;
        [Tooltip("How fast the burst slows as it grows: higher = a sharper punch then a slow drift out.")]
        [SerializeField, Min(1f)] private float _burstEaseOut = 3f;
        [Tooltip("Brightness during the build-up (start) and at the burst (peak); the glow is HDR, so >1 blooms.")]
        [SerializeField] private Vector2 _heat = new Vector2(0.7f, 1.3f);

        public float SlowScale => _slowScale;
        public float ChargeSeconds => _chargeSeconds;
        public float ReleaseSeconds => _releaseSeconds;
        public float RecoverRate => _recoverRate;
        public float RespawnAt => _respawnAt;
        public float BlastRadius => _blastRadius;
        public float StartSize => _startSize;
        public float ChargeSize => _chargeSize;
        public float BurstEaseOut => _burstEaseOut;
        public Vector2 Heat => _heat;
    }
}
