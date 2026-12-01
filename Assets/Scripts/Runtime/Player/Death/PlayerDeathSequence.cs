using System;
using CylinderShooter.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// The player's death: on impact the game slows down and a fireball swells where the ship was; at the burst the
    /// game speed snaps back (so the explosion feels heavy), the fireball grows outward and destroys every enemy it
    /// reaches (debris only, no score), and the ship reappears at the same place as it fades. On the last life it
    /// raises <see cref="Finished"/> with true instead, and the game over screen takes it from there.
    /// The timeline is <see cref="DeathSequenceState"/>; this moves time, the fireball and the ship.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerDeathSequence : MonoBehaviour
    {
        private static readonly int HeatId = Shader.PropertyToID("_Heat");
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");

        [Tooltip("The player's life (on the Ship).")]
        [SerializeField] private PlayerLife _life;
        [Tooltip("Timing, blast radius and fireball sizes (Tuning/Player/DeathProfile).")]
        [SerializeField] private DeathProfile _profile;
        [Tooltip("The fireball: a child sphere with the Death Blast material. Hidden until a death.")]
        [SerializeField] private MeshRenderer _fireball;

        private DeathSequenceState _state;
        private ITargetRegistry _targets;
        private CylinderConfig _cylinder;
        private MaterialPropertyBlock _block;
        private Action<DestructionEvent> _onDestroyed;
        private Vector3 _center;
        private float _baseTimeScale = 1f;
        private float _seed;

        /// <summary>The sequence ended. True = no lives left (the run is over).</summary>
        public event Action<bool> Finished;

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
            _block = new MaterialPropertyBlock();
            _fireball.enabled = false;
            _onDestroyed = HandleDestroyed;
            _life.Destroyed += _onDestroyed;
        }

        void Start()
        {
            ServiceLocator.TryGet(out _targets);
            ServiceLocator.TryGet(out _cylinder);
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
            _center = _cylinder != null ? death.Position.ToWorld(radius) : _life.transform.position;
            _seed = Random.Range(0f, 100f);
            _state.Begin();
            _fireball.transform.position = _center;
            _fireball.enabled = true;
            Apply();
        }

        void Update()
        {
            if (!IsPlaying) return;
            _state.Tick(Time.unscaledDeltaTime, out _, out bool respawn, out bool finished);
            Time.timeScale = _baseTimeScale * _state.TimeScale;
            Apply();
            if (_state.Phase == DeathPhase.Releasing || finished) ClearEnemies(CurrentSize() * 0.5f);
            if (respawn && _life.Status == PlayerStatus.Respawning) _life.CompleteRespawn();
            if (!finished) return;

            _fireball.enabled = false;
            Time.timeScale = _baseTimeScale;
            if (_life.Status == PlayerStatus.Respawning) _life.CompleteRespawn();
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
            float size = CurrentSize();
            _fireball.transform.localScale = new Vector3(size, size, size);
            bool charging = _state.Phase == DeathPhase.Charging;
            float heat = charging
                ? Mathf.Lerp(_profile.Heat.x, _profile.Heat.y, _state.ChargeProgress)
                : _profile.Heat.y;
            float fade = charging ? 0f : _state.ReleaseProgress * _state.ReleaseProgress;
            _fireball.GetPropertyBlock(_block);
            _block.SetFloat(HeatId, heat);
            _block.SetFloat(FadeId, fade);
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
