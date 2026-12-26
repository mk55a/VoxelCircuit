using System;
using CylinderShooter.Core;
using CylinderShooter.Formations;
using CylinderShooter.Ship;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CylinderShooter.Enemies
{
    public sealed class Chaser : MonoBehaviour, IDamageable, IContactHazard, IDestructible, IFormationMember, IBlastTarget, IRamTarget,
        IDroneReadout
    {
        [Header("Configuration")]
        [SerializeField] private ChaserTuning _tuning;
        [SerializeField] private ShipController _target;
        [SerializeField] private float _startAngleDegrees;
        [SerializeField] private float _startHeight;
        [SerializeField] private float _startHeadingDegrees;

        private ITargetRegistry _targets;
        private CylinderConfig _cylinder;
        private CylinderPosition _position;
        private readonly DronePilot _pilot = new DronePilot();
        private float _heading;
        private int _health;
        private ContactHazardRegistry _hazards;
        private FormationMotion _formation;
        private int _formationSlot;
        private Action<IFormationMember> _onReturned;
        private CylinderPosition _spawnPosition;
        private float _spawnHeading;
        private bool _hasSpawn;

        public bool IsAlive => _health > 0;
        public bool HasValidTuning => _tuning != null && _tuning.HitRadius > 0f && _tuning.Health > 0;
        public Vector3 Position => transform.position;
        public float Radius => _tuning.HitRadius;
        /// <summary>Crashing into it takes more than shooting it: see the tuning.</summary>
        float IContactHazard.Radius => _tuning.ContactRadius;
        public CylinderPosition PreviousContactPosition { get; private set; }
        public CylinderPosition ContactPosition => _position;
        public bool IsInFormation => _formation != null;
        public FormationMotion Formation => _formation;
        /// <summary>In a formation nobody is at the controls yet.</summary>
        public PilotPhase Phase => _pilot.Phase;
        public float Brake => IsInFormation ? 0f : _pilot.Brake;
        public float Warning => IsInFormation ? 0f : _pilot.Warning;

        /// <summary>Shot down or crashed into the player; not raised when cleared or returned to a pool.</summary>
        public event Action<DestructionEvent> Destroyed;

        public void PrepareSpawn(ShipController target, FormationMotion formation, int slot,
            Action<IFormationMember> onReturned)
        {
            if (gameObject.activeSelf || target == null || formation == null || onReturned == null)
                throw new InvalidOperationException("A pooled Chaser must be inactive and have a target, formation and owner.");
            _target = target;
            _formation = formation;
            _formationSlot = slot;
            _onReturned = onReturned;
            _spawnPosition = formation.PositionAt(slot);
            _spawnHeading = formation.HeadingAt(slot);
            _hasSpawn = true;
        }

        private void Awake()
        {
            if (_tuning == null || _target == null)
            {
                Debug.LogError("Chaser requires tuning and a ship target.", this);
                enabled = false;
                return;
            }

            _targets = ServiceLocator.Get<ITargetRegistry>();
            _hazards = ServiceLocator.Get<ContactHazardRegistry>();
            _cylinder = ServiceLocator.Get<CylinderConfig>();
            if (_cylinder.Radius <= 0f || _cylinder.MinHeight >= _cylinder.MaxHeight)
            {
                Debug.LogError("Chaser requires a positive radius and valid height bounds.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (!enabled || _targets == null)
            {
                return;
            }

            _position = _hasSpawn ? _spawnPosition : new CylinderPosition(_startAngleDegrees * Mathf.Deg2Rad,
                Mathf.Clamp(_startHeight, _cylinder.MinHeight, _cylinder.MaxHeight));
            _heading = _hasSpawn ? _spawnHeading : _startHeadingDegrees;
            _hasSpawn = false;
            PreviousContactPosition = _position;
            _health = _tuning.Health;
            TakeControls();
            ApplyPosition();
            _targets.Register(this);
            _hazards.Register(this);
        }

        private void Update()
        {
            PreviousContactPosition = _position;
            var targetPosition = new CylinderPosition(_target.Angle, _target.Height);
            if (_formation != null)
            {
                _position = _formation.PositionAt(_formationSlot);
                _heading = _formation.HeadingAt(_formationSlot);
                if (_target.IsPresent && _formation.IsWithinDetectionRange(_position, targetPosition))
                {
                    _formation.RemoveMember();
                    _formation = null;
                    TakeControls();
                }
                ApplyPosition();
                return;
            }
            _position = _pilot.Fly(_position, targetPosition, _target.IsPresent, IsMyTurnToLunge(), _tuning,
                _cylinder.Radius, _cylinder.MinHeight, _cylinder.MaxHeight, Time.deltaTime);
            _heading = _pilot.NoseDegrees;
            KeepApart();
            ApplyPosition();
        }

        /// <summary>They take turns: a whole group lunging together can't be dodged, and looks like a machine.</summary>
        private bool IsMyTurnToLunge()
        {
            if (!_pilot.IsReadyToLunge) return false;       // nearly always: then nobody has to be counted
            int attacking = 0;
            var hazards = _hazards.Hazards;
            for (int i = 0; i < hazards.Count; i++)
                if (hazards[i] is Chaser other && !other.IsInFormation && other._pilot.IsAttacking) attacking++;
            return attacking < _tuning.LungesAtOnce;
        }

        /// <summary>Every Chaser gets its own pilot, with its own reaction, speed and favourite side.</summary>
        private void TakeControls() => _pilot.TakeOver(
            new PilotTraits(Random.value, Random.value, Random.value, Random.value, Random.value), _heading, _tuning);

        /// <summary>
        /// They all steer at the same ship, so without this their paths meet and three of them look like one. Those still in
        /// formation are avoided too, but only free ones give way.
        /// </summary>
        private void KeepApart()
        {
            if (_tuning.KeepApart <= 0f) return;
            var separation = new Separation(_position, _tuning.KeepApart, _cylinder.Radius);
            var hazards = _hazards.Hazards;
            bool isFirst = false;                       // becomes true once this one has been passed in the list
            for (int i = 0; i < hazards.Count; i++)
            {
                if (hazards[i] is not Chaser other) continue;
                if (ReferenceEquals(other, this)) isFirst = true;
                else separation.Add(other._position, isFirst);
            }
            _position = separation.Apply(_tuning.KeepApartSpeed, Time.deltaTime, _cylinder.MinHeight, _cylinder.MaxHeight);
        }

        private void OnDisable()
        {
            _health = 0;
            _targets?.Unregister(this);
            _hazards?.Unregister(this);
            if (_formation != null) _formation.RemoveMember();
            _formation = null;
            _hasSpawn = false;
            var onReturned = _onReturned;
            _onReturned = null;
            onReturned?.Invoke(this);
        }

        public void TakeHit(int damage)
        {
            if (!IsAlive || damage <= 0)
            {
                return;
            }

            _health -= damage;
            if (_health <= 0)
            {
                DestroyInPlay(DestructionCause.Shot);
            }
        }

        public void DestroyOnContact()
        {
            if (IsAlive)
            {
                DestroyInPlay(DestructionCause.Contact);
            }
        }

        /// <summary>Rammed by the boosting ship.</summary>
        public void DestroyByRam()
        {
            if (IsAlive) DestroyInPlay(DestructionCause.Ram);
        }

        public void DestroyByBlast()
        {
            if (IsAlive) DestroyInPlay(DestructionCause.Blast);
        }

        private void DestroyInPlay(DestructionCause cause)
        {
            // The ship is the instigator: effects are pushed away from it.
            Destroyed?.Invoke(_target != null
                ? new DestructionEvent(_position, _target.Angle, cause)
                : new DestructionEvent(_position, cause));
            gameObject.SetActive(false);
        }

        public Quaternion SpawnRotation => Facing(_spawnPosition.Angle, _spawnHeading);

        private void ApplyPosition() => transform.SetPositionAndRotation(_position.ToWorld(_cylinder.Radius),
            Facing(_position.Angle, _heading));

        private static Quaternion Facing(float angle, float headingDegrees)
        {
            float heading = headingDegrees * Mathf.Deg2Rad;
            Vector3 direction = -CylinderSpace.Tangent(angle) * Mathf.Cos(heading)
                + Vector3.up * Mathf.Sin(heading);
            // Side-on to the camera: the model's side faces outward, and its up stays in the
            // screen plane, perpendicular to travel (pitches with the heading, never degenerate).
            // Flying left this points down. That is fine: the model looks the same from all four sides, so only the nose
            // turns and it never has to roll over (EnemyLookTests checks the model).
            return Quaternion.LookRotation(direction, Vector3.Cross(direction, CylinderSpace.Outward(angle)));
        }
    }
}
