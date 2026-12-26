using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>
    /// A value that swings to where it should be, passes it a little and settles, as things with weight do. Solved exactly, so
    /// it looks the same at every frame rate and never explodes after a long frame.
    /// </summary>
    public struct DampedSpring
    {
        public float Value;
        public float Speed;

        public DampedSpring(float value)
        {
            Value = value;
            Speed = 0f;
        }

        /// <param name="stiffness">How quickly it follows. 11 = there after about a quarter of a second.</param>
        /// <param name="damping">1 = stops without passing it, 0.4 = clearly swings past it, 0 = never stops.</param>
        public void Step(float to, float stiffness, float damping, float deltaTime)
        {
            if (stiffness <= 0f || deltaTime <= 0f) return;
            damping = Mathf.Clamp(damping, 0f, 0.99f);
            float swing = stiffness * Mathf.Sqrt(1f - damping * damping);
            float fade = Mathf.Exp(-damping * stiffness * deltaTime);
            float cos = Mathf.Cos(swing * deltaTime), sin = Mathf.Sin(swing * deltaTime);
            float away = Value - to;
            float next = fade * (away * cos + (Speed + damping * stiffness * away) / swing * sin);
            Speed = fade * (Speed * cos - (damping * stiffness * Speed + stiffness * stiffness * away) / swing * sin);
            Value = to + next;
        }

        /// <summary>The same for an angle in degrees: goes the short way round.</summary>
        public void StepAngle(float to, float stiffness, float damping, float deltaTime)
        {
            Step(Value + Mathf.DeltaAngle(Value, to), stiffness, damping, deltaTime);
            float whole = Mathf.DeltaAngle(0f, Value);
            Value = whole;
        }
    }
}
