using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Combat
{
    /// <summary>
    /// Draws one bullet as a plasma bolt with the gas it loses, on one flat square. The bolt's rules are
    /// <see cref="BoltVapour"/>, the picture is worked out by the Bolt shader; this only passes the numbers on. Driven by
    /// its <see cref="Bullet"/>, so it costs nothing while the bullet is in the pool.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BoltVapourRenderer : MonoBehaviour
    {
        private static readonly int StateId = Shader.PropertyToID("_State");
        private static readonly int ShapeId = Shader.PropertyToID("_Shape");
        private static readonly int EndId = Shader.PropertyToID("_End");

        [Tooltip("The child 'Bolt': a quad with the Bullet_Plasma material.")]
        [SerializeField] private MeshRenderer _renderer;
        [Tooltip("Size and timing (Tuning/Player/Bullet_Plasma).")]
        [SerializeField] private BoltVapourProfile _profile;

        private BoltVapour _bolt;
        private MaterialPropertyBlock _properties;
        private float _seed;

        public bool IsGone => _bolt.IsGone;

        /// <summary>Called once by the bullet. False (with an error) when the set-up is not complete.</summary>
        public bool Initialize()
        {
            string problem = _renderer == null ? "Renderer is empty: drag the child 'Bolt'." :
                _profile == null ? "Profile is empty: use Tuning/Player/Bullet_Plasma." : null;
            if (problem != null)
            {
                Debug.LogError($"{nameof(BoltVapourRenderer)}: {problem} (Cylinder Shooter > Player > Set Up Plasma Bullets " +
                               "fills in both.)", this);
                enabled = false;
                return false;
            }
            _bolt = new BoltVapour(_profile);
            _properties = new MaterialPropertyBlock();
            // So that two bolts side by side don't carry the same pattern. Not Random: gameplay shares its dice.
            _seed = Mathf.Repeat(transform.GetSiblingIndex() * 13.37f, 500f);
            return true;
        }

        public void Launch(float speed)
        {
            _bolt.Launch(speed);
            _seed = Mathf.Repeat(_seed + 41.3f, 500f);
            // The shader spreads the quad out, so the camera has to be told how much room it needs.
            float back = speed * _profile.TrailSeconds + _profile.BodyLength;
            float side = 6f * _profile.PuffRadius + _profile.TrailWidth + 10f * _profile.Radius;
            _renderer.localBounds = new Bounds(new Vector3(0f, 0f, -0.5f * back), new Vector3(side, side, back + side));
            Apply();
        }

        public void Vaporise() => _bolt.Vaporise();

        public void Tick(float deltaTime)
        {
            _bolt.Tick(deltaTime);
            Apply();
        }

        private void Apply()
        {
            _properties.SetVector(StateId, new Vector4(_bolt.Flown, Mathf.Max(1f, _bolt.Speed), _bolt.TrailLength, _seed));
            _properties.SetVector(EndId, new Vector4(_bolt.Vaporised, _bolt.SinceEnd, _profile.PuffRadius, _profile.TrailSeconds));
            _properties.SetVector(ShapeId, new Vector4(_profile.Radius, _profile.BodyLength, _profile.TrailWidth, 0f));
            _renderer.SetPropertyBlock(_properties);
        }
    }
}
