using UnityEngine;

namespace CylinderShooter.Effects
{
    /// <summary>How an enemy lights up when a hit doesn't destroy it.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Effects/Hit Flash Profile")]
    public sealed class HitFlashProfile : ScriptableObject
    {
        [Tooltip("The colour the whole model turns. Alpha = how much of the model's own colour it hides.")]
        [SerializeField] private Color _color = new Color(1f, 0.95f, 0.97f, 0.9f);
        [Tooltip("Seconds until the flash is gone. Keep it under the time between two bullets (about 0.14).")]
        [SerializeField, Min(0.01f)] private float _duration = 0.1f;

        public Color Color => _color;
        public float Duration => _duration;
    }
}
