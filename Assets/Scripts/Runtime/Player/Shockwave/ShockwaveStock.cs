using System;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// The scene's stock of shockwaves for one run. Listens to the player's kills and hands shockwaves out; the ship asks
    /// it before it fires one, and the HUD shows it. GameInstaller connects it and registers it as a service.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShockwaveStock : MonoBehaviour, IShockwaveStock
    {
        [Tooltip("How many there are at the start, at most, and how they are earned (Tuning/Player/ShockwaveSupply).")]
        [SerializeField] private ShockwaveSupplyProfile _profile;

        private ShockwaveSupply _supply;
        private IKillReport _kills;

        public int Count => _supply?.Count ?? 0;

        public event Action Used;
        public event Action Gained;
        public event Action Refused;

        /// <summary>Called by GameInstaller, before this object's own Awake. Without a kill report none are earned.</summary>
        public bool Initialize(IKillReport kills)
        {
            if (_profile == null)
            {
                Debug.LogError($"{nameof(ShockwaveStock)}: Profile is empty: use Tuning/Player/ShockwaveSupply. Shockwaves have no limit now.", this);
                return false;
            }
            _supply = new ShockwaveSupply(_profile);
            _supply.Used += () => Used?.Invoke();
            _supply.Gained += () => Gained?.Invoke();
            _supply.Refused += () => Refused?.Invoke();
            _kills = kills;
            if (_kills != null) _kills.EnemyKilled += HandleKilled;
            return true;
        }

        public bool TryUse() => _supply != null && _supply.TryUse();

        private void OnDestroy()
        {
            if (_kills != null) _kills.EnemyKilled -= HandleKilled;
        }

        private void HandleKilled(int killScore, DestructionCause cause)
        {
            if (cause.IsKill()) _supply.AddKill();
        }
    }
}
