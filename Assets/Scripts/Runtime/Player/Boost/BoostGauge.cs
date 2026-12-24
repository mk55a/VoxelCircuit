using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// The thin half circle above the ship that shows how much boost is left, and where the ship is in a busy fight. It is
    /// drawn on top of everything and always fills from screen-left to screen-right, whichever way the ship faces.
    /// It only shows: the amount is the ship's (<see cref="IBoostReadout"/>). GameInstaller connects it.
    /// </summary>
    [DefaultExecutionOrder(120)]    // after the ship has moved
    public sealed class BoostGauge : MonoBehaviour
    {
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int CreditId = Shader.PropertyToID("_Credit");
        private static readonly int RadiusId = Shader.PropertyToID("_Radius");
        private static readonly int LineId = Shader.PropertyToID("_Line");
        private static readonly int SizeId = Shader.PropertyToID("_Size");

        [Tooltip("Size of the gauge (Tuning/Player/Player_Boost).")]
        [SerializeField] private BoostProfile _profile;
        [Tooltip("The child 'Gauge': a quad with the Boost Gauge material.")]
        [SerializeField] private MeshRenderer _quad;

        private PlayerLife _life;
        private IBoostReadout _boost;
        private float _cylinderRadius;
        private MaterialPropertyBlock _properties;

        /// <summary>Called by GameInstaller, before this object's own Awake. False when something is missing.</summary>
        public bool Initialize(PlayerLife life, float cylinderRadius)
        {
            string missing =
                _profile == null ? "its 'Profile' (Tuning/Player/Player_Boost)" :
                _quad == null ? "its 'Quad' (the child 'Gauge')" :
                life == null ? "the player's life: set 'Player Life' on GameInstaller to the Ship" : null;
            if (missing != null)
            {
                Debug.LogError($"{nameof(BoostGauge)} '{name}' will not work: it needs {missing}.", this);
                enabled = false;
                return false;
            }
            _life = life;
            _boost = life.Ship;
            _cylinderRadius = cylinderRadius;
            _properties = new MaterialPropertyBlock();
            return true;
        }

        private void LateUpdate()
        {
            if (_life == null) return;
            bool visible = _life.CanControl;
            if (_quad.enabled != visible) _quad.enabled = visible;
            if (!visible) return;

            var ship = _life.Ship.Position;
            float size = 2f * (_profile.GaugeRadius + _profile.GaugeLine);
            var quad = _quad.transform;
            // Its back to the city, so its +x is screen-right.
            quad.SetPositionAndRotation(ship.ToWorld(_cylinderRadius),
                Quaternion.LookRotation(-CylinderSpace.Outward(ship.Angle), Vector3.up));
            quad.localScale = new Vector3(size, size, 1f);
            _properties.SetFloat(FillId, _boost.BoostFuel);
            _properties.SetFloat(CreditId, _boost.IsOnCredit ? 1f : 0f);
            _properties.SetFloat(RadiusId, _profile.GaugeRadius);
            _properties.SetFloat(LineId, _profile.GaugeLine);
            _properties.SetFloat(SizeId, size);
            _quad.SetPropertyBlock(_properties);
        }
    }
}
