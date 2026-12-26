using System;

namespace CylinderShooter.Core.UI
{
    /// <summary>
    /// Changes one thing for another by taking the old one apart and then putting the new one together. When the wish
    /// changes halfway it turns round from where it is, so quick presses never make it jump or queue up.
    /// </summary>
    public sealed class SwapProgress<T> where T : class
    {
        /// <summary>The one to draw now.</summary>
        public T Shown { get; private set; }

        /// <summary>0 = in pieces, 1 = whole.</summary>
        public float Progress { get; private set; }

        public bool IsWhole => Progress >= 1f;

        /// <param name="wanted">The one there should be. The first one starts in pieces.</param>
        public void Tick(T wanted, float deltaTime, float apartSeconds, float togetherSeconds)
        {
            if (Shown == null) Shown = wanted;
            bool right = ReferenceEquals(Shown, wanted);
            float seconds = right ? togetherSeconds : apartSeconds;
            float step = seconds <= 0f ? 1f : Math.Max(0f, deltaTime) / seconds;
            Progress = right ? Math.Min(1f, Progress + step) : Math.Max(0f, Progress - step);
            if (!right && Progress <= 0f) Shown = wanted;
        }
    }
}
