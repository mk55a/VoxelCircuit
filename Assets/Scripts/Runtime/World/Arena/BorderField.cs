using CylinderShooter.Core.Arena;
using UnityEngine;

namespace CylinderShooter.Arena
{
    /// <summary>
    /// The top of the flight area: a faint dotted line, and a patch of cells that lights up over the ship when it comes
    /// close, so the sky stays open until the limit matters. The look is all in the Border Field shader; this only tells
    /// it where the ship is and how close.
    /// </summary>
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CylinderBand), typeof(MeshRenderer))]
    public sealed class BorderField : MonoBehaviour
    {
        private static readonly int ShipAngleId = Shader.PropertyToID("_ShipAngle");
        private static readonly int RevealId = Shader.PropertyToID("_Reveal");
        private static readonly int LineHeightId = Shader.PropertyToID("_LineHeight");
        private static readonly int RadiusId = Shader.PropertyToID("_Radius");
        private static readonly int PatchReachId = Shader.PropertyToID("_PatchReach");

        [Tooltip("Whose height lights up the field: drag the Ship here.")]
        [SerializeField] private MonoBehaviour _targetSource;
        [SerializeField] private ArenaBorderProfile _profile;

        private ICylinderTarget _target;
        private CylinderBand _band;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _properties;

        /// <summary>How lit the field is now: 0 = hidden, 1 = the ship is at its highest position.</summary>
        public float Reveal { get; private set; }

        private void Awake()
        {
            _target = _targetSource as ICylinderTarget;
            _band = GetComponent<CylinderBand>();
            _renderer = GetComponent<MeshRenderer>();
            _properties = new MaterialPropertyBlock();
            if (_target == null) Fail("Target Source needs the Ship (its ShipController)");
            else if (_profile == null) Fail("Profile needs an Arena Border Profile (Tuning/World/ArenaBorderProfile)");
            else if (_band.Cylinder == null) Fail("the Cylinder Band on this object needs a Cylinder Config");
        }

        private void Fail(string message)
        {
            Debug.LogError($"BorderField: {message}.", this);
            enabled = false;
        }

        private void OnValidate()
        {
            // Dragging an object in picks its first script, so swap in the one that knows its position.
            if (_targetSource != null && !(_targetSource is ICylinderTarget) &&
                _targetSource.TryGetComponent(out ICylinderTarget target))
                _targetSource = target as MonoBehaviour;
        }

        private void LateUpdate()
        {
            float limit = _band.Cylinder.MaxHeight;
            float line = limit + _profile.LineAboveLimit;
            _band.SetWall(0f, 360f, line, line + _profile.FieldHeight, 16f);   // only rebuilds when a value changed

            float level = BorderProximity.Level(_target.Height, limit, _profile.RevealDistance);
            Reveal = BorderProximity.Ease(Reveal, level, _profile.RevealSpeed, Time.deltaTime);

            _properties.SetFloat(ShipAngleId, _target.Angle);
            _properties.SetFloat(RevealId, Reveal);
            _properties.SetFloat(LineHeightId, line);
            _properties.SetFloat(RadiusId, _band.Radius);
            _properties.SetFloat(PatchReachId, _profile.PatchReach);
            _renderer.SetPropertyBlock(_properties);
        }
    }
}
