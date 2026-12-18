using System.Collections.Generic;
using CylinderShooter.Core.UI;
using CylinderShooter.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Builds the main menu's centrepiece: a mesh of cubes (the voxel double helix, animated by the Menu Helix shader)
    /// on a "Menu Turntable" under the Menu Ring that turns with the ring, plus a soft "Core Glow" behind it that always
    /// faces the camera (it does not turn). The old dark "Core Column" is removed if found. The mesh is saved as
    /// an asset (rebuilt in place, so references survive); nothing is created at runtime. Materials and the profile are
    /// only created when missing.
    /// </summary>
    public static class MenuHelixBuilder
    {
        private const string TurntableName = "Menu Turntable";
        private const string HelixName = "Voxel Helix";
        private const string ColumnName = "Core Column";   // removed: replaced by the glow (dev log 01, decision 19)
        private const string GlowName = "Core Glow";
        private const float GlowSize = 13f;                // metres across, before the shader's squash

        [MenuItem("Cylinder Shooter/UI/Build Menu Helix")]
        public static void BuildIntoOpenScene()
        {
            var ring = Object.FindFirstObjectByType<MenuRing>();
            if (ring == null)
            {
                Debug.LogError("Build Menu Helix: open MainMenuScene first (it needs the Menu Ring).");
                return;
            }
            Create(ring);
            EditorSceneManager.MarkSceneDirty(ring.gameObject.scene);
            if (Application.isBatchMode) EditorSceneManager.SaveScene(ring.gameObject.scene);
            Debug.Log("Menu helix built. Tune its motion and colours on Materials/UI/Menu_Helix, its cube counts on " +
                      "Tuning/UI/MenuHelixProfile (then build again).");
        }

        /// <summary>For command-line use: opens MainMenuScene, builds the helix into it and saves it.</summary>
        public static void BuildIntoMainMenu()
        {
            EditorSceneManager.OpenScene(ProjectPaths.MainMenuScene);
            BuildIntoOpenScene();
        }

        /// <summary>Builds (or rebuilds) the helix and glow under <paramref name="ring"/> and links the turntable.</summary>
        public static void Create(MenuRing ring)
        {
            var profile = LoadOrCreateProfile();
            var mesh = SaveMesh(BuildMesh(profile));
            var helixMaterial = LoadOrCreateMaterial(ProjectPaths.MenuHelixMaterial, "VoxelCircuit/Menu Helix", null);
            var glowMaterial = LoadOrCreateMaterial(ProjectPaths.MenuGlowMaterial, "VoxelCircuit/Menu Glow", null);
            if (helixMaterial == null || glowMaterial == null) return;

            var turntable = Child(ring.transform, TurntableName);
            var helix = Child(turntable, HelixName);
            Renderer(helix, mesh, helixMaterial);

            var oldColumn = turntable.Find(ColumnName);
            if (oldColumn != null) Object.DestroyImmediate(oldColumn.gameObject);

            // The glow sits on the ring, not the turntable, so it always faces the camera (which looks down -Z).
            var glow = Child(ring.transform, GlowName);
            var temp = GameObject.CreatePrimitive(PrimitiveType.Quad);       // only to borrow Unity's quad mesh
            Renderer(glow, temp.GetComponent<MeshFilter>().sharedMesh, glowMaterial);
            Object.DestroyImmediate(temp);
            glow.localPosition = Vector3.zero;
            glow.localRotation = Quaternion.Euler(0f, 180f, 0f);            // the quad's front faces +Z, the camera
            glow.localScale = new Vector3(GlowSize, GlowSize, 1f);

            var so = new SerializedObject(ring);
            so.FindProperty("_turntable").objectReferenceValue = turntable;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static MenuHelixProfile LoadOrCreateProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<MenuHelixProfile>(ProjectPaths.MenuHelixProfile);
            if (profile != null) return profile;
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(ProjectPaths.MenuHelixProfile));
            profile = ScriptableObject.CreateInstance<MenuHelixProfile>();
            AssetDatabase.CreateAsset(profile, ProjectPaths.MenuHelixProfile);
            return profile;
        }

        /// <summary>
        /// One mesh, every cube's 24 corners: position = the corner's offset from the cube centre (-0.5..0.5), normal =
        /// its face, uv0 = (kind, strand), uv1 = (phase, extra). The shader puts each cube where it belongs.
        /// </summary>
        public static Mesh BuildMesh(MenuHelixProfile profile)
        {
            var cubes = HelixLayout.Build(profile.CubesPerStrand, profile.RungEvery, profile.CubesPerRung,
                profile.Strays, profile.Seed);
            var positions = new List<Vector3>(cubes.Count * 24);
            var normals = new List<Vector3>(cubes.Count * 24);
            var kinds = new List<Vector2>(cubes.Count * 24);
            var phases = new List<Vector2>(cubes.Count * 24);
            var triangles = new List<int>(cubes.Count * 36);
            foreach (var cube in cubes)
            {
                var kind = new Vector2((float)cube.Kind, cube.Strand);
                var phase = new Vector2(cube.Phase, cube.Extra);
                AddCube(positions, normals, triangles);
                for (int i = 0; i < 24; i++)
                {
                    kinds.Add(kind);
                    phases.Add(phase);
                }
            }
            var mesh = new Mesh { name = "Menu_Helix" };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, kinds);
            mesh.SetUVs(1, phases);
            mesh.SetTriangles(triangles, 0);
            // The shader moves the cubes, so the bounds must hold everywhere they can go (or the helix gets culled).
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(20f, 16f, 20f));
            return mesh;
        }

        private static readonly Vector3[] FaceNormals =
            { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        private static void AddCube(List<Vector3> positions, List<Vector3> normals, List<int> triangles)
        {
            foreach (var n in FaceNormals)
            {
                // Two axes across the face; the triangles below wind clockwise seen from outside (Unity's front face).
                Vector3 u = n.x != 0f ? Vector3.forward * n.x : n.y != 0f ? Vector3.right * n.y : Vector3.left * n.z;
                Vector3 v = Vector3.Cross(n, u);
                int start = positions.Count;
                Vector3 c = n * 0.5f;
                positions.Add(c - u * 0.5f - v * 0.5f);
                positions.Add(c - u * 0.5f + v * 0.5f);
                positions.Add(c + u * 0.5f + v * 0.5f);
                positions.Add(c + u * 0.5f - v * 0.5f);
                for (int i = 0; i < 4; i++) normals.Add(n);
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
                triangles.Add(start); triangles.Add(start + 3); triangles.Add(start + 2);
            }
        }

        private static Mesh SaveMesh(Mesh built)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(ProjectPaths.MenuHelixMesh);
            if (existing == null)
            {
                ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(ProjectPaths.MenuHelixMesh));
                AssetDatabase.CreateAsset(built, ProjectPaths.MenuHelixMesh);
                return built;
            }
            // Rebuild in place, so the scene keeps pointing at the same asset.
            existing.Clear();
            existing.SetVertices(built.vertices);
            existing.SetNormals(built.normals);
            var uv = new List<Vector2>();
            built.GetUVs(0, uv);
            existing.SetUVs(0, uv);
            built.GetUVs(1, uv);
            existing.SetUVs(1, uv);
            existing.SetTriangles(built.triangles, 0);
            existing.bounds = built.bounds;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(built);
            return existing;
        }

        private static Material LoadOrCreateMaterial(string path, string shaderName, Color? colour)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"Build Menu Helix: shader '{shaderName}' not found.");
                return null;
            }
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(path));
            var material = new Material(shader);
            if (colour.HasValue) material.SetColor("_BaseColor", colour.Value);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Transform Child(Transform parent, string name)
        {
            var found = parent.Find(name);
            if (found != null) return found;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void Renderer(Transform target, Mesh mesh, Material material)
        {
            // Not "??": a missing component is Unity's own kind of null, which "??" does not see.
            if (!target.TryGetComponent(out MeshFilter filter)) filter = target.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            if (!target.TryGetComponent(out MeshRenderer renderer)) renderer = target.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }
}
