using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// Drives an engine exhaust from any <see cref="IThrusterSource"/>: flame length, width and brightness,
    /// and an optional light. All parts are authored in the prefab; this only sets their values each frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ThrusterExhaust : MonoBehaviour
    {
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int HeatId = Shader.PropertyToID("_Heat");
        private static readonly int FlowId = Shader.PropertyToID("_Flow");

        private const float MinLeanSpeed = 6f;      // metres per second: slower, a tiny push would swing the flame around
        private const float MaxLeanSpeed = 200f;    // faster is a respawn
        private const float MaxLean = 0.6f;         // metres sideways per metre ahead

        [Tooltip("Component that implements IThrusterSource, e.g. the ShipController.")]
        [SerializeField] private MonoBehaviour _thrusterSource;
        [SerializeField] private ExhaustProfile _profile;

        [Header("Parts")]
        [Tooltip("Flame mesh with its pivot at the nozzle, pointing back along local -Z. Its X/Y scale is the nozzle size.")]
        [SerializeField] private Transform _flame;
        [SerializeField] private Renderer _flameRenderer;
        [Tooltip("Optional: light that brightens with the exhaust.")]
        [SerializeField] private Light _light;

        private readonly ThrusterLevel _level = new ThrusterLevel();
        private IThrusterSource _source;
        private MaterialPropertyBlock _flameProperties;
        private Vector2 _nozzleSize;
        private float _flow;
        private Vector3 _lastPosition;
        private Vector3 _path;      // the direction flown, smoothed. Zero = as the engine points

        private void Awake()
        {
            _source = _thrusterSource as IThrusterSource;
            string missing = FindMissingReference();
            if (missing != null)
            {
                Debug.LogError($"ThrusterExhaust on '{name}': {missing}", this);
                enabled = false;
                return;
            }

            _flameProperties = new MaterialPropertyBlock();
            _nozzleSize = _profile.NozzleHeight > 0f ? Vector2.one * _profile.NozzleHeight
                : new Vector2(_flame.localScale.x, _flame.localScale.y);
            if (_profile.Flame != null) _flameRenderer.sharedMaterial = _profile.Flame;
            _level.Reset(ThrusterMath.Idle);
            _lastPosition = _flame.position;
            Apply(_profile.Evaluate(_level.Value), 0f);
        }

        /// <summary>Burns like another engine. Only before this component's Awake.</summary>
        internal void UseProfile(ExhaustProfile profile) => _profile = profile;

        // Dragging a GameObject into the source slot picks its first script, which may not be the thruster.
        // Swap it for the component on that object that actually implements IThrusterSource.
        private void OnValidate()
        {
            if (_thrusterSource == null || _thrusterSource is IThrusterSource) return;
            if (_thrusterSource.TryGetComponent(out IThrusterSource source)) _thrusterSource = source as MonoBehaviour;
        }

        private string FindMissingReference()
        {
            if (_thrusterSource == null) return "Thruster Source is empty. Assign the ShipController.";
            if (_source == null) return $"Thruster Source '{_thrusterSource.GetType().Name}' does not implement IThrusterSource. Assign the ShipController.";
            if (_profile == null) return "Profile is empty. Assign an Exhaust Profile asset.";
            if (_flame == null) return "Flame is empty. Assign the flame object that gets scaled.";
            if (_flameRenderer == null) return "Flame Renderer is empty. Assign the object with the flame's Mesh Renderer.";
            return null;
        }

        private void LateUpdate()
        {
            float target = ThrusterMath.TargetLevel(_source.Speed, _source.CruiseSpeed, _source.BoostSpeed, _source.IsBoosting);
            _level.Tick(target, _profile.RiseRate, _profile.FallRate, Time.deltaTime);
            // Added up here instead of time x speed in the shader: there a change of speed would make all the gas jump.
            _flow += _profile.GasSpeed(_source.BoostHeat) * Time.deltaTime;
            Lean(Time.deltaTime);
            Apply(_profile.Evaluate(_level.Value), _source.BoostHeat);
        }

        /// <summary>
        /// Gas that has left the engine stays on the path the ship flew, so in a climb or a dive the flame leans away from
        /// where the engine points. A ship that turns round has no such path for a moment, and the flame goes straight.
        /// </summary>
        private void Lean(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            var engine = _flame.parent;
            var velocity = (_flame.position - _lastPosition) / deltaTime;
            _lastPosition = _flame.position;
            float ahead = Vector3.Dot(velocity, engine.forward);
            bool flying = ahead > MinLeanSpeed && ahead < MaxLeanSpeed;
            var goal = flying ? velocity / ahead - engine.forward : Vector3.zero;
            _path = Vector3.Lerp(_path, Vector3.ClampMagnitude(goal, MaxLean), 1f - Mathf.Exp(-_profile.LeanRate * deltaTime));
            _flame.rotation = Quaternion.FromToRotation(engine.forward, engine.forward + _path * _profile.Lean) * engine.rotation;
        }

        private void Apply(ExhaustState state, float heat)
        {
            float size = Mathf.Lerp(1f, _profile.HeatSize, heat);
            _flame.localScale = new Vector3(_nozzleSize.x * state.Width * size, _nozzleSize.y * state.Width * size,
                state.Length * size);

            _flameRenderer.GetPropertyBlock(_flameProperties);
            _flameProperties.SetFloat(IntensityId, state.Brightness * Mathf.Lerp(1f, _profile.HeatBrightness, heat));
            _flameProperties.SetFloat(HeatId, heat);
            _flameProperties.SetFloat(FlowId, _flow);
            _flameRenderer.SetPropertyBlock(_flameProperties);

            if (_light != null) _light.intensity = state.LightIntensity;
        }
    }
}
