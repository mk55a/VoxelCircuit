using CylinderShooter.Combat;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Turns the player's bullet prefab into a plasma bolt that boils off vapour. Replaces the old glowing box and its trail;
    /// existing tuning and material are kept.
    /// </summary>
    public static class BulletSetup
    {
        private const string PrefabPath = ProjectPaths.PrefabsFolder + "/Combat/Bullet.prefab";
        private const string ProfilePath = ProjectPaths.PlayerTuningFolder + "/Bullet_Plasma.asset";
        private const string MaterialPath = ProjectPaths.MaterialsFolder + "/Combat/Bullet_Plasma.mat";

        [MenuItem("Cylinder Shooter/Player/Set Up Plasma Bullets")]
        public static void Run()
        {
            var material = EnemySetupTools.LoadOrCreateMaterial(MaterialPath, "VoxelCircuit/Bolt");
            if (material == null) return;
            var profile = DirectorSetup.LoadOrCreate<BoltVapourProfile>(ProfilePath, out _);
            using (var editing = new PrefabUtility.EditPrefabContentsScope(PrefabPath))
            {
                var root = editing.prefabContentsRoot;
                var bullet = root.GetComponent<Bullet>();
                if (bullet == null)
                {
                    Debug.LogError($"{PrefabPath} needs a Bullet component.");
                    return;
                }
                if (root.GetComponent<BoltVapourRenderer>() == null)
                {
                    if (root.TryGetComponent(out TrailRenderer trail)) Object.DestroyImmediate(trail);
                    for (int i = root.transform.childCount - 1; i >= 0; i--)
                        Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                    var bolt = new GameObject("Bolt");
                    bolt.transform.SetParent(root.transform, false);
                    bolt.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                    var renderer = bolt.AddComponent<MeshRenderer>();
                    EnemyAssetTools.ConfigureUnlitRenderer(renderer, material);
                    var look = root.AddComponent<BoltVapourRenderer>();
                    DirectorSetup.SetReference(look, "_renderer", renderer);
                    DirectorSetup.SetReference(look, "_profile", profile);
                    DirectorSetup.SetReference(bullet, "_look", look);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"The bullets are plasma now. Size and timing: {ProfilePath}. Colours: {MaterialPath}.", profile);
        }
    }
}
