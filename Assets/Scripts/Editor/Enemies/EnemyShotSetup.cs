using CylinderShooter.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>The shot prefab and the scene's shot pool, shared by every enemy that shoots. Only adds what is missing.</summary>
    internal static class EnemyShotSetup
    {
        internal const string MaterialPath = ProjectPaths.MaterialsFolder + "/Combat/Enemy_Shot.mat";
        /// <summary>Enough for the spawn test level's Spitters and Gunners all shooting at once.</summary>
        private const int MinPrewarm = 64;

        internal static EnemyShot LoadOrCreatePrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<EnemyShot>(ProjectPaths.EnemyShotPrefab);
            if (existing != null) return existing;
            var material = EnemySetupTools.LoadOrCreateMaterial(MaterialPath, "VoxelCircuit/Enemy Shot");
            if (material == null) return null;
            var root = new GameObject("EnemyShot");
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                EnemyAssetTools.ConfigureUnlitRenderer(root.AddComponent<MeshRenderer>(), material);
                root.AddComponent<EnemyShot>();
                return PrefabUtility.SaveAsPrefabAsset(root, ProjectPaths.EnemyShotPrefab).GetComponent<EnemyShot>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        internal static void AddPool(GameInstaller installer, EnemyShot prefab)
        {
            var pool = Object.FindFirstObjectByType<EnemyShotPool>(FindObjectsInactive.Include);
            if (pool == null)
            {
                var go = new GameObject("Enemy Shot Pool");
                Undo.RegisterCreatedObjectUndo(go, "Add Enemy Shot Pool");
                pool = Undo.AddComponent<EnemyShotPool>(go);
                DirectorSetup.SetReference(pool, "_prefab", prefab);
            }
            var so = new SerializedObject(pool);
            var prewarm = so.FindProperty("_prewarm");
            if (prewarm.intValue < MinPrewarm) prewarm.intValue = MinPrewarm;
            so.ApplyModifiedProperties();
            DirectorSetup.SetReference(installer, "_enemyShots", pool);
            EditorSceneManager.MarkSceneDirty(installer.gameObject.scene);
        }
    }
}
