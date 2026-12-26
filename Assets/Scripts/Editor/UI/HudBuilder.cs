using CylinderShooter.Combat;
using CylinderShooter.GameOver;
using CylinderShooter.Hud;
using CylinderShooter.Menu;
using CylinderShooter.Scoring;
using CylinderShooter.Ship;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Adds the in-game HUD, the score, the shockwave stock, the player's death sequence and the game over screen to the open scene, without
    /// changing anything already there: a "Score" object (ScoreService) in GameInstaller's Score field, the player's
    /// life in its Player Life field, and the prefabs Prefabs/UI/Hud, Prefabs/Player/PlayerDeath and
    /// Prefabs/UI/GameOver (connected to the scene's ship). Creates prefabs, profiles and the fireball material the
    /// first time. Running it again only fills in what is missing.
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
            var stock = Object.FindFirstObjectByType<ShockwaveStock>();
            if (stock == null)
            {
                var go = new GameObject("Shockwave Stock");
                stock = go.AddComponent<ShockwaveStock>();
                Set(stock, "_profile", LoadOrCreate<ShockwaveSupplyProfile>(ProjectPaths.ShockwaveSupply));
                Undo.RegisterCreatedObjectUndo(go, "Add Shockwave Stock");
            }
            var life = Object.FindFirstObjectByType<PlayerLife>();
            var installerSo = new SerializedObject(installer);
            installerSo.FindProperty("_score").objectReferenceValue = score;
            installerSo.FindProperty("_shockwaveStock").objectReferenceValue = stock;
            if (life != null) installerSo.FindProperty("_playerLife").objectReferenceValue = life;
            installerSo.ApplyModifiedProperties();

            if (Object.FindFirstObjectByType<HudView>() == null)
            {
                var hud = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Undo.RegisterCreatedObjectUndo(hud, "Add HUD");
            }

            if (life == null)
            {
                Debug.LogWarning("Add HUD: no Player Life in the scene, so the death sequence and game over were not added.");
            }
            else
            {
                var death = Object.FindFirstObjectByType<PlayerDeathSequence>();
                if (death == null)
                {
                    var deathPrefab = LoadOrCreateDeathPrefab();
                    if (deathPrefab != null)
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(deathPrefab);
                        death = go.GetComponent<PlayerDeathSequence>();
                        Set(death, "_life", life);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(death);
                        Undo.RegisterCreatedObjectUndo(go, "Add Player Death");
                    }
                }
                if (death != null && Object.FindFirstObjectByType<GameOverScreen>() == null)
                {
                    var gameOverPrefab = LoadOrCreateGameOverPrefab();
                    if (gameOverPrefab != null)
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(gameOverPrefab);
                        var screen = go.GetComponent<GameOverScreen>();
                        Set(screen, "_death", death);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(screen);
                        Undo.RegisterCreatedObjectUndo(go, "Add Game Over");
                    }
                }
            }

            var hudView = Object.FindFirstObjectByType<HudView>();
            var gameOver = Object.FindFirstObjectByType<GameOverScreen>();
            if (gameOver != null && hudView != null)
            {
                Set(gameOver, "_hud", hudView);
                PrefabUtility.RecordPrefabInstancePropertyModifications(gameOver);
            }

            var scene = installer.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            if (Application.isBatchMode) EditorSceneManager.SaveScene(scene);
            Debug.Log($"HUD, score and shockwave stock are in {scene.name}. Save the scene (Ctrl+S), then press Play: ships and " +
                      "shockwaves top left, the bonus top centre, the score top right.");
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

        /// <summary>"Player Death": the sequence and its hidden fireball (a sphere with the Death Blast material).</summary>
        private static GameObject LoadOrCreateDeathPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectPaths.PlayerDeathPrefab);
            if (existing != null) return existing;
            var material = LoadOrCreateFireballMaterial();
            if (material == null) return null;
            var profile = LoadOrCreate<DeathProfile>(ProjectPaths.DeathProfile);

            var go = new GameObject("Player Death");
            go.SetActive(false);
            var fireball = new GameObject("Fireball", typeof(MeshFilter), typeof(MeshRenderer));
            fireball.transform.SetParent(go.transform, false);
            var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);   // only to borrow Unity's sphere mesh
            fireball.GetComponent<MeshFilter>().sharedMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
            var renderer = fireball.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;

            var sequence = go.AddComponent<PlayerDeathSequence>();
            Set(sequence, "_profile", profile);
            Set(sequence, "_fireball", renderer);
            go.SetActive(true);
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(ProjectPaths.PlayerDeathPrefab));
            PrefabUtility.SaveAsPrefabAsset(go, ProjectPaths.PlayerDeathPrefab);
            Object.DestroyImmediate(go);
            FireballSetup.AddFragments();
            return AssetDatabase.LoadAssetAtPath<GameObject>(ProjectPaths.PlayerDeathPrefab);
        }

        private static Material LoadOrCreateFireballMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.DeathBlastMaterial);
            if (existing != null) return existing;
            var shader = Shader.Find("VoxelCircuit/Death Blast");
            if (shader == null)
            {
                Debug.LogError("Shader 'VoxelCircuit/Death Blast' not found (Art/Shaders/DeathBlast.shader).");
                return null;
            }
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(ProjectPaths.DeathBlastMaterial));
            var material = new Material(shader) { name = "Death_Blast" };
            FireballSetup.AssignNoise(material);
            AssetDatabase.CreateAsset(material, ProjectPaths.DeathBlastMaterial);
            return material;
        }

        /// <summary>"Game Over": a UI Document (GameOver.uxml on Screen_Panel, drawn above the HUD), menu keys, the screen.</summary>
        private static GameObject LoadOrCreateGameOverPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectPaths.GameOverPrefab);
            if (existing != null)
            {
                CompleteGameOverPrefab();
                return existing;
            }
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ProjectPaths.GameOverUxml);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(ProjectPaths.ScreenPanel);
            if (uxml == null || panel == null)
            {
                Debug.LogError($"Add Game Over needs {ProjectPaths.GameOverUxml} and {ProjectPaths.ScreenPanel}.");
                return null;
            }
            var go = new GameObject("Game Over");
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = uxml;
            document.sortingOrder = 10;
            var input = go.AddComponent<InputSystemMenuInput>();
            var screen = go.AddComponent<GameOverScreen>();
            Set(screen, "_input", input);
            go.SetActive(true);
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(ProjectPaths.GameOverPrefab));
            PrefabUtility.SaveAsPrefabAsset(go, ProjectPaths.GameOverPrefab);
            Object.DestroyImmediate(go);
            CompleteGameOverPrefab();
            return AssetDatabase.LoadAssetAtPath<GameObject>(ProjectPaths.GameOverPrefab);
        }

        /// <summary>Gives the game over prefab its timing and its camera move. Fills in only what is empty.</summary>
        internal static void CompleteGameOverPrefab()
        {
            using var editing = new PrefabUtility.EditPrefabContentsScope(ProjectPaths.GameOverPrefab);
            var screen = editing.prefabContentsRoot.GetComponent<GameOverScreen>();
            if (!screen.TryGetComponent<GameOverCamera>(out var move)) move = screen.gameObject.AddComponent<GameOverCamera>();
            var so = new SerializedObject(screen);
            if (so.FindProperty("_profile").objectReferenceValue == null)
                so.FindProperty("_profile").objectReferenceValue = LoadOrCreate<GameOverProfile>(ProjectPaths.GameOverProfile);
            if (so.FindProperty("_camera").objectReferenceValue == null) so.FindProperty("_camera").objectReferenceValue = move;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
