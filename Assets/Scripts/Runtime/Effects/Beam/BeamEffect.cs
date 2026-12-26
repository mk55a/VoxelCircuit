using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// Draws the beam of any <see cref="IBeamSource"/> on this object's quad: a blinking line while it charges, the full
    /// beam while it fires, nothing otherwise. The look is all in the Beam shader; this only places the quad and tells
    /// it how far the beam reaches.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class BeamEffect : MonoBehaviour
    {
        private static readonly int FiringId = Shader.PropertyToID("_Firing");
        private static readonly int BlinkId = Shader.PropertyToID("_Blink");
        private static readonly int LengthId = Shader.PropertyToID("_Length");
        private static readonly int ReachId = Shader.PropertyToID("_Reach");
        private static readonly int WidthId = Shader.PropertyToID("_Width");
        private static readonly int HalfWidthId = Shader.PropertyToID("_HalfWidth");

        [Tooltip("The component that fires the beam (e.g. the Lancer). Drag the object in; the right component is picked.")]
        [SerializeField] private MonoBehaviour _beamSource;
        [Tooltip("Width of the drawn strip as a multiple of the deadly beam. The extra room holds the loose cubes beside it.")]
        [SerializeField, Range(1f, 8f)] private float _visualWidth = 4f;

        private IBeamSource _source;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _properties;

        private void OnValidate()
        {
            if (_beamSource != null && !(_beamSource is IBeamSource))
                _beamSource = _beamSource.GetComponent<IBeamSource>() as MonoBehaviour;
        }

        private void Awake()
        {
            _source = _beamSource as IBeamSource;
            _renderer = GetComponent<MeshRenderer>();
            _properties = new MaterialPropertyBlock();
            _renderer.enabled = false;
            if (_source != null) return;
            Debug.LogError("BeamEffect needs 'Beam Source': the component that fires the beam (e.g. the Lancer).", this);
            enabled = false;
        }

        private void OnDisable()
        {
            if (_renderer != null) _renderer.enabled = false;
        }

        private void LateUpdate()
        {
            var state = _source.BeamState;
            bool visible = state != BeamState.Idle;
            if (_renderer.enabled != visible) _renderer.enabled = visible;
            if (!visible) return;

            float length = _source.BeamFullLength;
            float width = _source.BeamHalfWidth * 2f * _visualWidth;
            transform.position = _source.BeamOrigin + Vector3.up * (length * 0.5f);
            transform.localScale = new Vector3(width, length, 1f);

            bool firing = state == BeamState.Firing;
            _properties.SetFloat(FiringId, firing ? 1f : 0f);
            _properties.SetFloat(BlinkId, _source.BlinkLevel);
            _properties.SetFloat(LengthId, length);
            _properties.SetFloat(ReachId, firing ? _source.BeamReach : length);
            _properties.SetFloat(WidthId, width);
            _properties.SetFloat(HalfWidthId, _source.BeamHalfWidth);
            _renderer.SetPropertyBlock(_properties);
        }
    }
}
