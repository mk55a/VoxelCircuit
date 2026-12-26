using CylinderShooter.Arena;
using CylinderShooter.Effects;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>How close groups appear, how far apart they keep, and how they materialise.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Director/Spawn Placement")]
    public sealed class SpawnPlacementProfile : ScriptableObject
    {
        [Header("How close (metres along the ring)")]
        [Tooltip("From the edge of the normal screen to the nearest member of a new group. The boost view is wider, so " +
                 "during a boost groups may appear on screen. Negative = appear on screen.")]
        [SerializeField] private float _edgeMargin = 1f;
        [Tooltip("The nearest member is never closer to the ship than this, whatever the camera shows. The screen edge " +
                 "is about 18 m from the ship when the camera is centred.")]
        [SerializeField, Min(0f)] private float _minDistanceFromPlayer = 15f;
        [Tooltip("0 to 1: how much a group allows for the ship's movement while it forms. 1 = it is just off-screen when it " +
                 "wakes up, so it forms further ahead of a ship flying towards it. 0 = it is just off-screen when it starts " +
                 "forming, and a fast ship has passed it before it wakes up.")]
        [SerializeField, Range(0f, 1f)] private float _leadShip = 1f;
        [Tooltip("When another group is in the way, a group may appear this much further out. If that isn't enough it " +
                 "waits until there is room, so nothing ever appears far away.")]
        [SerializeField, Min(0f)] private float _maxExtraDistance = 10f;
        [Tooltip("Empty space kept between two groups, sideways or in height.")]
        [SerializeField, Min(0f)] private float _groupGap = 2.5f;

        [Header("Materialising")]
        [Tooltip("How enemies form out of cubes before they wake up (Assets/Tuning/Effects/SpawnIn_Enemy). Empty = they " +
                 "are there at once.")]
        [SerializeField] private SpawnInProfile _spawnIn;

        [Header("Arena")]
        [Tooltip("The arena's border (Assets/Tuning/World/ArenaBorderProfile). Tells enemies that stand on the base ring " +
                 "(e.g. the Lancer) how high its deck is. Not needed for enemies that fly.")]
        [SerializeField] private ArenaBorderProfile _arenaBorder;

        public float EdgeMargin => _edgeMargin;
        public float MinDistanceFromPlayer => _minDistanceFromPlayer;
        public float LeadShip => _leadShip;
        public float MaxExtraDistance => _maxExtraDistance;
        public float GroupGap => _groupGap;
        public SpawnInProfile SpawnIn => _spawnIn;
        public ArenaBorderProfile ArenaBorder => _arenaBorder;
    }
}
