using UnityEngine;

namespace CylinderShooter.Core
{
    public static class CylinderContact
    {
        private const float MaxSegmentAngle = Mathf.PI / 32f;

        public static bool SweptSpheres(CylinderPosition startA, CylinderPosition endA, float radiusA,
            CylinderPosition startB, CylinderPosition endB, float radiusB, float cylinderRadius)
        {
            float deltaA = CylinderSpace.ShortestDelta(startA.Angle, endA.Angle);
            float deltaB = CylinderSpace.ShortestDelta(startB.Angle, endB.Angle);
            int segments = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(deltaA), Mathf.Abs(deltaB)) / MaxSegmentAngle));
            Vector3 previousA = startA.ToWorld(cylinderRadius);
            Vector3 previousB = startB.ToWorld(cylinderRadius);
            float combinedRadius = radiusA + radiusB;
            // Account for the maximum arc-to-chord error in each segment.
            float tolerance = cylinderRadius * (2f - Mathf.Cos(deltaA / (2f * segments))
                - Mathf.Cos(deltaB / (2f * segments)));
            float limit = combinedRadius + tolerance;
            for (int i = 1; i <= segments; i++)
            {
                float t = (float)i / segments;
                Vector3 nextA = CylinderPosition.Lerp(startA, endA, t).ToWorld(cylinderRadius);
                Vector3 nextB = CylinderPosition.Lerp(startB, endB, t).ToWorld(cylinderRadius);
                Vector3 relativeStart = previousA - previousB;
                Vector3 relativeMovement = (nextA - previousA) - (nextB - previousB);
                float lengthSquared = relativeMovement.sqrMagnitude;
                float closest = lengthSquared > 0f
                    ? Mathf.Clamp01(-Vector3.Dot(relativeStart, relativeMovement) / lengthSquared)
                    : 0f;
                if ((relativeStart + relativeMovement * closest).sqrMagnitude <= limit * limit)
                {
                    return true;
                }
                previousA = nextA;
                previousB = nextB;
            }
            return false;
        }

        /// <summary>
        /// Did a sphere moving from <paramref name="start"/> to <paramref name="end"/> touch an upright beam that stands
        /// still? Works on the unrolled surface (metres round the ring, metres up), so a fast crossing is never missed.
        /// </summary>
        public static bool SweptSphereBeam(CylinderPosition start, CylinderPosition end, float radius,
            CylinderPosition beamStart, float beamLength, float beamHalfWidth, float cylinderRadius)
        {
            float x0 = CylinderSpace.ShortestDelta(beamStart.Angle, start.Angle) * cylinderRadius;
            float x1 = x0 + CylinderSpace.ShortestDelta(start.Angle, end.Angle) * cylinderRadius;
            float bottom = beamStart.Height;
            float top = bottom + Mathf.Max(0f, beamLength);
            float limit = radius + beamHalfWidth;

            // Crossing the beam's line: touching if it happened between the beam's ends.
            if (x0 * x1 <= 0f && !Mathf.Approximately(x0, x1))
            {
                float height = Mathf.Lerp(start.Height, end.Height, x0 / (x0 - x1));
                if (height >= bottom && height <= top) return true;
            }
            // Otherwise the closest approach is at an end of the path or an end of the beam.
            var a = new Vector2(x0, start.Height);
            var b = new Vector2(x1, end.Height);
            var low = new Vector2(0f, bottom);
            var high = new Vector2(0f, top);
            float closest = Mathf.Min(
                Mathf.Min(SquaredDistance(a, low, high), SquaredDistance(b, low, high)),
                Mathf.Min(SquaredDistance(low, a, b), SquaredDistance(high, a, b)));
            return closest <= limit * limit;
        }

        private static float SquaredDistance(Vector2 point, Vector2 from, Vector2 to)
        {
            Vector2 segment = to - from;
            float lengthSquared = segment.sqrMagnitude;
            float t = lengthSquared > 0f ? Mathf.Clamp01(Vector2.Dot(point - from, segment) / lengthSquared) : 0f;
            return (from + segment * t - point).sqrMagnitude;
        }
    }
}
