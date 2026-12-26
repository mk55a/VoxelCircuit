using CylinderShooter.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// Tuning for the player's death: slow motion at impact, the explosion's build-up and burst, the radius it clears,
    /// and how long the next ship takes to form. When that ship can fly again is on PlayerLifeTuning.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Player Death Profile")]
    public sealed class DeathProfile : ScriptableObject, IDeathSettings, IFireballSettings, IFragmentSettings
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
        [Tooltip("Temperature at impact (X) and at the burst (Y). 0.3 = dark red, 0.6 = orange, 0.9 = yellow, above 1 = white.")]
        [SerializeField] private Vector2 _heat = new Vector2(0.7f, 1.3f);

        [Header("Fire and glowing gas (looks only: nothing here changes which enemies die)")]
        [Tooltip("Seconds after the burst until the fire has lost two thirds of its heat. Higher = burns longer.")]
        [SerializeField, Min(0.01f)] private float _coolSeconds = 0.3f;
        [Tooltip("Seconds after the burst until the last golden glow is gone. ")]
        [FormerlySerializedAs("_smokeSeconds")]
        [SerializeField, Min(0.05f)] private float _afterglowSeconds = 1f;
        [Tooltip("How fast the hot gas ends up rising, in metres per second.")]
        [SerializeField, Min(0f)] private float _riseSpeed = 1.6f;
        [Tooltip("How empty the middle gets as the gas flies outward. 0 = stays full, 0.8 = a thin shell. ")]
        [SerializeField, Range(0f, 0.95f)] private float _hollow = 0.9f;

        [Header("Burning pieces thrown out past the explosion (looks only: they hit nothing)")]
        [Tooltip("Pieces with no bonus (1.00x).")]
        [SerializeField, Range(0, 5)] private int _fewestFragments = 2;
        [Tooltip("One more piece for every this much bonus the player had when the ship was hit. 0.5 = 3 pieces at 1.50x, " +
                 "4 at 2.00x. 0 = always the fewest.")]
        [SerializeField, Min(0f)] private float _bonusPerFragment = 0.5f;
        [Tooltip("Never more than this. Each one needs a trail under the Player Death prefab (it has 5).")]
        [SerializeField, Range(0, 5)] private int _mostFragments = 5;
        [Tooltip("Speed at the burst in metres per second. Speed / drag = how far they get: 48 / 2.4 = 20 m, twice the blast.")]
        [SerializeField, Range(0f, 80f)] private float _fragmentSpeed = 48f;
        [Tooltip("How quickly the air stops them, per second.")]
        [SerializeField, Min(0.01f)] private float _fragmentDrag = 2.4f;
        [Tooltip("How strongly they fall, in metres per second, per second. 9.8 = real gravity.")]
        [SerializeField, Min(0f)] private float _fragmentGravity = 9.8f;
        [Tooltip("Seconds until a piece has burned out.")]
        [SerializeField, Min(0.05f)] private float _fragmentBurnSeconds = 1f;

        [Header("The next ship")]
        [Tooltip("Seconds the ship takes to form out of its cubes. This is the last part of the Respawn Delay on " +
                 "PlayerLifeTuning, not extra time. 0 = it is suddenly there.")]
        [SerializeField, Min(0f)] private float _formSeconds = 1.2f;

        public float SlowScale => _slowScale;
        public float ChargeSeconds => _chargeSeconds;
        public float ReleaseSeconds => _releaseSeconds;
        public float RecoverRate => _recoverRate;
        public float BlastRadius => _blastRadius;
        public float StartSize => _startSize;
        public float ChargeSize => _chargeSize;
        public float BurstEaseOut => _burstEaseOut;
        public Vector2 Heat => _heat;
        public float CoolSeconds => _coolSeconds;
        public float AfterglowSeconds => _afterglowSeconds;
        public float RiseSpeed => _riseSpeed;
        public float Hollow => _hollow;
        public int FewestFragments => _fewestFragments;
        public int MostFragments => _mostFragments;
        public float BonusPerFragment => _bonusPerFragment;
        public float FragmentSpeed => _fragmentSpeed;
        public float FragmentDrag => _fragmentDrag;
        public float FragmentGravity => _fragmentGravity;
        public float FragmentBurnSeconds => _fragmentBurnSeconds;
        public float FormSeconds => _formSeconds;
    }
}
