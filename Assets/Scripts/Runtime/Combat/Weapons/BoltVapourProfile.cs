using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Combat
{
    /// <summary>
    /// Size and timing of the player's plasma bolts. Only the look: damage, speed, range and hit radius are on WeaponTuning.
    /// Colours are on the material. Each ship can have its own (Bullets on its Ship Design).
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Bolt Vapour Profile")]
    public sealed class BoltVapourProfile : ScriptableObject, IBoltVapourSettings
    {
        [Tooltip("Colours of the bolt (Materials/Combat). Empty = the material on the Bullet prefab.")]
        [SerializeField] private Material _material;

        [Header("The bolt")]
        [Tooltip("Half the thickness of the white-hot bolt, in metres.")]
        [SerializeField, Min(0.01f)] private float _radius = 0.075f;
        [Tooltip("Length of the hot part, in metres.")]
        [SerializeField, Min(0.1f)] private float _bodyLength = 1f;

        [Header("Gas that boils off while it flies")]
        [Tooltip("Seconds until that gas is gone. Seconds x bullet speed = metres of trail: 0.07 at 60 m/s = 4.2 m. Bullets are " +
                 "about 8.5 m apart, so above 0.14 the trails run into one long line.")]
        [SerializeField, Min(0.01f)] private float _trailSeconds = 0.07f;
        [Tooltip("How wide the gas has spread when it is gone, in metres. With twin shots the bolts are 0.9 m apart.")]
        [SerializeField, Min(0.05f)] private float _trailWidth = 0.32f;

        [Header("Turning into vapour where it ends (a hit, or the end of its range)")]
        [Tooltip("Seconds until the vapour is gone.")]
        [SerializeField, Min(0.01f)] private float _vaporiseSeconds = 0.24f;
        [Tooltip("How far the vapour spreads from where the bolt ended, in metres.")]
        [SerializeField, Min(0.05f)] private float _puffRadius = 0.4f;

        public Material Material => _material;
        public float Radius => _radius;
        public float BodyLength => _bodyLength;
        public float TrailSeconds => _trailSeconds;
        public float TrailWidth => _trailWidth;
        public float VaporiseSeconds => _vaporiseSeconds;
        public float PuffRadius => _puffRadius;
    }
}
