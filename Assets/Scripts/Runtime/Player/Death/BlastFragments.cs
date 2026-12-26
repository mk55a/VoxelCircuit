using CylinderShooter.Core;
using CylinderShooter.Effects;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// The burning pieces of the energy core that the player's death throws out past the explosion, each with a trail of fire
    /// behind it. Only a look: they hit nothing. <see cref="PlayerDeathSequence"/> throws them.
    /// The trails are children of the prefab, off until they are needed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BlastFragments : MonoBehaviour
    {
        private const float FastestPiece = 80f;     // metres per second, for the number of puffs to make room for
        private const float TipLength = 0.7f;

        [Tooltip("One child per piece (Mesh Filter + Mesh Renderer with the Blast_Fragment material). " +
                 "At least as many as 'Most Fragments' on the Death Profile.")]
        [SerializeField] private MeshRenderer[] _trails;
        [Tooltip("How the gas behind a piece behaves (Tuning/Player/Vapour_BlastFragment).")]
        [SerializeField] private VapourProfile _trailProfile;

        private sealed class Piece
        {
            public BlastFragment Flight;
            public VapourTrail Trail;
            public VapourRibbon Ribbon;
            public MeshRenderer Renderer;
        }

        private Piece[] _pieces;
        private CylinderPosition _from;
        private float _radius;

        /// <summary>Pieces still burning.</summary>
        public int BurningCount { get; private set; }

        /// <summary>Called once by the death sequence. False (with an error) when the set-up is not complete.</summary>
        public bool Initialize(IFragmentSettings settings)
        {
            string problem =
                _trailProfile == null ? "Trail Profile is empty: use Tuning/Player/Vapour_BlastFragment." :
                _trails == null || _trails.Length < settings.MostFragments
                    ? $"Trails needs {settings.MostFragments} children (Most Fragments on the Death Profile): run " +
                      "Cylinder Shooter > Player > Add Burning Pieces To Death Prefab." :
                System.Array.Exists(_trails, t => t == null || t.GetComponent<MeshFilter>() == null)
                    ? "every entry in Trails must be a child with a Mesh Filter and a Mesh Renderer." : null;
            if (problem != null)
            {
                Debug.LogError($"{nameof(BlastFragments)}: {problem}", this);
                enabled = false;
                return false;
            }
            int puffs = Mathf.CeilToInt(FastestPiece * _trailProfile.Lifetime / _trailProfile.Spacing) + 4;
            _pieces = new Piece[_trails.Length];
            for (int i = 0; i < _pieces.Length; i++)
            {
                var trail = new VapourTrail(_trailProfile, puffs);
                _pieces[i] = new Piece
                {
                    Flight = new BlastFragment(settings), Trail = trail, Renderer = _trails[i],
                    Ribbon = new VapourRibbon(trail, _trailProfile.Lifetime, _trails[i].GetComponent<MeshFilter>(), TipLength)
                };
                _trails[i].enabled = false;
            }
            enabled = false;        // until something explodes
            return true;
        }

        public void Throw(CylinderPosition from, float radius, int count)
        {
            if (_pieces == null) return;
            _from = from;
            _radius = radius;
            count = Mathf.Min(count, _pieces.Length);
            float turn = Random.value;
            for (int i = 0; i < _pieces.Length; i++)
            {
                _pieces[i].Trail.Clear();
                _pieces[i].Renderer.enabled = false;
                if (i < count) _pieces[i].Flight.Throw(i, count, turn, Random.Range(-1f, 1f));
            }
            BurningCount = count;
            enabled = count > 0;
        }

        private void LateUpdate()
        {
            bool anything = false;
            BurningCount = 0;
            for (int i = 0; i < _pieces.Length; i++)
            {
                var piece = _pieces[i];
                piece.Flight.Tick(Time.deltaTime);
                if (piece.Flight.IsBurning) BurningCount++;
                var position = _from.Moved(CylinderSpace.ArcToAngle(piece.Flight.Along, _radius), piece.Flight.Up).ToWorld(_radius);
                piece.Trail.Tick(position, piece.Flight.Heat, Time.deltaTime);
                bool visible = piece.Trail.Count > 1;
                if (piece.Renderer.enabled != visible) piece.Renderer.enabled = visible;
                anything |= visible || piece.Flight.IsBurning;
                if (!visible) continue;
                piece.Renderer.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                piece.Ribbon.Draw(position, piece.Flight.Heat);
            }
            if (!anything) enabled = false;
        }

        private void OnDestroy()
        {
            if (_pieces == null) return;
            foreach (var piece in _pieces) piece.Ribbon.Dispose();
        }
    }
}
