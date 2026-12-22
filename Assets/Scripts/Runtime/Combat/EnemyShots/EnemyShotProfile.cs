using UnityEngine;

namespace CylinderShooter.Combat
{
    /// <summary>How one kind of enemy shot flies. Its colours are on the shot prefab's material.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Enemies/Enemy Shot Profile")]
    public sealed class EnemyShotProfile : ScriptableObject
    {
        [Tooltip("Metres per second. Slow shots stay in the way longer: they are obstacles more than bullets. The ship cruises at 22 and climbs at 12.")]
        [SerializeField, Min(0.1f)] private float _speed = 4f;
        [Tooltip("Metres it flies in total. Range / speed = the seconds it stays in the way. The flight area is 12 m tall.")]
        [SerializeField, Min(0.1f)] private float _range = 12f;
        [Tooltip("The last metres of its range, over which it breaks up. It is harmless from the start of the fade.")]
        [SerializeField, Min(0f)] private float _fadeDistance = 2.5f;
        [Tooltip("Radius that hurts, in metres. A little smaller than what is drawn, so near misses feel fair.")]
        [SerializeField, Min(0.01f)] private float _hitRadius = 0.25f;
        [Tooltip("Radius that is drawn, in metres.")]
        [SerializeField, Min(0.05f)] private float _visualRadius = 0.35f;

        public float Speed => _speed;
        public float Range => _range;
        public float FadeDistance => Mathf.Min(_fadeDistance, _range);
        public float HitRadius => _hitRadius;
        public float VisualRadius => _visualRadius;
    }
}
