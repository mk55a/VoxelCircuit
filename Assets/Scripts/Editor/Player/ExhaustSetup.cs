using CylinderShooter.Effects;
using CylinderShooter.Ship;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Gives the ship prefab its burning flame and the gas it leaves behind: the engine's vapour and a thin streak from each
    /// wing tip. Only adds what is missing, so sizes and colours that were tuned by hand stay. Every scene with the ship gets it.
    /// </summary>
    public static class ExhaustSetup
    {
        private const string ShipPath = ProjectPaths.PrefabsFolder + "/Player/Ship.prefab";
        // The model's wing tips (Kestrel_Voxels.json): the back edge of the outermost cubes.
        private static readonly Vector3 WingTip = new Vector3(0.6f, -0.2f, -0.8f);

        [MenuItem("Cylinder Shooter/Player/Set Up Exhaust And Vapour On Ship Prefab")]
        public static void Run()
        {
            var vapour = LoadOrCreateMaterial("Exhaust_Vapour", null);
            var streak = LoadOrCreateMaterial("Wing_Streak", m =>
            {
                m.SetColor("_HotColor", new Color(0.55f, 0.85f, 1f));
                m.SetColor("_ColdColor", new Color(0.5f, 0.62f, 0.75f));
                m.SetFloat("_Opacity", 0.3f);
                m.SetFloat("_Threads", 0f);
                m.SetFloat("_Lumps", 0.9f);
            });
            if (vapour == null || streak == null) return;
            var engineProfile = DirectorSetup.LoadOrCreate<VapourProfile>(ProjectPaths.PlayerTuningFolder + "/Vapour_Engine.asset", out _);
            var wingProfile = DirectorSetup.LoadOrCreate<VapourProfile>(ProjectPaths.PlayerTuningFolder + "/Vapour_WingTips.asset", out bool isNew);
            if (isNew)
            {
                var so = new SerializedObject(wingProfile);
                so.FindProperty("_lifetime").floatValue = 0.3f;
                so.FindProperty("_ejectSpeed").floatValue = 0f;
                so.FindProperty("_turbulence").floatValue = 0.3f;
                so.FindProperty("_startWidth").floatValue = 0.03f;
                so.FindProperty("_endWidth").floatValue = 0.1f;
                so.FindProperty("_coldStrength").floatValue = 0.35f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            using (var editing = new PrefabUtility.EditPrefabContentsScope(ShipPath))
            {
                var ship = editing.prefabContentsRoot.GetComponent<ShipController>();
                var exhaust = editing.prefabContentsRoot.GetComponentInChildren<ThrusterExhaust>(true);
                var flame = exhaust != null
                    ? new SerializedObject(exhaust).FindProperty("_flameRenderer").objectReferenceValue as Renderer : null;
                if (ship == null || flame == null)
                {
                    Debug.LogError($"{ShipPath} needs a ShipController and a ThrusterExhaust with a 'Flame Renderer'.");
                    return;
                }
                // The shader draws the flame itself; the stepped blocks of the old mesh would draw it six times.
                flame.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                var model = exhaust.transform.parent;
                AddTrail(ship, "Engine Vapour", exhaust.transform, new Vector3(0f, 0f, -0.1f), engineProfile, vapour);
                AddTrail(ship, "Wing Streak Right", model, WingTip, wingProfile, streak);
                AddTrail(ship, "Wing Streak Left", model, new Vector3(-WingTip.x, WingTip.y, WingTip.z), wingProfile, streak);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("The ship's exhaust and vapour are ready. Flame: Kestrel_Exhaust and Exhaust_Flame. Gas left behind: " +
                      "Vapour_Engine, Vapour_WingTips and the materials Exhaust_Vapour, Wing_Streak.");
        }

        /// <summary>The trail sits next to the model, not in it: the gas has to stay when the ship is destroyed.</summary>
        private static void AddTrail(ShipController ship, string name, Transform emitterParent, Vector3 emitterPosition,
            VapourProfile profile, Material material)
        {
            if (ship.transform.Find(name) != null) return;
            var emitter = new GameObject(name + " Emitter");
            emitter.transform.SetParent(emitterParent, false);
            emitter.transform.localPosition = emitterPosition;

            var trail = new GameObject(name);
            trail.transform.SetParent(ship.transform, false);
            trail.AddComponent<MeshFilter>();
            EnemyAssetTools.ConfigureUnlitRenderer(trail.AddComponent<MeshRenderer>(), material);
            var component = trail.AddComponent<VapourTrailRenderer>();
            DirectorSetup.SetReference(component, "_thrusterSource", ship);
            DirectorSetup.SetReference(component, "_emitter", emitter.transform);
            DirectorSetup.SetReference(component, "_profile", profile);
        }

        private static Material LoadOrCreateMaterial(string name, System.Action<Material> setUp)
        {
            string path = $"{ProjectPaths.MaterialsFolder}/Player/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var shader = Shader.Find("VoxelCircuit/Vapour");
            if (shader == null)
            {
                Debug.LogError("Shader 'VoxelCircuit/Vapour' not found (Assets/Art/Shaders).");
                return null;
            }
            material = new Material(shader);
            setUp?.Invoke(material);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
