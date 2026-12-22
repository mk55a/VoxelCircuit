using UnityEngine;

namespace CylinderShooter.Core
{
    public interface IVolleySettings : IFuseSettings
    {
        /// <summary>Seconds of rest between a burst and the next warning.</summary>
        float Cooldown { get; }

        /// <summary>How many times it fires after one warning.</summary>
        int BurstCount { get; }

        /// <summary>Seconds between two of those.</summary>
        float BurstInterval { get; }
    }

    public enum VolleyStep
    {
        None,
        /// <summary>The warning just started: choose the barrels and show them.</summary>
        ChargeStarted,
        /// <summary>Fire now. Comes once per shot of a burst, the first when the warning ends.</summary>
        Fired
    }

    /// <summary>
    /// The rhythm of an enemy that shoots: warn, fire (once or as a burst), rest, and again. It can wait for the player to
    /// come near first; one that never waits passes a distance of 0. The wait and the warning are the same fuse the
    /// Bomber uses. Once a warning has started the shots always come.
    /// </summary>
    public sealed class VolleyCycle
    {
        private readonly IVolleySettings _settings;
        private readonly ProximityFuse _fuse;
        private float _restLeft;
        private int _burstLeft;
        private float _nextShotIn;

        public VolleyCycle(IVolleySettings settings)
        {
            _settings = settings ?? throw new System.ArgumentNullException(nameof(settings));
            _fuse = new ProximityFuse(settings);
        }

        public bool IsCharging => _fuse.IsArmed;
        public float ChargeProgress => _fuse.IsArmed ? _fuse.Progress : 0f;
        public float BlinkLevel => _fuse.BlinkLevel;

        public void Reset()
        {
            _restLeft = 0f;
            _burstLeft = 0;
            _fuse.Reset();
        }

        public VolleyStep Tick(float deltaTime, float distanceToPlayer, bool playerTargetable)
        {
            if (_burstLeft > 0)
            {
                _nextShotIn -= Mathf.Max(0f, deltaTime);
                return _nextShotIn > 0f ? VolleyStep.None : Fire();
            }
            if (_restLeft > 0f)
            {
                _restLeft -= Mathf.Max(0f, deltaTime);
                return VolleyStep.None;
            }
            bool wasCharging = _fuse.IsArmed;
            if (_fuse.Tick(deltaTime, distanceToPlayer, playerTargetable))
            {
                _fuse.Reset();
                _burstLeft = Mathf.Max(1, _settings.BurstCount);
                return Fire();
            }
            return !wasCharging && _fuse.IsArmed ? VolleyStep.ChargeStarted : VolleyStep.None;
        }

        private VolleyStep Fire()
        {
            _burstLeft--;
            _nextShotIn = _settings.BurstInterval;
            if (_burstLeft == 0) _restLeft = _settings.Cooldown;
            return VolleyStep.Fired;
        }
    }

    /// <summary>Which of three barrels (left, middle, right) fire for a number of shots. Always symmetrical.</summary>
    public static class VolleyPattern
    {
        public const int Barrels = 3;

        public static bool Fires(int barrel, int shots)
        {
            if (barrel < 0 || barrel >= Barrels) return false;
            bool middle = barrel == 1;
            return shots >= 3 || (shots == 2 ? !middle : shots == 1 && middle);
        }
    }
}
