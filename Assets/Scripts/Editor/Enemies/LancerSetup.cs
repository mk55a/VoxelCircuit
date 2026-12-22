using CylinderShooter.Effects;
using CylinderShooter.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// One-click setup for the Lancer: its materials, tuning assets, prefab and Enemy asset, and its place in the spawn
    /// test level. It only adds what is missing, so running it again never overwrites tuning. To rebuild the prefab,
    /// delete it first. The model files come from Tools/VoxelModels/lancer.py.
    /// </summary>
    public static class LancerSetup
    {
        private const string BeamMaterialPath = ProjectPaths.MaterialsFolder + "/VFX/Lancer_Beam.mat";
        private const string TuningPath = ProjectPaths.TuningFolder + "/Enemies/LancerTuning.asset";
        private const string LampProfilePath = ProjectPaths.TuningFolder + "/Enemies/Lancer_Lamps.asset";

        [MenuItem("Cylinder Shooter/Enemies/Build Lancer And Add To Spawn Test Level")]
        public static void Run()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Set up the Lancer outside Play mode.");
                return;
            }
            var prefab = BuildPrefab();
            if (prefab == null) return;
            var enemy = EnemySetupTools.LoadOrCreateEnemy(ProjectPaths.LancerEnemy, prefab, 2, 2, 150, 45f,
                EnemySetupTools.LoadOrCreateStanding());
            if (!EnemySetupTools.ConnectBorder() || !EnemySetupTools.AddToSpawnTestLevel(enemy, 6f, 1f, 1, 1.5f, 2)) return;
            AssetDatabase.SaveAssets();
            Selection.activeObject = enemy;
            Debug.Log("The Lancer is ready and in the spawn test level (ST_Mines and ST_Peak). Tune it on " +
                      $"{TuningPath}; the beam's colours are on {BeamMaterialPath}.", enemy);
        }

        private static Lancer BuildPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Lancer>(ProjectPaths.LancerPrefab);
            if (existing != null) return existing;
            var material = EnemySetupTools.LoadOrCreateMaterial(BeamMaterialPath, "VoxelCircuit/Beam");
            if (material == null) return null;
            var tuning = DirectorSetup.LoadOrCreate<LancerTuning>(TuningPath, out _);
            var lamps = EnemySetupTools.LoadOrCreateLamps(LampProfilePath, new Color(3f, 1.6f, 1.6f));
            var lancer = EnemySetupTools.Create<Lancer>("Lancer", tuning, lamps);
            if (lancer == null) return null;
            try
            {
                AddBeam(lancer, material);
                return PrefabUtility.SaveAsPrefabAsset(lancer.gameObject, ProjectPaths.LancerPrefab).GetComponent<Lancer>();
            }
            finally
            {
                Object.DestroyImmediate(lancer.gameObject);
            }
        }

        private static void AddBeam(Lancer lancer, Material material)
        {
            // On the Default layer, so the gameplay outline isn't drawn around light.
            var beam = new GameObject("Beam");
            beam.transform.SetParent(lancer.transform, false);
            // The shader turns the quad to the camera; this makes its culling box as wide as what is drawn.
            beam.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            beam.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var renderer = beam.AddComponent<MeshRenderer>();
            EnemyAssetTools.ConfigureUnlitRenderer(renderer, material);
            renderer.enabled = false;                                   // BeamEffect shows it when there is a beam
            DirectorSetup.SetReference(beam.AddComponent<BeamEffect>(), "_beamSource", lancer);
        }
    }
}
