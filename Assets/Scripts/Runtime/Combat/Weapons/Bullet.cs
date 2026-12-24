using System;
using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Combat
{
    /// <summary>
    /// One shot: flies along the cylinder, hits the first target in its way and ends there or at the end of its range. What
    /// is left of it then turns to vapour; that is only a look and can't hit anything.
    /// </summary>
    public sealed class Bullet : MonoBehaviour
    {
        float _cylinderRadius;
        ITargetRegistry _targets;
        Action<Bullet> _release;

        CylinderPosition _position;
        Vector2 _velocity;
        float _lifeLeft;
        float _hitRadius;
        int _damage;
        bool _active;
        bool _vaporising;

        [Tooltip("Optional: draws the bolt and its vapour (on this prefab). Without it the bullet is gone the moment it ends.")]
        [SerializeField] private BoltVapourRenderer _look;

        public void Initialize(float cylinderRadius, ITargetRegistry targets, Action<Bullet> release)
        {
            _cylinderRadius = cylinderRadius;
            _targets = targets;
            _release = release;
            if (_look != null && !_look.Initialize()) _look = null;
        }

        /// <summary>Surface velocity: x screen-right, y up (world units/second).</summary>
        /// <param name="look">How the shot looks. Null = the look on this prefab.</param>
        public void Launch(CylinderPosition start, Vector2 surfaceVelocity, float lifetime, float hitRadius, int damage,
            BoltVapourProfile look = null)
        {
            _position = start;
            _velocity = surfaceVelocity;
            _lifeLeft = lifetime;
            _hitRadius = hitRadius;
            _damage = damage;
            _active = true;
            _vaporising = false;
            ApplyTransform();
            if (_look != null) _look.Launch(surfaceVelocity.magnitude, look);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!_active)
            {
                if (!_vaporising) return;
                _look.Tick(dt);
                if (!_look.IsGone) return;
                _vaporising = false;
                _release(this);
                return;
            }

            _lifeLeft -= dt;
            if (_lifeLeft <= 0f) { End(); return; }

            Vector3 previous = transform.position;
            _position = _position.Moved(-_velocity.x * dt / _cylinderRadius, _velocity.y * dt);
            ApplyTransform();
            if (_look != null) _look.Tick(dt);

            TestHits(previous, transform.position);
        }

        void TestHits(Vector3 from, Vector3 to)
        {
            var targets = _targets.Targets;
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (!target.IsAlive || !Overlap.SegmentSphere(from, to, _hitRadius, target.Position, target.Radius)) continue;
                // It ends on the target's skin, not a whole frame's flight behind it.
                Vector3 way = to - from;
                float length = way.magnitude;
                if (length > 0f)
                    transform.position = from + way / length *
                        Mathf.Clamp(Vector3.Dot(target.Position - from, way) / length - target.Radius, 0f, length);
                target.TakeHit(_damage);
                End();
                return;
            }
        }

        void ApplyTransform()
        {
            transform.position = _position.ToWorld(_cylinderRadius);
            Vector3 dir = -CylinderSpace.Tangent(_position.Angle) * _velocity.x + Vector3.up * _velocity.y;
            if (dir.sqrMagnitude > 1e-6f)
            {
                Vector3 forward = dir.normalized;
                // Side-on to the camera, matching the ship and enemies.
                Vector3 up = Vector3.Cross(forward, CylinderSpace.Outward(_position.Angle));
                transform.rotation = Quaternion.LookRotation(forward, up);
            }
        }

        void End()
        {
            _active = false;
            _vaporising = _look != null;
            if (_vaporising) _look.Vaporise();
            else _release(this);
        }
    }
}
