using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>Aiming on the screen plane of the cylinder: 0 degrees is screen-right, 90 is up.</summary>
    public static class AimMath
    {
        public static float DegreesTowards(CylinderPosition from, CylinderPosition to, float radius)
        {
            float right = -CylinderSpace.ShortestDelta(from.Angle, to.Angle) * radius;
            return Mathf.Atan2(to.Height - from.Height, right) * Mathf.Rad2Deg;
        }

        /// <summary>x = screen-right, y = up. Length 1.</summary>
        public static Vector2 Direction(float degrees) =>
            new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

        /// <summary>The place a number of metres away in a screen direction.</summary>
        public static CylinderPosition Ahead(CylinderPosition from, Vector2 direction, float metres, float radius) =>
            from.Moved(-direction.x * metres / radius, direction.y * metres);
    }
}
