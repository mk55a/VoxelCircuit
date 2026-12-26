using CylinderShooter.PowerUps;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>Sets up the twin-shot power-up: its drone, tuning, and place in the open scene. Only adds what is missing.</summary>
    public static class TwinShotSetup
    {
        private const string EffectPath = ProjectPaths.PlayerTuningFolder + "/PowerUp_TwinShot.asset";
        internal const string DronePrefabPath = ProjectPaths.PrefabsFolder + "/Player/SupplyDrone.prefab";
        internal const string ProfilePath = ProjectPaths.PlayerTuningFolder + "/PowerUpDrop_TwinShot.asset";

        [MenuItem("Cylinder Shooter/Player/Add Twin Shot Power-Up To Open Scene")]
        public static void Run()
        {
            var installer = PowerUpSetupTools.FindInstaller();
            if (installer == null) return;
            var material = PowerUpSetupTools.LoadOrCreateMaterial(PowerUpSetupTools.MaterialPath, "SupplyDrone");
            if (material == null) return;
            var pod = PowerUpSetupTools.LoadModel("GunPod", material);
            if (pod == null) return;

            var profile = PowerUpSetupTools.LoadOrRepairProfile<MuzzlePowerUp>(ProfilePath, EffectPath,
                PowerUpSetupTools.LoadOrCreatePulse(PowerUpSetupTools.PulsePath));
            var drone = PowerUpSetupTools.LoadOrCreateDrone(DronePrefabPath, material, profile, load =>
            {
                PowerUpSetupTools.Add(pod, load, "Top Pod", new Vector3(0f, -0.2f, 0f));
                PowerUpSetupTools.Add(pod, load, "Bottom Pod", new Vector3(0f, -0.6f, 0f));
            });
            if (drone == null) return;
            PowerUpSetupTools.AddDroneToScene(installer, drone, "Twin Shot Drone");
            AssetDatabase.SaveAssets();
            Debug.Log("The twin-shot power-up is ready. Save the scene to keep it. When it comes and where: " +
                      $"{ProfilePath}. What it does: {EffectPath}.", installer);
        }
    }
}
