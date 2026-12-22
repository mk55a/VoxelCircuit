using CylinderShooter.Combat;
using CylinderShooter.Enemies;
using CylinderShooter.Formations;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// One-click setup for the Gunner: its material, tuning assets, prefab, formation and Enemy asset, its place in the
    /// spawn test level, and the open scene's shot pool. It only adds what is missing, so running it again never
    /// overwrites tuning. The model files come from Tools/VoxelModels/gunner.py.
    /// </summary>
    public static class GunnerSetup
    {
        private const string TuningPath = ProjectPaths.TuningFolder + "/Enemies/GunnerTuning.asset";
        private const string ShotProfilePath = ProjectPaths.TuningFolder + "/Enemies/Shot_Gunner.asset";
        private const string LampProfilePath = ProjectPaths.TuningFolder + "/Enemies/Gunner_Lamps.asset";
        private const string FormationPath = ProjectPaths.FormationsFolder + "/GunnerDrift.asset";

        [MenuItem("Cylinder Shooter/Enemies/Build Gunner And Add To Open Scene")]
        public static void Run()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Set up the Gunner outside Play mode.");
                return;
            }
            var installer = Object.FindFirstObjectByType<GameInstaller>();
            if (installer == null)
            {
                Debug.LogError("The open scene has no GameInstaller. Open a level scene (e.g. GameDirector) first.");
                return;
            }
            var shot = EnemyShotSetup.LoadOrCreatePrefab();
            var prefab = shot != null ? BuildPrefab() : null;
            if (prefab == null) return;
            var enemy = EnemySetupTools.LoadOrCreateEnemy(ProjectPaths.GunnerEnemy, prefab, 3, 3, 150, 35f,
                LoadOrCreateFormation(), 2);
            if (!EnemySetupTools.AddToSpawnTestLevel(enemy, 4f, 1f, 1, 1.5f, 3)) return;
            EnemyShotSetup.AddPool(installer, shot);
            AssetDatabase.SaveAssets();
            Debug.Log("The Gunner is ready, in the spawn test level (ST_Mines and ST_Peak), and the scene has a pool for its " +
                      $"shots. Save the scene to keep it. Tune it on {TuningPath} and {ShotProfilePath}; how it flies is " +
                      $"on {FormationPath}.", installer);
        }

        private static Gunner BuildPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Gunner>(ProjectPaths.GunnerPrefab);
            if (existing != null) return existing;
            var tuning = DirectorSetup.LoadOrCreate<GunnerTuning>(TuningPath, out bool created);
            if (created) DirectorSetup.SetReference(tuning, "_shot", LoadOrCreateShotProfile());
            var lamps = EnemySetupTools.LoadOrCreateLamps(LampProfilePath, new Color(1.2f, 3f, 0.9f));
            var gunner = EnemySetupTools.Create<Gunner>("Gunner", tuning, lamps);
            if (gunner == null) return null;
            try
            {
                return PrefabUtility.SaveAsPrefabAsset(gunner.gameObject, ProjectPaths.GunnerPrefab).GetComponent<Gunner>();
            }
            finally
            {
                Object.DestroyImmediate(gunner.gameObject);
            }
        }

        /// <summary>As slow as the Spitter's, but they fly further: they have to reach the player's part of the screen.</summary>
        private static EnemyShotProfile LoadOrCreateShotProfile()
        {
            var profile = DirectorSetup.LoadOrCreate<EnemyShotProfile>(ShotProfilePath, out bool created);
            if (!created) return profile;
            var so = new SerializedObject(profile);
            so.FindProperty("_range").floatValue = 18f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return profile;
        }

        /// <summary>One or two, drifting towards the player with a slow bob.</summary>
        private static FormationDefinition LoadOrCreateFormation()
        {
            var formation = DirectorSetup.LoadOrCreate<FormationDefinition>(FormationPath, out bool created);
            if (!created) return formation;
            var so = new SerializedObject(formation);
            so.FindProperty("_shape").enumValueIndex = (int)FormationShape.WaveQueue;
            so.FindProperty("_count").intValue = 1;
            so.FindProperty("_horizontalSpacing").floatValue = 8f;
            so.FindProperty("_speed").floatValue = 1.5f;
            so.FindProperty("_detectionRange").floatValue = 0f;
            so.FindProperty("_waveAmplitude").floatValue = 1f;
            so.FindProperty("_waveFrequency").floatValue = 0.15f;
            so.FindProperty("_wavePhaseDegrees").floatValue = 120f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return formation;
        }
    }
}
