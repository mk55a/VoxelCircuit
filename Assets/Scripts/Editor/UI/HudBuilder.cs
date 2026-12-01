using CylinderShooter.Combat;
using CylinderShooter.Hud;
using CylinderShooter.Scoring;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Adds the in-game HUD and the score to the open scene, without changing anything already there: a "Score" object
    /// (ScoreService) dragged into GameInstaller's Score field, and the HUD prefab (Prefabs/UI/Hud). Creates the
    /// prefab and the two profiles the first time. Running it again only fills in what is missing.
    /// </summary>
    public static class HudBuilder
    {
        [MenuItem("Cylinder Shooter/UI/Add HUD To Open Scene")]
        public static void AddToOpenScene()
        {
            var installer = Object.FindFirstObjectByType<GameInstaller>();
            if (installer == null)
            {
                Debug.LogError("Add HUD: the open scene has no GameInstaller. Open a level scene (e.g. GameDirector).");
                return;
            }

            var scoreProfile = LoadOrCreate<ScoreProfile>(ProjectPaths.ScoreProfile);
            var hudProfile = LoadOrCreate<HudProfile>(ProjectPaths.HudProfile);
            var prefab = LoadOrCreateHudPrefab(hudProfile);
            if (prefab == null) return;

            var score = Object.FindFirstObjectByType<ScoreService>();
            if (score == null)
            {
                var go = new GameObject("Score");
                go.SetActive(false);   // fill in the profile first; ScoreService checks it when it wakes up
                score = go.AddComponent<ScoreService>();
                Set(score, "_profile", scoreProfile);
                go.SetActive(true);
                Undo.RegisterCreatedObjectUndo(go, "Add Score");
            }
            var installerSo = new SerializedObject(installer);
            installerSo.FindProperty("_score").objectReferenceValue = score;
            installerSo.ApplyModifiedProperties();

            if (Object.FindFirstObjectByType<HudView>() == null)
            {
                var hud = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Undo.RegisterCreatedObjectUndo(hud, "Add HUD");
            }

            var scene = installer.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            if (Application.isBatchMode) EditorSceneManager.SaveScene(scene);
            Debug.Log($"HUD and score added to {scene.name}. Press Play: the score is top right, the bonus top centre.");
        }

        /// <summary>For command-line use: opens GameDirector, adds the HUD and saves it.</summary>
        public static void AddToGameDirector()
        {
            EditorSceneManager.OpenScene(ProjectPaths.GameDirectorScene);
            AddToOpenScene();
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>The HUD prefab: a UI Document (Hud.uxml drawn by Screen_Panel) and a HudView.</summary>
        private static GameObject LoadOrCreateHudPrefab(HudProfile profile)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectPaths.HudPrefab);
            if (existing != null) return existing;
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ProjectPaths.HudUxml);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(ProjectPaths.ScreenPanel);
            if (uxml == null || panel == null)
            {
                Debug.LogError($"Add HUD needs {ProjectPaths.HudUxml} and {ProjectPaths.ScreenPanel} (made by " +
                               "Cylinder Shooter > UI > Create Or Reset Main Menu Scene).");
                return null;
            }
            var go = new GameObject("HUD");
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = uxml;
            var view = go.AddComponent<HudView>();
            Set(view, "_profile", profile);
            go.SetActive(true);
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(ProjectPaths.HudPrefab));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, ProjectPaths.HudPrefab);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
