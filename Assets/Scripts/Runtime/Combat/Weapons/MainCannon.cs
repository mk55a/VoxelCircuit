using System.Collections.Generic;
using CylinderShooter.Core;
using CylinderShooter.Ship;
using UnityEngine;

namespace CylinderShooter.Combat
{
    /// <summary>
    /// The ship's gun. Fires one bullet per muzzle at the same moment: one muzzle in the middle, or more with a power-up.
    /// </summary>
    public sealed class MainCannon : MonoBehaviour, IWeapon, IMuzzles
    {
        [SerializeField] private WeaponTuning _tuning;
        [SerializeField] private ShipController _aimSource;
        [SerializeField] private MonoBehaviour _fireInput;
        [SerializeField] private PlayerLife _life;

        readonly FireRateLimiter _limiter = new FireRateLimiter();
        IFireInput _input;
        IBulletPool _pool;
        float _cylinderRadius;
        BoltVapourProfile _bullets;     // null = the look on the bullet prefab
        readonly List<float> _muzzles = new List<float> { 0f };     // heights from the ship's centre

        public int MuzzleCount => _muzzles.Count;

        void Awake()
        {
            _input = _fireInput as IFireInput;
            if (_aimSource == null || _input == null)
            {
                Debug.LogError("MainCannon needs a ship aim source and an IFireInput assigned.", this);
                enabled = false;
                return;
            }

            _pool = ServiceLocator.Get<IBulletPool>();
            _cylinderRadius = ServiceLocator.Get<CylinderConfig>().Radius;
        }

        void Update()
        {
            int direction = _input.FireDirection;
            if (direction != 0) TryFire(direction);
        }

        /// <summary>How the shots look from now on. Null = as on the bullet prefab.</summary>
        internal void UseBullets(BoltVapourProfile look) => _bullets = look;

        public void SetMuzzles(IReadOnlyList<float> heights)
        {
            _muzzles.Clear();
            for (int i = 0; i < heights.Count; i++) _muzzles.Add(heights[i]);
        }

        public void ResetMuzzles()
        {
            _muzzles.Clear();
            _muzzles.Add(0f);
        }

        /// <summary>Fires one shot from every muzzle to screen-left (negative) or screen-right (positive), whichever way the ship faces.</summary>
        public bool TryFire(float direction)
        {
            if (Mathf.Approximately(direction, 0f)) return false;
            if (_life != null && !_life.CanControl) return false;
            if (!_limiter.TryFire(Time.time, _tuning.ShotsPerSecond)) return false;

            float dir = Mathf.Sign(direction);
            float inherited = Mathf.Max(0f, _aimSource.HorizontalVelocity * dir) * _tuning.InheritVelocity;
            var velocity = new Vector2(dir * (_tuning.BulletSpeed + inherited), 0f);

            for (int i = 0; i < _muzzles.Count; i++)
            {
                var start = _aimSource.Position.Moved(-dir * _tuning.MuzzleOffset / _cylinderRadius, _muzzles[i]);
                _pool.Get().Launch(start, velocity, _tuning.BulletLifetime, _tuning.BulletHitRadius, _tuning.Damage,
                    _bullets);
            }
            return true;
        }
    }
}
