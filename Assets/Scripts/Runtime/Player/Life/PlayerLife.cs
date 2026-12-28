using System;
using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Ship
{
    public sealed class PlayerLife : MonoBehaviour, IDestructible, ILivesReadout
    {
        [SerializeField] private PlayerLifeTuning _tuning;
        [SerializeField] private ShipController _ship;
        [SerializeField] private GameObject _visual;

        private PlayerLifeState _state;
        private float _guardRadius;
        private int _startingLives;

        public event Action<int> OnLivesChanged;
        public event Action<PlayerStatus> OnStatusChanged;

        /// <summary>Raised each time the ship loses a life (not on respawn).</summary>
        public event Action<DestructionEvent> Destroyed;

        event Action<int> ILivesReadout.LivesChanged
        {
            add => OnLivesChanged += value;
            remove => OnLivesChanged -= value;
        }

        public int Lives => _state.Lives;
        public PlayerStatus Status => _state.Status;
        public bool CanControl => Status != PlayerStatus.Respawning && Status != PlayerStatus.Dead;
        public ShipController Ship => _ship;

        /// <summary>Game seconds until the next ship is flying. 0 when none is on its way.</summary>
        public float RespawnRemaining => _state.RespawnRemaining;

        /// <summary>How far from the ship's centre things touch it: its own radius, or its shield's while that is up.</summary>
        public float ContactRadius => Mathf.Max(_tuning.ContactRadius, _guardRadius);

        private void Awake()
        {
            if (_tuning == null || _ship == null || _visual == null || _visual == gameObject
                || !_visual.transform.IsChildOf(transform) || _tuning.ContactRadius <= 0f)
            {
                Debug.LogError("PlayerLife requires tuning, ship, a child visual and a positive contact radius.", this);
                enabled = false;
                return;
            }
            _state = new PlayerLifeState(_startingLives > 0 ? _startingLives : _tuning.StartingLives, _tuning.RespawnDelay, _tuning.InvulnerabilityDuration,
                _tuning.EndRunWhenOutOfLives);
            _state.OnLivesChanged += lives => OnLivesChanged?.Invoke(lives);
            _state.OnStatusChanged += HandleStatusChanged;
        }

        private void Update()
        {
            _state.Tick(Time.deltaTime);
        }

        /// <summary>
        /// Ships at the start of the run, instead of the tuning's (a difficulty mode). Only counts before this component
        /// wakes up, so GameInstaller sets it. 0 = the tuning's.
        /// </summary>
        public void UseStartingLives(int lives) => _startingLives = lives;

        public void AddLives(int count) => _state.AddLives(count);
        public void RemoveLives(int count) => _state.RemoveLives(count);
        public void GrantInvulnerability(float seconds) => _state.GrantInvulnerability(seconds);

        /// <summary>A shield of this radius is round the ship: things touch that instead. 0 = no shield.</summary>
        public void SetGuardRadius(float radius) => _guardRadius = radius;

        /// <summary>Destroys the ship with no known cause: effects burst evenly.</summary>
        public bool TryDestroy() => TryDestroy(new DestructionEvent(_ship.Position));

        /// <summary>Destroys the ship by something at <paramref name="instigatorAngle"/>: effects are pushed away from it.</summary>
        public bool TryDestroy(float instigatorAngle) =>
            TryDestroy(new DestructionEvent(_ship.Position, instigatorAngle));

        private bool TryDestroy(DestructionEvent destruction)
        {
            if (!_state.TryDestroy()) return false;
            Destroyed?.Invoke(destruction);
            return true;
        }

        private void HandleStatusChanged(PlayerStatus status)
        {
            if (status == PlayerStatus.Respawning || status == PlayerStatus.Dead)
            {
                _ship.StopAtCurrentPosition();
                _visual.SetActive(false);
            }
            else if (!_visual.activeSelf)
            {
                _ship.ResetAfterRespawn();
                _visual.SetActive(true);
            }
            OnStatusChanged?.Invoke(status);
        }
    }
}
