using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>
    /// Rolls a model over smoothly when the object it sits in turns its top round in a single frame. A model with a top and a
    /// bottom has to swap them when it goes from flying right to flying left; this makes that a quick roll instead of a jump.
    /// Angles in degrees, round the nose.
    /// </summary>
    public struct UprightRoll
    {
        /// <summary>How far the model is still turned away from where the object points it.</summary>
        public float Angle { get; private set; }

        /// <summary>Starts at rest, exactly as the object is turned.</summary>
        public void Reset() => Angle = 0f;

        /// <summary>The object just turned its top round: the model stays where it was and will follow.</summary>
        public void Turned() => Angle = Mathf.DeltaAngle(0f, Angle + 180f);

        /// <summary>Moves towards <paramref name="lean"/>, the angle it flies at.</summary>
        /// <param name="rate">How quickly it follows, per second. At 9 it is nearly there after a third of a second.</param>
        public void Step(float lean, float rate, float deltaTime) =>
            Angle = Mathf.LerpAngle(Angle, lean, 1f - Mathf.Exp(-Mathf.Max(0f, rate) * deltaTime));
    }
}
