using CylinderShooter.Effects;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Makes the explosions of killed enemies and connects them through the pulse all enemies share: a fireball when shot, blue
    /// plasma when rammed, and a bigger fireball for the Bomber's blast. Existing values are kept, so it is safe to run
    /// again. No scene or prefab is touched.
    /// </summary>
    public static class KillExplosionSetup
    {
        private const string Folder = ProjectPaths.TuningFolder + "/Effects/";
        private const string VfxMaterials = ProjectPaths.MaterialsFolder + "/VFX/";
        private const string MeshPath = "Assets/Art/VFX/Burst_Squares.asset";
        private const int Squares = 41;         // as many as the shaders can use

        [MenuItem("Cylinder Shooter/Enemies/Set Up Kill Explosions")]
        public static void Run()
        {
            var kill = AssetDatabase.LoadAssetAtPath<PulseProfile>(Folder + "Pulse_Vaporize.asset");
            var blast = AssetDatabase.LoadAssetAtPath<PulseProfile>(Folder + "Pulse_Blast.asset");
            var debris = AssetDatabase.LoadAssetAtPath<DebrisProfile>(Folder + "Debris_Chaser.asset");
            if (kill == null || blast == null || debris == null)
            {
                Debug.LogError($"{Folder} needs Pulse_Vaporize, Pulse_Blast and Debris_Chaser.");
                return;
            }
            var fire = Material("Enemy_Explosion", "VoxelCircuit/Enemy Explosion");
            var plasma = Material("Plasma_Burst", "VoxelCircuit/Plasma Burst");
            if (fire == null || plasma == null) return;
            var mesh = LoadOrBakeMesh();
            var shot = Burst("Explosion_Kill", fire, mesh, 0.5f, 1f, 0.6f);
            // The fireball is 1.1 x Size: this makes it end where the blast stops hurting.
            var mine = Burst("Explosion_Blast", fire, mesh, 0.7f, 0.91f, 0f);
            var ram = Burst("Plasma_Ram", plasma, mesh, 0.5f, 1f, 0.7f);

            var rammed = DirectorSetup.LoadOrCreate<PulseProfile>(Folder + "Pulse_Ram.asset", out bool isNew);
            if (isNew) UseOnly(rammed, ram);
            if (Get(kill, "_rammed") == null)
            {
                UseOnly(kill, shot);
                DirectorSetup.SetReference(kill, "_rammed", rammed);
                var so = new SerializedObject(debris);
                so.FindProperty("_shotForce").floatValue = 2.2f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (Get(blast, "_burst") == null) UseOnly(blast, mine);
            AssetDatabase.SaveAssets();
            Debug.Log($"Shot enemies explode, rammed ones burst into plasma. Look: {VfxMaterials}. Time and size: {Folder}.", shot);
        }

        private static Material Material(string name, string shader)
        {
            var material = EnemySetupTools.LoadOrCreateMaterial($"{VfxMaterials}{name}.mat", shader);
            if (material == null) return null;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static BurstProfile Burst(string name, Material material, Mesh mesh, float seconds, float size, float push)
        {
            var burst = DirectorSetup.LoadOrCreate<BurstProfile>($"{Folder}{name}.asset", out bool isNew);
            DirectorSetup.SetReference(burst, "_material", material);
            DirectorSetup.SetReference(burst, "_mesh", mesh);
            if (!isNew) return burst;
            var so = new SerializedObject(burst);
            so.FindProperty("_seconds").floatValue = seconds;
            so.FindProperty("_size").floatValue = size;
            so.FindProperty("_push").floatValue = push;
            so.ApplyModifiedPropertiesWithoutUndo();
            return burst;
        }

        /// <summary>The burst alone: no flash, ring or sparks.</summary>
        private static void UseOnly(PulseProfile pulse, BurstProfile burst)
        {
            var so = new SerializedObject(pulse);
            so.FindProperty("_burst").objectReferenceValue = burst;
            so.FindProperty("_flashSize").floatValue = 0f;
            so.FindProperty("_ringSize").floatValue = 0f;
            so.FindProperty("_sparkCount").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Object Get(Object target, string field) =>
            new SerializedObject(target).FindProperty(field).objectReferenceValue;

        /// <summary>Loose squares, numbered in z. The shaders decide what each one is and move it.</summary>
        private static Mesh LoadOrBakeMesh()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (mesh != null) return mesh;
            var vertices = new Vector3[Squares * 4];
            var triangles = new int[Squares * 6];
            for (int i = 0; i < Squares; i++)
            {
                int v = i * 4, t = i * 6;
                vertices[v] = new Vector3(-1f, -1f, i);
                vertices[v + 1] = new Vector3(-1f, 1f, i);
                vertices[v + 2] = new Vector3(1f, 1f, i);
                vertices[v + 3] = new Vector3(1f, -1f, i);
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
            mesh = new Mesh { name = "Burst_Squares", indexFormat = IndexFormat.UInt16, vertices = vertices, triangles = triangles };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, MeshPath);
            return mesh;
        }
    }
}
