using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Ship
{
    [DefaultExecutionOrder(100)]
    public sealed class PlayerContact : MonoBehaviour
    {
        [SerializeField] private ShipController _ship;
        [SerializeField] private PlayerLife _life;
        [SerializeField] private CylinderConfig _cylinder;

        private readonly System.Collections.Generic.List<IContactHazard> _touched =
            new System.Collections.Generic.List<IContactHazard>();
        private ContactHazardRegistry _hazards;
        private CylinderPosition _previous;
        private bool _hasPrevious;

        private void Awake()
        {
            if (_ship == null || _life == null || _cylinder == null || _cylinder.Radius <= 0f)
            {
                Debug.LogError("PlayerContact requires the ship, life component and a valid cylinder.", this);
                enabled = false;
                return;
            }
            _hazards = ServiceLocator.Get<ContactHazardRegistry>();
        }

        private void LateUpdate()
        {
            var current = _ship.Position;
            if (!_life.CanControl)
            {
                _hasPrevious = false;
                return;
            }

            var start = _hasPrevious ? _previous : current;
            // Collect every hazard touched first, then destroy them. Destroying one can remove others from the
            // registry while we look (a mine's blast destroys its formation mates), which broke the old single loop.
            _touched.Clear();
            var hazards = _hazards.Hazards;
            for (int i = hazards.Count - 1; i >= 0; i--)
            {
                var hazard = hazards[i];
                if (hazard.IsAlive && CylinderContact.SweptSpheres(start, current, _life.ContactRadius,
                    hazard.PreviousContactPosition, hazard.ContactPosition, hazard.Radius, _cylinder.Radius))
                {
                    _touched.Add(hazard);
                }
            }

            bool destroyed = false;
            for (int i = 0; i < _touched.Count; i++)
            {
                var hazard = _touched[i];
                if (!hazard.IsAlive) continue;   // already destroyed by an earlier one's blast
                var where = hazard.ContactPosition;
                hazard.DestroyOnContact();
                if (!destroyed && _life.Status == PlayerStatus.Alive && _life.TryDestroy(where.Angle))
                {
                    destroyed = true;
                }
            }
            _touched.Clear();
            if (!destroyed) destroyed = TouchesBeam(start, current);
            if (destroyed)
            {
                _hasPrevious = false;
                return;
            }
            _previous = current;
            _hasPrevious = true;
        }

        /// <summary>A beam costs the ship a life but isn't affected itself. An invulnerable ship passes through.</summary>
        private bool TouchesBeam(CylinderPosition start, CylinderPosition current)
        {
            if (_life.Status != PlayerStatus.Alive) return false;
            var beams = _hazards.Beams;
            for (int i = beams.Count - 1; i >= 0; i--)
            {
                var beam = beams[i];
                if (beam.IsBeamDeadly && CylinderContact.SweptSphereBeam(start, current, _life.ContactRadius,
                        beam.BeamStart, beam.BeamReach, beam.BeamHalfWidth, _cylinder.Radius))
                    return _life.TryDestroy(beam.BeamStart.Angle);
            }
            return false;
        }
    }
}
