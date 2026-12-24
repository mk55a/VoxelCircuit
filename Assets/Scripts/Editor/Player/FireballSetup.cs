using CylinderShooter.Core;
using CylinderShooter.Effects;
using CylinderShooter.Ship;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Bakes the lumpy 3D pattern the death fireball is made of and gives it to the Death Blast material. Needed once; run it
    /// again only after changing <see cref="BillowNoise"/>. Also gives the death prefab its burning pieces.
    /// </summary>
    public static class FireballSetup
    {
        private const string NoisePath = "Assets/Art/VFX/Fireball_Noise.asset";
        private const int Size = 64;

        [MenuItem("Cylinder Shooter/Player/Bake Fireball Noise")]
        public static void Run()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.DeathBlastMaterial);
            if (material == null)
            {
                Debug.LogError($"{ProjectPaths.DeathBlastMaterial} is missing: 'Add HUD To Open Scene' makes it.");
                return;
            }
            AssignNoise(material, rebake: true);
            AssetDatabase.SaveAssets();
            Debug.Log($"The fireball noise is ready: {NoisePath}, used by {ProjectPaths.DeathBlastMaterial}.");
        }

        /// <summary>Only adds what is missing, so tuned assets stay. Every scene with the prefab gets the pieces.</summary>
        [MenuItem("Cylinder Shooter/Player/Add Burning Pieces To Death Prefab")]
        public static void AddFragments()
        {
            const string materialPath = ProjectPaths.MaterialsFolder + "/VFX/Blast_Fragment.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                var shader = Shader.Find("VoxelCircuit/Vapour");
                if (shader == null)
                {
                    Debug.LogError("Shader 'VoxelCircuit/Vapour' not found (Assets/Art/Shaders).");
                    return;
                }
                material = new Material(shader);
                material.SetColor("_SourceColor", new Color(1.6f, 1.1f, 0.4f));
                material.SetColor("_HotColor", new Color(3.4f, 1.1f, 0.09f));
                material.SetColor("_ColdColor", new Color(1.3f, 0.2f, 0.015f));
                material.SetFloat("_Opacity", 1f);
                material.SetFloat("_Cover", 0f);
                material.SetFloat("_Threads", 4f);
                material.SetFloat("_Lumps", 1f);
                material.SetFloat("_Cooling", 0.7f);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            var profile = DirectorSetup.LoadOrCreate<VapourProfile>(ProjectPaths.PlayerTuningFolder + "/Vapour_BlastFragment.asset", out bool isNew);
            if (isNew)
            {
                var so = new SerializedObject(profile);
                so.FindProperty("_lifetime").floatValue = 0.42f;
                so.FindProperty("_spacing").floatValue = 0.3f;
                so.FindProperty("_ejectSpeed").floatValue = 0f;
                so.FindProperty("_turbulence").floatValue = 1.8f;
                so.FindProperty("_drag").floatValue = 3f;
                so.FindProperty("_startWidth").floatValue = 1.05f;
                so.FindProperty("_endWidth").floatValue = 0.4f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            using (var editing = new PrefabUtility.EditPrefabContentsScope(ProjectPaths.PlayerDeathPrefab))
            {
                var root = editing.prefabContentsRoot;
                var sequence = root.GetComponent<PlayerDeathSequence>();
                if (sequence == null)
                {
                    Debug.LogError($"{ProjectPaths.PlayerDeathPrefab} needs a PlayerDeathSequence.");
                    return;
                }
                if (root.GetComponent<BlastFragments>() == null)
                {
                    var fragments = root.AddComponent<BlastFragments>();
                    var so = new SerializedObject(fragments);
                    so.FindProperty("_trailProfile").objectReferenceValue = profile;
                    var trails = so.FindProperty("_trails");
                    trails.arraySize = 5;
                    for (int i = 0; i < trails.arraySize; i++)
                    {
                        var piece = new GameObject($"Burning Piece {i + 1}");
                        piece.transform.SetParent(root.transform, false);
                        piece.AddComponent<MeshFilter>();
                        var renderer = piece.AddComponent<MeshRenderer>();
                        EnemyAssetTools.ConfigureUnlitRenderer(renderer, material);
                        renderer.enabled = false;
                        trails.GetArrayElementAtIndex(i).objectReferenceValue = renderer;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                    DirectorSetup.SetReference(sequence, "_fragments", fragments);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("The death prefab's burning pieces are ready. Number and flight: DeathProfile. Trails: Vapour_BlastFragment " +
                      "and the material Blast_Fragment.");
        }

        public static void AssignNoise(Material material, bool rebake = false)
        {
            var noise = AssetDatabase.LoadAssetAtPath<Texture3D>(NoisePath);
            if (noise == null)
            {
                noise = new Texture3D(Size, Size, Size, TextureFormat.R8, false)
                {
                    name = "Fireball_Noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear
                };
                Fill(noise);
                AssetDatabase.CreateAsset(noise, NoisePath);
                // The object just saved is not the one on disk; a material pointing at it would end up with an empty field.
                AssetDatabase.SaveAssets();
                noise = AssetDatabase.LoadAssetAtPath<Texture3D>(NoisePath);
            }
            else if (rebake)
            {
                Fill(noise);
                EditorUtility.SetDirty(noise);
            }
            material.SetTexture("_Noise", noise);
            EditorUtility.SetDirty(material);
        }

        private static void Fill(Texture3D noise)
        {
            var values = new byte[Size * Size * Size];
            for (int z = 0, i = 0; z < Size; z++)
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++, i++)
                values[i] = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(
                    BillowNoise.Sample((x + 0.5f) / Size, (y + 0.5f) / Size, (z + 0.5f) / Size)));
            noise.SetPixelData(values, 0);
            noise.Apply(false);
        }
    }
}
