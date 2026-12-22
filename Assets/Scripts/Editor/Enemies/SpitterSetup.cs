using CylinderShooter.Combat;
using CylinderShooter.Enemies;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// One-click setup for the Spitter: its materials, tuning assets, prefabs (the enemy and its shot) and Enemy asset,
    /// its place in the spawn test level, and the open scene's shot pool. It only adds what is missing, so running it
    /// again never overwrites tuning. The model files come from Tools/VoxelModels/spitter.py.
    /// </summary>
    public static class SpitterSetup
    {
        private const string TuningPath = ProjectPaths.TuningFolder + "/Enemies/SpitterTuning.asset";
        private const string ShotProfilePath = ProjectPaths.TuningFolder + "/Enemies/Shot_Spitter.asset";
        private const string LampProfilePath = ProjectPaths.TuningFolder + "/Enemies/Spitter_Lamps.asset";

        [MenuItem("Cylinder Shooter/Enemies/Build Spitter And Add To Open Scene")]
        public static void Run()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Set up the Spitter outside Play mode.");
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
            var enemy = EnemySetupTools.LoadOrCreateEnemy(ProjectPaths.SpitterEnemy, prefab, 4, 4, 100, 35f,
                EnemySetupTools.LoadOrCreateStanding());
            if (!EnemySetupTools.ConnectBorder() || !EnemySetupTools.AddToSpawnTestLevel(enemy, 3f, 1f, 2, 1.5f, 4)) return;
            EnemyShotSetup.AddPool(installer, shot);
            AssetDatabase.SaveAssets();
            Debug.Log("The Spitter is ready, in the spawn test level (ST_Mines and ST_Peak), and the scene has a pool for " +
                      $"its shots. Save the scene to keep it. Tune it on {TuningPath} and {ShotProfilePath}; the shot's " +
                      $"colours are on {EnemyShotSetup.MaterialPath}.", installer);
        }

        private static Spitter BuildPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Spitter>(ProjectPaths.SpitterPrefab);
            if (existing != null) return existing;
            var tuning = DirectorSetup.LoadOrCreate<SpitterTuning>(TuningPath, out bool created);
            if (created)
                DirectorSetup.SetReference(tuning, "_shot",
                    DirectorSetup.LoadOrCreate<EnemyShotProfile>(ShotProfilePath, out _));
            var lamps = EnemySetupTools.LoadOrCreateLamps(LampProfilePath, new Color(1.2f, 3f, 0.9f));
            var spitter = EnemySetupTools.Create<Spitter>("Spitter", tuning, lamps);
            if (spitter == null) return null;
            try
            {
                return PrefabUtility.SaveAsPrefabAsset(spitter.gameObject, ProjectPaths.SpitterPrefab).GetComponent<Spitter>();
            }
            finally
            {
                Object.DestroyImmediate(spitter.gameObject);
            }
        }
    }
}
