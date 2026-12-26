using System;
using CylinderShooter.Combat;
using CylinderShooter.Effects;
using CylinderShooter.Ship;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Makes the player's ships from their models (Tools/VoxelModels/player_ships.py): materials, tuning, designs and the
    /// loose cubes they form from. Puts the Shard on the ship prefab. Run it again after changing a model; tuning,
    /// materials and designs that exist stay as they are.
    /// </summary>
    public static class ShipDesignSetup
    {
        internal const string ArtFolder = "Assets/Art/Ships";
        internal const string DesignFolder = ProjectPaths.PlayerTuningFolder + "/Ships";
        private const string ShipPath = ProjectPaths.PrefabsFolder + "/Player/Ship.prefab";
        private const string OldFormingShape = ArtFolder + "/Ship_SpawnIn.asset";
        private const float FormingBoundsRadius = 5f;      // room for the ball the cubes start in, plus the ship

        [MenuItem("Cylinder Shooter/Player/Set Up Ship Designs")]
        public static void Run()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Set up the ship designs outside Play mode.");
                return;
            }
            var normal = AssetDatabase.LoadAssetAtPath<ShipTuning>(ProjectPaths.ShipTuning);
            if (normal == null)
            {
                Debug.LogError($"{ProjectPaths.ShipTuning} is missing.");
                return;
            }
            ProjectPaths.EnsureFolder(DesignFolder);
            // Positions in metres, printed by player_ships.py.
            var shard = LoadOrCreate("Shard", normal, new Vector3(0f, -0.114f, -0.874f), new Vector3(0.684f, -0.152f, -0.57f));
            var beetle = LoadOrCreate("Beetle", LoadOrCreateSlowTuning(normal), new Vector3(0f, 0.076f, -1.102f),
                new Vector3(0.456f, 0.076f, -0.8f));
            var kestrel = LoadOrCreate("Kestrel", normal, new Vector3(0f, -0.05f, -1.154f), new Vector3(0.6f, -0.2f, -0.8f));
            if (shard == null || beetle == null || kestrel == null) return;
            BakeFormingShapes();
            AssetDatabase.SaveAssets();
            if (!GiveHeavyEngineAndGreenBullets(beetle)) return;
            if (!PutOnPrefab(shard) || !ConnectEngineVapour()) return;
            AssetDatabase.SaveAssets();
            Debug.Log($"The ships are ready in {DesignFolder}. To fly another one: the Ship in the scene > Ship Look > Design.");
        }

        /// <summary>Bakes the loose cubes of every design again, from the cubes the ship breaks into.</summary>
        internal static void BakeFormingShapes()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ShipDesign"))
            {
                var design = AssetDatabase.LoadAssetAtPath<ShipDesign>(AssetDatabase.GUIDToAssetPath(guid));
                if (design.Voxels == null) continue;
                string path = design.FormingShape != null ? AssetDatabase.GetAssetPath(design.FormingShape)
                    : ProjectPaths.FolderOf(AssetDatabase.GetAssetPath(design.Voxels)) + $"/{design.name}_SpawnIn.asset";
                var mesh = SpawnInSetup.Bake(design.Voxels, Matrix4x4.identity, path, FormingBoundsRadius);
                if (design.FormingShape != mesh) DirectorSetup.SetReference(design, "_formingShape", mesh);
            }
        }

        private static ShipDesign LoadOrCreate(string ship, ShipTuning tuning, Vector3 nozzle, Vector3 wingTip)
        {
            string art = $"{ArtFolder}/{ship}/{ship}";
            var material = LoadOrCreateMaterial(ship, art);
            if (material == null) return null;
            if (ship != "Kestrel") EnemyAssetTools.ConfigureModel(art + ".obj", ship, material);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(art + ".obj");
            var voxels = AssetDatabase.LoadAssetAtPath<TextAsset>(art + "_Voxels.json");
            if (model == null || voxels == null)
            {
                Debug.LogError($"{art}.obj or {art}_Voxels.json is missing. Run Tools/VoxelModels/player_ships.py.");
                return null;
            }
            var design = DirectorSetup.LoadOrCreate<ShipDesign>($"{DesignFolder}/Ship_{ship}.asset", out bool isNew);
            if (!isNew) return design;
            var so = new SerializedObject(design);
            so.FindProperty("_tuning").objectReferenceValue = tuning;
            so.FindProperty("_model").objectReferenceValue = model.GetComponentInChildren<MeshFilter>().sharedMesh;
            so.FindProperty("_material").objectReferenceValue = material;
            so.FindProperty("_voxels").objectReferenceValue = voxels;
            if (ship == "Kestrel")      // its cubes were baked before there were designs
                so.FindProperty("_formingShape").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Mesh>(OldFormingShape);
            so.FindProperty("_nozzle").vector3Value = nozzle;
            so.FindProperty("_wingTip").vector3Value = wingTip;
            so.ApplyModifiedPropertiesWithoutUndo();
            return design;
        }

        /// <summary>The Kestrel's toon material (same rim, outline and light bands) with this ship's colours and no glow.</summary>
        private static Material LoadOrCreateMaterial(string ship, string art)
        {
            string path = $"{ProjectPaths.MaterialsFolder}/Player/{ship}_Toon.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var kestrel = AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.MaterialsFolder + "/Player/Kestrel_Toon.mat");
            if (kestrel == null)
            {
                Debug.LogError($"{path} is copied from Kestrel_Toon.mat, which is missing.");
                return null;
            }
            EnemyAssetTools.ConfigurePixelTexture(art + "_Palette.png");
            EnemyAssetTools.ConfigurePixelTexture(art + "_Emission.png");
            var material = new Material(kestrel);
            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(art + "_Palette.png");
            material.SetTexture("_BaseMap", palette);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", palette);
            material.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(art + "_Emission.png"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>A heavy ship: about three quarters of the normal speed, and slower to get going and to turn round.</summary>
        private static ShipTuning LoadOrCreateSlowTuning(ShipTuning normal)
        {
            const string path = ProjectPaths.PlayerTuningFolder + "/ShipTuning_Beetle.asset";
            var tuning = AssetDatabase.LoadAssetAtPath<ShipTuning>(path);
            if (tuning != null) return tuning;
            tuning = Object.Instantiate(normal);        // the boost tank is the same for every ship
            tuning.name = "ShipTuning_Beetle";
            AssetDatabase.CreateAsset(tuning, path);
            var so = new SerializedObject(tuning);
            so.FindProperty("_thrust").floatValue = 37f;
            so.FindProperty("_verticalThrust").floatValue = 22f;
            so.FindProperty("_drag").floatValue = 2.2f;                 // glides on: thrust / drag has to stay above the top speed
            so.FindProperty("_maxSpeed").floatValue = 16f;
            so.FindProperty("_maxVerticalSpeed").floatValue = 9f;
            so.FindProperty("_turnTime").floatValue = 0.26f;
            so.FindProperty("_maxBankAngle").floatValue = 22f;
            so.FindProperty("_bankSmoothing").floatValue = 6f;
            so.FindProperty("_boostHeatDistance").floatValue = 33f;     // as many seconds as the others at its lower speed
            so.FindProperty("_boostRollSeconds").floatValue = 0.9f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return tuning;
        }

        /// <summary>Only fills in what is empty on the design, so a look that was chosen by hand stays.</summary>
        private static bool GiveHeavyEngineAndGreenBullets(ShipDesign beetle)
        {
            const string player = ProjectPaths.MaterialsFolder + "/Player/";
            var flame = EnemySetupTools.LoadOrCreateMaterial(player + "Exhaust_Heavy.mat", "VoxelCircuit/Heavy Exhaust");
            var vapour = CopyMaterial(player + "Exhaust_Vapour.mat", player + "Exhaust_Vapour_Green.mat", m =>
            {
                m.SetColor("_HotColor", new Color(0.01f, 0.2f, 0.04f));
                m.SetColor("_ColdColor", new Color(0.05f, 0.12f, 0.065f));
            });
            var bolt = CopyMaterial(ProjectPaths.CombatMaterialsFolder + "/Bullet_Plasma.mat",
                ProjectPaths.CombatMaterialsFolder + "/Bullet_Green.mat", m =>
                {
                    m.SetColor("_CoreColor", new Color(1.7f, 2.7f, 1.3f));
                    m.SetColor("_HotColor", new Color(0.2f, 1.9f, 0.28f));
                    m.SetColor("_GlowColor", new Color(0.03f, 0.5f, 0.08f));
                    m.SetColor("_VapourColor", new Color(0.14f, 0.5f, 0.18f));
                });
            if (flame == null || vapour == null || bolt == null) return false;

            var exhaust = DirectorSetup.LoadOrCreate<ExhaustProfile>(ProjectPaths.PlayerTuningFolder + "/Beetle_Exhaust.asset", out bool isNew);
            if (isNew)
            {
                var so = new SerializedObject(exhaust);
                so.FindProperty("_flame").objectReferenceValue = flame;
                so.FindProperty("_nozzleHeight").floatValue = 0.42f;        // as high as the model's engine
                SetState(so, "_idle", 0.35f, 0.9f, 0.7f);
                SetState(so, "_cruise", 0.95f, 1f, 0.85f);
                SetState(so, "_boost", 2.3f, 1.25f, 1f);
                so.FindProperty("_gasSpeed").vector2Value = new Vector2(5f, 10f);
                so.FindProperty("_riseRate").floatValue = 7f;
                so.FindProperty("_fallRate").floatValue = 2.5f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var bullets = DirectorSetup.LoadOrCreate<BoltVapourProfile>(ProjectPaths.PlayerTuningFolder + "/Bullet_Green.asset", out isNew);
            if (isNew)
            {
                // As big as the other ship's: only the colour is different.
                var plasma = AssetDatabase.LoadAssetAtPath<BoltVapourProfile>(ProjectPaths.PlayerTuningFolder + "/Bullet_Plasma.asset");
                if (plasma != null) EditorUtility.CopySerialized(plasma, bullets);
                bullets.name = "Bullet_Green";
                DirectorSetup.SetReference(bullets, "_material", bolt);
            }
            if (beetle.Exhaust == null) DirectorSetup.SetReference(beetle, "_exhaust", exhaust);
            if (beetle.EngineVapour == null) DirectorSetup.SetReference(beetle, "_engineVapour", vapour);
            if (beetle.Bullets == null) DirectorSetup.SetReference(beetle, "_bullets", bullets);
            return true;
        }

        private static void SetState(SerializedObject exhaust, string state, float length, float width, float brightness)
        {
            var property = exhaust.FindProperty(state);
            property.FindPropertyRelative("_length").floatValue = length;
            property.FindPropertyRelative("_width").floatValue = width;
            property.FindPropertyRelative("_brightness").floatValue = brightness;
        }

        private static Material CopyMaterial(string from, string to, Action<Material> recolour)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(to);
            if (existing != null) return existing;
            var source = AssetDatabase.LoadAssetAtPath<Material>(from);
            if (source == null)
            {
                Debug.LogError($"{to} is copied from {from}, which is missing.");
                return null;
            }
            var copy = new Material(source);
            recolour(copy);
            AssetDatabase.CreateAsset(copy, to);
            return copy;
        }

        private static bool ConnectEngineVapour()
        {
            using var editing = new PrefabUtility.EditPrefabContentsScope(ShipPath);
            var look = editing.prefabContentsRoot.GetComponent<ShipLook>();
            var trail = editing.prefabContentsRoot.transform.Find("Engine Vapour");
            if (look == null || trail == null)
            {
                Debug.LogError($"{ShipPath} needs a Ship Look and an 'Engine Vapour' child " +
                               "(Cylinder Shooter > Player > Set Up Exhaust And Vapour On Ship Prefab).");
                return false;
            }
            var field = new SerializedObject(look).FindProperty("_engineVapour");
            if (field.objectReferenceValue == null)
                DirectorSetup.SetReference(look, "_engineVapour", trail.GetComponent<MeshRenderer>());
            return true;
        }

        private static bool PutOnPrefab(ShipDesign design)
        {
            using var editing = new PrefabUtility.EditPrefabContentsScope(ShipPath);
            var root = editing.prefabContentsRoot;
            if (root.GetComponent<ShipLook>() != null) return true;
            var shatter = root.GetComponent<ShatterOnDestroyed>();
            var exhaust = root.GetComponentInChildren<ThrusterExhaust>(true);
            var old = shatter != null ? new SerializedObject(shatter).FindProperty("_model").objectReferenceValue as Transform : null;
            var right = exhaust != null ? exhaust.transform.parent.Find("Wing Streak Right Emitter") : null;
            var left = exhaust != null ? exhaust.transform.parent.Find("Wing Streak Left Emitter") : null;
            if (old == null || right == null || left == null)
            {
                Debug.LogError($"{ShipPath} needs a ShatterOnDestroyed with a 'Model', an exhaust and wing streaks " +
                               "(Cylinder Shooter > Player > Set Up Exhaust And Vapour On Ship Prefab).");
                return false;
            }
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(design.Model));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, old.parent);
            model.name = "Ship Model";
            foreach (var part in model.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = root.layer;
            var filter = model.GetComponentInChildren<MeshFilter>();
            filter.GetComponent<MeshRenderer>().sharedMaterial = design.Material;
            DirectorSetup.SetReference(shatter, "_model", model.transform);
            DirectorSetup.SetReference(shatter, "_voxelData", design.Voxels);
            Object.DestroyImmediate(old.gameObject);
            exhaust.transform.localPosition = design.Nozzle;
            right.localPosition = design.WingTip;
            left.localPosition = new Vector3(-design.WingTip.x, design.WingTip.y, design.WingTip.z);

            var look = root.AddComponent<ShipLook>();
            DirectorSetup.SetReference(look, "_design", design);
            DirectorSetup.SetReference(look, "_model", filter);
            DirectorSetup.SetReference(look, "_nozzle", exhaust.transform);
            DirectorSetup.SetReference(look, "_rightWingTip", right);
            DirectorSetup.SetReference(look, "_leftWingTip", left);
            return true;
        }
    }
}
