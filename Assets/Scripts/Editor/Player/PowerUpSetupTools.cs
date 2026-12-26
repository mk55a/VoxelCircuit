using System;
using CylinderShooter.Combat;
using CylinderShooter.Effects;
using CylinderShooter.PowerUps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// What setting up any power-up needs: the drone's models and materials, a drone prefab with a load, its tuning, and
    /// the drone in the open scene, connected to GameInstaller. Only adds what is missing, and never touches the ship.
    /// </summary>
    internal static class PowerUpSetupTools
    {
        private const string ArtFolder = "Assets/Art/PowerUps/";
        private const string ShipMaterialPath = ProjectPaths.MaterialsFolder + "/Player/Kestrel_Toon.mat";
        internal const string MaterialPath = ProjectPaths.MaterialsFolder + "/Player/PowerUp_Toon.mat";
        internal const string PulsePath = ProjectPaths.TuningFolder + "/Effects/Pulse_PowerUp.asset";

        /// <summary>The open scene's GameInstaller. Null, with the reason in the Console, when nothing can be set up.</summary>
        internal static GameInstaller FindInstaller()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Set up power-ups outside Play mode.");
                return null;
            }
            var installer = Object.FindFirstObjectByType<GameInstaller>();
            if (installer == null)
                Debug.LogError("The open scene has no GameInstaller. Open a level scene (e.g. GameDirector) first.");
            return installer;
        }

        /// <summary>
        /// The ship's own toon material (same rim, outline and bands) with the palette of <paramref name="model"/>.
        /// <paramref name="setUp"/> runs only on a new material.
        /// </summary>
        internal static Material LoadOrCreateMaterial(string path, string model, Action<Material> setUp = null)
        {
            string palette = $"{ArtFolder}{model}/{model}_Palette.png";
            string emission = $"{ArtFolder}{model}/{model}_Emission.png";
            EnemyAssetTools.ConfigurePixelTexture(palette);
            EnemyAssetTools.ConfigurePixelTexture(emission);
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var ship = AssetDatabase.LoadAssetAtPath<Material>(ShipMaterialPath);
            if (ship == null)
            {
                Debug.LogError($"{path} is copied from {ShipMaterialPath}, which is missing.");
                return null;
            }
            var material = new Material(ship);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(palette));
            material.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(emission));
            material.SetColor("_EmissionColor", new Color(1.1f, 1.1f, 1.1f));
            setUp?.Invoke(material);
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(path));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal static GameObject LoadModel(string name, Material material)
        {
            string path = $"{ArtFolder}{name}/{name}.obj";
            EnemyAssetTools.ConfigureModel(path, name, material);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) Debug.LogError($"{path} is missing. Run Tools/VoxelModels/supply_drone.py.");
            return model;
        }

        /// <summary>Puts a model into a prefab that is being built, on the layer that gets the outline.</summary>
        internal static GameObject Add(GameObject model, Transform parent, string name, Vector3 position,
            Material material = null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            instance.name = name;
            instance.transform.localPosition = position;
            foreach (var t in instance.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = EnemyAssetTools.GameplayLayer;
            if (material != null)
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;
            return instance;
        }

        internal static PulseProfile LoadOrCreatePulse(string path, Color? color = null)
        {
            var pulse = DirectorSetup.LoadOrCreate<PulseProfile>(path, out bool created);
            if (!created) return pulse;
            var so = new SerializedObject(pulse);
            so.FindProperty("_ringSize").floatValue = 2.4f;
            so.FindProperty("_ringLifetime").floatValue = 0.35f;
            so.FindProperty("_sparkCount").intValue = 24;
            if (color.HasValue) so.FindProperty("_color").colorValue = color.Value;
            so.ApplyModifiedPropertiesWithoutUndo();
            return pulse;
        }

        /// <summary>
        /// A drone's tuning. Runs every time, so a profile that lost its Effect (e.g. by the Inspector's Reset) gets its
        /// references back. Numbers are kept, and so is a pulse that was emptied on purpose.
        /// </summary>
        internal static PowerUpDropProfile LoadOrRepairProfile<TEffect>(string path, string effectPath, PulseProfile pulse,
            Action<SerializedObject> setUp = null) where TEffect : PowerUpEffect
        {
            var profile = DirectorSetup.LoadOrCreate<PowerUpDropProfile>(path, out bool created);
            if (created && setUp != null)
            {
                var so = new SerializedObject(profile);
                setUp(so);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (profile.Effect != null) return profile;
            DirectorSetup.SetReference(profile, "_effect", DirectorSetup.LoadOrCreate<TEffect>(effectPath, out _));
            if (profile.Pulse == null) DirectorSetup.SetReference(profile, "_pulse", pulse);
            return profile;
        }

        /// <summary>The drone as a prefab. <paramref name="fillLoad"/> adds what it carries, between its arms.</summary>
        internal static PowerUpDrop LoadOrCreateDrone(string path, Material material, PowerUpDropProfile profile,
            Action<Transform> fillLoad)
        {
            var existing = AssetDatabase.LoadAssetAtPath<PowerUpDrop>(path);
            if (existing != null) return existing;
            var shared = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var drone = LoadModel("SupplyDrone", shared);
            var rotor = LoadModel("DroneRotor", shared);
            if (drone == null || rotor == null) return null;
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path)) { layer = EnemyAssetTools.GameplayLayer };
            try
            {
                var visual = new GameObject("Visual") { layer = root.layer };
                visual.transform.SetParent(root.transform, false);
                Add(drone, visual.transform, "Body", Vector3.zero, material);
                var front = Add(rotor, visual.transform, "Front Rotor", new Vector3(0f, 0.9f, 1f), material);
                var back = Add(rotor, visual.transform, "Back Rotor", new Vector3(0f, 0.9f, -1f), material);
                var load = new GameObject("Load") { layer = root.layer };
                load.transform.SetParent(visual.transform, false);
                fillLoad(load.transform);

                var drop = root.AddComponent<PowerUpDrop>();
                var so = new SerializedObject(drop);
                so.FindProperty("_profile").objectReferenceValue = profile;
                so.FindProperty("_visual").objectReferenceValue = visual;
                so.FindProperty("_load").objectReferenceValue = load;
                var rotors = so.FindProperty("_rotors");
                rotors.arraySize = 2;
                rotors.GetArrayElementAtIndex(0).objectReferenceValue = front.transform;
                rotors.GetArrayElementAtIndex(1).objectReferenceValue = back.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
                visual.SetActive(false);
                return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<PowerUpDrop>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The prefab's instance in the open scene, added when there is none.</summary>
        internal static T FindOrAddToScene<T>(T prefab, string name) where T : Component
        {
            var found = Array.Find(Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                c => PrefabUtility.GetCorrespondingObjectFromSource(c) == prefab);
            if (found != null) return found;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
            Undo.RegisterCreatedObjectUndo(instance, $"Add {name}");
            instance.name = name;
            return instance.GetComponent<T>();
        }

        internal static void AddDroneToScene(GameInstaller installer, PowerUpDrop prefab, string name)
        {
            var drop = FindOrAddToScene(prefab, name);
            var so = new SerializedObject(installer);
            var list = so.FindProperty("_powerUps");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == drop) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = drop;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(installer.gameObject.scene);
        }
    }
}
