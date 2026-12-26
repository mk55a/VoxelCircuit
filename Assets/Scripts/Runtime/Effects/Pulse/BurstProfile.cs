using UnityEngine;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// A small explosion, drawn completely by its shader: blue plasma for rammed enemies, a fireball for shot ones. Colours
    /// and shape are on the material; the sizes there are multiples of what was destroyed, so it fits every enemy.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Effects/Burst Profile")]
    public sealed class BurstProfile : ScriptableObject
    {
        [Tooltip("Colours and shape (e.g. Materials/VFX/Enemy_Explosion). 'Enable GPU Instancing' must be on.")]
        [SerializeField] private Material _material;
        [Tooltip("The baked squares the shader moves (Art/VFX/Burst_Squares).")]
        [SerializeField] private Mesh _mesh;
        [Tooltip("Seconds until the last of it is gone. Short = out of the player's way.")]
        [SerializeField, Min(0.05f)] private float _seconds = 0.5f;
        [Tooltip("Makes the whole burst bigger or smaller. 1 = the material's sizes.")]
        [SerializeField, Min(0.05f)] private float _size = 1f;
        [Tooltip("How strongly it is blown away from the player, along the shot. 0 = evenly to all sides.")]
        [SerializeField, Range(0f, 2f)] private float _push = 0.7f;
        [Tooltip("At most this many at once. One more replaces the oldest.")]
        [SerializeField, Range(1, 200)] private int _maxAtOnce = 48;

        public Material Material => _material;
        public Mesh Mesh => _mesh;
        public float Seconds => _seconds;
        public float Size => _size;
        public float Push => _push;
        public int MaxAtOnce => _maxAtOnce;
        public bool IsComplete => _material != null && _mesh != null && _material.enableInstancing;
    }
}
