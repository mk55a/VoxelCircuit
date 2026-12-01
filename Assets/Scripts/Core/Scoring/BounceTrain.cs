using System;

namespace CylinderShooter.Core.Scoring
{
    /// <summary>
    /// The bonus text's bounces: every rise queues bounces (one per <c>stepsPerBounce</c> steps, at least one), and
    /// they play one after another. <see cref="Scale"/> is 1 at rest and goes up to 1 + amplitude in the middle of a
    /// bounce (a half sine), so the text grows and shrinks smoothly.
    /// </summary>
    public sealed class BounceTrain
    {
        private float _time;

        public int Pending { get; private set; }

        /// <summary>Queues the bounces for a rise of <paramref name="steps"/> steps.</summary>
        public void Add(int steps, int stepsPerBounce)
        {
            if (steps <= 0) return;
            int per = Math.Max(1, stepsPerBounce);
            Pending += (steps + per - 1) / per;
        }

        public void Clear()
        {
            Pending = 0;
            _time = 0f;
        }

        /// <summary>Plays the queue. Returns the text scale for this frame.</summary>
        public float Tick(float deltaTime, float bounceSeconds, float amplitude)
        {
            if (Pending == 0)
            {
                _time = 0f;
                return 1f;
            }
            float duration = Math.Max(0.01f, bounceSeconds);
            _time += Math.Max(0f, deltaTime);
            if (_time >= duration)
            {
                _time -= duration;
                Pending--;
                if (Pending == 0)
                {
                    _time = 0f;
                    return 1f;
                }
            }
            return 1f + amplitude * (float)Math.Sin(Math.PI * _time / duration);
        }
    }
}
