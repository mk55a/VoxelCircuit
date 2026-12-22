using UnityEngine;

namespace CylinderShooter.Core.Arena
{
    /// <summary>How strongly the arena's hidden field shows, from how close the ship is to the height it can't pass.</summary>
    public static class BorderProximity
    {
        /// <summary>0 while the ship is further than <paramref name="revealDistance"/> below the limit, 1 at the limit.</summary>
        public static float Level(float height, float limit, float revealDistance)
        {
            if (revealDistance <= 0f) return height >= limit ? 1f : 0f;
            return Mathf.Clamp01(1f - (limit - height) / revealDistance);
        }

        /// <summary>Eases toward the target at the same speed at any frame rate, and really arrives at 0.</summary>
        public static float Ease(float current, float target, float rate, float deltaTime)
        {
            float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-rate * deltaTime));
            return Mathf.Abs(next - target) < 0.001f ? target : next;
        }
    }
}
