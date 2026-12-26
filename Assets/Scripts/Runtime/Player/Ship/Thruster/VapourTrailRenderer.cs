using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// Draws the gas that a boosting ship leaves behind (<see cref="VapourTrail"/>) as one ribbon in the world. Only there
    /// above cruise speed, so it costs nothing in normal flight. Reads any <see cref="IThrusterSource"/>.
    /// </summary>
    [DefaultExecutionOrder(130)]        // after ShipBanking has rolled the model: the wing tips have to be where they are seen
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class VapourTrailRenderer : MonoBehaviour
    {
        private const float FastestShip = 60f;      // metres per second, for the number of puffs to make room for

        [Tooltip("Component that implements IThrusterSource, e.g. the ShipController.")]
        [SerializeField] private MonoBehaviour _thrusterSource;
        [Tooltip("Where the gas comes out: an empty child of the ship's model, so it rolls with the ship.")]
        [SerializeField] private Transform _emitter;
        [Tooltip("How the gas behaves (Tuning/Player/Vapour_...).")]
        [SerializeField] private VapourProfile _profile;

        private IThrusterSource _source;
        private VapourTrail _trail;
        private MeshRenderer _renderer;
        private VapourRibbon _ribbon;

        /// <summary>Puffs in the air now.</summary>
        public int PuffCount => _trail?.Count ?? 0;

        private void Awake()
        {
            _source = _thrusterSource as IThrusterSource;
            string missing =
                _source == null ? "'Thruster Source' must be a component that implements IThrusterSource. Assign the ShipController." :
                _emitter == null ? "'Emitter' is empty. Assign the empty child of the ship's model where the gas comes out." :
                _profile == null ? "'Profile' is empty. Assign a Vapour Profile (Tuning/Player)." : null;
            _renderer = GetComponent<MeshRenderer>();
            _renderer.enabled = false;
            if (missing != null)
            {
                Debug.LogError($"{nameof(VapourTrailRenderer)} on '{name}': {missing}", this);
                enabled = false;
                return;
            }
            _trail = new VapourTrail(_profile, Mathf.CeilToInt(FastestShip * _profile.Lifetime / _profile.Spacing) + 4);
            _ribbon = new VapourRibbon(_trail, _profile.Lifetime, GetComponent<MeshFilter>());
        }

        private void OnValidate()
        {
            if (_thrusterSource == null || _thrusterSource is IThrusterSource) return;
            if (_thrusterSource.TryGetComponent(out IThrusterSource source)) _thrusterSource = source as MonoBehaviour;
        }

        private void OnDisable()
        {
            _trail?.Clear();
            if (_renderer != null) _renderer.enabled = false;
        }

        private void OnDestroy() => _ribbon?.Dispose();

        private void LateUpdate()
        {
            float strength = Strength();
            _trail.Tick(_emitter.position, strength, Time.deltaTime);
            bool visible = _trail.Count > 1;
            if (_renderer.enabled != visible) _renderer.enabled = visible;
            if (!visible) return;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);     // the points are already in the world
            _ribbon.Draw(_emitter.position, strength);
        }

        /// <summary>Follows the speed, not the button: a ship that is still fast still leaves gas behind.</summary>
        private float Strength()
        {
            if (!_emitter.gameObject.activeInHierarchy) return 0f;      // the ship was destroyed
            float overCruise = ThrusterMath.TargetLevel(_source.Speed, _source.CruiseSpeed, _source.BoostSpeed, false)
                               - ThrusterMath.Cruise;
            return Mathf.Clamp01(overCruise) * Mathf.Lerp(_profile.ColdStrength, 1f, _source.BoostHeat);
        }
    }
}
