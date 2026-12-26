using System.Collections.Generic;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>Appends cubes to mesh lists, for the tools that bake many blocks into one mesh.</summary>
    internal static class CubeMeshWriter
    {
        public const int VerticesPerCube = 24;

        private static readonly Vector3[] FaceNormals =
            { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        /// <summary>A 1 m cube round the origin: 24 corners, so every face keeps its own flat normal.</summary>
        public static void AddUnitCube(List<Vector3> positions, List<Vector3> normals, List<int> triangles) =>
            AddBox(positions, normals, triangles, Vector3.zero, Quaternion.identity, Vector3.one);

        public static void AddBox(List<Vector3> positions, List<Vector3> normals, List<int> triangles, Vector3 centre,
            Quaternion rotation, Vector3 size)
        {
            foreach (var n in FaceNormals)
            {
                // Two axes across the face; the triangles below wind clockwise seen from outside (Unity's front face).
                Vector3 u = n.x != 0f ? Vector3.forward * n.x : n.y != 0f ? Vector3.right * n.y : Vector3.left * n.z;
                Vector3 v = Vector3.Cross(n, u);
                int start = positions.Count;
                Vector3 c = n * 0.5f;
                Add(c - u * 0.5f - v * 0.5f);
                Add(c - u * 0.5f + v * 0.5f);
                Add(c + u * 0.5f + v * 0.5f);
                Add(c + u * 0.5f - v * 0.5f);
                Vector3 normal = rotation * n;
                for (int i = 0; i < 4; i++) normals.Add(normal);
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
                triangles.Add(start); triangles.Add(start + 3); triangles.Add(start + 2);
            }

            void Add(Vector3 corner) => positions.Add(centre + rotation * Vector3.Scale(corner, size));
        }
    }
}
