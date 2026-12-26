using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>
    /// Keeps enemies that chase the same target from ending up on top of each other, where the player would see one and meet
    /// three. Add every neighbour, then ask where to go. They may still overlap a little; they never line up exactly.
    /// </summary>
    public struct Separation
    {
        /// <summary>The push is at full strength once this share of the gap is missing.</summary>
        private const float FullPushAt = 0.35f;
        private const float SamePlace = 0.0001f;

        private readonly CylinderPosition _position;
        private readonly float _gap;
        private readonly float _radius;
        private Vector2 _push;      // x along the ring (growing angle), y up

        public Separation(CylinderPosition position, float gap, float radius)
        {
            _position = position;
            _gap = gap;
            _radius = radius;
            _push = Vector2.zero;
        }

        /// <param name="isFirst">
        /// Which of the two gives way upwards when they are in exactly the same place. The other one must be told the opposite.
        /// </param>
        public void Add(CylinderPosition other, bool isFirst)
        {
            float up = _position.Height - other.Height;
            if (up >= _gap || up <= -_gap) return;                          // most neighbours end here: no angle maths
            float along = CylinderSpace.ShortestDelta(other.Angle, _position.Angle) * _radius;
            float squared = along * along + up * up;
            if (squared >= _gap * _gap) return;

            float distance = Mathf.Sqrt(squared);
            float strength = Mathf.Min(1f, (_gap - distance) / (_gap * FullPushAt));
            _push += distance > SamePlace
                ? new Vector2(along, up) * (strength / distance)
                : new Vector2(0f, isFirst ? 1f : -1f);
        }

        /// <summary>The position after moving away from the neighbours, at most <paramref name="speed"/> metres per second.</summary>
        public CylinderPosition Apply(float speed, float deltaTime, float minHeight, float maxHeight)
        {
            if (_push == Vector2.zero) return _position;
            Vector2 step = Vector2.ClampMagnitude(_push, 1f) * (speed * deltaTime);
            var next = _position.Moved(step.x / _radius, step.y);
            return next.WithHeight(Mathf.Clamp(next.Height, minHeight, maxHeight));
        }
    }
}
