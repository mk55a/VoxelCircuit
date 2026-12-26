using CylinderShooter.Effects;
using CylinderShooter.Ship;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Lets the death prefab show the next ship forming out of its cubes. Run it again after changing the ship's model:
    /// it bakes the cubes again and only adds what is missing otherwise.
    /// </summary>
    public static class ShipReformingSetup
    {
        private const string ShipPath = ProjectPaths.PrefabsFolder + "/Player/Ship.prefab";
        private const string MeshPath = "Assets/Art/Ships/Ship_SpawnIn.asset";
        private const string MaterialPath = ProjectPaths.MaterialsFolder + "/VFX/Ship_Spawn_In.mat";
        private const float GatherRadius = 3f;

        [MenuItem("Cylinder Shooter/Player/Set Up Ship Re-Forming")]
        public static void Run()
        {
            var ship = AssetDatabase.LoadAssetAtPath<GameObject>(ShipPath);
            if (ship == null)
            {
                Debug.LogError($"{ShipPath} is missing.");
                return;
            }
            // Every ship design has its own cubes; this mesh is only for a ship without a Ship Look.
            ShipDesignSetup.BakeFormingShapes();
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (mesh == null) mesh = SpawnInSetup.Bake(ship, MeshPath, GatherRadius + 2f);
            if (mesh == null) return;
            bool isNew = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) == null;
            var material = EnemySetupTools.LoadOrCreateMaterial(MaterialPath, "VoxelCircuit/Spawn In");
            if (material == null) return;
            if (isNew)
            {
                // The player's cyan; the enemies' version is magenta.
                material.SetColor("_GlowColor", new Color(0.25f, 1.4f, 2.4f));
                material.SetColor("_FlashColor", new Color(0.8f, 1.4f, 1.8f));
                material.SetFloat("_GatherRadius", GatherRadius);
                material.SetFloat("_Swirl", 0.6f);
            }
            AssetDatabase.SaveAssets();

            using (var editing = new PrefabUtility.EditPrefabContentsScope(ProjectPaths.PlayerDeathPrefab))
            {
                var root = editing.prefabContentsRoot;
                var sequence = root.GetComponent<PlayerDeathSequence>();
                if (sequence == null)
                {
                    Debug.LogError($"{ProjectPaths.PlayerDeathPrefab} needs a PlayerDeathSequence.");
                    return;
                }
                if (root.GetComponent<ShipReforming>() == null)
                {
                    var child = new GameObject("Forming Ship");
                    child.transform.SetParent(root.transform, false);
                    child.AddComponent<MeshFilter>();
                    EnemyAssetTools.ConfigureUnlitRenderer(child.AddComponent<MeshRenderer>(), material);
                    var reforming = root.AddComponent<ShipReforming>();
                    DirectorSetup.SetReference(reforming, "_effect", child.AddComponent<SpawnInEffect>());
                    DirectorSetup.SetReference(reforming, "_shape", mesh);
                    DirectorSetup.SetReference(sequence, "_reforming", reforming);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"The next ship forms out of its cubes. How long: Form Seconds on DeathProfile. Look: {MaterialPath}.");
        }
    }
}
