using CylinderShooter.Core.Arena;
using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>
    /// Lets one piece of debris land on the base ring: it bounces, slides and comes to rest there, and falls on when it is
    /// not above the ring or slides off it. Pure maths, so it runs in a job and is unit tested.
    /// </summary>
    public readonly struct DebrisLanding
    {
        /// <summary>A piece this little below the surface still counts as lying on it (rounding).</summary>
        private const float Tolerance = 0.05f;

        private readonly float _bounce;
        private readonly float _damping;
        private readonly float _friction;
        private readonly float _restSpeed;

        /// <param name="bounce">Share of the falling speed kept as upward speed (0-1).</param>
        /// <param name="damping">Share of the sideways speed lost at each bounce (0-1).</param>
        /// <param name="friction">How quickly a lying piece stops sliding, per second.</param>
        /// <param name="restSpeed">Slower impacts than this (m/s) don't bounce any more.</param>
        public DebrisLanding(float bounce, float damping, float friction, float restSpeed)
        {
            _bounce = bounce;
            _damping = damping;
            _friction = friction;
            _restSpeed = restSpeed;
        }

        /// <summary>Call after the piece has moved. Tests its whole fall this frame, so a fast piece can't skip the ring.</summary>
        /// <returns>True if the piece touched the ring.</returns>
        public bool Resolve(ref Vector3 position, ref Vector3 velocity, float halfSize, float deltaTime, in RingDeck deck)
        {
            if (velocity.y > 0f || !deck.TryGetTop(position.x, position.z, out float top)) return false;
            float rest = top + halfSize;
            float before = position.y - velocity.y * deltaTime;
            if (position.y > rest || before < rest - Tolerance) return false;      // still above, or already below the ring

            position.y = rest;
            bool bounces = -velocity.y > _restSpeed;
            float keep = bounces ? 1f - _damping : Mathf.Exp(-_friction * deltaTime);
            velocity = new Vector3(velocity.x * keep, bounces ? -velocity.y * _bounce : 0f, velocity.z * keep);
            return true;
        }
    }
}
