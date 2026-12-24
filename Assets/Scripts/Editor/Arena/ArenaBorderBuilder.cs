using System.Collections.Generic;
using System.Linq;
using CylinderShooter.Arena;
using CylinderShooter.Core;
using CylinderShooter.Core.Arena;
using CylinderShooter.Effects;
using CylinderShooter.Ship;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Builds the arena's borders (the solid ring below, the beacons and hidden field above) as one prefab and adds it to
    /// the open scene, connected to its ship. The ring is baked into a few meshes saved as an asset, so nothing is
    /// created while the game runs. Run it again after changing the profile's baked values: meshes and beacons are
    /// updated in place; the profile and materials are only created when missing, so tuning is never lost.
    /// </summary>
    public static class ArenaBorderBuilder
    {
        private const int RingChunks = 24;      // arcs of 15 degrees, so the camera skips the ones out of view
        private const string RingName = "Base Ring";
        private const string BeaconsName = "Beacons";
        private const string FieldName = "Top Field";

        [MenuItem("Cylinder Shooter/Arena/Add Arena Border To Open Scene")]
        public static void AddToOpenScene()
        {
            var ship = Object.FindFirstObjectByType<ShipController>();
            if (ship == null)
            {
                Debug.LogError("Add Arena Border: the open scene has no Ship. Open a level scene (e.g. GameDirector).");
                return;
            }
            var prefab = BuildPrefab();
            if (prefab == null) return;

            var field = Object.FindFirstObjectByType<BorderField>();
            if (field == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, ship.gameObject.scene);
                Undo.RegisterCreatedObjectUndo(instance, "Add Arena Border");
                field = instance.GetComponentInChildren<BorderField>();
            }
            var so = new SerializedObject(field);
            so.FindProperty("_targetSource").objectReferenceValue = ship;
            so.ApplyModifiedProperties();

            // Debris lands on this ring, not on an endless floor.
            var debris = Object.FindFirstObjectByType<VoxelDebris>();
            if (debris != null)
            {
                so = new SerializedObject(debris);
                so.FindProperty("_border").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<ArenaBorderProfile>(ProjectPaths.ArenaBorderProfile);
                so.ApplyModifiedProperties();
            }

            EditorSceneManager.MarkSceneDirty(ship.gameObject.scene);
            Debug.Log($"Arena border added to {ship.gameObject.scene.name}. Save the scene, press Play and fly to the top: " +
                      "the field lights up. Tune it on Tuning/World/ArenaBorderProfile and Materials/Arena/Border_Field.");
        }

        /// <summary>Creates the prefab, or updates the existing one from the profile.</summary>
        public static GameObject BuildPrefab()
        {
            var cylinder = AssetDatabase.LoadAssetAtPath<CylinderConfig>(ProjectPaths.CylinderConfig);
            var beaconMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ProjectPaths.BeaconModel);
            if (cylinder == null || beaconMesh == null)
            {
                Debug.LogError($"Arena border needs {ProjectPaths.CylinderConfig} and {ProjectPaths.BeaconModel} " +
                               "(made by Tools/VoxelModels/beacon.py).");
                return null;
            }
            var profile = LoadOrCreateProfile();
            var solid = LoadOrCreateSolidMaterial();
            var fieldMaterial = LoadOrCreateFieldMaterial();
            if (solid == null || fieldMaterial == null) return null;
            var meshes = BakeRing(cylinder, profile);

            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectPaths.ArenaBorderPrefab) != null;
            var root = exists ? PrefabUtility.LoadPrefabContents(ProjectPaths.ArenaBorderPrefab)
                : new GameObject("Arena Border");
            try
            {
                var ring = Child(root.transform, RingName);
                for (int i = 0; i < meshes.Count; i++)
                    Renderer(Child(ring, $"Arc {i + 1:00}"), meshes[i], solid);
                PlaceBeacons(Child(root.transform, BeaconsName), beaconMesh, solid, cylinder, profile);
                SetUpField(Child(root.transform, FieldName), fieldMaterial, cylinder, profile);
                ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(ProjectPaths.ArenaBorderPrefab));
                return PrefabUtility.SaveAsPrefabAsset(root, ProjectPaths.ArenaBorderPrefab);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        private static void PlaceBeacons(Transform parent, Mesh mesh, Material material, CylinderConfig cylinder,
            ArenaBorderProfile profile)
        {
            float height = cylinder.MaxHeight + profile.LineAboveLimit + profile.BeaconLift;
            for (int i = 0; i < profile.BeaconCount; i++)
            {
                var beacon = Child(parent, $"Beacon {i + 1:00}");
                float angle = CylinderSpace.TwoPi * i / profile.BeaconCount;
                beacon.localPosition = CylinderSpace.ToWorld(angle, height, cylinder.Radius);
                beacon.localRotation = Quaternion.LookRotation(CylinderSpace.Tangent(angle), Vector3.up);   // side-on
                Renderer(beacon, mesh, material);
            }
            for (int i = parent.childCount - 1; i >= profile.BeaconCount; i--)
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }

        private static void SetUpField(Transform target, Material material, CylinderConfig cylinder,
            ArenaBorderProfile profile)
        {
            Renderer(target, null, material);
            if (!target.TryGetComponent(out CylinderBand band)) band = target.gameObject.AddComponent<CylinderBand>();
            float line = cylinder.MaxHeight + profile.LineAboveLimit;
            var so = new SerializedObject(band);
            so.FindProperty("_cylinder").objectReferenceValue = cylinder;
            so.FindProperty("_shape").enumValueIndex = (int)CylinderBandShape.Wall;
            so.FindProperty("_radiusOffset").floatValue = 0f;               // exactly where the ship flies
            so.FindProperty("_bottom").floatValue = line;
            so.FindProperty("_top").floatValue = line + profile.FieldHeight;
            so.FindProperty("_startAngleDegrees").floatValue = 0f;
            so.FindProperty("_arcDegrees").floatValue = 360f;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (!target.TryGetComponent(out BorderField field)) field = target.gameObject.AddComponent<BorderField>();
            so = new SerializedObject(field);
            so.FindProperty("_profile").objectReferenceValue = profile;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static List<Mesh> BakeRing(CylinderConfig cylinder, ArenaBorderProfile profile)
        {
            var settings = profile.Ring;
            float deckTop = cylinder.MinHeight - profile.DeckBelowLimit;
            var boxes = ArenaRingLayout.Build(cylinder.Radius, deckTop, settings);
            int slots = System.Enum.GetValues(typeof(RingSlot)).Length;
            int segments = Mathf.Max(1, boxes[boxes.Count - 1].Segment + 1);

            var saved = AssetDatabase.LoadAllAssetsAtPath(ProjectPaths.ArenaRingMeshes).OfType<Mesh>()
                .ToDictionary(m => m.name);
            var meshes = new List<Mesh>(RingChunks);
            for (int chunk = 0; chunk < RingChunks; chunk++)
            {
                var positions = new List<Vector3>();
                var normals = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>();
                foreach (var box in boxes)
                {
                    if (box.Segment * RingChunks / segments != chunk) continue;
                    CubeMeshWriter.AddBox(positions, normals, triangles,
                        CylinderSpace.ToWorld(box.Angle, box.Height, cylinder.Radius + box.RadiusOffset),
                        Quaternion.LookRotation(CylinderSpace.Outward(box.Angle), Vector3.up), box.Size);
                    var uv = new Vector2(((int)box.Slot + 0.5f) / slots, 0.5f);
                    for (int i = 0; i < CubeMeshWriter.VerticesPerCube; i++) uvs.Add(uv);
                }

                // The first mesh is the asset itself, and Unity names that one after its file.
                string name = chunk == 0 ? "Arena_Ring" : $"Arena_Ring_{chunk + 1:00}";
                bool isNew = !saved.TryGetValue(name, out var mesh);
                if (isNew) mesh = new Mesh { name = name };
                mesh.Clear();                                    // rebuilt in place, so the prefab keeps its references
                mesh.SetVertices(positions);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                if (isNew && chunk == 0)
                {
                    ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(ProjectPaths.ArenaRingMeshes));
                    AssetDatabase.CreateAsset(mesh, ProjectPaths.ArenaRingMeshes);
                }
                else if (isNew) AssetDatabase.AddObjectToAsset(mesh, ProjectPaths.ArenaRingMeshes);
                EditorUtility.SetDirty(mesh);
                meshes.Add(mesh);
            }
            AssetDatabase.SaveAssets();
            return meshes;
        }

        private static ArenaBorderProfile LoadOrCreateProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<ArenaBorderProfile>(ProjectPaths.ArenaBorderProfile);
            if (profile != null) return profile;
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(ProjectPaths.ArenaBorderProfile));
            profile = ScriptableObject.CreateInstance<ArenaBorderProfile>();
            AssetDatabase.CreateAsset(profile, ProjectPaths.ArenaBorderProfile);
            return profile;
        }

        /// <summary>Ring and beacons: lit by the scene like the buildings, matte, with glowing lamps.</summary>
        private static Material LoadOrCreateSolidMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.ArenaBorderMaterial);
            if (existing != null) return existing;
            var palette = PreparePalette(ProjectPaths.ArenaArtFolder + "/Beacon_Palette.png");
            var emission = PreparePalette(ProjectPaths.ArenaArtFolder + "/Beacon_Emission.png");
            var material = CreateMaterial(ProjectPaths.ArenaBorderMaterial, "Universal Render Pipeline/Lit");
            if (material == null) return null;
            material.SetTexture("_BaseMap", palette);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_EmissionMap", emission);
            material.SetColor("_EmissionColor", Color.white * 1.2f);
            // Like the city's materials. With None, Unity removes the emission keyword again and the lamps stay dark.
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            material.EnableKeyword("_EMISSION");
            material.SetFloat("_Smoothness", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LoadOrCreateFieldMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.BorderFieldMaterial);
            return existing != null ? existing
                : CreateMaterial(ProjectPaths.BorderFieldMaterial, "VoxelCircuit/Border Field");
        }

        private static Material CreateMaterial(string path, string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"Arena border: shader '{shaderName}' not found.");
                return null;
            }
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(path));
            var material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Texture2D PreparePalette(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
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
