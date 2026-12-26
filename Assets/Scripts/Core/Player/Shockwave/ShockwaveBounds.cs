using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>
    /// The box one half of the wave can fill, in the wave object's own space. Unity skips objects whose box is outside the
    /// picture, and it only knows the flat strip mesh, not the shape the shader gives it. Without this box the whole half
    /// vanishes as soon as its front leaves the screen, while its gas should still be seen.
    /// </summary>
    public static class ShockwaveBounds
    {
        /// <param name="reach">Longest the strip gets behind the middle of the front, in metres along the wall.</param>
        /// <param name="margin">Extra metres ahead of, above and below the ring.</param>
        /// <param name="surfaceRadius">Radius of the wall the reach is measured on.</param>
        /// <param name="drawnRadius">Radius the wave is drawn at.</param>
        /// <param name="tallestReach">Farthest the ring can reach above or below its centre, in metres.</param>
        public static Bounds Local(float reach, float margin, float surfaceRadius, float drawnRadius, float tallestReach)
        {
            float stretch = drawnRadius / surfaceRadius;
            float ahead = margin * stretch;
            float behind = reach * stretch;
            // The strip follows the wall, so its far end lies this much nearer the cylinder's axis (local +Z for one half, -Z for the other).
            float sag = drawnRadius * (1f - Mathf.Cos(Mathf.Min(reach / surfaceRadius, Mathf.PI)));
            float halfHeight = tallestReach + margin;

            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(-behind, -halfHeight, -sag), new Vector3(ahead, halfHeight, sag));
            return bounds;
        }
    }
}
