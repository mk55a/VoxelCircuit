using UnityEngine;

namespace CylinderShooter.Core.UI
{
    /// <summary>
    /// The camera's view for the dial menu. The dial is a circle in the UI at the right of the screen, the tunnel is real
    /// 3D. This gives the view in which the tunnel's middle is exactly the circle's middle and its first ring exactly the
    /// circle's size. Turning the camera sideways instead would make the rings egg-shaped.
    /// </summary>
    public static class DialProjection
    {
        /// <param name="screen">Size of the UI, in its own units.</param>
        /// <param name="centre">The circle's middle, from the top left corner.</param>
        /// <param name="radius">The circle's radius, in the same units.</param>
        /// <param name="ringRadius">Radius of the first ring, in metres.</param>
        /// <param name="ringDistance">How far in front of the camera that ring is, in metres.</param>
        public static Matrix4x4 Fit(Vector2 screen, Vector2 centre, float radius, float ringRadius, float ringDistance,
            float near, float far)
        {
            float scale = ringRadius / ringDistance * near / radius;      // metres on the near plane per UI unit
            return Matrix4x4.Frustum(-centre.x * scale, (screen.x - centre.x) * scale,
                -(screen.y - centre.y) * scale, centre.y * scale, near, far);
        }
    }
}
