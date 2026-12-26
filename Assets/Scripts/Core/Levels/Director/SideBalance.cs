using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>
    /// How much each side of the player has had lately, in credits, fading over time. The director sends the next group
    /// to the side that has had less, so the challenge comes from both sides instead of by the luck of a coin.
    /// </summary>
    public sealed class SideBalance
    {
        private float _left;
        private float _right;
        private float _lastTime;

        public void Clear() => _left = _right = 0f;

        /// <param name="memory">Seconds over which older groups fade out.</param>
        public void Add(int side, float cost, float now, float memory)
        {
            Fade(now, memory);
            if (side < 0) _left += Mathf.Max(0f, cost);
            else _right += Mathf.Max(0f, cost);
        }

        /// <summary>The side that has had less (+1 right, -1 left), or 0 when they are even.</summary>
        public int LighterSide(float now, float memory)
        {
            Fade(now, memory);
            return Mathf.Approximately(_left, _right) ? 0 : _left < _right ? -1 : 1;
        }

        private void Fade(float now, float memory)
        {
            float keep = memory > 0f ? Mathf.Exp(-Mathf.Max(0f, now - _lastTime) / memory) : 0f;
            _left *= keep;
            _right *= keep;
            _lastTime = now;
        }
    }
}
