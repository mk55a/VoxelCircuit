using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// How the menu's voxel helix is built: how many cubes, rungs and strays.
    /// These shape the mesh, so after changing them run Cylinder Shooter > UI > Build Menu Helix. The motion and look
    /// (speed, twist, radius, height, colours) are on the Menu_Helix material and can be tuned live.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/UI/Menu Helix Profile")]
    public sealed class MenuHelixProfile : ScriptableObject
    {
        [Tooltip("Cubes along each of the two strands. More = a denser, smoother strand.")]
        [SerializeField, Range(8, 120)] private int _cubesPerStrand = 44;
        [Tooltip("A rung joins the strands after every this many strand cubes. 0 = no rungs.")]
        [SerializeField, Range(0, 10)] private int _rungEvery = 3;
        [Tooltip("Cubes across each rung (not counting the strand cubes at its ends).")]
        [SerializeField, Range(1, 8)] private int _cubesPerRung = 4;
        [Tooltip("Loose cubes drifting round the helix, breaking off and rejoining the strands.")]
        [SerializeField, Range(0, 120)] private int _strays = 36;
        [Tooltip("Seed for the strays' random values: the same seed always builds the same helix.")]
        [SerializeField] private int _seed = 17;

        public int CubesPerStrand => _cubesPerStrand;
        public int RungEvery => _rungEvery;
        public int CubesPerRung => _cubesPerRung;
        public int Strays => _strays;
        public int Seed => _seed;
    }
}
