using CylinderShooter.Core;
using CylinderShooter.Levels;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>Creates the three difficulty modes with starting numbers. A mode that exists is left alone.</summary>
    public static class DifficultySetup
    {
        public const string EasyPath = ProjectPaths.DifficultyFolder + "/Easy.asset";
        public const string ExperiencedPath = ProjectPaths.DifficultyFolder + "/Experienced.asset";
        public const string HardPath = ProjectPaths.DifficultyFolder + "/Hard.asset";

        [MenuItem("Cylinder Shooter/Director/Create Difficulty Modes")]
        public static void CreateModes()
        {
            Mode(EasyPath, 0.7f, 0.7f, 1.3f, 0.6f, PincerRule.Never, 4);
            Mode(ExperiencedPath, 1f, 1f, 1f, 1f, PincerRule.AsDesigned, 3);
            Mode(HardPath, 1.3f, 1.25f, 0.8f, 1.3f, PincerRule.Always, 2);
            AssetDatabase.SaveAssets();
            Debug.Log($"The difficulty modes are in {ProjectPaths.DifficultyFolder}. Drag one into the Level Manager's " +
                      "'Difficulty' field to play it.");
        }

        private static void Mode(string path, float income, float maxAlive, float cooldown, float laneFocus,
            PincerRule pincers, int ships)
        {
            var mode = DirectorSetup.LoadOrCreate<DifficultyProfile>(path, out bool created);
            if (!created) return;
            var so = new SerializedObject(mode);
            so.FindProperty("_income").floatValue = income;
            so.FindProperty("_maxAlive").floatValue = maxAlive;
            so.FindProperty("_cooldown").floatValue = cooldown;
            so.FindProperty("_laneFocus").floatValue = laneFocus;
            so.FindProperty("_pincers").enumValueIndex = (int)pincers;
            so.FindProperty("_ships").intValue = ships;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mode);
        }
    }
}
