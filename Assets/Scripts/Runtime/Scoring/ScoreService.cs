using System;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
using UnityEngine;

namespace CylinderShooter.Scoring
{
    /// <summary>
    /// Keeps the score for one run. It listens to kills (from the enemy pool) and to the player being hit, and nothing
    /// else knows about it: the HUD reads it through <see cref="IScoreReadout"/>. Kills are collected during the frame
    /// and raise the bonus together at the end of it, so a shockwave that kills 20 counts as one +0.20x rise.
    /// GameInstaller connects it and registers it as a service.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScoreService : MonoBehaviour, IScoreReadout, IBonusAccount
    {
        [Tooltip("The scoring rules (Tuning/Scoring/ScoreProfile).")]
        [SerializeField] private ScoreProfile _profile;

        private ScoreKeeper _keeper;
        private IKillReport _kills;
        private IPlayerWatch _player;
        private Action<int, DestructionCause> _onKilled;
        private Action _onHit;
        private int _killsThisFrame;

        public long Score => _keeper?.Score ?? 0;
        public double Bonus => _keeper?.Bonus.Value ?? 1.0;
        public BonusPhase Phase => _keeper?.Bonus.Phase ?? BonusPhase.Idle;

        public event Action<int> BonusRaised;
        public event Action BonusLost;
        public event Action BonusSpent;

        void Awake() => EnsureReady();

        /// <summary>
        /// Called by GameInstaller with where kills and hits come from. Either may be null (nothing scores).
        /// GameInstaller runs first (execution order -100), so this can come before this object's own Awake: it sets
        /// itself up here rather than relying on Awake having run.
        /// </summary>
        public void Initialize(IKillReport kills, IPlayerWatch player)
        {
            if (!EnsureReady()) return;
            Unsubscribe();
            _kills = kills;
            _player = player;
            if (_kills != null) _kills.EnemyKilled += _onKilled;
            if (_player != null) _player.Hit += _onHit;
        }

        void OnDestroy() => Unsubscribe();

        private bool EnsureReady()
        {
            if (_keeper != null) return true;
            if (_profile == null)
            {
                Debug.LogError($"{nameof(ScoreService)}: Profile is empty: use Tuning/Scoring/ScoreProfile.", this);
                enabled = false;
                return false;
            }
            _keeper = new ScoreKeeper(_profile);
            _onKilled = HandleKilled;
            _onHit = HandleHit;
            return true;
        }

        private void Unsubscribe()
        {
            if (_kills != null) _kills.EnemyKilled -= _onKilled;
            if (_player != null) _player.Hit -= _onHit;
        }

        private void HandleKilled(int killScore, DestructionCause cause)
        {
            if (!enabled || !cause.IsKill()) return;
            _keeper.AddKill(killScore);
            _killsThisFrame++;
        }

        public bool Spend(float amount)
        {
            if (_keeper == null || !enabled) return false;
            if (_keeper.Bonus.Spend(amount) > 0) BonusSpent?.Invoke();
            return _keeper.Bonus.Steps > 0;
        }

        private void HandleHit()
        {
            if (!enabled) return;
            _killsThisFrame = 0;
            if (_keeper.Bonus.Steps == 0) return;
            _keeper.Bonus.Reset();
            BonusLost?.Invoke();
        }

        void LateUpdate()
        {
            if (_killsThisFrame > 0)
            {
                int kills = _killsThisFrame;
                _killsThisFrame = 0;
                _keeper.EndBatch(kills);
                BonusRaised?.Invoke(kills);
            }
            else if (_keeper.Bonus.Tick(Time.deltaTime))
            {
                BonusLost?.Invoke();
            }
        }
    }
}
