using System.IO;
using CylinderShooter.Ship;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Photographs every ship design for the game over screen: the real model and material, in an empty scene of its own,
    /// always from the same place, so a new or changed ship only needs this menu item. A picture costs the game nothing,
    /// where a second camera filming the model would cost a render every frame.
    /// </summary>
    public static class ShipPortraits
    {
        private const int Width = 1200;
        private const int Height = 640;
        private const float Yaw = 26f;              // degrees turned toward the nose
        private const float Pitch = 14f;            // degrees from above
        private const float Distance = 10f;
        private const float FieldOfView = 7.6f;     // fits a ship of 2.2 m with some air

        [MenuItem("Cylinder Shooter/Player/Take Ship Portraits")]
        public static void Run()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ShipDesign"))
            {
                var design = AssetDatabase.LoadAssetAtPath<ShipDesign>(AssetDatabase.GUIDToAssetPath(guid));
                if (design.Model == null || design.Material == null)
                {
                    Debug.LogError($"'{design.name}' has no Model or Material, so there is nothing to photograph.", design);
                    continue;
                }
                string path = $"{ProjectPaths.FolderOf(AssetDatabase.GetAssetPath(design.Model))}/{design.name}_Portrait.png";
                File.WriteAllBytes(path, Photograph(design));
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
                DirectorSetup.SetReference(design, "_portrait", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Every ship has a new portrait next to its model.");
        }

        private static byte[] Photograph(ShipDesign design)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 8);
            try
            {
                var ship = new GameObject("Ship", typeof(MeshFilter), typeof(MeshRenderer));
                ship.GetComponent<MeshFilter>().sharedMesh = design.Model;
                ship.GetComponent<MeshRenderer>().sharedMaterial = design.Material;
                var sun = new GameObject("Sun", typeof(Light));
                sun.GetComponent<Light>().type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(50f, 215f, 0f);
                var eye = new GameObject("Camera", typeof(Camera));
                foreach (var thing in new[] { ship, sun, eye }) EditorSceneManager.MoveGameObjectToScene(thing, scene);

                // The nose is +Z and must point to the left of the picture, so the camera stands on its left:
                // from +X the nose would be on the right.
                var from = Quaternion.Euler(0f, Yaw, 0f) * Vector3.left;
                from = (from + Vector3.up * Mathf.Tan(Pitch * Mathf.Deg2Rad)).normalized;
                Vector3 middle = design.Model.bounds.center;
                eye.transform.SetPositionAndRotation(middle + from * Distance, Quaternion.LookRotation(-from, Vector3.up));
                var camera = eye.GetComponent<Camera>();
                camera.scene = scene;
                camera.fieldOfView = FieldOfView;
                camera.nearClipPlane = 1f;
                camera.farClipPlane = Distance * 2f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.targetTexture = target;

                // The camera doesn't write how see-through a pixel is. Photographed on black and on white, the difference tells.
                var onBlack = Shoot(camera, target, Color.black);
                var onWhite = Shoot(camera, target, Color.white);
                var picture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                for (int i = 0; i < onBlack.Length; i++)
                {
                    float alpha = Mathf.Clamp01(1f - (onWhite[i].g - onBlack[i].g));
                    onBlack[i] = alpha <= 0.004f ? Color.clear
                        : new Color(onBlack[i].r / alpha, onBlack[i].g / alpha, onBlack[i].b / alpha, alpha);
                }
                picture.SetPixels(onBlack);
                byte[] png = picture.EncodeToPNG();
                Object.DestroyImmediate(picture);
                return png;
            }
            finally
            {
                RenderTexture.ReleaseTemporary(target);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static Color[] Shoot(Camera camera, RenderTexture target, Color background)
        {
            camera.backgroundColor = background;
            camera.Render();
            var before = RenderTexture.active;
            RenderTexture.active = target;
            var read = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = before;
            var pixels = read.GetPixels();
            Object.DestroyImmediate(read);
            return pixels;
        }
    }
}
