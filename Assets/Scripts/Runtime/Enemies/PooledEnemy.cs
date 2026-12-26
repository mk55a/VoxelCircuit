using System;
using CylinderShooter.Core;
using CylinderShooter.Formations;
using CylinderShooter.Ship;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>
    /// What enemies share whatever they do (Lancer, Spitter, Gunner): their place in a formation, health, spawning from
    /// the pool, and being hit, rammed or cleared. The enemy itself only adds how it attacks and which way it faces.
    /// </summary>
    public abstract class PooledEnemy : MonoBehaviour, IDamageable, IContactHazard, IDestructible, IHitReporter,
        IFormationMember, IBlastTarget, IRamTarget
    {
        [Tooltip("The player ship. Set automatically when spawned; only needed for one placed in a scene by hand.")]
        [SerializeField] private ShipController _target;
        [Tooltip("Where a hand-placed one is, in degrees round the ring.")]
        [SerializeField] private float _startAngleDegrees;
        [Tooltip("Height of a hand-placed one's centre. The base ring's deck is at -7, so about -6 stands on it.")]
        [SerializeField] private float _startHeight = -5.95f;

        private ITargetRegistry _targets;
        private PlayerLife _playerLife;
        private CylinderPosition _position;
        private int _health;
        private FormationMotion _formation;
        private int _formationSlot;
        private Action<IFormationMember> _onReturned;
        private CylinderPosition _spawnPosition;
        private bool _hasSpawn;

        public abstract bool HasValidTuning { get; }
        public abstract float Radius { get; }

        public bool IsAlive => _health > 0;
        public Vector3 Position => transform.position;
        public FormationMotion Formation => _formation;
        public CylinderPosition PreviousContactPosition { get; private set; }
        public CylinderPosition ContactPosition => _position;

        protected CylinderConfig Cylinder { get; private set; }
        protected ContactHazardRegistry Hazards { get; private set; }
        protected CylinderPosition PlayerPosition => new CylinderPosition(_target.Angle, _target.Height);

        /// <summary>Which way the model points: its forward along the screen, its side to the camera.</summary>
        protected abstract Quaternion FacingAt(CylinderPosition position);

        /// <summary>Hits it takes to destroy it.</summary>
        protected abstract int StartingHealth { get; }

        public event Action<DestructionEvent> Destroyed;
        public event Action HitTaken;

        /// <summary>Resolve services and create state. Return what is missing (shown as an error), or null when ready.</summary>
        protected abstract string Prepare();

        /// <summary>Back to its starting state: it has just been placed.</summary>
        protected abstract void OnPlaced();

        /// <param name="alongRing">Metres round the ring to the player.</param>
        protected abstract void Attack(float deltaTime, float alongRing, bool playerTargetable);

        /// <summary>Destroyed or cleared: stop everything it was doing.</summary>
        protected abstract void OnRemoved();

        public void PrepareSpawn(ShipController target, FormationMotion formation, int slot,
            Action<IFormationMember> onReturned)
        {
            if (gameObject.activeSelf || target == null || formation == null || onReturned == null)
                throw new InvalidOperationException($"A pooled {GetType().Name} must be inactive and have a target, formation and owner.");
            _target = target;
            _playerLife = target.GetComponent<PlayerLife>();
            _formation = formation;
            _formationSlot = slot;
            _onReturned = onReturned;
            _spawnPosition = formation.PositionAt(slot);
            _hasSpawn = true;
            OnPrepared(_spawnPosition);
        }

        public Quaternion SpawnRotation => FacingAt(_spawnPosition);

        /// <summary>It will wake up here, after materialising. It may not have been awake before.</summary>
        protected virtual void OnPrepared(CylinderPosition position) { }

        private void Awake()
        {
            if (_target != null && _playerLife == null) _playerLife = _target.GetComponent<PlayerLife>();
            string problem =
                !HasValidTuning ? $"needs a tuning asset in 'Tuning' (Assets/Tuning/Enemies/{GetType().Name}Tuning) with positive values"
                : _target == null ? "needs the player ship in 'Target' (set automatically when it is spawned)"
                : _playerLife == null ? "has a target ship without PlayerLife (Cylinder Shooter > Add Player Lives To Scene)"
                : null;
            if (problem == null)
            {
                Cylinder = ServiceLocator.Get<CylinderConfig>();
                Hazards = ServiceLocator.Get<ContactHazardRegistry>();
                problem = Prepare();
            }
            if (problem != null)
            {
                Debug.LogError($"{GetType().Name} {problem}.", this);
                enabled = false;
                return;
            }
            _targets = ServiceLocator.Get<ITargetRegistry>();
        }

        private void OnEnable()
        {
            if (!enabled || _targets == null) return;

            _position = _hasSpawn ? _spawnPosition
                : new CylinderPosition(_startAngleDegrees * Mathf.Deg2Rad, _startHeight);
            _hasSpawn = false;
            PreviousContactPosition = _position;
            _health = StartingHealth;
            OnPlaced();
            ApplyPosition();
            _targets.Register(this);
            Hazards.Register(this);
        }

        private void Update()
        {
            PreviousContactPosition = _position;
            if (_formation != null) _position = _formation.PositionAt(_formationSlot);
            float alongRing = Mathf.Abs(CylinderSpace.ShortestDelta(_position.Angle, _target.Angle)) * Cylinder.Radius;
            Attack(Time.deltaTime, alongRing, _playerLife.CanControl);
            ApplyPosition();
        }

        private void OnDisable()
        {
            _health = 0;
            if (_targets != null)
            {
                _targets.Unregister(this);
                Hazards.Unregister(this);
                OnRemoved();
            }
            _formation?.RemoveMember();
            _formation = null;
            _hasSpawn = false;
            var onReturned = _onReturned;
            _onReturned = null;
            onReturned?.Invoke(this);
        }

        public void TakeHit(int damage)
        {
            if (!IsAlive || damage <= 0) return;
            _health -= damage;
            if (_health > 0) HitTaken?.Invoke();
            else Die(DestructionCause.Shot);
        }

        public void DestroyOnContact()
        {
            if (IsAlive) Die(DestructionCause.Contact);
        }

        /// <summary>Rammed by the boosting ship: gone in one hit, however tough it is.</summary>
        public void DestroyByRam()
        {
            if (IsAlive) Die(DestructionCause.Ram);
        }

        public void DestroyByBlast()
        {
            if (IsAlive) Die(DestructionCause.Blast);
        }

        private void Die(DestructionCause cause)
        {
            _health = 0;
            Destroyed?.Invoke(new DestructionEvent(_position, _target.Angle, cause));
            gameObject.SetActive(false);
        }

        private void ApplyPosition() =>
            transform.SetPositionAndRotation(_position.ToWorld(Cylinder.Radius), FacingAt(_position));
    }
}
