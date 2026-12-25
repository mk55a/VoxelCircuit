using CylinderShooter.Enemies;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Connects the enemies' second look (dev log 13) after Tools/VoxelModels/enemies.py has written the models: the Chaser
    /// rolls instead of drilling, its lamps glow like the others', and the materialising effect is baked again.
    /// </summary>
    public static class EnemyLookSetup
    {
        private const string TuningPath = ProjectPaths.TuningFolder + "/Enemies/ChaserTuning.asset";
        private const string MaterialPath = ProjectPaths.MaterialsFolder + "/Enemies/Chaser_Toon.mat";
        private const string LancerTuningPath = ProjectPaths.TuningFolder + "/Enemies/LancerTuning.asset";
        /// <summary>Half the old and half the new Lancer's height: it stands with its middle this far above the ring.</summary>
        private const float OldLancerHalf = 1.05f, NewLancerHalf = 1.026f;
        private const float ChaserRim = 0.3f;
        private static readonly Color LampGlow = new(0.6f, 0.45f, 0.25f);

        [MenuItem("Cylinder Shooter/Enemies/Set Up Enemy Looks")]
        public static void Run()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Set up the enemy looks outside Play mode.");
                return;
            }
            var tuning = AssetDatabase.LoadAssetAtPath<ChaserTuning>(TuningPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (tuning == null || material == null)
            {
                Debug.LogError($"The enemy looks need {TuningPath} and {MaterialPath}.");
                return;
            }
            // The old Chaser had no lamps, so its material hardly glowed. A value that was tuned since is left alone.
            if (material.GetColor("_EmissionColor").maxColorComponent < 0.1f)
            {
                material.SetColor("_EmissionColor", LampGlow);
                // It leans, so its whole roof would catch the cyan edge light and stop looking like an enemy.
                material.SetFloat("_RimStrength", ChaserRim);
                EditorUtility.SetDirty(material);
            }
            RollInsteadOfDrill(tuning);
            StandLancerOnItsFeet();
            AssetDatabase.SaveAssets();
            SpawnInSetup.Run();
            Debug.Log($"The enemies' new looks are connected. The Chaser's lean and roll: {TuningPath}.", tuning);
        }

        private static void StandLancerOnItsFeet()
        {
            var lancer = AssetDatabase.LoadAssetAtPath<LancerTuning>(LancerTuningPath);
            if (lancer == null) return;
            var data = new SerializedObject(lancer);
            var height = data.FindProperty("_heightAboveDeck");
            if (!Mathf.Approximately(height.floatValue, OldLancerHalf)) return;
            height.floatValue = NewLancerHalf;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RollInsteadOfDrill(ChaserTuning tuning)
        {
            var root = PrefabUtility.LoadPrefabContents(ProjectPaths.ChaserPrefab);
            try
            {
                var spin = root.GetComponent<ChaserVisualSpin>();
                if (spin == null) return;                                   // done before
                var model = new SerializedObject(spin).FindProperty("_model").objectReferenceValue;
                Object.DestroyImmediate(spin);
                var roll = root.AddComponent<ChaserRoll>();
                DirectorSetup.SetReference(roll, "_model", model);
                DirectorSetup.SetReference(roll, "_tuning", tuning);
                PrefabUtility.SaveAsPrefabAsset(root, ProjectPaths.ChaserPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
