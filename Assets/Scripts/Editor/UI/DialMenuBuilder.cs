using System;
using System.Collections.Generic;
using System.IO;
using CylinderShooter.Effects;
using CylinderShooter.Menu;
using CylinderShooter.Ship;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Builds the main menu (the tunnel dial) in one click: the tunnel's mesh, its materials, the tuning assets and
    /// MainMenuScene. The words are in UI/Menu/DialMenu.uxml + .uss, which this tool never touches. Assets are only
    /// created when missing; the scene and the mesh are rebuilt each time.
    /// </summary>
    public static class DialMenuBuilder
    {
        private const int Segments = 48;        // cubes in a full ring; the shader has the same number
        private const int Rings = 18;
        private const float FarClip = 250f;
        private const string Level1Scene = "GameDirector";

        [MenuItem("Cylinder Shooter/UI/Create Or Reset Main Menu Scene")]
        public static void CreateOrReset()
        {
            if (!Application.isBatchMode)
            {
                if (File.Exists(ProjectPaths.MainMenuScene) && !EditorUtility.DisplayDialog("Main menu",
                        "MainMenuScene will be rebuilt. The words (UXML/USS), tuning and materials are kept.", "Rebuild", "Cancel"))
                    return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            }

            // An empty scene first: opening one later would unload the assets loaded below.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ProjectPaths.DialMenuUxml);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(ProjectPaths.ScreenPanel);
            var forming = AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.ShipSpawnInMaterial);
            var roster = LoadOrCreateRoster();
            var tunnelMaterial = LoadOrCreateMaterial(ProjectPaths.MenuTunnelMaterial, "VoxelCircuit/Menu Tunnel", null);
            var backdropMaterial = LoadOrCreateMaterial(ProjectPaths.MenuBackdropMaterial, "VoxelCircuit/Menu Backdrop", null);
            var glowMaterial = LoadOrCreateMaterial(ProjectPaths.MenuEngineGlowMaterial, "VoxelCircuit/Menu Glow", glow =>
            {
                glow.SetColor("_Color", new Color(0.22f, 0.8f, 1.15f, 1f));
                glow.SetFloat("_Falloff", 2.4f);
                glow.SetFloat("_Squash", 1f);
            });
            if (uxml == null || panel == null || forming == null || roster == null || tunnelMaterial == null ||
                backdropMaterial == null || glowMaterial == null)
            {
                Debug.LogError($"The main menu needs {ProjectPaths.DialMenuUxml}, {ProjectPaths.ScreenPanel}, " +
                               $"{ProjectPaths.ShipSpawnInMaterial}, the ships in {ProjectPaths.ShipDesignsFolder} and the " +
                               "shaders Menu Tunnel, Menu Backdrop and Menu Glow.");
                return;
            }
            var profile = LoadOrCreate<DialMenuProfile>(ProjectPaths.DialMenuProfile);

            var camera = CreateCameraAndLight();
            var services = new GameObject("Menu Services").AddComponent<MenuServices>();
            Set(services, "_ships", roster);

            var menuObject = new GameObject("Dial Menu");
            var input = menuObject.AddComponent<InputSystemMenuInput>();
            var menu = menuObject.AddComponent<DialMenu>();
            var screens = CreateScreens(menuObject.transform);
            Set(menu, "_profile", profile);
            Set(menu, "_input", input);
            Set(menu, "_home", screens[0]);

            var ui = new GameObject("Menu UI");
            ui.SetActive(false);        // the document builds its elements when it is switched on, so fill it in first
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = uxml;
            var view = ui.AddComponent<DialMenuView>();
            Set(view, "_menu", menu);
            SetList(view, "_screens", screens);
            ui.SetActive(true);

            var tunnel = CreateMeshObject("Tunnel", null, BuildTunnelMesh(), tunnelMaterial).AddComponent<MenuTunnel>();
            Set(tunnel, "_menu", menu);
            Set(tunnel, "_view", view);
            Set(tunnel, "_camera", camera);

            var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var backdrop = CreateMeshObject("Backdrop", null, quad, backdropMaterial).transform;
            backdrop.position = new Vector3(0f, 0f, FarClip - 20f);
            backdrop.localScale = new Vector3(1100f, 1100f, 1f);

            CreateShip(menu, roster.Find(null), forming, glowMaterial, quad);

            EditorSceneManager.SaveScene(scene, ProjectPaths.MainMenuScene);
            AddScenesToBuild();
            AssetDatabase.SaveAssets();
            Debug.Log($"Main menu built: {ProjectPaths.MainMenuScene}. Press Play, then use Up/Down, Enter and Backspace.");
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

        private static Material LoadOrCreateMaterial(string path, string shaderName, Action<Material> setUp)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var shader = Shader.Find(shaderName);
            if (shader == null) return null;
            material = new Material(shader);
            setUp?.Invoke(material);
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(path));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static ShipRoster LoadOrCreateRoster()
        {
            var roster = AssetDatabase.LoadAssetAtPath<ShipRoster>(ProjectPaths.ShipRoster);
            if (roster != null) return roster;
            var ships = new List<ShipDesign>();
            foreach (string name in new[] { "Shard", "Beetle", "Kestrel" })
            {
                var ship = LoadShip(name);
                if (ship == null) return null;
                ships.Add(ship);
            }
            roster = LoadOrCreate<ShipRoster>(ProjectPaths.ShipRoster);
            SetList(roster, "_ships", ships);
            return roster;
        }

        private static ShipDesign LoadShip(string name) =>
            AssetDatabase.LoadAssetAtPath<ShipDesign>($"{ProjectPaths.ShipDesignsFolder}/Ship_{name}.asset");

        /// <summary>Cubes of size 1, all in the same place: the shader puts them in their rings.</summary>
        private static Mesh BuildTunnelMesh()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ProjectPaths.MenuTunnelMesh);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = "Menu_Tunnel";
            mesh.indexFormat = IndexFormat.UInt16;
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            Vector3[] corners = cube.vertices, sides = cube.normals;
            int[] triangles = cube.triangles;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var places = new List<Vector2>();
            var indices = new List<int>();
            for (int ring = 0; ring < Rings; ring++)
            for (int segment = 0; segment < Segments; segment++)
            {
                int first = vertices.Count;
                vertices.AddRange(corners);
                normals.AddRange(sides);
                for (int i = 0; i < corners.Length; i++) places.Add(new Vector2(segment / (float)Segments, ring));
                foreach (int index in triangles) indices.Add(first + index);
            }
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, places);
            mesh.SetTriangles(indices, 0, false);
            // Unity can't know where the shader puts the cubes, and would stop drawing them.
            mesh.bounds = new Bounds(new Vector3(0f, 0f, FarClip * 0.5f), Vector3.one * FarClip);
            if (isNew)
            {
                ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(ProjectPaths.MenuTunnelMesh));
                AssetDatabase.CreateAsset(mesh, ProjectPaths.MenuTunnelMesh);
            }
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // ---------------------------------------------------------------- scene

        private static Camera CreateCameraAndLight()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.fieldOfView = 40f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = FarClip;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.043f, 0.047f, 0.094f);
            go.AddComponent<AudioListener>();

            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.None;
            light.transform.rotation = Quaternion.Euler(42f, -28f, 0f);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.32f, 0.42f);
            return camera;
        }

        private static List<DialScreen> CreateScreens(Transform parent)
        {
            var home = CreateScreen(parent, "Screen Home", "screen-home", "", true);
            var play = CreateScreen(parent, "Screen Play", "screen-play", "Play", false);
            var ships = CreateScreen(parent, "Screen Ships", "screen-ships", "Ships", false);
            var controls = CreateScreen(parent, "Screen Controls", "screen-controls", "Controls", false);
            var settings = CreateScreen(parent, "Screen Settings", "screen-settings", "Settings", false);
            var credits = CreateScreen(parent, "Screen Credits", "screen-credits", "Credits", false);
            var exit = CreateScreen(parent, "Screen Exit", "screen-exit", "Exit", false);

            AddOpener(home, "play", play);
            var shipsWord = AddOpener(home, "ships", ships);
            SetItem(home, 1, "_detail", shipsWord.AddComponent<ChosenShipDetail>());
            AddOpener(home, "controls", controls);
            AddOpener(home, "settings", settings);
            AddOpener(home, "credits", credits);
            AddOpener(home, "exit", exit);

            var level = AddItem<LaunchLevelAction>(play, "level-1", "START");
            Set(level, "_sceneName", Level1Scene);
            AddItem(play, "level-2", "LOCKED", null);
            AddItem(play, "level-3", "LOCKED", null);

            foreach (string name in new[] { "Shard", "Beetle", "Kestrel" })
                Set(AddItem<ChooseShipAction>(ships, name.ToLowerInvariant(), "FLY THIS ONE"), "_design", LoadShip(name));

            foreach (string name in new[] { "move", "fire", "boost", "shockwave" }) AddItem(controls, name, "", null);
            AddItem<ScreenModeAction>(settings, "screen", "CHANGE");
            foreach (string name in new[] { "game", "fonts" }) AddItem(credits, name, "", null);
            AddItem<BackAction>(exit, "stay", "CHOOSE");
            AddItem<QuitAction>(exit, "leave", "CHOOSE");
            return new List<DialScreen> { home, play, ships, controls, settings, credits, exit };
        }

        private static DialScreen CreateScreen(Transform parent, string name, string element, string title, bool wraps)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var screen = go.AddComponent<DialScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("_elementName").stringValue = element;
            so.FindProperty("_title").stringValue = title;
            so.FindProperty("_wraps").boolValue = wraps;
            so.ApplyModifiedPropertiesWithoutUndo();
            return screen;
        }

        private static GameObject AddOpener(DialScreen screen, string element, DialScreen target)
        {
            var action = AddItem<OpenDialScreenAction>(screen, element, "OPEN");
            Set(action, "_screen", target);
            return action.gameObject;
        }

        private static T AddItem<T>(DialScreen screen, string element, string prompt) where T : MonoBehaviour
        {
            var go = new GameObject(element);
            go.transform.SetParent(screen.transform, false);
            var action = go.AddComponent<T>();
            AddItem(screen, element, prompt, action);
            return action;
        }

        private static void AddItem(DialScreen screen, string element, string prompt, MonoBehaviour action)
        {
            var so = new SerializedObject(screen);
            var items = so.FindProperty("_items");
            items.arraySize++;
            var item = items.GetArrayElementAtIndex(items.arraySize - 1);
            item.FindPropertyRelative("_elementName").stringValue = element;
            item.FindPropertyRelative("_prompt").stringValue = prompt;
            item.FindPropertyRelative("_action").objectReferenceValue = action;
            item.FindPropertyRelative("_detail").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetItem(DialScreen screen, int index, string field, Object value)
        {
            var so = new SerializedObject(screen);
            so.FindProperty("_items").GetArrayElementAtIndex(index).FindPropertyRelative(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateShip(DialMenu menu, ShipDesign design, Material forming, Material glow, Mesh quad)
        {
            var root = new GameObject("Menu Ship");
            var ship = root.AddComponent<MenuShip>();
            int gameplay = LayerMask.NameToLayer("Gameplay");       // the layer that gets the outline

            var model = CreateMeshObject("Model", root.transform, design.Model, design.Material);
            var pieces = CreateMeshObject("Forming Ship", root.transform, design.FormingShape, forming);
            var effect = pieces.AddComponent<SpawnInEffect>();
            if (gameplay >= 0) model.layer = gameplay;
            var engine = CreateMeshObject("Engine Glow", root.transform, quad, glow).transform;
            engine.localPosition = design.Nozzle;
            engine.localScale = Vector3.one * 1.1f;

            Set(ship, "_menu", menu);
            Set(ship, "_model", model.GetComponent<MeshFilter>());
            Set(ship, "_forming", effect);
            Set(ship, "_engine", engine);
        }

        private static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        /// <summary>The menu is the first scene of the build; the level it starts has to be in the list too.</summary>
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

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetList<T>(Object target, string field, List<T> values) where T : Object
        {
            var so = new SerializedObject(target);
            var list = so.FindProperty(field);
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
