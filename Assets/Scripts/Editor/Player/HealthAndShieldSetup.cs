using CylinderShooter.Combat;
using CylinderShooter.PowerUps;
using CylinderShooter.Ship;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Sets up the health power-up (a shiny green drone, one extra ship) and the shield power-up (its drone, and the shield
    /// that follows the ship) in the open scene. Only adds what is missing, and never touches the ship.
    /// </summary>
    public static class HealthAndShieldSetup
    {
        private const string HealthMaterialPath = ProjectPaths.MaterialsFolder + "/Player/PowerUp_Health_Toon.mat";
        private const string ShieldMaterialPath = ProjectPaths.MaterialsFolder + "/VFX/Player_Shield.mat";
        private const string HealthPulsePath = ProjectPaths.TuningFolder + "/Effects/Pulse_Health.asset";
        private const string HealthEffectPath = ProjectPaths.PlayerTuningFolder + "/PowerUp_Health.asset";
        private const string ShieldEffectPath = ProjectPaths.PlayerTuningFolder + "/PowerUp_Shield.asset";
        private const string HealthDropPath = ProjectPaths.PlayerTuningFolder + "/PowerUpDrop_Health.asset";
        private const string ShieldDropPath = ProjectPaths.PlayerTuningFolder + "/PowerUpDrop_Shield.asset";
        private const string ShieldProfilePath = ProjectPaths.PlayerTuningFolder + "/Player_Shield.asset";
        private const string HealthDronePath = ProjectPaths.PrefabsFolder + "/Player/HealthDrone.prefab";
        private const string ShieldDronePath = ProjectPaths.PrefabsFolder + "/Player/ShieldDrone.prefab";
        private const string ShieldPrefabPath = ProjectPaths.PrefabsFolder + "/Player/PlayerShield.prefab";
        private static readonly Vector3 BelowTheArms = new Vector3(0f, -1.25f, 0f);

        [MenuItem("Cylinder Shooter/Player/Add Health And Shield Power-Ups To Open Scene")]
        public static void Run()
        {
            var installer = PowerUpSetupTools.FindInstaller();
            if (installer == null) return;
            // The drone's models use this one unless a prefab says otherwise, so it must exist first.
            var blue = PowerUpSetupTools.LoadOrCreateMaterial(PowerUpSetupTools.MaterialPath, "SupplyDrone");
            var green = PowerUpSetupTools.LoadOrCreateMaterial(HealthMaterialPath, "HealthCross", MakeShinyGreen);
            var bubble = LoadOrCreateShieldMaterial();
            if (blue == null || green == null || bubble == null) return;
            var cross = PowerUpSetupTools.LoadModel("HealthCross", green);
            var ring = PowerUpSetupTools.LoadModel("ShieldRing", blue);
            if (cross == null || ring == null) return;

            // Each kind of drone hovers at its own height, so two that are here at the same time never overlap.
            var health = PowerUpSetupTools.LoadOrRepairProfile<ExtraShipPowerUp>(HealthDropPath, HealthEffectPath,
                PowerUpSetupTools.LoadOrCreatePulse(HealthPulsePath, new Color(0.45f, 1f, 0.62f)),
                so => SetVisits(so, 80, 120, 4f));
            var shield = PowerUpSetupTools.LoadOrRepairProfile<ShieldPowerUp>(ShieldDropPath, ShieldEffectPath,
                PowerUpSetupTools.LoadOrCreatePulse(PowerUpSetupTools.PulsePath), so => SetVisits(so, 60, 80, -2f));

            var healthDrone = PowerUpSetupTools.LoadOrCreateDrone(HealthDronePath, green, health,
                load => PowerUpSetupTools.Add(cross, load, "Cross", BelowTheArms));
            var shieldDrone = PowerUpSetupTools.LoadOrCreateDrone(ShieldDronePath, blue, shield,
                load => PowerUpSetupTools.Add(ring, load, "Ring", BelowTheArms));
            if (healthDrone == null || shieldDrone == null) return;

            PowerUpSetupTools.AddDroneToScene(installer, healthDrone, "Health Drone");
            PowerUpSetupTools.AddDroneToScene(installer, shieldDrone, "Shield Drone");
            AddShieldToScene(installer, LoadOrCreateShieldPrefab(bubble));
            AssetDatabase.SaveAssets();
            Debug.Log("The health and shield power-ups are ready. Save the scene to keep them. When they come: " +
                      $"{HealthDropPath} and {ShieldDropPath}. How long the shield lasts: {ShieldEffectPath}. " +
                      $"Its size and blinking: {ShieldProfilePath}.", installer);
        }

        private static void SetVisits(SerializedObject profile, int first, int between, float height)
        {
            profile.FindProperty("_killsNeeded").intValue = first;
            profile.FindProperty("_killsBetween").intValue = between;
            profile.FindProperty("_hoverHeight").floatValue = height;
        }

        private static void MakeShinyGreen(Material material)
        {
            material.SetColor("_RimColor", new Color(0.8f, 1f, 0.86f));
            material.SetColor("_OutlineColor", new Color(0.02f, 0.42f, 0.2f));
            material.SetFloat("_Sheen", 1f);
            material.EnableKeyword("_GAMEPLAY_SHEEN");
        }

        private static Material LoadOrCreateShieldMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(ShieldMaterialPath);
            if (existing != null) return existing;
            var shader = Shader.Find("VoxelCircuit/Shield");
            if (shader == null)
            {
                Debug.LogError("Shader 'VoxelCircuit/Shield' not found (Art/Shaders/Shield.shader).");
                return null;
            }
            var material = new Material(shader);
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(ShieldMaterialPath));
            AssetDatabase.CreateAsset(material, ShieldMaterialPath);
            return material;
        }

        private static PlayerShield LoadOrCreateShieldPrefab(Material material)
        {
            var existing = AssetDatabase.LoadAssetAtPath<PlayerShield>(ShieldPrefabPath);
            if (existing != null) return existing;
            var root = new GameObject("PlayerShield");
            var bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            try
            {
                Object.DestroyImmediate(bubble.GetComponent<Collider>());
                bubble.name = "Bubble";
                bubble.transform.SetParent(root.transform, false);
                var renderer = bubble.GetComponent<MeshRenderer>();
                EnemyAssetTools.ConfigureUnlitRenderer(renderer, material);
                var shield = root.AddComponent<PlayerShield>();
                DirectorSetup.SetReference(shield, "_profile", DirectorSetup.LoadOrCreate<ShieldProfile>(ShieldProfilePath, out _));
                DirectorSetup.SetReference(shield, "_bubble", renderer);
                bubble.SetActive(false);
                return PrefabUtility.SaveAsPrefabAsset(root, ShieldPrefabPath).GetComponent<PlayerShield>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void AddShieldToScene(GameInstaller installer, PlayerShield prefab)
        {
            var so = new SerializedObject(installer);
            var field = so.FindProperty("_shield");
            if (field.objectReferenceValue != null) return;
            field.objectReferenceValue = PowerUpSetupTools.FindOrAddToScene(prefab, "Player Shield");
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(installer.gameObject.scene);
        }
    }
}
