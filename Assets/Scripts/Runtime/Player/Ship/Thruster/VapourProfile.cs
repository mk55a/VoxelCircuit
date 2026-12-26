using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Effects
{
    /// <summary>One kind of trail in the air, e.g. the engine's vapour or the thin streaks from the wing tips.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Effects/Vapour Profile")]
    public sealed class VapourProfile : ScriptableObject, IVapourSettings
    {
        [Header("Life")]
        [Tooltip("Seconds until the gas has cooled down and is gone. At boost speed (40 m/s) 0.5 s is a trail of 20 m.")]
        [SerializeField, Range(0.05f, 2f)] private float _lifetime = 0.55f;
        [Tooltip("Metres between two puffs. Smaller = smoother in turns, but more work.")]
        [SerializeField, Range(0.2f, 2f)] private float _spacing = 0.35f;

        [Header("Physics")]
        [Tooltip("Metres per second with which the gas is thrown backward. The air then stops it.")]
        [SerializeField, Min(0f)] private float _ejectSpeed = 9f;
        [Tooltip("Highest speed sideways in metres per second. Makes the trail billow and drift apart.")]
        [SerializeField, Min(0f)] private float _turbulence = 1.6f;
        [Tooltip("How quickly the air stops the gas, per second. 4 = nearly still after half a second.")]
        [SerializeField, Min(0.01f)] private float _drag = 4f;

        [Header("Size")]
        [Tooltip("Metres, at the ship.")]
        [SerializeField, Min(0.01f)] private float _startWidth = 0.35f;
        [Tooltip("Metres, when the gas is gone.")]
        [SerializeField, Min(0.01f)] private float _endWidth = 1.3f;

        [Header("Amount")]
        [Tooltip("How much gas there is at the start of a boost, compared to full build-up (1).")]
        [SerializeField, Range(0f, 1f)] private float _coldStrength = 0.55f;

        public float Lifetime => _lifetime;
        public float Spacing => _spacing;
        public float EjectSpeed => _ejectSpeed;
        public float Turbulence => _turbulence;
        public float Drag => _drag;
        public float StartWidth => _startWidth;
        public float EndWidth => _endWidth;
        public float ColdStrength => _coldStrength;
    }
}
