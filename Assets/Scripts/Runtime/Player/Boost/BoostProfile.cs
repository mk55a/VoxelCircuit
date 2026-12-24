using CylinderShooter.Effects;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// Ramming, the scrap and the size of the gauge. How long the boost lasts, refills and builds up is on ShipTuning. The
    /// colours of the gauge and of the shock cone are on their materials.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Player Boost Profile")]
    public sealed class BoostProfile : ScriptableObject
    {
        [Header("Ramming")]
        [Tooltip("Metres from the ship's centre in which a boosting ship destroys enemies. The ship is 2.2 m long.")]
        [SerializeField, Min(0.1f)] private float _ramRadius = 1.8f;
        [Tooltip("Seconds after a boost in which the ship, still fast, can't be hit and goes on ramming.")]
        [SerializeField, Min(0.05f)] private float _grace = 0.25f;

        [Header("Scrap")]
        [Tooltip("Optional: how the few cubes caught on the shock cone fly on and fall when the boost ends " +
                 "(Tuning/Effects/Debris_Scrap).")]
        [SerializeField] private DebrisProfile _scrapDebris;

        [Header("Gauge")]
        [Tooltip("Radius of the half circle in metres. The ship and the scrap should fit inside; the boost flame reaches past it.")]
        [SerializeField, Min(0.5f)] private float _gaugeRadius = 2.3f;
        [Tooltip("Thickness of the line in metres.")]
        [SerializeField, Min(0.01f)] private float _gaugeLine = 0.07f;

        public float RamRadius => _ramRadius;
        public float Grace => _grace;
        public DebrisProfile ScrapDebris => _scrapDebris;
        public float GaugeRadius => _gaugeRadius;
        public float GaugeLine => _gaugeLine;
    }
}
