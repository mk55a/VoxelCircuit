using System.Collections.Generic;
using System.IO;
using CylinderShooter.Arena;
using CylinderShooter.Core.UI;
using CylinderShooter.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Builds the curved main menu in one click: MainMenuScene, the two UI Toolkit PanelSettings (one draws into the
    /// menu image, one draws the key hints on the screen), the menu image, the glass material and the tuning assets.
    /// The layouts themselves are hand-made UXML/USS files in UI/Menu (edit them in Window > UI Toolkit > UI Builder);
    /// this tool never touches them. Assets are only created when missing; the scene is rebuilt each time.
    /// </summary>
    public static class MainMenuBuilder
    {
        /// <summary>Screens and panels as named in MainMenu.uxml, left to right. Tests check the UXML has them all.</summary>
        public static readonly string[] HomePanels = { "panel-play", "panel-controls" };
        public static readonly string[] PlayPanels = { "panel-level-1", "panel-level-2", "panel-level-3" };
        public const string HomeScreen = "screen-home";
        public const string PlayScreen = "screen-play";
        public const string BackHint = "hint-back";

        // The menu image: one region of 1024 x 640 pixels per glass slot on the ring (MenuRingProfile.SlotCount),
        // side by side. Most panels one screen may have: half the ring, so two screens fit while the ring turns.
        public const int MaxPanelsPerScreen = 3;
        private const int SlotWidth = 1024;
        private const int SlotHeight = 640;

        private const float MenuRadius = 9f;              // metres, for a new Menu_Cylinder; tune it there afterwards
        private const float CameraFieldOfView = 40f;

        private const string Level1Scene = "GameDirector";

        [MenuItem("Cylinder Shooter/UI/Create Or Reset Main Menu Scene")]
        public static void CreateOrReset()
        {
            if (!Application.isBatchMode)
            {
                if (File.Exists(ProjectPaths.MainMenuScene) && !EditorUtility.DisplayDialog("Main menu",
                        "MainMenuScene will be rebuilt. The UXML/USS layouts, PanelSettings, tuning, the glass " +
                        "material and the menu image are kept.", "Rebuild", "Cancel"))
                    return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            }

            // 0. A new empty scene first: opening a scene unloads assets nothing uses yet, which would cut the links
            //    to the assets loaded below.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Assets.
            var menuUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ProjectPaths.MenuUxml);
            var hintsUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ProjectPaths.KeyHintsUxml);
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ProjectPaths.UiTheme);
            if (menuUxml == null || hintsUxml == null || theme == null)
            {
                Debug.LogError($"Main menu needs {ProjectPaths.MenuUxml}, {ProjectPaths.KeyHintsUxml} and {ProjectPaths.UiTheme}.");
                return;
            }
            var cylinder = LoadOrCreateMenuCylinder();
            var profile = LoadOrCreate<MenuRingProfile>(ProjectPaths.MenuRingProfile);
            var image = LoadOrCreateMenuImage(profile.SlotCount);
            var glass = LoadOrCreateGlassMaterial(image);
            var imagePanel = LoadOrCreateImagePanel(theme, image);
            var screenPanel = LoadOrCreateScreenPanel(theme);
            if (glass == null) return;

            // 2. The scene.
            SetUpEnvironment();
            CreateMenuCamera(cylinder.Radius + profile.CameraDistance);
            var capture = CreateMenuUi(imagePanel, menuUxml, profile.SlotCount, out var home, out _);
            var hints = CreateKeyHints(screenPanel, hintsUxml);
            CreateRing(profile, cylinder, glass, capture, home, hints);

            EditorSceneManager.SaveScene(scene, ProjectPaths.MainMenuScene);
            AddScenesToBuild();
            AssetDatabase.SaveAssets();
            Debug.Log($"Main menu built: {ProjectPaths.MainMenuScene}. Press Play, then use Left/Right, Enter and Backspace.");
        }

        // ---------------------------------------------------------------- assets

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static CylinderConfig LoadOrCreateMenuCylinder()
        {
            bool existed = AssetDatabase.LoadAssetAtPath<CylinderConfig>(ProjectPaths.MenuCylinder) != null;
            var cylinder = LoadOrCreate<CylinderConfig>(ProjectPaths.MenuCylinder);
            if (!existed)
            {
                var so = new SerializedObject(cylinder);
                so.FindProperty("_radius").floatValue = MenuRadius;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return cylinder;
        }

        private static RenderTexture LoadOrCreateMenuImage(int slots)
        {
            var existing = AssetDatabase.LoadAssetAtPath<RenderTexture>(ProjectPaths.MenuCaptureTexture);
            if (existing != null)
            {
                // One region per ring slot: resize when the slot count changed.
                if (existing.width != SlotWidth * slots || existing.height != SlotHeight)
                {
                    existing.Release();
                    existing.width = SlotWidth * slots;
                    existing.height = SlotHeight;
                    EditorUtility.SetDirty(existing);
                }
                return existing;
            }
            ProjectPaths.EnsureFolder(ProjectPaths.MenuUiFolder);
            var image = new RenderTexture(SlotWidth * slots, SlotHeight, 24, RenderTextureFormat.ARGB32)
            {
                name = "Menu_Capture",
                useMipMap = true,            // smaller copies for the parts of the panel that lean away: no shimmer
                autoGenerateMips = true,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                wrapMode = TextureWrapMode.Clamp
            };
            AssetDatabase.CreateAsset(image, ProjectPaths.MenuCaptureTexture);
            return image;
        }

        private static Material LoadOrCreateGlassMaterial(RenderTexture image)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.MenuGlassMaterial);
            if (existing != null)
            {
                existing.SetTexture("_UiTex", image);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            var shader = Shader.Find("VoxelCircuit/Menu Glass");
            if (shader == null)
            {
                Debug.LogError("Shader 'VoxelCircuit/Menu Glass' not found (Art/Shaders/MenuGlass.shader).");
                return null;
            }
            ProjectPaths.EnsureFolder(ProjectPaths.UiMaterialsFolder);
            var material = new Material(shader) { name = "Menu_Glass" };
            material.SetTexture("_UiTex", image);
            AssetDatabase.CreateAsset(material, ProjectPaths.MenuGlassMaterial);
            return material;
        }

        /// <summary>
        /// PanelSettings decide WHERE a UI Toolkit document draws and how big a pixel is. This one draws into the menu
        /// image (Target Texture), 1 UI pixel = 1 image pixel, and clears the image to black before each redraw.
        /// </summary>
        private static PanelSettings LoadOrCreateImagePanel(ThemeStyleSheet theme, RenderTexture image)
        {
            bool existed = AssetDatabase.LoadAssetAtPath<PanelSettings>(ProjectPaths.MenuCapturePanel) != null;
            var panel = LoadOrCreate<PanelSettings>(ProjectPaths.MenuCapturePanel);
            if (existed) return panel;
            panel.themeStyleSheet = theme;
            panel.targetTexture = image;
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            panel.scale = 1f;
            panel.clearColor = true;
            panel.colorClearValue = Color.clear;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        /// <summary>This one draws straight to the screen, scaled from a 1920 x 1080 design to any screen size.</summary>
        private static PanelSettings LoadOrCreateScreenPanel(ThemeStyleSheet theme)
        {
            bool existed = AssetDatabase.LoadAssetAtPath<PanelSettings>(ProjectPaths.ScreenPanel) != null;
            var panel = LoadOrCreate<PanelSettings>(ProjectPaths.ScreenPanel);
            if (existed) return panel;
            panel.themeStyleSheet = theme;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            panel.sortingOrder = 10;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        // ---------------------------------------------------------------- scene

        private static void SetUpEnvironment()
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.SkyMaterial);
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Skybox;
        }

        /// <summary>The camera the player sees through: outside the ring, looking at the front panel.</summary>
        private static void CreateMenuCamera(float distanceFromCentre)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.SetPositionAndRotation(new Vector3(0f, 0f, distanceFromCentre), Quaternion.Euler(0f, 180f, 0f));
            var camera = go.AddComponent<Camera>();
            camera.fieldOfView = CameraFieldOfView;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 2000f;
            camera.clearFlags = CameraClearFlags.Skybox;
            go.AddComponent<AudioListener>();
        }

        /// <summary>
        /// "Menu UI": the UI Document that draws MainMenu.uxml into the menu image, and under it the logic objects:
        /// one MenuScreen per screen, one MenuPanel (plus its action) per panel, each naming its UXML element.
        /// </summary>
        private static MenuCapture CreateMenuUi(PanelSettings panel, VisualTreeAsset uxml, int slots, out MenuScreen home,
            out MenuScreen play)
        {
            var go = new GameObject("Menu UI");
            go.SetActive(false);   // fill everything in first; the UI Document builds its visual tree when switched on
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = uxml;
            var capture = go.AddComponent<MenuCapture>();
            SetInt(capture, "_slots", slots);

            home = CreateScreen(go.transform, "Screen Home", HomeScreen);
            play = CreateScreen(go.transform, "Screen Play", PlayScreen);

            var playPanel = CreatePanel(home, "Play", HomePanels[0], false);
            var open = playPanel.gameObject.AddComponent<OpenScreenAction>();
            SetObject(open, "_screen", play);
            SetObject(playPanel, "_action", open);
            CreatePanel(home, "Controls", HomePanels[1], false);

            var level1 = CreatePanel(play, "Level 1", PlayPanels[0], false);
            var load = level1.gameObject.AddComponent<LoadSceneAction>();
            SetString(load, "_sceneName", Level1Scene);
            SetObject(level1, "_action", load);
            CreatePanel(play, "Level 2", PlayPanels[1], true);
            CreatePanel(play, "Level 3", PlayPanels[2], true);

            go.SetActive(true);
            return capture;
        }

        private static MenuScreen CreateScreen(Transform parent, string name, string element)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var screen = go.AddComponent<MenuScreen>();
            SetString(screen, "_elementName", element);
            return screen;
        }

        private static MenuPanel CreatePanel(MenuScreen screen, string name, string element, bool locked)
        {
            var go = new GameObject(name);
            go.transform.SetParent(screen.transform, false);
            var panel = go.AddComponent<MenuPanel>();
            SetString(panel, "_elementName", element);
            SetBool(panel, "_locked", locked);

            var so = new SerializedObject(screen);
            var list = so.FindProperty("_panels");
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = panel;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        /// <summary>The flat key hints: a second UI Document, drawn straight to the screen.</summary>
        private static MenuKeyHints CreateKeyHints(PanelSettings panel, VisualTreeAsset uxml)
        {
            var go = new GameObject("Key Hints");
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = uxml;
            var hints = go.AddComponent<MenuKeyHints>();
            SetString(hints, "_backHintName", BackHint);
            go.SetActive(true);
            return hints;
        }

        /// <summary>The ring of glass panels (one per image slot) and the menu that turns it.</summary>
        private static void CreateRing(MenuRingProfile profile, CylinderConfig cylinder, Material glass,
            MenuCapture capture, MenuScreen home, MenuKeyHints hints)
        {
            var ring = new GameObject("Menu Ring");
            var input = ring.AddComponent<InputSystemMenuInput>();
            var menu = ring.AddComponent<MenuRing>();

            float bend = profile.PanelBendDegrees;
            float spacing = MenuRingState.SpacingFor(profile.SlotCount);
            float arcLength = cylinder.Radius * bend * Mathf.Deg2Rad;
            float halfHeight = arcLength * SlotHeight / SlotWidth * 0.5f;
            var surfaces = new List<MenuPanelSurface>();
            for (int i = 0; i < profile.SlotCount; i++)
            {
                var slot = new GameObject($"Panel Slot {i + 1}", typeof(MeshFilter), typeof(MeshRenderer));
                slot.SetActive(false);   // fill in the fields first; CylinderBand checks them as soon as it is on
                slot.transform.SetParent(ring.transform, false);
                slot.transform.localRotation = Quaternion.Euler(0f, -i * spacing, 0f);
                var renderer = slot.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = glass;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

                var band = slot.AddComponent<CylinderBand>();
                var so = new SerializedObject(band);
                so.FindProperty("_cylinder").objectReferenceValue = cylinder;
                so.FindProperty("_radiusOffset").floatValue = 0f;
                so.FindProperty("_maxSegmentLength").floatValue = 0.1f;   // small ring: short segments keep it smooth
                so.ApplyModifiedPropertiesWithoutUndo();
                band.SetWall(-bend * 0.5f, bend, -halfHeight, halfHeight, arcLength);
                surfaces.Add(slot.AddComponent<MenuPanelSurface>());
                slot.SetActive(true);    // CylinderBand builds its mesh now
            }

            var menuSo = new SerializedObject(menu);
            menuSo.FindProperty("_profile").objectReferenceValue = profile;
            menuSo.FindProperty("_input").objectReferenceValue = input;
            menuSo.FindProperty("_capture").objectReferenceValue = capture;
            menuSo.FindProperty("_firstScreen").objectReferenceValue = home;
            menuSo.FindProperty("_keyHints").objectReferenceValue = hints;
            var mainCamera = Camera.main;
            if (mainCamera != null) menuSo.FindProperty("_camera").objectReferenceValue = mainCamera.transform;
            var list = menuSo.FindProperty("_surfaces");
            list.arraySize = surfaces.Count;
            for (int i = 0; i < surfaces.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = surfaces[i];
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            MenuHelixBuilder.Create(menu);   // the centrepiece: voxel helix and core column, turning with the ring
        }

        /// <summary>The menu is the first scene of the build; Level 1 (GameDirector) must be in the list to be loaded.</summary>
        private static void AddScenesToBuild()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ProjectPaths.MainMenuScene);
            scenes.Insert(0, new EditorBuildSettingsScene(ProjectPaths.MainMenuScene, true));
            if (!scenes.Exists(s => s.path == ProjectPaths.GameDirectorScene))
                scenes.Add(new EditorBuildSettingsScene(ProjectPaths.GameDirectorScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------------------------------------------------------------- small helpers

        private static void SetObject(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
