using System.Collections.Generic;
using CylinderShooter.Core;
using CylinderShooter.Formations;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>
    /// Finds the exact place for a group: its nearest member just past the edge of the normal screen on the requested
    /// side. If another group is there it tries other heights first and then a little further out, never more than the
    /// placement's Max Extra Distance: a group that doesn't fit nearby waits instead of appearing far away.
    /// </summary>
    internal sealed class SpawnPlacer
    {
        private readonly SpawnPlacementProfile _placement;
        private readonly CylinderConfig _cylinder;
        private readonly List<FormationMotion> _groups;

        /// <param name="groups">Every group in the arena or materialising (the spawner's live list).</param>
        public SpawnPlacer(SpawnPlacementProfile placement, CylinderConfig cylinder, List<FormationMotion> groups)
        {
            _placement = placement;
            _cylinder = cylinder;
            _groups = groups;
        }

        /// <summary>Metres along the ring from the player to the nearest member, on one side.</summary>
        /// <param name="shipTravel">Metres the ship will fly to the right while the group forms (left is negative).</param>
        public float NearestDistance(CylinderPosition player, Camera camera, float normalFieldOfView, float memberRadius, int side,
            float shipTravel)
        {
            Vector3 eye = camera.transform.position;
            float cameraAngle = Mathf.Atan2(eye.x, eye.z);
            float halfHeight = Mathf.Tan(normalFieldOfView * 0.5f * Mathf.Deg2Rad);
            float edge = ScreenEdge.AlongRing(_cylinder.Radius, new Vector2(eye.x, eye.z).magnitude,
                Mathf.Atan(halfHeight * camera.aspect));
            // The camera looks ahead of the ship, so the two edges are not equally far from the player.
            float cameraAhead = -side * CylinderSpace.ShortestDelta(player.Angle, cameraAngle) * _cylinder.Radius;
            return Mathf.Max(_placement.MinDistanceFromPlayer, cameraAhead + edge + _placement.EdgeMargin + memberRadius +
                side * shipTravel * _placement.LeadShip);
        }

        /// <param name="distance">Metres along the ring from the player to the group's centre.</param>
        /// <param name="height">The wanted height of its centre.</param>
        /// <param name="lowest">Lowest height its centre may have. The same as highest = it can't move up or down.</param>
        /// <param name="beaconStep">Radians between beacons for one that hangs from them, otherwise 0.</param>
        public bool TryPlace(FormationMotion group, CylinderPosition player, int side, float distance, float height,
            float lowest, float highest, float beaconStep)
        {
            float step = Mathf.Max(0.5f, _placement.GroupGap);
            int heights = 1 + 2 * Mathf.CeilToInt((highest - lowest) / step);
            for (float extra = 0f; extra <= _placement.MaxExtraDistance; extra += step)
            {
                float angle = player.Angle - side * Mathf.Min(distance + extra, Mathf.PI * _cylinder.Radius) / _cylinder.Radius;
                angle = AtBeacon(angle, side, beaconStep);
                for (int i = 0; i < heights; i++)
                {
                    // The wanted height, then one step above, one below, two above, and so on.
                    float shifted = height + (i + 1) / 2 * step * ((i & 1) == 1 ? 1f : -1f);
                    if (shifted < lowest - 1e-3f || shifted > highest + 1e-3f) continue;
                    var centre = new CylinderPosition(angle, shifted);
                    if (IsTaken(group, centre)) continue;
                    group.SetCenter(centre);
                    return true;
                }
            }
            return false;
        }

        /// <summary>The next beacon at or beyond an angle, going away from the player on that side.</summary>
        private static float AtBeacon(float angle, int side, float beaconStep)
        {
            if (beaconStep <= 0f) return angle;
            float beacon = angle / beaconStep;
            return (side > 0 ? Mathf.Floor(beacon) : Mathf.Ceil(beacon)) * beaconStep;
        }

        /// <summary>Would the group overlap another one, counting the gap to keep between them?</summary>
        private bool IsTaken(FormationMotion group, CylinderPosition centre)
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                var other = _groups[i];
                float along = Mathf.Abs(CylinderSpace.ShortestDelta(centre.Angle, other.Center.Angle)) * _cylinder.Radius;
                float up = Mathf.Abs(centre.Height - other.Center.Height);
                if (along < group.HalfWidth + other.HalfWidth + _placement.GroupGap &&
                    up < group.HalfHeight + other.HalfHeight + _placement.GroupGap) return true;
            }
            return false;
        }
    }
}
