using UnityEngine;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// Draws one enemy forming out of its own cubes. The mesh holds every visible cube of the model; the shader gathers
    /// them from a small ball round the enemy, so this only passes on how far along it is. Pooled by its
    /// owner (FormingGroups).
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SpawnInEffect : MonoBehaviour
    {
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");

        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _properties;

        /// <summary>Called once by the pool.</summary>
        public void Initialize()
        {
            _filter = GetComponent<MeshFilter>();
            _renderer = GetComponent<MeshRenderer>();
            _properties = new MaterialPropertyBlock();
            gameObject.SetActive(false);
        }

        public void Show(Mesh mesh, Vector3 position, Quaternion rotation)
        {
            _filter.sharedMesh = mesh;
            transform.SetPositionAndRotation(position, rotation);
            SetProgress(0f);
            gameObject.SetActive(true);
        }

        /// <param name="progress">0 = nothing yet, 1 = formed, above 1 = formed and waiting.</param>
        public void SetProgress(float progress)
        {
            _properties.SetFloat(ProgressId, progress);
            _renderer.SetPropertyBlock(_properties);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
