using UnityEngine;

namespace CylinderShooter.Core.UI
{
    /// <summary>
    /// A camera view on the arena, stored as angle, distance from the arena's middle and height. Blending two of these
    /// moves the camera round the ring; blending two plain positions would cut straight through the buildings.
    /// </summary>
    public readonly struct OrbitView
    {
        public OrbitView(float angle, float radius, float height, Vector3 look, float fieldOfView)
        {
            Angle = angle;
            Radius = radius;
            Height = height;
            Look = look;
            FieldOfView = fieldOfView;
        }

        /// <summary>Radians round the cylinder.</summary>
        public float Angle { get; }
        public float Radius { get; }
        public float Height { get; }

        /// <summary>The point the camera looks at.</summary>
        public Vector3 Look { get; }
        public float FieldOfView { get; }

        public Vector3 Position => CylinderSpace.ToWorld(Angle, Height, Radius);
        public Quaternion Rotation => Quaternion.LookRotation(Look - Position, Vector3.up);

        /// <summary>The view of a camera that is somewhere already.</summary>
        public static OrbitView From(Vector3 position, Vector3 look, float fieldOfView) =>
            new OrbitView(Mathf.Atan2(position.x, position.z), new Vector2(position.x, position.z).magnitude, position.y, look, fieldOfView);

        /// <summary>
        /// A point measured from an angle on the ring: x = metres along the ring (toward bigger angles, which is left on
        /// screen), y = height, z = metres from the middle.
        /// </summary>
        public static Vector3 Around(float angle, Vector3 local) =>
            CylinderSpace.Tangent(angle) * local.x + Vector3.up * local.y + CylinderSpace.Outward(angle) * local.z;

        /// <summary>0 = from, 1 = to. The short way round.</summary>
        public static OrbitView Blend(OrbitView from, OrbitView to, float t) => new OrbitView(
            from.Angle + CylinderSpace.ShortestDelta(from.Angle, to.Angle) * t,
            Mathf.LerpUnclamped(from.Radius, to.Radius, t),
            Mathf.LerpUnclamped(from.Height, to.Height, t),
            Vector3.LerpUnclamped(from.Look, to.Look, t),
            Mathf.LerpUnclamped(from.FieldOfView, to.FieldOfView, t));
    }
}
