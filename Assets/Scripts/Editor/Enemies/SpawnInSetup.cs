using System.Collections.Generic;
using CylinderShooter.Effects;
using CylinderShooter.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Sets up how enemies materialise: bakes one mesh of loose cubes per enemy, and makes the effect's material, prefab
    /// and profile, and connects them. Run it again after changing an enemy's model; it never overwrites tuning.
    /// </summary>
    public static class SpawnInSetup
    {
        private const string MeshFolder = "Assets/Art/Enemies/SpawnIn";
        private const string MaterialPath = ProjectPaths.MaterialsFolder + "/VFX/Spawn_In.mat";
        private const string PrefabPath = ProjectPaths.PrefabsFolder + "/Enemies/SpawnIn.prefab";
        private const string ProfilePath = ProjectPaths.TuningFolder + "/Effects/SpawnIn_Enemy.asset";
        /// <summary>Half the size of the box the camera checks: room for the ball the cubes start in.</summary>
        private const float BoundsRadius = 3f;

        [MenuItem("Cylinder Shooter/Enemies/Set Up Spawn-In Effect")]
        public static void Run()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Set up the spawn-in effect outside Play mode.");
                return;
            }
            var placement = AssetDatabase.LoadAssetAtPath<SpawnPlacementProfile>(DirectorSpawnSetup.PlacementPath);
            if (placement == null)
            {
                Debug.LogError($"The spawn-in effect needs {DirectorSpawnSetup.PlacementPath} (Cylinder Shooter > Director).");
                return;
            }
            var material = EnemySetupTools.LoadOrCreateMaterial(MaterialPath, "VoxelCircuit/Spawn In");
            if (material == null) return;
            var profile = DirectorSetup.LoadOrCreate<SpawnInProfile>(ProfilePath, out _);
            if (profile.Prefab == null) DirectorSetup.SetReference(profile, "_prefab", LoadOrCreatePrefab(material));
            if (placement.SpawnIn == null) DirectorSetup.SetReference(placement, "_spawnIn", profile);

            int baked = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
                if (Bake(AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid)))) baked++;
            AssetDatabase.SaveAssets();
            Debug.Log($"Enemies now materialise before they wake up ({baked} enemy shapes baked). Timing: {ProfilePath}. " +
                      $"Look: {MaterialPath}. How close they appear: {DirectorSpawnSetup.PlacementPath}.", profile);
        }

        /// <summary>Bakes an enemy's loose cubes from the voxel data its debris uses. False when it has none.</summary>
        internal static bool Bake(EnemyDefinition enemy)
        {
            var prefab = enemy.Prefab?.gameObject;
            var mesh = prefab != null ? Bake(prefab, $"{MeshFolder}/{prefab.name}_SpawnIn.asset", BoundsRadius) : null;
            if (mesh == null) return false;
            if (enemy.SpawnInMesh != mesh) DirectorSetup.SetReference(enemy, "_spawnInMesh", mesh);
            return true;
        }

        /// <summary>
        /// Bakes the loose cubes of any prefab that shatters (enemies, the player's ship). Null, with a warning, when it has
        /// no voxel data.
        /// </summary>
        /// <param name="boundsRadius">Half the size of the box the camera checks: room for the ball the cubes start in.</param>
        internal static Mesh Bake(GameObject prefab, string path, float boundsRadius)
        {
            if (prefab.TryGetComponent(out VoxelParts several))
            {
                var pieces = new List<(TextAsset, Matrix4x4)>();
                foreach (var part in several.Parts)
                    if (part.Voxels != null && part.Transform != null)
                        pieces.Add((part.Voxels, prefab.transform.worldToLocalMatrix * part.Transform.localToWorldMatrix));
                return Bake(pieces, path, boundsRadius);
            }
            var shatter = prefab.GetComponent<ShatterOnDestroyed>();
            var source = shatter != null ? new SerializedObject(shatter) : null;
            var data = source?.FindProperty("_voxelData").objectReferenceValue as TextAsset;
            if (data == null)
            {
                Debug.LogWarning($"'{prefab.name}' has no ShatterOnDestroyed with voxel data, so it can't show itself forming.",
                    prefab);
                return null;
            }
            var model = source.FindProperty("_model").objectReferenceValue as Transform;
            if (model == null) model = prefab.transform;

            return Bake(data, prefab.transform.worldToLocalMatrix * model.localToWorldMatrix, path, boundsRadius);
        }

        /// <summary>Bakes the loose cubes of a model. <paramref name="toRoot"/>: from the model to the object it sits in.</summary>
        internal static Mesh Bake(TextAsset voxels, Matrix4x4 toRoot, string path, float boundsRadius) =>
            Bake(new[] { (voxels, toRoot) }, path, boundsRadius);

        private static Mesh Bake(IReadOnlyList<(TextAsset Voxels, Matrix4x4 ToRoot)> pieces, string path, float boundsRadius)
        {
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(path));
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            Fill(mesh, pieces, boundsRadius);
            mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void Fill(Mesh mesh, IReadOnlyList<(TextAsset Voxels, Matrix4x4 ToRoot)> pieces, float boundsRadius)
        {
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var colors = new List<Color32>();
            var centres = new List<Vector3>();
            foreach (var (voxels, toRoot) in pieces)
            {
                // Parsed fresh: a cached shape could be the model from before it was exported again.
                var shape = VoxelShape.Parse(voxels.text);
                float size = shape.VoxelSize;
                Vector3Int Cell(Vector3 p) => Vector3Int.RoundToInt(p / size * 2f);     // halves: a model may sit on half cells
                var filled = new HashSet<Vector3Int>();
                foreach (var p in shape.Positions) filled.Add(Cell(p));

                Vector3 cube = toRoot.lossyScale * size;
                for (int i = 0; i < shape.Count; i++)
                {
                    var cell = Cell(shape.Positions[i]);
                    if (filled.Contains(cell + Vector3Int.right * 2) && filled.Contains(cell + Vector3Int.left * 2) &&
                        filled.Contains(cell + Vector3Int.up * 2) && filled.Contains(cell + Vector3Int.down * 2) &&
                        filled.Contains(cell + Vector3Int.forward * 2) && filled.Contains(cell + Vector3Int.back * 2))
                        continue;                                                       // buried: never seen once formed
                    Vector3 centre = toRoot.MultiplyPoint3x4(shape.Positions[i]);
                    CubeMeshWriter.AddBox(positions, normals, triangles, centre, toRoot.rotation, cube);
                    for (int v = 0; v < CubeMeshWriter.VerticesPerCube; v++)
                    {
                        colors.Add(shape.Colors[i]);
                        centres.Add(centre);
                    }
                }
            }
            mesh.Clear();
            mesh.indexFormat = positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, centres);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (boundsRadius * 2f));
        }

        private static SpawnInEffect LoadOrCreatePrefab(Material material)
        {
            var existing = AssetDatabase.LoadAssetAtPath<SpawnInEffect>(PrefabPath);
            if (existing != null) return existing;
            var root = new GameObject("SpawnIn");
            try
            {
                root.AddComponent<MeshFilter>();
                EnemyAssetTools.ConfigureUnlitRenderer(root.AddComponent<MeshRenderer>(), material);
                root.AddComponent<SpawnInEffect>();
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath).GetComponent<SpawnInEffect>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
