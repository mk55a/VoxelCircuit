using CylinderShooter.Effects;
using CylinderShooter.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Puts the four hinged fins on the Chaser prefab and connects the parts that move them (dev log 15). Part of
    /// Cylinder Shooter > Enemies > Set Up Enemy Looks. Does nothing to a prefab that already has them.
    /// </summary>
    internal static class ChaserDroneSetup
    {
        private const string Art = "Assets/Art/Enemies/Chaser/";
        private const string ProfilePath = ProjectPaths.TuningFolder + "/Enemies/ChaserFins.asset";
        // Where the folded fins sit. Tools/VoxelModels/enemies.py uses the same numbers for the debris.
        private const int Fins = 4;
        private const float FirstRoll = 45f, Out = 0.17f, Forward = 0.12f, Folded = 12f;

        /// <summary>False, with an error, when something it needs is missing.</summary>
        public static bool Run(Material material)
        {
            var importer = AssetImporter.GetAtPath(Art + "Chaser_Fin.obj") as ModelImporter;
            var bodyVoxels = AssetDatabase.LoadAssetAtPath<TextAsset>(Art + "Chaser_Body_Voxels.json");
            var finVoxels = AssetDatabase.LoadAssetAtPath<TextAsset>(Art + "Chaser_Fin_Voxels.json");
            if (importer == null || bodyVoxels == null || finVoxels == null)
            {
                Debug.LogError($"The Chaser's fins need Chaser_Fin.obj, Chaser_Body_Voxels.json and Chaser_Fin_Voxels.json in {Art}. " +
                               "Run Tools/VoxelModels/enemies.py first.");
                return false;
            }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;     // it uses the body's material
                importer.SaveAndReimport();
            }
            var finModel = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Chaser_Fin.obj");
            var profile = DirectorSetup.LoadOrCreate<DroneFinsProfile>(ProfilePath, out _);

            var root = PrefabUtility.LoadPrefabContents(ProjectPaths.ChaserPrefab);
            try
            {
                if (root.GetComponent<DroneFins>() != null) return true;            // done before
                var model = new SerializedObject(root.GetComponent<ShatterOnDestroyed>()).FindProperty("_model")
                    .objectReferenceValue as Transform;
                if (model == null)
                {
                    Debug.LogError("The Chaser prefab's ShatterOnDestroyed needs 'Model': the model inside it.");
                    return false;
                }
                model.localRotation = Quaternion.identity;

                var fins = new Transform[Fins];
                for (int i = 0; i < Fins; i++)
                {
                    var fin = (GameObject)PrefabUtility.InstantiatePrefab(finModel, model);
                    fin.name = $"Fin {i + 1}";
                    var roll = Quaternion.Euler(0f, 0f, FirstRoll + 360f / Fins * i);
                    fin.transform.SetLocalPositionAndRotation(roll * new Vector3(0f, Out, Forward),
                        roll * Quaternion.Euler(Folded, 0f, 0f));
                    foreach (var child in fin.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = root.layer;
                    foreach (var renderer in fin.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        renderer.sharedMaterial = material;
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                    }
                    fins[i] = fin.transform;
                }

                var mover = root.AddComponent<DroneFins>();
                DirectorSetup.SetReference(mover, "_drone", root.GetComponent<Chaser>());
                DirectorSetup.SetReference(mover, "_model", model);
                DirectorSetup.SetReference(mover, "_profile", profile);
                var parts = root.AddComponent<VoxelParts>();
                var moverData = new SerializedObject(mover);
                var partsData = new SerializedObject(parts);
                var finList = moverData.FindProperty("_fins");
                var partList = partsData.FindProperty("_parts");
                finList.arraySize = Fins;
                partList.arraySize = Fins + 1;
                SetPart(partList.GetArrayElementAtIndex(0), bodyVoxels, model);
                for (int i = 0; i < Fins; i++)
                {
                    finList.GetArrayElementAtIndex(i).objectReferenceValue = fins[i];
                    SetPart(partList.GetArrayElementAtIndex(i + 1), finVoxels, fins[i]);
                }
                moverData.ApplyModifiedPropertiesWithoutUndo();
                partsData.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, ProjectPaths.ChaserPrefab);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetPart(SerializedProperty part, TextAsset voxels, Transform transform)
        {
            part.FindPropertyRelative("Voxels").objectReferenceValue = voxels;
            part.FindPropertyRelative("Transform").objectReferenceValue = transform;
        }
    }
}
