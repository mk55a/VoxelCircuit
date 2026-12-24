using System.Runtime.InteropServices;
using CylinderShooter.Core;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// Draws the gas that a boosting ship leaves behind (<see cref="VapourTrail"/>) as one ribbon in the world. Only there
    /// above cruise speed, so it costs nothing in normal flight. Reads any <see cref="IThrusterSource"/>.
    /// Not Unity's TrailRenderer: that one colours a trail by its length, so a trail that gets shorter lights up again,
    /// and its points stand still, while gas has a speed of its own.
    /// </summary>
    [DefaultExecutionOrder(130)]        // after ShipBanking has rolled the model: the wing tips have to be where they are seen
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class VapourTrailRenderer : MonoBehaviour
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 Position;
            public Vector4 Data;        // across (-1 to 1), age (0 to 1), metres flown, strength
        }

        private const float FastestShip = 60f;      // metres per second, for the number of puffs to make room for
        private const MeshUpdateFlags NoChecks = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices |
                                                 MeshUpdateFlags.DontNotifyMeshUsers;

        [Tooltip("Component that implements IThrusterSource, e.g. the ShipController.")]
        [SerializeField] private MonoBehaviour _thrusterSource;
        [Tooltip("Where the gas comes out: an empty child of the ship's model, so it rolls with the ship.")]
        [SerializeField] private Transform _emitter;
        [Tooltip("How the gas behaves (Tuning/Player/Vapour_...).")]
        [SerializeField] private VapourProfile _profile;

        private IThrusterSource _source;
        private VapourTrail _trail;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private NativeArray<Vertex> _vertices;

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
            BuildMesh(_trail.Capacity + 1);     // + 1: the end that is still at the engine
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

        private void OnDestroy()
        {
            if (_vertices.IsCreated) _vertices.Dispose();
            if (_mesh != null) Destroy(_mesh);
        }

        private void LateUpdate()
        {
            float strength = Strength();
            _trail.Tick(_emitter.position, strength, Time.deltaTime);
            bool visible = _trail.Count > 1;
            if (_renderer.enabled != visible) _renderer.enabled = visible;
            if (!visible) return;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);     // the points are already in the world
            Draw(strength);
        }

        /// <summary>Follows the speed, not the button: a ship that is still fast still leaves gas behind.</summary>
        private float Strength()
        {
            if (!_emitter.gameObject.activeInHierarchy) return 0f;      // the ship was destroyed
            float overCruise = ThrusterMath.TargetLevel(_source.Speed, _source.CruiseSpeed, _source.BoostSpeed, false)
                               - ThrusterMath.Cruise;
            return Mathf.Clamp01(overCruise) * Mathf.Lerp(_profile.ColdStrength, 1f, _source.BoostHeat);
        }

        private void BuildMesh(int points)
        {
            _vertices = new NativeArray<Vertex>(points * 2, Allocator.Persistent);
            _mesh = new Mesh { name = $"{name} (generated)", hideFlags = HideFlags.DontSave };
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(points * 2,
                new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4));
            var indices = new ushort[(points - 1) * 6];
            for (int i = 0, n = 0; i < points - 1; i++)
            {
                int v = i * 2;
                indices[n++] = (ushort)v; indices[n++] = (ushort)(v + 1); indices[n++] = (ushort)(v + 2);
                indices[n++] = (ushort)(v + 2); indices[n++] = (ushort)(v + 1); indices[n++] = (ushort)(v + 3);
            }
            _mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt16);
            _mesh.SetIndexBufferData(indices, 0, 0, indices.Length, NoChecks);
            _mesh.subMeshCount = 1;
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void Draw(float strength)
        {
            int points = 0;
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            var before = _emitter.position;
            if (_trail.IsEmitting)
                Put(points++, before, before - _trail[0].Position, 0f, _trail.Distance, strength, ref min, ref max);
            else
                before = _trail[0].Position;
            for (int i = 0; i < _trail.Count; i++)
            {
                var puff = _trail[i];
                var after = i + 1 < _trail.Count ? _trail[i + 1].Position : puff.Position;
                Put(points++, puff.Position, before - after, puff.Age, puff.Distance, puff.Strength, ref min, ref max);
                before = puff.Position;
            }
            _mesh.SetVertexBufferData(_vertices, 0, 0, points * 2, 0, NoChecks);
            var bounds = new Bounds();
            bounds.SetMinMax(min, max);
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, (points - 1) * 6) { bounds = bounds, vertexCount = points * 2 }, NoChecks);
            _mesh.bounds = bounds;
        }

        private void Put(int point, Vector3 position, Vector3 along, float age, float distance, float strength,
            ref Vector3 min, ref Vector3 max)
        {
            // Flat on the cylinder, which is what the camera looks at.
            var outward = new Vector3(position.x, 0f, position.z);
            var side = Vector3.Cross(outward, along).normalized * (_trail.WidthAt(age) * 0.5f);
            float age01 = Mathf.Clamp01(age / _profile.Lifetime);
            Vector3 a = position - side, b = position + side;
            _vertices[point * 2] = new Vertex { Position = a, Data = new Vector4(-1f, age01, distance, strength) };
            _vertices[point * 2 + 1] = new Vertex { Position = b, Data = new Vector4(1f, age01, distance, strength) };
            min = Vector3.Min(min, Vector3.Min(a, b));
            max = Vector3.Max(max, Vector3.Max(a, b));
        }
    }
}
