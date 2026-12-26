using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>Smoothed facing in [-1, 1] (+1 = screen right). A full flip takes <c>turnTime</c> seconds.</summary>
    public sealed class ShipFacing
    {
        const float InputDeadZone = 0.1f;

        public float Value { get; private set; } = 1f;

        public void Update(float horizontalInput, float turnTime, float dt)
        {
            if (Mathf.Abs(horizontalInput) < InputDeadZone) return;
            float rate = turnTime <= 0f ? float.MaxValue : 2f / turnTime;
            Value = Mathf.MoveTowards(Value, Mathf.Sign(horizontalInput), rate * dt);
        }

        /// <summary>Finishes a turn at once: a ship lost halfway through one must not come back end-on to the camera.</summary>
        public void Settle() => Value = Value >= 0f ? 1f : -1f;
    }
}
