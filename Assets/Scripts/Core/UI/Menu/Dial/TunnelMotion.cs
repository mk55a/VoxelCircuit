using UnityEngine;

namespace CylinderShooter.Core.UI
{
    public interface ITunnelSettings
    {
        /// <summary>Rings per second while nothing happens.</summary>
        float CruiseSpeed { get; }
        /// <summary>Rings passed when a screen is opened (and the same back again).</summary>
        float RingsPerScreen { get; }
        /// <summary>How quickly that step and the dial's turn are made.</summary>
        float FollowRate { get; }
        /// <summary>Degrees the tunnel turns for one word on the dial.</summary>
        float DegreesPerWord { get; }
        /// <summary>Extra rings per second at the end of a launch.</summary>
        float LaunchSpeed { get; }
        /// <summary>Seconds from Enter on a level until the level may start.</summary>
        float LaunchSeconds { get; }
    }

    /// <summary>
    /// Flying through the menu's tunnel: a slow cruise, a push when a screen opens, a turn with the dial, and the dive
    /// when a level starts.
    /// </summary>
    public sealed class TunnelMotion
    {
        /// <summary>
        /// The tunnel's pattern repeats after this many rings, and so does <see cref="Travel"/>. Without it the number
        /// would keep growing and lose its decimals, and the tunnel would begin to stutter. The shader uses the same number.
        /// </summary>
        public const int Repeat = 1024;

        private readonly ITunnelSettings _settings;
        private float _depth;

        public TunnelMotion(ITunnelSettings settings) => _settings = settings;

        /// <summary>Rings passed so far, 0 to <see cref="Repeat"/>.</summary>
        public float Travel { get; private set; }

        /// <summary>How far the tunnel is turned, in degrees.</summary>
        public float Turn { get; private set; }

        public bool IsLaunching { get; private set; }

        /// <summary>0 = just started, 1 = the level may start.</summary>
        public float Launch { get; private set; }

        public void StartLaunch() => IsLaunching = true;

        /// <param name="depth">How many screens deep the menu is (home = 0).</param>
        /// <param name="dialIndex">The dial's chosen word, counted on without going back to 0.</param>
        public void Tick(float deltaTime, int depth, int dialIndex)
        {
            deltaTime = Mathf.Max(0f, deltaTime);
            float follow = 1f - Mathf.Exp(-_settings.FollowRate * deltaTime);
            if (IsLaunching)
                Launch = _settings.LaunchSeconds <= 0f ? 1f : Mathf.Min(1f, Launch + deltaTime / _settings.LaunchSeconds);

            float step = (depth - _depth) * follow;
            _depth += step;
            Turn += (dialIndex * _settings.DegreesPerWord - Turn) * follow;
            Travel = Mathf.Repeat(Travel + step * _settings.RingsPerScreen +
                                  deltaTime * (_settings.CruiseSpeed + _settings.LaunchSpeed * Launch * Launch), Repeat);
        }
    }
}
