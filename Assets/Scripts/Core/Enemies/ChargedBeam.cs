using UnityEngine;

namespace CylinderShooter.Core
{
    public enum BeamState
    {
        /// <summary>Off, waiting for the player to come within range.</summary>
        Idle,
        /// <summary>Showing a harmless warning line.</summary>
        Charging,
        /// <summary>On, and deadly, until its owner is destroyed.</summary>
        Firing
    }

    /// <summary>How a beam warms up. The fuse part (range, warning time, blinking) works like the Bomber's.</summary>
    public interface IBeamSettings : IFuseSettings
    {
        /// <summary>Seconds the beam takes to shoot up to its full length once it fires.</summary>
        float GrowDuration { get; }
    }

    /// <summary>What a beam effect needs to draw a beam. Lengths in metres.</summary>
    public interface IBeamSource
    {
        BeamState BeamState { get; }

        /// <summary>1 while the warning blinks on (and always while firing), 0 while it blinks off.</summary>
        float BlinkLevel { get; }

        /// <summary>World position the beam leaves from.</summary>
        Vector3 BeamOrigin { get; }

        float BeamFullLength { get; }
        float BeamReach { get; }
        float BeamHalfWidth { get; }
    }

    /// <summary>
    /// The timing of a beam that stays on: waits for the player, warns, then shoots up and never stops. Reuses the
    /// proximity fuse for the wait and the warning, so both enemies read the same way to the player.
    /// </summary>
    public sealed class ChargedBeam
    {
        private readonly IBeamSettings _settings;
        private readonly ProximityFuse _fuse;
        private float _firingTime;

        public ChargedBeam(IBeamSettings settings)
        {
            _settings = settings ?? throw new System.ArgumentNullException(nameof(settings));
            _fuse = new ProximityFuse(settings);
        }

        public BeamState State { get; private set; }

        /// <summary>0 when the warning starts, 1 once it fires.</summary>
        public float ChargeProgress => State == BeamState.Firing ? 1f : _fuse.Progress;

        public float BlinkLevel => State == BeamState.Firing ? 1f : _fuse.BlinkLevel;

        /// <summary>How much of its full length the beam has reached: 0 until it fires, then up to 1.</summary>
        public float Extension => State != BeamState.Firing ? 0f
            : _settings.GrowDuration <= 0f ? 1f : Mathf.Clamp01(_firingTime / _settings.GrowDuration);

        public void Reset()
        {
            State = BeamState.Idle;
            _firingTime = 0f;
            _fuse.Reset();
        }

        /// <param name="distanceToPlayer">Metres round the ring to the player (the beam covers every height).</param>
        /// <param name="playerTargetable">False while the player is respawning: an idle beam doesn't start then.</param>
        public void Tick(float deltaTime, float distanceToPlayer, bool playerTargetable)
        {
            if (State == BeamState.Firing)
            {
                _firingTime += Mathf.Max(0f, deltaTime);
                return;
            }
            bool fires = _fuse.Tick(deltaTime, distanceToPlayer, playerTargetable);
            State = fires ? BeamState.Firing : _fuse.IsArmed ? BeamState.Charging : BeamState.Idle;
        }
    }
}
