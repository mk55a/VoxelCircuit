using System;
using CylinderShooter.Core;
using CylinderShooter.Enemies;
using CylinderShooter.Formations;
using CylinderShooter.Levels;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Creates the eight situations, the rules they share, the staircase formations and a level to try them in. The
    /// spawn test level and its stages are never touched, so the old and the new way can be compared.
    /// </summary>
    public static class SituationSetup
    {
        private const string Folder = ProjectPaths.SituationFolder;
        public const string LevelPath = Folder + "/Level_Situations.asset";
        public const string RulesPath = Folder + "/SituationRules.asset";

        /// <summary>Enemies of one kind a bullet hell or a wall may need at once. Stages with their own limit keep it.</summary>
        private const int MostShooters = 8;
        private const int MostLancers = 4;

        /// <summary>How far a row flies in 0.2 seconds at the formations' speed of 7 m/s.</summary>
        private const float StairStep = 1.4f;

        /// <summary>Metres between shooters that come as a pack, so the last one is still near the screen.</summary>
        private const float ShooterSpacing = 4f;

        [MenuItem("Cylinder Shooter/Director/Create Or Reset Situation Test Level")]
        public static void CreateSituationTestLevel()
        {
            var chaser = Load<EnemyDefinition>(ProjectPaths.SpawnTestFolder + "/Enemy_Chaser.asset");
            var bomber = Load<EnemyDefinition>(ProjectPaths.SpawnTestFolder + "/Enemy_Bomber.asset");
            var gunner = Load<EnemyDefinition>(ProjectPaths.GunnerEnemy);
            var spitter = Load<EnemyDefinition>(ProjectPaths.SpitterEnemy);
            var lancer = Load<EnemyDefinition>(ProjectPaths.LancerEnemy);
            var costs = Load<EnemyCostTable>(DirectorSpawnSetup.SpawnTestCostsPath);
            var grid = Load<FormationDefinition>(ProjectPaths.FormationsFolder + "/Grid.asset");
            var column = Load<FormationDefinition>(ProjectPaths.FormationsFolder + "/VerticalLine.asset");
            var drift = Load<FormationDefinition>(ProjectPaths.FormationsFolder + "/GunnerDrift.asset");
            var standing = Load<FormationDefinition>(ProjectPaths.FormationsFolder + "/Standing.asset");
            if (chaser == null || bomber == null || gunner == null || spitter == null || lancer == null || costs == null ||
                grid == null || column == null || drift == null || standing == null)
            {
                Debug.LogError("The situation test level needs the five enemies and Costs_SpawnTest in " +
                               $"{ProjectPaths.SpawnTestFolder}, and Grid, VerticalLine, GunnerDrift and Standing in {ProjectPaths.FormationsFolder}.");
                return;
            }

            SetJobs(chaser, EnemyJobs.Chase, 0);
            SetJobs(bomber, EnemyJobs.Block, 0);
            SetJobs(lancer, EnemyJobs.Block, MostLancers);
            SetJobs(spitter, EnemyJobs.Shoot, MostShooters);
            SetJobs(gunner, EnemyJobs.Shoot, MostShooters);

            var stairsUp = Variant("StairsUp", grid, so => so.FindProperty("_rowShift").floatValue = StairStep);
            var stairsDown = Variant("StairsDown", grid, so => so.FindProperty("_rowShift").floatValue = -StairStep);
            var gunnerPack = Variant("GunnerPack", drift, so =>
            {
                // Above each other, so a slow pack enters the screen, and opens fire, all at once.
                so.FindProperty("_shape").enumValueIndex = (int)FormationShape.VerticalLine;
                so.FindProperty("_verticalSpacing").floatValue = ShooterSpacing;
            });
            var standingPack = Variant("StandingPack", standing,
                so => so.FindProperty("_horizontalSpacing").floatValue = ShooterSpacing);
            var rules = DirectorSetup.LoadOrCreate<SituationRulesProfile>(RulesPath, out _);

            var left = Situation("Pressure_Left", "Pressure left", SituationSides.Left, EnemyJobs.Any, 6f, 30f);
            var right = Situation("Pressure_Right", "Pressure right", SituationSides.Right, EnemyJobs.Any, 6f, 30f);
            var both = Situation("Pressure_Both", "Pressure both sides", SituationSides.Both, EnemyJobs.Any, 10f, 40f);
            var leanLeft = Situation("Pressure_LeanLeft", "Pressure both, more left", SituationSides.LeanLeft, EnemyJobs.Any, 14f, 40f);
            var leanRight = Situation("Pressure_LeanRight", "Pressure both, more right", SituationSides.LeanRight, EnemyJobs.Any, 14f, 40f);
            var chasers = Situation("Chasers", "Chasers", SituationSides.Any, EnemyJobs.Chase, 6f, 30f);
            var block = Situation("BlockSpace", "Block space", SituationSides.Any, EnemyJobs.Block, 10f, 50f,
                (bomber, new EnemyFormationOption(grid, 5, 25)),
                (bomber, new EnemyFormationOption(stairsUp, 10, 25)),
                (bomber, new EnemyFormationOption(stairsDown, 10, 25)),
                (bomber, new EnemyFormationOption(column, 4, 6)));
            var bullets = Situation("BulletHell", "Bullet hell", SituationSides.Any, EnemyJobs.Shoot, 10f, 40f,
                (gunner, new EnemyFormationOption(gunnerPack, 2, 3)),
                (spitter, new EnemyFormationOption(standingPack, 2, 4)));

            var warmUp = Stage("SIT_WarmUp", StageEndMode.TimeUp, 25f, 25f, 8f, 3f, 0.8f, 1f, 20f, 40,
                new[] { Row(chaser, 3f, 0), Row(bomber, 1f, 0) }, left, right, chasers);
            var build = Stage("SIT_Build", StageEndMode.TimeUp, 40f, 40f, 12f, 6f, 0.7f, 1.2f, 40f, 80,
                new[] { Row(chaser, 3f, 0), Row(bomber, 2f, 0), Row(lancer, 1f, 2), Row(spitter, 1f, 3), Row(gunner, 1f, 2) },
                left, right, both, leanLeft, leanRight, block);
            var peak = Stage("SIT_Peak", StageEndMode.TimeUp, 45f, 45f, 20f, 8f, 0.8f, 1.5f, 60f, 120,
                new[] { Row(chaser, 3f, 0), Row(bomber, 2f, 0), Row(lancer, 1f, 0), Row(spitter, 1f, 0), Row(gunner, 1.5f, 0) },
                left, right, both, leanLeft, leanRight, chasers, block, bullets);
            var rest = Stage("SIT_Rest", StageEndMode.TimeUp, 12f, 12f, 0f, 0.8f, 1f, 1f, 8f, 10,
                new[] { Row(chaser, 1f, 0) });
            DirectorEdit.Edit(rest, so => so.FindProperty("_streakCounts").boolValue = false);

            // The rest of the level: intense, release, in runs of two, two and three. Every intense stage has its own
            // character (what it asks of the player), and each run ends harder than the one before.
            var everyone = new[] { Row(chaser, 3f, 0), Row(bomber, 2f, 0), Row(lancer, 1f, 0), Row(spitter, 1f, 0), Row(gunner, 1.5f, 0) };
            StageDefinition Intense(string name, float rate, float from, float to,
                params (SituationDefinition situation, float weight)[] situations)
            {
                var stage = Stage(name, StageEndMode.TimeUp, 35f, 35f, 20f, rate, from, to, 60f, 120, everyone,
                    System.Array.ConvertAll(situations, s => s.situation));
                DirectorEdit.Edit(stage, so =>
                {
                    var list = so.FindProperty("_situations");
                    for (int i = 0; i < situations.Length; i++)
                        list.GetArrayElementAtIndex(i).FindPropertyRelative("_weight").floatValue = situations[i].weight;
                });
                return stage;
            }
            var sides = Intense("SIT_Sides", 7f, 0.8f, 1.2f, (left, 1f), (right, 1f), (leanLeft, 1f), (leanRight, 1f), (both, 1f));
            var walls = Intense("SIT_Walls", 7f, 1f, 1.4f, (block, 3f), (left, 1f), (right, 1f), (chasers, 1f));
            var shots = Intense("SIT_Bullets", 7.5f, 0.9f, 1.3f, (bullets, 3f), (left, 1f), (right, 1f), (block, 1f));
            var hunt = Intense("SIT_Hunt", 8f, 1f, 1.4f, (chasers, 3f), (leanLeft, 1f), (leanRight, 1f), (both, 1f));
            var crossfire = Intense("SIT_Crossfire", 7f, 0.9f, 1.2f, (both, 2f), (leanLeft, 1f), (leanRight, 1f), (bullets, 2f));
            var crush = Intense("SIT_Crush", 7.5f, 1f, 1.3f, (block, 2f), (chasers, 2f), (both, 1f));
            var finale = Intense("SIT_Finale", 8f, 1f, 1.5f, (left, 1f), (right, 1f), (both, 1f), (leanLeft, 1f), (leanRight, 1f),
                (chasers, 1f), (block, 1f), (bullets, 1f));

            // Longer than the first rest: what is left of two or three intense stages has to be cleared before it is quiet.
            var breather = Stage("SIT_Release", StageEndMode.TimeUp, 18f, 18f, 0f, 0.5f, 1f, 1f, 8f, 10, new[] { Row(chaser, 1f, 0) });
            DirectorEdit.Edit(breather, so => so.FindProperty("_streakCounts").boolValue = false);

            var opening = Wave("Wave_Situations", "Opening", warmUp, build, peak, rest);
            var release = Wave("Wave_Release", "Release", breather);
            var level = DirectorSetup.LoadOrCreate<LevelDefinition>(LevelPath, out _);
            DirectorSetup.SetList(level, "_waves", opening,
                Wave("Wave_Intense_1", "Intense x2", sides, walls), release,
                Wave("Wave_Intense_2", "Intense x2, harder", shots, hunt), release,
                Wave("Wave_Intense_3", "Intense x3", crossfire, crush, finale), release);
            DirectorSetup.SetReference(level, "_costs", costs);
            DirectorSetup.SetReference(level, "_situationRules", rules);
            AssetDatabase.SaveAssets();
            Debug.Log($"{LevelPath} is ready. Put it in the Level Manager's 'Level' field to play it.", level);
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        /// <param name="most">Raises the enemy's own limit (and how many are made before play) to this; never lowers it.</param>
        private static void SetJobs(EnemyDefinition enemy, EnemyJobs jobs, int most) => DirectorEdit.Edit(enemy, so =>
        {
            so.FindProperty("_jobs").intValue = (int)jobs;
            Raise(so.FindProperty("_maxAlive"), most, zeroIsNoLimit: true);
            Raise(so.FindProperty("_prewarm"), most, zeroIsNoLimit: false);
        });

        private static void Raise(SerializedProperty value, int least, bool zeroIsNoLimit)
        {
            if (value.intValue >= least || (zeroIsNoLimit && value.intValue == 0)) return;
            value.intValue = least;
        }

        /// <summary>A copy of a formation with something changed.</summary>
        private static FormationDefinition Variant(string name, FormationDefinition source,
            Action<SerializedObject> change)
        {
            var copy = DirectorSetup.LoadOrCreate<FormationDefinition>($"{ProjectPaths.FormationsFolder}/{name}.asset", out _);
            EditorUtility.CopySerialized(source, copy);
            copy.name = name;
            DirectorEdit.Edit(copy, change);
            return copy;
        }

        private static SituationDefinition Situation(string name, string displayName, SituationSides sides, EnemyJobs jobs,
            float smallest, float full, params (EnemyDefinition enemy, EnemyFormationOption shape)[] shapes)
        {
            var situation = DirectorSetup.LoadOrCreate<SituationDefinition>($"{Folder}/{name}.asset", out _);
            DirectorEdit.Edit(situation, so =>
            {
                so.FindProperty("_displayName").stringValue = displayName;
                so.FindProperty("_sides").intValue = (int)sides;
                so.FindProperty("_jobs").intValue = (int)jobs;
                so.FindProperty("_smallestCredits").floatValue = smallest;
                so.FindProperty("_fullCredits").floatValue = full;
                var list = so.FindProperty("_shapes");
                list.arraySize = shapes.Length;
                for (int i = 0; i < shapes.Length; i++)
                {
                    var element = list.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("_enemy").objectReferenceValue = shapes[i].enemy;
                    DirectorEdit.Write(element.FindPropertyRelative("_formation"), shapes[i].shape);
                }
            });
            return situation;
        }

        private static StandardWaveDefinition Wave(string name, string displayName, params StageDefinition[] stages)
        {
            var wave = DirectorSetup.LoadOrCreate<StandardWaveDefinition>($"{Folder}/{name}.asset", out _);
            DirectorSetup.SetList(wave, "_stages", stages);
            DirectorEdit.Edit(wave, so => so.FindProperty("_displayName").stringValue = displayName);
            return wave;
        }

        private static StageEnemyEntry Row(EnemyDefinition enemy, float weight, int maxAlive) =>
            new StageEnemyEntry(enemy, weight, maxAlive);

        private static StageDefinition Stage(string name, StageEndMode endMode, float duration, float maxDuration, float start,
            float rate, float pressureAtStart, float pressureAtEnd, float cap, int maxAlive, StageEnemyEntry[] enemies,
            params SituationDefinition[] situations)
        {
            var stage = DirectorSetup.LoadOrCreate<StageDefinition>($"{Folder}/{name}.asset", out _);
            DirectorEdit.Edit(stage, so =>
            {
                so.FindProperty("_endMode").enumValueIndex = (int)endMode;
                so.FindProperty("_duration").floatValue = duration;
                so.FindProperty("_maxDuration").floatValue = maxDuration;
                so.FindProperty("_startingCredits").floatValue = start;
                so.FindProperty("_creditsPerSecond").floatValue = rate;
                so.FindProperty("_pressureAtStart").floatValue = pressureAtStart;
                so.FindProperty("_pressureAtEnd").floatValue = pressureAtEnd;
                so.FindProperty("_creditCap").floatValue = cap;
                so.FindProperty("_maxAlive").intValue = maxAlive;
                so.FindProperty("_streakCounts").boolValue = true;
                DirectorEdit.Write(so.FindProperty("_enemies"), enemies);
                var list = so.FindProperty("_situations");
                list.arraySize = situations.Length;
                for (int i = 0; i < situations.Length; i++)
                {
                    var element = list.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("_situation").objectReferenceValue = situations[i];
                    element.FindPropertyRelative("_weight").floatValue = 1f;
                }
            });
            return stage;
        }
    }
}
