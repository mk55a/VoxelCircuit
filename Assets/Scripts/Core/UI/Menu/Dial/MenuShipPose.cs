using UnityEngine;

namespace CylinderShooter.Core.UI
{
    /// <summary>Places are in metres from the camera, with the tunnel's middle straight ahead (Z = into the tunnel).</summary>
    public interface IMenuShipSettings
    {
        Vector3 FlyingPlace { get; }
        Vector2 FlyingSway { get; }
        float FlyingRoll { get; }
        Vector3 ShowPlace { get; }
        float ShowTurnSpeed { get; }
        float ShowStartAngle { get; }
        float Tilt { get; }
        float LaunchDistance { get; }
    }

    /// <summary>
    /// Where the ship in the menu is: flying ahead in the tunnel, close up and turning while a ship is being chosen, or
    /// diving into the tunnel when a level starts. The three blend into each other, so it never jumps.
    /// </summary>
    public readonly struct MenuShipPose
    {
        private const float SwaySpeed = 0.8f;      // radians per second

        private MenuShipPose(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
        }

        public Vector3 Position { get; }
        public Quaternion Rotation { get; }

        /// <param name="time">Seconds, for the swaying.</param>
        /// <param name="show">0 = flying, 1 = on show.</param>
        /// <param name="showTime">Seconds since the ships screen opened, for the turning.</param>
        /// <param name="launch">0 to 1 while a level starts.</param>
        public static MenuShipPose At(IMenuShipSettings settings, float time, float show, float showTime, float launch)
        {
            float flying = 1f - show;
            float dive = launch * launch;
            float steady = flying * (1f - dive);
            var sway = new Vector3(settings.FlyingSway.x * Mathf.Sin(time * SwaySpeed - 0.6f),
                settings.FlyingSway.y * Mathf.Sin(time * SwaySpeed * 1.6f), 0f);

            var position = Vector3.Lerp(settings.FlyingPlace, settings.ShowPlace, show) + sway * steady;
            position.x *= 1f - dive;
            position.y *= 1f - dive;
            position.z += settings.LaunchDistance * dive * launch;

            // The angle is taken the short way round, or the ship would spin back all its turns when the screen closes.
            float yaw = Mathf.DeltaAngle(0f, settings.ShowStartAngle + settings.ShowTurnSpeed * showTime) * show;
            float roll = -settings.FlyingRoll * Mathf.Sin(time * SwaySpeed) * steady;
            var rotation = Quaternion.Euler(-settings.Tilt * (1f - dive), 0f, 0f) *
                           Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(roll, Vector3.forward);
            return new MenuShipPose(position, rotation);
        }
    }
}
