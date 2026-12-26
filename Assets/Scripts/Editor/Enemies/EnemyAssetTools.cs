using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// The steps every voxel enemy's setup shares: import settings for its generated model and textures, and a toon
    /// material that matches the other enemies. Existing materials are never changed.
    /// </summary>
    internal static class EnemyAssetTools
    {
        private const string ChaserMaterialPath = ProjectPaths.MaterialsFolder + "/Enemies/Chaser_Toon.mat";

        /// <summary>The layer the outline is drawn for.</summary>
        internal static int GameplayLayer
        {
            get
            {
                int layer = LayerMask.NameToLayer("Gameplay");
                return layer < 0 ? 6 : layer;
            }
        }

        /// <summary>For effects made of light: no shadows, no probes.</summary>
        internal static void ConfigureUnlitRenderer(MeshRenderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>Sharp palette squares: no smoothing, no compression, no smaller copies.</summary>
        internal static void ConfigurePixelTexture(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return;
            bool changed = false;
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (changed) importer.SaveAndReimport();
        }

        /// <summary>A copy of the Chaser's toon material (same rim, outline and bands) with this enemy's textures.</summary>
        internal static Material LoadOrCreateToonMaterial(string path, string palettePath, string emissionPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var chaser = AssetDatabase.LoadAssetAtPath<Material>(ChaserMaterialPath);
            if (chaser == null)
            {
                Debug.LogError($"{path} is copied from {ChaserMaterialPath}, which is missing.");
                return null;
            }
            var material = new Material(chaser);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(palettePath));
            material.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(emissionPath));
            material.SetColor("_EmissionColor", new Color(0.6f, 0.45f, 0.25f));
            ProjectPaths.EnsureFolder(ProjectPaths.FolderOf(path));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Makes the imported model use the toon material instead of its own.</summary>
        internal static void ConfigureModel(string path, string materialName, Material material)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer) return;
            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), materialName);
            importer.GetExternalObjectMap().TryGetValue(id, out var current);
            bool changed = current != material || importer.importCameras || importer.importLights ||
                           importer.addCollider;
            if (!changed) return;
            importer.AddRemap(id, material);
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.SaveAndReimport();
        }
    }
}
