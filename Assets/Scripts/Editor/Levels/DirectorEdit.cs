using System;
using CylinderShooter.Enemies;
using CylinderShooter.Levels;
using UnityEditor;
using Object = UnityEngine.Object;

namespace CylinderShooter.Editor
{
    /// <summary>Writing director assets from setup menus.</summary>
    internal static class DirectorEdit
    {
        public static void Edit(Object target, Action<SerializedObject> change)
        {
            var so = new SerializedObject(target);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        public static void Write(SerializedProperty element, EnemyFormationOption option)
        {
            element.FindPropertyRelative("_formation").objectReferenceValue = option.Formation;
            element.FindPropertyRelative("_minCount").intValue = option.MinCount;
            element.FindPropertyRelative("_maxCount").intValue = option.MaxCount;
            element.FindPropertyRelative("_weight").floatValue = option.Weight;
        }

        public static void Write(SerializedProperty list, StageEnemyEntry[] enemies)
        {
            list.arraySize = enemies.Length;
            for (int i = 0; i < enemies.Length; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_enemy").objectReferenceValue = enemies[i].Definition;
                element.FindPropertyRelative("_enabled").boolValue = enemies[i].Enabled;
                element.FindPropertyRelative("_weight").floatValue = enemies[i].Weight;
                element.FindPropertyRelative("_maxAlive").intValue = enemies[i].MaxAlive;
            }
        }
    }
}
