using CylinderShooter.Enemies;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Connects the enemies' looks (dev logs 13 and 15) after Tools/VoxelModels/enemies.py has written the models: the
    /// Chaser's lights glow like the others', it gets its hinged fins, and the materialising effect is baked again.
    /// </summary>
    public static class EnemyLookSetup
    {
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
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                Debug.LogError($"The enemy looks need {MaterialPath}.");
                return;
            }
            // The old Chaser had no lamps, so its material hardly glowed. A value that was tuned since is left alone.
            if (material.GetColor("_EmissionColor").maxColorComponent < 0.1f)
            {
                material.SetColor("_EmissionColor", LampGlow);
                // More edge light turns it cyan, the player's colour.
                material.SetFloat("_RimStrength", ChaserRim);
                EditorUtility.SetDirty(material);
            }
            StandLancerOnItsFeet();
            if (!ChaserDroneSetup.Run(material)) return;
            AssetDatabase.SaveAssets();
            SpawnInSetup.Run();
            Debug.Log("The enemies' looks are connected.", material);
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
    }
}
