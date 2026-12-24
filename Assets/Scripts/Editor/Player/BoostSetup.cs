using System.Collections.Generic;
using CylinderShooter.Combat;
using CylinderShooter.Core;
using CylinderShooter.Effects;
using CylinderShooter.Ship;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Sets up ramming, the shock cone, the scrap and the boost gauge in the open scene. Only adds what is missing (the baked scrap
    /// mesh is renewed every time), and never touches the ship.
    /// </summary>
    public static class BoostSetup
    {
        private const string PrefabPath = ProjectPaths.PrefabsFolder + "/Player/PlayerBoost.prefab";
        private const string ProfilePath = ProjectPaths.PlayerTuningFolder + "/Player_Boost.asset";
        private const string DebrisPath = ProjectPaths.TuningFolder + "/Effects/Debris_Scrap.asset";
        private const string GaugeMaterialPath = ProjectPaths.MaterialsFolder + "/VFX/Boost_Gauge.mat";
        private const string ScrapMaterialPath = ProjectPaths.MaterialsFolder + "/VFX/Scrap_Plough.mat";
        private const string ConeMaterialPath = ProjectPaths.MaterialsFolder + "/VFX/Shock_Cone.mat";
        private const string MeshPath = "Assets/Art/VFX/Scrap_Plough.asset";

        [MenuItem("Cylinder Shooter/Player/Add Boost Ramming And Gauge To Open Scene")]
        public static void Run()
        {
            var installer = PowerUpSetupTools.FindInstaller();
            if (installer == null) return;
            var gauge = LoadOrCreateMaterial(GaugeMaterialPath, "VoxelCircuit/Boost Gauge");
            var scrap = LoadOrCreateMaterial(ScrapMaterialPath, "VoxelCircuit/Scrap Plough");
            var cone = LoadOrCreateMaterial(ConeMaterialPath, "VoxelCircuit/Shock Cone");
            if (gauge == null || scrap == null || cone == null) return;
            var mesh = BakeMesh();
            var prefab = LoadOrCreatePrefab(LoadOrRepairProfile(), gauge, scrap, mesh);
            AddConeIfMissing(cone);

            var ram = PowerUpSetupTools.FindOrAddToScene(prefab, "Player Boost");
            var so = new SerializedObject(installer);
            so.FindProperty("_boostRam").objectReferenceValue = ram;
            so.FindProperty("_boostGauge").objectReferenceValue = ram.GetComponent<BoostGauge>();
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(installer.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Boost ramming and the gauge are ready. Save the scene to keep them. Ramming, scrap and gauge size: " +
                      $"{ProfilePath}. How long the boost lasts, its refill, credit and build-up: the ship's ShipTuning. Gauge " +
                      $"colours: {GaugeMaterialPath}, shock cone: {ConeMaterialPath}.", installer);
        }

        private static Material LoadOrCreateMaterial(string path, string shaderName)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"Shader '{shaderName}' not found (Assets/Art/Shaders).");
                return null;
            }
            var material = new Material(shader);
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(path));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static BoostProfile LoadOrRepairProfile()
        {
            var debris = DirectorSetup.LoadOrCreate<DebrisProfile>(DebrisPath, out bool newDebris);
            if (newDebris)
            {
                var so = new SerializedObject(debris);
                so.FindProperty("_maxPieces").intValue = ScrapLayout.CubeCount;
                so.FindProperty("_burstSpeed").vector2Value = new Vector2(0f, 2f);
                so.FindProperty("_pushSpeed").vector2Value = new Vector2(10f, 26f);
                so.FindProperty("_upSpeed").vector2Value = new Vector2(-1f, 3f);
                so.FindProperty("_towardCameraSpeed").vector2Value = new Vector2(0f, 2f);
                so.FindProperty("_lifetime").vector2Value = new Vector2(2f, 3f);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var profile = DirectorSetup.LoadOrCreate<BoostProfile>(ProfilePath, out bool newProfile);
            if (newProfile)
                DirectorSetup.SetReference(profile, "_scrapDebris", debris);
            return profile;
        }

        /// <summary>All cubes of the scrap in one mesh. The shader shows as many as there are.</summary>
        private static Mesh BakeMesh()
        {
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            Vector3[] corners = cube.vertices, cornerNormals = cube.normals;
            int[] cornerTriangles = cube.triangles;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color32>();
            var centres = new List<Vector3>();
            var numbers = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i < ScrapLayout.CubeCount; i++)
            {
                int first = vertices.Count;
                var centre = ScrapLayout.PositionOf(i);
                for (int v = 0; v < corners.Length; v++)
                {
                    vertices.Add(centre + corners[v] * ScrapLayout.CubeSize);
                    normals.Add(cornerNormals[v]);
                    colors.Add(ScrapLayout.ColorOf(i));
                    centres.Add(centre);
                    numbers.Add(new Vector2(i, 0f));
                }
                foreach (int t in cornerTriangles) triangles.Add(first + t);
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = "Scrap_Plough";
            mesh.indexFormat = IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, centres);
            mesh.SetUVs(1, numbers);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, MeshPath);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>Also for a prefab made before there was a shock cone. Scenes that use it get the cone by themselves.</summary>
        private static void AddConeIfMissing(Material material)
        {
            using var editing = new PrefabUtility.EditPrefabContentsScope(PrefabPath);
            var ram = editing.prefabContentsRoot.GetComponent<BoostRam>();
            if (new SerializedObject(ram).FindProperty("_cone").objectReferenceValue != null) return;
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Shock Cone";
            quad.transform.SetParent(editing.prefabContentsRoot.transform, false);
            var renderer = quad.GetComponent<MeshRenderer>();
            EnemyAssetTools.ConfigureUnlitRenderer(renderer, material);
            renderer.enabled = false;
            DirectorSetup.SetReference(ram, "_cone", renderer);
        }

        private static BoostRam LoadOrCreatePrefab(BoostProfile profile, Material gaugeMaterial, Material scrapMaterial, Mesh mesh)
        {
            var existing = AssetDatabase.LoadAssetAtPath<BoostRam>(PrefabPath);
            if (existing != null) return existing;
            var root = new GameObject("PlayerBoost");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            try
            {
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.name = "Gauge";
                quad.transform.SetParent(root.transform, false);
                var gaugeRenderer = quad.GetComponent<MeshRenderer>();
                EnemyAssetTools.ConfigureUnlitRenderer(gaugeRenderer, gaugeMaterial);

                var scrap = new GameObject("Scrap");
                scrap.transform.SetParent(root.transform, false);
                scrap.AddComponent<MeshFilter>().sharedMesh = mesh;
                var scrapRenderer = scrap.AddComponent<MeshRenderer>();
                EnemyAssetTools.ConfigureUnlitRenderer(scrapRenderer, scrapMaterial);
                scrapRenderer.enabled = false;

                var ram = root.AddComponent<BoostRam>();
                DirectorSetup.SetReference(ram, "_profile", profile);
                DirectorSetup.SetReference(ram, "_scrap", scrapRenderer);
                var gauge = root.AddComponent<BoostGauge>();
                DirectorSetup.SetReference(gauge, "_profile", profile);
                DirectorSetup.SetReference(gauge, "_quad", gaugeRenderer);
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath).GetComponent<BoostRam>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
