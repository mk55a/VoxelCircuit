using System;
using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Combat
{
    /// <summary>
    /// A shot fired by an enemy. It grows at the barrel as a warning (<see cref="Hold"/>), then flies straight
    /// (<see cref="Launch"/>), and breaks up at the end of its range. It is a contact hazard while flying, so the
    /// player's swept contact test covers it. Deactivating it, for whatever reason, gives it back to its pool.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class EnemyShot : MonoBehaviour, IProjectileHazard
    {
        private static readonly int ChargeId = Shader.PropertyToID("_Charge");
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static readonly int RadiusId = Shader.PropertyToID("_Radius");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");

        private MeshRenderer _renderer;
        private MaterialPropertyBlock _properties;
        private float _cylinderRadius;
        private ContactHazardRegistry _hazards;
        private Action<EnemyShot> _onReturned;
        private EnemyShotProfile _profile;
        private CylinderPosition _position;
        private Vector2 _direction;
        private float _travelled;
        private bool _flying;

        public bool IsAlive => _flying && _travelled < _profile.Range - _profile.FadeDistance;
        public float Radius => _profile.HitRadius;
        public CylinderPosition PreviousContactPosition { get; private set; }
        public CylinderPosition ContactPosition => _position;

        /// <summary>Called once by the pool, while inactive.</summary>
        public void Initialize(float cylinderRadius, ContactHazardRegistry hazards, Action<EnemyShot> onReturned)
        {
            _cylinderRadius = cylinderRadius;
            _hazards = hazards;
            _onReturned = onReturned;
            _renderer = GetComponent<MeshRenderer>();
            _properties = new MaterialPropertyBlock();
            _properties.SetFloat(SeedId, UnityEngine.Random.Range(0f, 100f));
        }

        /// <summary>Shows it growing at a barrel. Harmless until launched.</summary>
        /// <param name="direction">Where it will fly: x screen-right, y up.</param>
        public void Hold(EnemyShotProfile profile, CylinderPosition position, Vector2 direction)
        {
            _profile = profile;
            _position = PreviousContactPosition = position;
            _direction = direction.normalized;
            _travelled = 0f;
            _flying = false;
            Place();
            SetCharge(0f);
        }

        /// <summary>Keeps a held shot at a barrel that moves or turns.</summary>
        public void MoveHeld(CylinderPosition position, Vector2 direction)
        {
            if (_flying) return;
            _position = PreviousContactPosition = position;
            _direction = direction.normalized;
            Place();
        }

        /// <param name="charge">0 = just appeared, 1 = full size, about to be launched.</param>
        public void SetCharge(float charge) => Show(charge, 1f);

        public void Launch()
        {
            if (_flying) return;
            _flying = true;
            _hazards.Register(this);
            Show(2f, 1f);                                       // above 1 the shader adds the trail
        }

        /// <summary>Removes it now (its owner died while charging, or it hit the player).</summary>
        public void Remove() => gameObject.SetActive(false);

        public void DestroyOnContact() => Remove();

        private void Update()
        {
            if (!_flying) return;
            float step = _profile.Speed * Time.deltaTime;
            _travelled += step;
            if (_travelled >= _profile.Range)
            {
                Remove();
                return;
            }
            PreviousContactPosition = _position;
            _position = _position.Moved(-_direction.x * step / _cylinderRadius, _direction.y * step);
            Place();
            float fadeLeft = _profile.Range - _travelled;
            if (fadeLeft < _profile.FadeDistance) Show(2f, fadeLeft / _profile.FadeDistance);
        }

        private void OnDisable()
        {
            if (_onReturned == null) return;
            _flying = false;
            _hazards.Unregister(this);
            _onReturned(this);
        }

        /// <summary>The quad is 4 x 6 radii with the ball near its front end, leaving room behind for the trail.</summary>
        private void Place()
        {
            Vector3 forward = -CylinderSpace.Tangent(_position.Angle) * _direction.x + Vector3.up * _direction.y;
            float radius = _profile.VisualRadius;
            transform.SetPositionAndRotation(_position.ToWorld(_cylinderRadius) - forward * radius,
                Quaternion.LookRotation(-CylinderSpace.Outward(_position.Angle), forward));
            transform.localScale = new Vector3(radius * 4f, radius * 6f, 1f);
        }

        private void Show(float charge, float fade)
        {
            _properties.SetFloat(ChargeId, charge);
            _properties.SetFloat(FadeId, fade);
            _properties.SetFloat(RadiusId, _profile.VisualRadius);
            _renderer.SetPropertyBlock(_properties);
        }
    }
}
