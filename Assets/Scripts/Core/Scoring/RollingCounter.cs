using System;

namespace CylinderShooter.Core.Scoring
{
    /// <summary>
    /// The number the HUD shows: it rolls up toward the real score in steps (10 by default) instead of jumping. The
    /// speed grows with how far behind it is (points per second = gap x CatchUpRate, at least MinSpeed), so a big gap
    /// rolls fast from the start and slows down as it catches up. A big enough speed moves the visible digits in 100s
    /// or 1000s per frame; the shown value always stays a multiple of the step.
    /// </summary>
    public sealed class RollingCounter
    {
        private double _carry;

        public long Shown { get; private set; }
        public long Target { get; private set; }
        public bool IsRolling => Shown < Target;

        /// <summary>Sets the score to roll toward. A lower score (a restart) is shown at once.</summary>
        public void SetTarget(long target)
        {
            Target = Math.Max(0, target);
            if (Target < Shown)
            {
                Shown = Target;
                _carry = 0;
            }
        }

        /// <summary>Advances the roll. Returns true when the shown number changed this frame.</summary>
        public bool Tick(float deltaTime, float minSpeed, float catchUpRate, int step)
        {
            if (!IsRolling)
            {
                _carry = 0;
                return false;
            }
            step = Math.Max(1, step);
            double speed = Math.Max(minSpeed, (Target - Shown) * (double)catchUpRate);
            _carry += speed * Math.Max(0f, deltaTime);
            long steps = (long)(_carry / step);
            if (steps <= 0) return false;
            _carry -= steps * (double)step;
            Shown = Math.Min(Target, Shown + steps * step);
            if (Shown == Target) _carry = 0;
            return true;
        }
    }
}
