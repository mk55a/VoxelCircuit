using System.Collections.Generic;
using CylinderShooter.Cam;
using CylinderShooter.Core;
using CylinderShooter.Formations;
using CylinderShooter.Ship;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>
    /// Brings the director's groups into the arena: asks the spawn gate, has the place found (just off-screen on the
    /// requested side, or a set distance along the ring), takes enemies from the pool, lets them materialise, and moves
    /// the formations. Decides only *where exactly*; what, how many, which lane and which side come from the director.
    /// </summary>
    public sealed class EnemySpawner : MonoBehaviour, IEnemySpawner, IFormingEnemies
    {
        private const string NoPlaceReason = "no free place on that side right now";

        [SerializeField] private ShipController _ship;
        [SerializeField] private Camera _camera;
        [Tooltip("Optional: the camera's boost zoom, so the screen edge is taken from the normal view, also during a boost.")]
        [SerializeField] private FovBoostEffect _fovBoost;
        [SerializeField] private EnemyPool _pool;
        [Tooltip("Where groups may appear (e.g. Assets/Tuning/Director/SpawnPlacement).")]
        [SerializeField] private SpawnPlacementProfile _placement;

        private readonly List<FormationMotion> _motions = new List<FormationMotion>();
        private CylinderConfig _cylinder;
        private SpawnPlacer _placer;
        private FormingGroups _forming;

        public int ActiveFormations => _motions.Count;
        public ShipController Ship => _ship;
        public int FormingCount => _forming?.Count ?? 0;

        private void Awake()
        {
            if (_ship == null || _camera == null || _pool == null || _placement == null)
            {
                Debug.LogError("EnemySpawner needs 'Ship' (the player), 'Camera' (Main Camera), 'Pool' (the Enemy Pool) " +
                               "and 'Placement' (Assets/Tuning/Director/SpawnPlacement).", this);
                enabled = false;
                return;
            }
            _cylinder = ServiceLocator.Get<CylinderConfig>();
            _placer = new SpawnPlacer(_placement, _cylinder, _motions);
            var spawnIn = _placement.SpawnIn;
            if (spawnIn == null) return;
            if (spawnIn.Prefab != null) _forming = new FormingGroups(spawnIn, _pool, _cylinder.Radius, transform);
            else
                Debug.LogError($"'{spawnIn.name}' needs the effect prefab in 'Prefab' (Assets/Prefabs/Enemies/SpawnIn). " +
                               "Until then enemies appear at once.", spawnIn);
        }

        private void Update()
        {
            _forming?.Tick(Time.deltaTime, _ship.Position);
            for (int i = _motions.Count - 1; i >= 0; i--)
            {
                if (_motions[i].MembersRemaining == 0) _motions.RemoveAt(i);
                else if (_forming == null || !_forming.IsForming(_motions[i])) _motions[i].Advance(Time.deltaTime);
            }
        }

        public void CancelForming()
        {
            if (_forming == null) return;
            for (int i = _motions.Count - 1; i >= 0; i--)
                if (_forming.IsForming(_motions[i])) _motions.RemoveAt(i);
            _forming.Cancel();
        }

        public SpawnOutcome TrySpawn(in SpawnRequest request, ISpawnApproval approval)
        {
            if (!enabled || _cylinder == null) return SpawnOutcome.Invalid("the spawner isn't set up");
            if (!(request.Enemy is EnemyDefinition enemy))
                return SpawnOutcome.Invalid("the group's enemy isn't an Enemy asset");
            if (!(request.Formation is EnemyFormationOption option) || option.Formation == null)
                return SpawnOutcome.Invalid($"'{enemy.DisplayName}' has a formation row with no formation");
            var prefab = enemy.Prefab;
            if (prefab == null || !prefab.HasValidTuning)
                return SpawnOutcome.Invalid($"'{enemy.DisplayName}' has no usable prefab");

            var formation = option.Formation;
            int count = request.Count;
            if (!TryGetHeight(prefab, enemy, formation, count, request.Height, out float height, out float lowest,
                    out float highest, out float beaconStep, out string problem))
                return SpawnOutcome.Invalid(problem);

            var verdict = approval.Approve(enemy, count);
            if (verdict != SpawnVerdict.Approved)
                return SpawnOutcome.Refused(verdict, SpawnGate.Describe(verdict, enemy, count));

            int side = request.ScreenSide >= 0 ? 1 : -1;
            var motion = new FormationMotion(formation, _ship.Position, _cylinder.Radius, -side, count);
            float distance = request.Entry != null && request.Entry.Style == EntryStyle.AtDistance
                ? request.Entry.Distance
                : _placer.NearestDistance(_ship.Position, _camera, NormalFieldOfView, prefab.Radius, side,
                    ShipTravel(enemy, count)) + motion.HalfWidth;
            if (!_placer.TryPlace(motion, _ship.Position, side, distance, height, lowest, highest, beaconStep))
                return SpawnOutcome.NoRoom(NoPlaceReason);

            _motions.Add(motion);
            bool forms = Forms(enemy);
            if (forms) _forming.Begin(motion);
            for (int i = 0; i < count; i++)
            {
                var member = _pool.Take(enemy);
                member.PrepareSpawn(_ship, motion, i, _pool.ReturnHandler);
                if (forms)
                {
                    _pool.Reserve(member);
                    _forming.Add(member, enemy.SpawnInMesh);
                }
                else _pool.Activate(member);
            }
            return SpawnOutcome.Spawned(count);
        }

        /// <summary>
        /// The height of the group's centre: the lane the director asked for, kept inside the arena, or on the base ring
        /// for enemies that stand on it, or under a beacon for one that can hang when the upper lane was asked for.
        /// </summary>
        /// <param name="lowest">Lowest height the centre may move to when the place is taken.</param>
        /// <param name="highest">Highest height the centre may move to. Fixed enemies can't move: all three are equal.</param>
        /// <param name="beaconStep">Radians between beacons when it hangs (it must be at one), otherwise 0.</param>
        private bool TryGetHeight(IFormationMember prefab, EnemyDefinition enemy, FormationDefinition formation, int count,
            float requested, out float height, out float lowest, out float highest, out float beaconStep, out string problem)
        {
            float halfHeight = formation.HalfHeightFor(count);
            problem = null;
            beaconStep = 0f;
            if (prefab is IDeckMounted mounted)
            {
                height = lowest = highest = 0f;
                if (_placement.ArenaBorder == null)
                    problem = $"'{enemy.DisplayName}' stands on the base ring: set 'Arena Border' on '{_placement.name}'";
                else if (halfHeight > 0f)
                    problem = $"'{enemy.DisplayName}' stands on the base ring, so '{formation.name}' must be flat";
                else if (mounted.CanHang && requested > 0f && count == 1 && _placement.ArenaBorder.BeaconCount > 0)
                {
                    height = _cylinder.MaxHeight + _placement.ArenaBorder.HangPointAboveLimit - mounted.HeightAboveDeck;
                    beaconStep = CylinderSpace.TwoPi / _placement.ArenaBorder.BeaconCount;
                }
                else
                    height = _cylinder.MinHeight - _placement.ArenaBorder.DeckBelowLimit + mounted.HeightAboveDeck;
                lowest = highest = height;
                return problem == null;
            }

            lowest = _cylinder.MinHeight + halfHeight;
            highest = _cylinder.MaxHeight - halfHeight;
            if (lowest > highest) problem = $"{count} in '{formation.name}' is taller than the arena";
            height = Mathf.Clamp(requested, lowest, Mathf.Max(lowest, highest));
            return problem == null;
        }

        private bool Forms(EnemyDefinition enemy) => _forming != null && enemy.SpawnInMesh != null;

        /// <summary>
        /// Metres the ship will fly to the right while a group forms, if it keeps its speed. Nobody knows how
        /// long a boost will be held, so it is taken as cruise speed.
        /// </summary>
        private float ShipTravel(EnemyDefinition enemy, int count) => !Forms(enemy) ? 0f
            : Mathf.Clamp(_ship.HorizontalVelocity, -_ship.CruiseSpeed, _ship.CruiseSpeed) *
              SpawnInTimeline.FormTime(_placement.SpawnIn, count);

        private float NormalFieldOfView => _fovBoost != null ? _fovBoost.NormalFieldOfView : _camera.fieldOfView;
    }
}
