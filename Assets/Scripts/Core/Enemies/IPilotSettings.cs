using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>How a <see cref="DronePilot"/> flies. Ranges (x to y) are spread over the pilots, so that no two fly alike.</summary>
    public interface IPilotSettings
    {
        /// <summary>Metres per second on a normal run.</summary>
        float Speed { get; }
        /// <summary>How much faster or slower than that a pilot can be: 0.12 = 12%.</summary>
        float SpeedVariation { get; }
        /// <summary>How many times its speed it flies on a clear run at the target.</summary>
        float Sprint { get; }
        /// <summary>The share of its speed that is left while it turns back.</summary>
        float TurningSpeed { get; }
        /// <summary>Seconds between what the target does and what the pilot sees.</summary>
        Vector2 Reaction { get; }
        /// <summary>How quickly the drone gets the speed the pilot wants, per second. Low = drifts far past.</summary>
        Vector2 Grip { get; }
        /// <summary>The engines' limit, in metres per second, per second.</summary>
        float Acceleration { get; }
        /// <summary>Seconds it aims ahead of a target far away.</summary>
        float LookAhead { get; }
        /// <summary>Metres it comes in from the side, from far away.</summary>
        Vector2 SideStep { get; }
        /// <summary>Unsteady hands, in metres per second.</summary>
        float Unsteadiness { get; }

        /// <summary>Lunges when the target is nearer than this, in metres. 0 = never lunges.</summary>
        float LungeRange { get; }
        /// <summary>Too close to pull back first, in metres.</summary>
        float LungeNearest { get; }
        /// <summary>Seconds it pulls back before it lunges: the player's warning.</summary>
        float LungeWarning { get; }
        float LungeSpeed { get; }
        float LungeSeconds { get; }
        /// <summary>Seconds it needs to find the target again after a lunge.</summary>
        float LungeRecovery { get; }
        /// <summary>Seconds of normal chasing before the next lunge.</summary>
        Vector2 LungeRest { get; }

        /// <summary>How quickly the nose follows what the pilot looks at, and how far it swings past (see DampedSpring).</summary>
        float NoseStiffness { get; }
        float NoseDamping { get; }
    }
}
