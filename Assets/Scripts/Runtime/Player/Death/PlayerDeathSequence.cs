using System;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// The player's death: on impact the game slows down and a fireball swells where the ship was; at the burst the
    /// game speed snaps back (so the explosion feels heavy), the fireball grows outward and destroys every enemy it
    /// reaches (debris only, no score). The next ship forms later (<see cref="ShipReforming"/>). On the last life it
    /// raises <see cref="Finished"/> with true instead, and the game over screen takes it from there.
    /// The timeline is <see cref="DeathSequenceState"/>, the cooling gas is <see cref="FireballGas"/>; this moves
    /// time and the fireball. The glowing gas and the burning pieces
    /// (<see cref="BlastFragments"/>) outlive the sequence: they only look, the blast is over by then.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerDeathSequence : MonoBehaviour
    {
        private static readonly int HeatId = Shader.PropertyToID("_Heat");
        private static readonly int AmountId = Shader.PropertyToID("_Amount");
        private static readonly int HollowId = Shader.PropertyToID("_Hollow");
        private static readonly int FlowId = Shader.PropertyToID("_Flow");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");

        // The sphere is bigger than the fireball, so its lumps fit inside. The same number is in the shader (BOUNDS).
        private const float BoundsScale = 1.5f;

        [Tooltip("The player's life (on the Ship).")]
        [SerializeField] private PlayerLife _life;
        [Tooltip("Timing, blast radius and fireball sizes (Tuning/Player/DeathProfile).")]
        [SerializeField] private DeathProfile _profile;
        [Tooltip("The fireball: a child sphere with the Death Blast material. Hidden until a death.")]
        [SerializeField] private MeshRenderer _fireball;
        [Tooltip("Optional: burning pieces thrown out past the explosion (on this prefab).")]
        [SerializeField] private BlastFragments _fragments;
        [Tooltip("Optional: shows the next ship forming out of its cubes (on this prefab).")]
        [SerializeField] private ShipReforming _reforming;

        private DeathSequenceState _state;
        private FireballGas _gas;
        private ITargetRegistry _targets;
        private CylinderConfig _cylinder;
        private MaterialPropertyBlock _block;
        private Action<DestructionEvent> _onDestroyed;
        private Vector3 _center;
        private CylinderPosition _at;
        private IScoreReadout _score;
        private double _bonus = 1.0;
        private float _baseTimeScale = 1f;
        private float _seed;

        /// <summary>The sequence ended. True = no lives left (the run is over).</summary>
        public event Action<bool> Finished;

        /// <summary>The life it belongs to. Its ship is the one that was flown.</summary>
        public PlayerLife Life => _life;

        public bool IsPlaying => _state != null && _state.IsActive;

        void Awake()
        {
            string problem = _life == null ? "Life is empty: drag the Ship (Player Life)." :
                _profile == null ? "Profile is empty: use Tuning/Player/DeathProfile." :
                _fireball == null ? "Fireball is empty: drag the child 'Fireball' (a sphere with the Death Blast material)." :
                null;
            if (problem != null)
            {
                Debug.LogError($"{nameof(PlayerDeathSequence)}: {problem}", this);
                enabled = false;
                return;
            }
            _state = new DeathSequenceState(_profile);
            _gas = new FireballGas(_profile);
            _block = new MaterialPropertyBlock();
            _fireball.enabled = false;
            if (_fragments != null && !_fragments.Initialize(_profile)) _fragments = null;
            if (_reforming != null) _reforming.Initialize(_life, _profile.FormSeconds);
            _onDestroyed = HandleDestroyed;
            _life.Destroyed += _onDestroyed;
        }

        void Start()
        {
            ServiceLocator.TryGet(out _targets);
            ServiceLocator.TryGet(out _cylinder);
            ServiceLocator.TryGet(out _score);
        }

        void OnDestroy()
        {
            if (_life != null) _life.Destroyed -= _onDestroyed;
            if (IsPlaying) Time.timeScale = _baseTimeScale;
        }

        private void HandleDestroyed(DestructionEvent death)
        {
            if (!enabled) return;
            if (!IsPlaying) _baseTimeScale = Time.timeScale;   // the Level Debugger may have changed it
            float radius = _cylinder != null ? _cylinder.Radius : 0f;
            _at = death.Position;
            _center = _cylinder != null ? death.Position.ToWorld(radius) : _life.transform.position;
            _seed = Random.Range(0f, 100f);
            _state.Begin();
            _gas.Ignite();
            _fireball.enabled = true;
            Apply();
        }

        void Update()
        {
            if (IsPlaying) Advance();
            else if (_score != null) _bonus = _score.Bonus;     // the hit takes the bonus away, so this keeps the one before it
            if (!_gas.IsVisible) return;
            _gas.Tick(Time.deltaTime, _state.Phase != DeathPhase.Charging);
            _fireball.enabled = _gas.IsVisible;
            if (_gas.IsVisible) Apply();
        }

        private void Advance()
        {
            _state.Tick(Time.unscaledDeltaTime, out bool released, out bool finished);
            Time.timeScale = _baseTimeScale * _state.TimeScale;
            if (released && _fragments != null && _cylinder != null)
                _fragments.Throw(_at, _cylinder.Radius, BlastFragment.CountFor(_bonus, _profile));
            if (_state.Phase == DeathPhase.Releasing || finished) ClearEnemies(CurrentSize() * 0.5f);
            if (!finished) return;

            Time.timeScale = _baseTimeScale;
            Finished?.Invoke(_life.Status == PlayerStatus.Dead);
        }

        /// <summary>Fireball size (metres across) now: swells while charging, then bursts out to the blast radius.</summary>
        private float CurrentSize()
        {
            if (_state.Phase == DeathPhase.Charging)
                return Mathf.Lerp(_profile.StartSize, _profile.ChargeSize, 1f - (1f - _state.ChargeProgress) * (1f - _state.ChargeProgress));
            float burst = 1f - Mathf.Pow(1f - _state.ReleaseProgress, _profile.BurstEaseOut);
            return Mathf.Lerp(_profile.ChargeSize, _profile.BlastRadius * 2f, burst);
        }

        private void Apply()
        {
            float size = CurrentSize() * BoundsScale;
            _fireball.transform.localScale = new Vector3(size, size, size);
            _fireball.transform.position = _center + Vector3.up * _gas.Rise;
            float heat = Mathf.Lerp(_profile.Heat.x, _profile.Heat.y, _state.ChargeProgress) * _gas.Heat;
            _fireball.GetPropertyBlock(_block);
            _block.SetFloat(HeatId, heat);
            _block.SetFloat(AmountId, _gas.Amount);
            _block.SetFloat(HollowId, _gas.Hollow);
            _block.SetFloat(FlowId, _gas.Flow);
            _block.SetFloat(SeedId, _seed);
            _fireball.SetPropertyBlock(_block);
        }

        /// <summary>Destroys every blast target the fireball has reached. Backwards: destroyed enemies leave the list.</summary>
        private void ClearEnemies(float radius)
        {
            if (_targets == null) return;
            var targets = _targets.Targets;
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                if (i >= targets.Count) continue;
                var target = targets[i];
                if (!target.IsAlive || !(target is IBlastTarget blastTarget)) continue;
                float reach = radius + target.Radius;
                if ((target.Position - _center).sqrMagnitude <= reach * reach) blastTarget.DestroyByBlast();
            }
        }
    }
}
