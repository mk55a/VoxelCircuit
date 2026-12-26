using System;
using System.Runtime.InteropServices;
using CylinderShooter.Core;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// Draws a <see cref="VapourTrail"/> as one ribbon in the world, whatever left it behind: a boosting ship or a burning
    /// piece of one. Everything it needs is made once; drawing allocates nothing.
    /// Not Unity's TrailRenderer: that one colours a trail by its length, so a trail that gets shorter lights up again,
    /// and its points stand still, while gas has a speed of its own.
    /// </summary>
    internal sealed class VapourRibbon : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 Position;
            public Vector4 Data;        // across (-1 to 1), age (0 to 1), metres flown, strength
        }

        private const MeshUpdateFlags NoChecks = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices |
                                                 MeshUpdateFlags.DontNotifyMeshUsers;

        private readonly VapourTrail _trail;
        private readonly float _lifetime;
        private readonly float _tipLength;
        private readonly Mesh _mesh;
        private NativeArray<Vertex> _vertices;
        private Vector3 _min, _max;
        private float _tip;

        /// <param name="tipLength">Metres over which the front end widens from a point. 0 = it starts at full width.</param>
        public VapourRibbon(VapourTrail trail, float lifetime, MeshFilter target, float tipLength = 0f)
        {
            _trail = trail;
            _lifetime = lifetime;
            _tipLength = tipLength;
            int points = trail.Capacity + 1;     // + 1: the end that is still at the source
            _vertices = new NativeArray<Vertex>(points * 2, Allocator.Persistent);
            _mesh = new Mesh { name = $"{target.name} (generated)", hideFlags = HideFlags.DontSave };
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
            target.sharedMesh = _mesh;
        }

        public void Dispose()
        {
            if (_vertices.IsCreated) _vertices.Dispose();
            if (_mesh != null) Object.Destroy(_mesh);
        }

        /// <summary>The object with the ribbon must stand at the world's origin: the points are already in the world.</summary>
        /// <param name="source">Where the gas comes out now.</param>
        public void Draw(Vector3 source, float strength)
        {
            int points = 0;
            _min = Vector3.positiveInfinity;
            _max = Vector3.negativeInfinity;
            _tip = 0f;
            var before = source;
            if (_trail.IsEmitting)
                Put(points++, before, before - _trail[0].Position, 0f, _trail.Distance, strength);
            else
                before = _trail[0].Position;
            for (int i = 0; i < _trail.Count; i++)
            {
                var puff = _trail[i];
                var after = i + 1 < _trail.Count ? _trail[i + 1].Position : puff.Position;
                if (_tipLength > 0f) _tip += Vector3.Distance(before, puff.Position);
                Put(points++, puff.Position, before - after, puff.Age, puff.Distance, puff.Strength);
                before = puff.Position;
            }
            _mesh.SetVertexBufferData(_vertices, 0, 0, points * 2, 0, NoChecks);
            var bounds = new Bounds();
            bounds.SetMinMax(_min, _max);
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, (points - 1) * 6) { bounds = bounds, vertexCount = points * 2 }, NoChecks);
            _mesh.bounds = bounds;
        }

        private void Put(int point, Vector3 position, Vector3 along, float age, float distance, float strength)
        {
            float width = _trail.WidthAt(age);
            if (_tipLength > 0f) width *= Mathf.Sqrt(Mathf.Clamp01(_tip / _tipLength));     // round, like a drop
            // Flat on the cylinder, which is what the camera looks at.
            var outward = new Vector3(position.x, 0f, position.z);
            var side = Vector3.Cross(outward, along).normalized * (width * 0.5f);
            float age01 = Mathf.Clamp01(age / _lifetime);
            Vector3 a = position - side, b = position + side;
            _vertices[point * 2] = new Vertex { Position = a, Data = new Vector4(-1f, age01, distance, strength) };
            _vertices[point * 2 + 1] = new Vertex { Position = b, Data = new Vector4(1f, age01, distance, strength) };
            _min = Vector3.Min(_min, Vector3.Min(a, b));
            _max = Vector3.Max(_max, Vector3.Max(a, b));
        }
    }
}
