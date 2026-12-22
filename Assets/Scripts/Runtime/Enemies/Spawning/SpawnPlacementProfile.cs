using CylinderShooter.Arena;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>Where the spawner may put a group so it arrives out of the player's sight, and apart from other groups.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Director/Spawn Placement")]
    public sealed class SpawnPlacementProfile : ScriptableObject
    {
        [Tooltip("Extra margin outside the screen edge, as a fraction of the screen width, so nothing pops in at the edge.")]
        [SerializeField, Min(0f)] private float _viewportMargin = 0.02f;
        [Tooltip("Off (default): a group arrives just past the edge of the screen as it is right now, so enemies close in " +
                 "from nearby. On: it must also be outside the wider boost view. The ring never leaves that wider view, " +
                 "so every group then falls back to Hidden Beyond Distance, about a quarter of the ring away.")]
        [SerializeField] private bool _hideFromBoostView;
        [Tooltip("Points at least this far from the camera, in metres, count as hidden (lost in the fog behind the glass " +
                 "arena). 0 = only off-screen points count.")]
        [SerializeField, Min(0f)] private float _hiddenBeyondDistance = 102f;
        [Tooltip("How many places around half the cylinder are tried when looking for a hidden spot. More = finer, slower.")]
        [SerializeField, Range(16, 1024)] private int _searchSteps = 256;
        [Tooltip("Metres a new group's centre keeps from groups already in the arena at a similar height, so groups " +
                 "don't arrive on top of each other.")]
        [SerializeField, Min(0f)] private float _groupSpacing = 12f;

        [Tooltip("The arena's border (Assets/Tuning/World/ArenaBorderProfile). Tells enemies that stand on the base ring " +
                 "(e.g. the Lancer) how high its deck is. Not needed for enemies that fly.")]
        [SerializeField] private ArenaBorderProfile _arenaBorder;

        public float ViewportMargin => _viewportMargin;
        public bool HideFromBoostView => _hideFromBoostView;
        public float HiddenBeyondDistance => _hiddenBeyondDistance;
        public int SearchSteps => _searchSteps;
        public float GroupSpacing => _groupSpacing;
        public ArenaBorderProfile ArenaBorder => _arenaBorder;
    }
}
