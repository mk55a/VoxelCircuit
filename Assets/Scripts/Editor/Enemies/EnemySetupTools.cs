using CylinderShooter.Arena;
using CylinderShooter.Effects;
using CylinderShooter.Enemies;
using CylinderShooter.Formations;
using CylinderShooter.Levels;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// The setup steps shared by enemies built on PooledEnemy (Lancer, Spitter, Gunner): the parts of the prefab they
    /// have in common, their Enemy asset, and adding them to the spawn test level. Only adds what is missing.
    /// </summary>
    internal static class EnemySetupTools
    {
        private const string HitFlashPath = ProjectPaths.TuningFolder + "/Effects/HitFlash_Enemy.asset";
        private const string DebrisProfilePath = ProjectPaths.TuningFolder + "/Effects/Debris_Chaser.asset";
        private const string PulsePath = ProjectPaths.TuningFolder + "/Effects/Pulse_Vaporize.asset";
        private const string FormationPath = ProjectPaths.FormationsFolder + "/Standing.asset";

        /// <summary>
        /// A new, unsaved enemy with its model, debris, pulse, blinking lamps and hit flash. The caller adds what is
        /// special, saves it as a prefab and destroys it. Null (with an error) when something is missing.
        /// </summary>
        internal static T Create<T>(string name, ScriptableObject tuning, FuseLampProfile lamps)
            where T : PooledEnemy, Core.IFuseSource
        {
            string folder = $"Assets/Art/Enemies/{name}/{name}";
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(folder + ".obj");
            var voxels = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "_Voxels.json");
            var debris = AssetDatabase.LoadAssetAtPath<DebrisProfile>(DebrisProfilePath);
            var pulse = AssetDatabase.LoadAssetAtPath<PulseProfile>(PulsePath);
            if (modelAsset == null || voxels == null || debris == null || pulse == null)
            {
                Debug.LogError($"The {name} needs {folder}.obj and {folder}_Voxels.json (made by Tools/VoxelModels), " +
                               $"{DebrisProfilePath} and {PulsePath}.");
                return null;
            }
            EnemyAssetTools.ConfigurePixelTexture(folder + "_Palette.png");
            EnemyAssetTools.ConfigurePixelTexture(folder + "_Emission.png");
            var material = EnemyAssetTools.LoadOrCreateToonMaterial(
                $"{ProjectPaths.MaterialsFolder}/Enemies/{name}_Toon.mat", folder + "_Palette.png", folder + "_Emission.png");
            if (material == null) return null;
            EnemyAssetTools.ConfigureModel(folder + ".obj", name, material);
            var flash = DirectorSetup.LoadOrCreate<HitFlashProfile>(HitFlashPath, out _);

            int layer = EnemyAssetTools.GameplayLayer;
            var root = new GameObject(name) { layer = layer };
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
            model.name = name;
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            var renderer = model.GetComponentInChildren<MeshRenderer>();

            // The enemy first, so dragging the prefab into an object field picks it (dragging picks the first script).
            var enemy = root.AddComponent<T>();
            DirectorSetup.SetReference(enemy, "_tuning", tuning);

            var shatter = root.AddComponent<ShatterOnDestroyed>();
            DirectorSetup.SetReference(shatter, "_voxelData", voxels);
            DirectorSetup.SetReference(shatter, "_model", model.transform);
            DirectorSetup.SetReference(shatter, "_profile", debris);

            var pop = root.AddComponent<PulseOnDestroyed>();
            DirectorSetup.SetReference(pop, "_profile", pulse);
            DirectorSetup.SetReference(pop, "_model", model.transform);

            var blinker = root.AddComponent<FuseLamps>();
            DirectorSetup.SetReference(blinker, "_fuseSource", enemy);
            DirectorSetup.SetReference(blinker, "_renderer", renderer);
            DirectorSetup.SetReference(blinker, "_profile", lamps);

            var hitFlash = root.AddComponent<HitFlash>();
            DirectorSetup.SetReference(hitFlash, "_renderer", renderer);
            DirectorSetup.SetReference(hitFlash, "_profile", flash);
            return enemy;
        }

        internal static FuseLampProfile LoadOrCreateLamps(string path, Color armed)
        {
            var lamps = DirectorSetup.LoadOrCreate<FuseLampProfile>(path, out bool created);
            if (!created) return lamps;
            var so = new SerializedObject(lamps);
            so.FindProperty("_armedOn").colorValue = armed;
            so.ApplyModifiedPropertiesWithoutUndo();
            return lamps;
        }

        internal static Material LoadOrCreateMaterial(string path, string shaderName)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"Shader '{shaderName}' not found.");
                return null;
            }
            var material = new Material(shader);
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(path));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <param name="distance">Metres round the ring where it arrives. Further than its wake range, so the player
        /// always sees it warn.</param>
        internal static EnemyDefinition LoadOrCreateEnemy(string path, PooledEnemy prefab, int maxAlive, int prewarm,
            int killScore, float distance, FormationDefinition formation, int maxCount = 1)
        {
            var enemy = DirectorSetup.LoadOrCreate<EnemyDefinition>(path, out bool created);
            if (!created) return enemy;
            var data = new SerializedObject(enemy);
            data.FindProperty("_displayName").stringValue = prefab.name;
            data.FindProperty("_prefab").objectReferenceValue = prefab;
            data.FindProperty("_maxAlive").intValue = maxAlive;
            data.FindProperty("_prewarm").intValue = prewarm;
            data.FindProperty("_killScore").intValue = killScore;
            var formations = data.FindProperty("_formations");
            formations.arraySize = 1;
            var option = formations.GetArrayElementAtIndex(0);
            option.FindPropertyRelative("_formation").objectReferenceValue = formation;
            option.FindPropertyRelative("_minCount").intValue = 1;
            option.FindPropertyRelative("_maxCount").intValue = maxCount;
            option.FindPropertyRelative("_weight").floatValue = 1f;
            var entries = data.FindProperty("_entries");
            entries.arraySize = 1;
            var entry = entries.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("_style").enumValueIndex = (int)Core.EntryStyle.AtDistance;
            entry.FindPropertyRelative("_distance").floatValue = distance;
            entry.FindPropertyRelative("_weight").floatValue = 1f;
            data.ApplyModifiedPropertiesWithoutUndo();
            return enemy;
        }

        /// <summary>One enemy that stays where it is put.</summary>
        internal static FormationDefinition LoadOrCreateStanding()
        {
            var formation = DirectorSetup.LoadOrCreate<FormationDefinition>(FormationPath, out bool created);
            if (!created) return formation;
            var so = new SerializedObject(formation);
            so.FindProperty("_shape").enumValueIndex = (int)FormationShape.HorizontalLine;
            so.FindProperty("_count").intValue = 1;
            so.FindProperty("_horizontalSpacing").floatValue = 20f;
            so.FindProperty("_speed").floatValue = 0f;
            so.FindProperty("_detectionRange").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return formation;
        }

        /// <summary>Tells the spawner how high the base ring and the beacons are.</summary>
        internal static bool ConnectBorder()
        {
            var placement = AssetDatabase.LoadAssetAtPath<SpawnPlacementProfile>(DirectorSpawnSetup.PlacementPath);
            var border = AssetDatabase.LoadAssetAtPath<ArenaBorderProfile>(ProjectPaths.ArenaBorderProfile);
            if (placement == null || border == null)
            {
                Debug.LogError($"This enemy is fixed to the arena's border, so it needs {ProjectPaths.ArenaBorderProfile} " +
                               "(run Cylinder Shooter > Arena > Add Arena Border To Open Scene) and " +
                               $"{DirectorSpawnSetup.PlacementPath}.");
                return false;
            }
            if (placement.ArenaBorder == null) DirectorSetup.SetReference(placement, "_arenaBorder", border);
            return true;
        }

        /// <summary>Adds its cost and its rows in ST_Mines and ST_Peak if missing. Nothing else in the level changes.</summary>
        internal static bool AddToSpawnTestLevel(EnemyDefinition enemy, float cost, float minesWeight, int minesMaxAlive,
            float peakWeight, int peakMaxAlive)
        {
            var costs = AssetDatabase.LoadAssetAtPath<EnemyCostTable>(DirectorSpawnSetup.SpawnTestCostsPath);
            var mines = AssetDatabase.LoadAssetAtPath<StageDefinition>(ProjectPaths.SpawnTestFolder + "/ST_Mines.asset");
            var peak = AssetDatabase.LoadAssetAtPath<StageDefinition>(ProjectPaths.SpawnTestFolder + "/ST_Peak.asset");
            if (costs == null || mines == null || peak == null)
            {
                Debug.LogError("The spawn test level is incomplete. Run Cylinder Shooter > Director > Create Or Reset " +
                               "Spawn Test Level first (it resets that level's tuning).");
                return false;
            }
            if (TryAddRow(costs, "_costs", enemy, out var so, out var row))
            {
                row.FindPropertyRelative("_cost").floatValue = cost;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            AddToStage(mines, enemy, minesWeight, minesMaxAlive);
            AddToStage(peak, enemy, peakWeight, peakMaxAlive);
            return true;
        }

        private static void AddToStage(StageDefinition stage, EnemyDefinition enemy, float weight, int maxAlive)
        {
            if (!TryAddRow(stage, "_enemies", enemy, out var so, out var row)) return;
            row.FindPropertyRelative("_enabled").boolValue = true;
            row.FindPropertyRelative("_weight").floatValue = weight;
            row.FindPropertyRelative("_maxAlive").intValue = maxAlive;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Adds a row for this enemy to a list. False when it already has one.</summary>
        private static bool TryAddRow(Object asset, string listName, EnemyDefinition enemy, out SerializedObject so,
            out SerializedProperty row)
        {
            so = new SerializedObject(asset);
            row = null;
            var list = so.FindProperty(listName);
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("_enemy").objectReferenceValue == enemy) return false;
            list.arraySize++;
            row = list.GetArrayElementAtIndex(list.arraySize - 1);
            row.FindPropertyRelative("_enemy").objectReferenceValue = enemy;
            return true;
        }
    }
}
