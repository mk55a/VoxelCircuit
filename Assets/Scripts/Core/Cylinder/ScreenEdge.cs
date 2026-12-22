using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>Where the ring leaves the screen, seen from a camera outside it that looks at its axis.</summary>
    public static class ScreenEdge
    {
        /// <summary>
        /// Metres along the ring from the point straight in front of the camera to the edge of the screen. With a view so
        /// wide that the ring never leaves it, the furthest point that can be seen before the ring curves away.
        /// </summary>
        /// <param name="cameraDistance">Metres from the ring's axis to the camera.</param>
        /// <param name="halfViewAngle">Half the horizontal field of view, in radians.</param>
        public static float AlongRing(float ringRadius, float cameraDistance, float halfViewAngle)
        {
            if (cameraDistance <= ringRadius) return 0f;
            // The view line meets the ring where ringRadius * sin(angle + half) = cameraDistance * sin(half).
            float sine = cameraDistance * Mathf.Sin(halfViewAngle) / ringRadius;
            float angle = sine < 1f ? Mathf.Asin(sine) - halfViewAngle : Mathf.Acos(ringRadius / cameraDistance);
            return Mathf.Max(0f, angle) * ringRadius;
        }
    }
}
