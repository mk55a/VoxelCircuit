using System;
using CylinderShooter.Core;
using CylinderShooter.Core.PowerUps;
using CylinderShooter.Core.Scoring;
using CylinderShooter.Effects;
using CylinderShooter.Ship;
using UnityEngine;

namespace CylinderShooter.PowerUps
{
    /// <summary>
    /// A drone that brings one power-up, once per run or again after more kills: it counts the player's kills, flies in from above the arena, hovers
    /// where it stopped and gives its load to the ship that flies through it. Enemies and bullets don't touch it.
    /// GameInstaller connects it. The object stays active and hidden in the scene until it is needed.
    /// </summary>
    [DefaultExecutionOrder(110)]    // after the ship has moved (like PlayerContact)
    public sealed class PowerUpDrop : MonoBehaviour
    {
        [Tooltip("When it comes, how it flies and what it gives (e.g. Tuning/Player/PowerUpDrop_TwinShot).")]
        [SerializeField] private PowerUpDropProfile _profile;
        [Tooltip("Child holding everything that is drawn. Hidden until it comes.")]
        [SerializeField] private GameObject _visual;
        [Tooltip("Child of the visual with what it carries. Hidden once taken.")]
        [SerializeField] private GameObject _load;
        [Tooltip("Spun round their own up axis.")]
        [SerializeField] private Transform[] _rotors;

        private PowerUpDropState _state;
        private IKillReport _kills;
        private IRunEvents _run;
        private ShipController _ship;
        private PlayerLife _life;
        private float _cylinderRadius;
        private float _angle;
        private CylinderPosition _previous;
        private CylinderPosition _shipPrevious;

        public PowerUpDropPhase Phase => _state?.Phase ?? PowerUpDropPhase.Waiting;

        /// <summary>The player has just taken it.</summary>
        public event Action Taken;

        /// <summary>Called by GameInstaller, before this object's own Awake.</summary>
        /// <param name="kills">Where kills are reported.</param>
        /// <param name="run">Optional: a new run takes the power-up away and lets the drone come again.</param>
        public void Initialize(IKillReport kills, IRunEvents run, ShipController ship, PlayerLife life, float cylinderRadius)
        {
            string missing =
                _profile == null ? "its 'Profile' (a PowerUpDrop_... asset in Tuning/Player)" :
                _profile.Effect == null ? $"an 'Effect' on its profile '{_profile.name}' (a PowerUp_... asset in Tuning/Player)" :
                _visual == null ? "its 'Visual' (the child that is drawn)" :
                _load == null ? "its 'Load' (the child with what it carries)" :
                kills == null ? "a working Enemy Pool, Enemy Spawner and Level Manager on GameInstaller (it counts kills)" :
                ship == null ? "the ship: set 'Player Life' on GameInstaller to the Ship" : null;
            if (missing != null)
            {
                Debug.LogError($"{nameof(PowerUpDrop)} '{name}' will not come: it needs {missing}.", this);
                enabled = false;
                return;
            }
            Disconnect();
            _state = new PowerUpDropState(_profile);
            _kills = kills;
            _run = run;
            _ship = ship;
            _life = life;
            _cylinderRadius = cylinderRadius;
            _kills.EnemyKilled += OnEnemyKilled;
            if (_run != null) _run.RunStarted += OnRunStarted;
            _visual.SetActive(false);
        }

        private void OnDestroy() => Disconnect();

        private void Disconnect()
        {
            if (_kills != null) _kills.EnemyKilled -= OnEnemyKilled;
            if (_run != null) _run.RunStarted -= OnRunStarted;
            _kills = null;
            _run = null;
        }

        private void OnRunStarted()
        {
            _state.Reset();
            _visual.SetActive(false);
            _profile.Effect.Remove(_ship);
        }

        private void OnEnemyKilled(int score, DestructionCause cause)
        {
            if (!enabled || cause != DestructionCause.Shot || !_state.AddKill()) return;
            _angle = _ship.Position.Angle - _ship.FacingSign * _profile.DistanceAhead / _cylinderRadius;
            _load.SetActive(true);
            _visual.SetActive(true);
            _previous = Place();
            _shipPrevious = _ship.Position;
        }

        private void LateUpdate()
        {
            if (_state == null || !_state.IsVisible) return;
            _state.Tick(Time.deltaTime);
            if (!_state.IsVisible)
            {
                _visual.SetActive(false);
                return;
            }
            var now = Place();
            float turn = _profile.RotorSpeed * 360f * Time.deltaTime;
            for (int i = 0; i < _rotors.Length; i++) _rotors[i].Rotate(0f, turn, 0f, Space.Self);

            var ship = _ship.Position;
            if (_state.CanBeTaken && (_life == null || _life.CanControl) && CylinderContact.SweptSpheres(_shipPrevious, ship,
                    0f, _previous, now, _profile.PickupRadius, _cylinderRadius))
                Take();
            _previous = now;
            _shipPrevious = ship;
        }

        private void Take()
        {
            if (!_profile.Effect.Apply(_ship))
            {
                Debug.LogError($"'{_profile.Effect.name}' could not be given to the ship: it needs {_profile.Effect.Needs}.", this);
                enabled = false;
                return;
            }
            _state.TryTake();
            _load.SetActive(false);
            if (_profile.Pulse != null && ServiceLocator.TryGet<IPulseEmitter>(out var pulses))
                pulses.Emit(_ship.Position.ToWorld(_cylinderRadius), _profile.PulseRadius, _profile.Pulse);
            Taken?.Invoke();
        }

        private CylinderPosition Place()
        {
            var position = new CylinderPosition(_angle, _profile.HoverHeight + _state.HeightOffset);
            transform.SetPositionAndRotation(position.ToWorld(_cylinderRadius),
                Quaternion.LookRotation(-CylinderSpace.Tangent(_angle), Vector3.up));
            return position;
        }
    }
}
