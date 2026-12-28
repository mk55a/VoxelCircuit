using System.Collections.Generic;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
using CylinderShooter.Effects;
using CylinderShooter.Enemies;
using CylinderShooter.Levels;
using CylinderShooter.PowerUps;
using CylinderShooter.Scoring;
using CylinderShooter.Ship;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using CylinderShooter.Debugging;
#endif

namespace CylinderShooter.Combat
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameInstaller : MonoBehaviour
    {
        [SerializeField] private CylinderConfig _cylinder;
        [SerializeField] private BulletPool _bulletPool;
        [Tooltip("Optional: shots fired by enemies (e.g. the Spitter), shared by all of them.")]
        [SerializeField] private EnemyShotPool _enemyShots;
        [Tooltip("Optional: shared voxel debris for destruction effects.")]
        [SerializeField] private VoxelDebris _debris;
        [Tooltip("Optional: shared energy pulses for destruction effects.")]
        [SerializeField] private PulseEmitter _pulses;
        [Tooltip("Optional: the scene's shockwave (the player's special move).")]
        [SerializeField] private ShockwaveEmitter _shockwave;
        [Tooltip("Optional: runs the scene's level (waves and stages).")]
        [SerializeField] private LevelManager _levelManager;
        [Tooltip("Optional: the scene's enemy pool, prepared with every enemy the level can spawn.")]
        [SerializeField] private EnemyPool _enemyPool;
        [Tooltip("Optional: brings the director's groups into the arena. Needs the Enemy Pool.")]
        [SerializeField] private EnemySpawner _enemySpawner;
        [Tooltip("Optional: keeps the score and bonus (the HUD reads it). Scores the Enemy Pool's kills.")]
        [SerializeField] private ScoreService _score;
        [Tooltip("Optional: the player's life (on the Ship), so the HUD can show lives. Empty = taken from the Enemy " +
                 "Spawner's ship.")]
        [SerializeField] private PlayerLife _playerLife;

        [Tooltip("Optional: power-ups that come during a run (e.g. the Twin Shot Drone). Need the Enemy Pool and the ship.")]
        [SerializeField] private PowerUpDrop[] _powerUps;

        [Tooltip("Optional: the scene's shield round the ship (Prefabs/Player/PlayerShield). The shield power-up needs it.")]
        [SerializeField] private PlayerShield _shield;

        [Tooltip("Optional: ramming while boosting, with the shock cone and the scrap (on Prefabs/Player/PlayerBoost).")]
        [SerializeField] private BoostRam _boostRam;
        [Tooltip("Optional: the half circle above the ship that shows the boost left (on Prefabs/Player/PlayerBoost).")]
        [SerializeField] private BoostGauge _boostGauge;

        [Tooltip("Optional: the shockwaves the player has and earns (the 'Shockwave Stock' object). Empty = no limit.")]
        [SerializeField] private ShockwaveStock _shockwaveStock;

        TargetRegistry _targets;
        ContactHazardRegistry _hazards;
        // Kept separately: LevelManager may already be destroyed when this is.
        IRunEvents _runEvents;
        PlayerWatch _playerWatch;
        ILivesReadout _lives;
        bool _hasEnemyShots;
        bool _hasShield;
        bool _hasStock;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        IRunDebug _runDebug;
#endif

        void Awake()
        {
            _targets = new TargetRegistry();
            _hazards = new ContactHazardRegistry();
            _bulletPool.Initialize(_cylinder.Radius, _targets);

            ServiceLocator.Register(_cylinder);
            ServiceLocator.Register<ITargetRegistry>(_targets);
            ServiceLocator.Register<IBulletPool>(_bulletPool);
            ServiceLocator.Register(_hazards);
            _hasEnemyShots = _enemyShots != null && _enemyShots.Initialize(_cylinder.Radius, _hazards);
            if (_hasEnemyShots) ServiceLocator.Register<IEnemyShotPool>(_enemyShots);

            if (_debris != null)
            {
                _debris.Initialize(_cylinder);
                ServiceLocator.Register<IDebrisEmitter>(_debris);
            }
            if (_pulses != null) ServiceLocator.Register<IPulseEmitter>(_pulses);
            if (_shockwave != null) ServiceLocator.Register<IShockwaveEmitter>(_shockwave);

            bool canSpawn = false;
            if (_levelManager != null && _enemyPool != null && _enemySpawner != null && _levelManager.Level != null)
            {
                var enemies = new List<EnemyDefinition>();
                _levelManager.Level.CollectEnemies(enemies);
                canSpawn = _enemyPool.Initialize(enemies);
            }
            if (canSpawn && _enemySpawner.Ship != null)
                _playerWatch = new PlayerWatch(_enemySpawner.Ship, _enemySpawner.Ship.GetComponent<PlayerLife>());
            if (_levelManager != null && _levelManager.Initialize(new HazardBattlefield(_hazards, canSpawn ? _enemySpawner : null),
                    canSpawn ? _enemySpawner : null, canSpawn ? _enemyPool : null, _playerWatch,
                    canSpawn ? _enemyPool : null))
            {
                _runEvents = _levelManager.Run;
                ServiceLocator.Register(_runEvents);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                _runDebug = _levelManager.RunDebug;
                ServiceLocator.Register(_runDebug);
#endif
            }

            if (_score != null)
            {
                _score.Initialize(canSpawn ? _enemyPool : null, _playerWatch);
                ServiceLocator.Register<IScoreReadout>(_score);
                ServiceLocator.Register<IBonusAccount>(_score);
            }

            _hasStock = _shockwaveStock != null && _shockwaveStock.Initialize(canSpawn ? _enemyPool : null);
            if (_hasStock)
            {
                ServiceLocator.Register<IShockwaveStock>(_shockwaveStock);
                ServiceLocator.Register<IShockwaveReadout>(_shockwaveStock);
            }

            var life = _playerLife != null ? _playerLife
                : _enemySpawner != null && _enemySpawner.Ship != null ? _enemySpawner.Ship.GetComponent<PlayerLife>() : null;
            if (life != null)
            {
                // Before the player's own Awake: this object wakes up first.
                if (_levelManager != null && _levelManager.Difficulty != null)
                    life.UseStartingLives(_levelManager.Difficulty.Ships);
                _lives = life;
                ServiceLocator.Register(_lives);
            }

            _hasShield = _shield != null && _shield.Initialize(life, _cylinder.Radius);
            if (_hasShield) ServiceLocator.Register<IPlayerShield>(_shield);

            if (_boostRam != null) _boostRam.Initialize(life, _cylinder.Radius);
            if (_boostGauge != null) _boostGauge.Initialize(life, _cylinder.Radius);

            if (_powerUps == null) return;
            for (int i = 0; i < _powerUps.Length; i++)
                if (_powerUps[i] != null)
                    _powerUps[i].Initialize(canSpawn ? _enemyPool : null, _runEvents, life != null ? life.Ship : null, life,
                        _cylinder.Radius);
        }

        void OnDestroy()
        {
            ServiceLocator.Unregister(_cylinder);
            ServiceLocator.Unregister<ITargetRegistry>(_targets);
            ServiceLocator.Unregister<IBulletPool>(_bulletPool);
            ServiceLocator.Unregister(_hazards);
            if (_hasEnemyShots) ServiceLocator.Unregister<IEnemyShotPool>(_enemyShots);
            if (_debris != null) ServiceLocator.Unregister<IDebrisEmitter>(_debris);
            if (_pulses != null) ServiceLocator.Unregister<IPulseEmitter>(_pulses);
            if (_shockwave != null) ServiceLocator.Unregister<IShockwaveEmitter>(_shockwave);
            if (_runEvents != null) ServiceLocator.Unregister(_runEvents);
            if (_score != null)
            {
                ServiceLocator.Unregister<IScoreReadout>(_score);
                ServiceLocator.Unregister<IBonusAccount>(_score);
            }
            if (_lives != null) ServiceLocator.Unregister(_lives);
            if (_hasShield) ServiceLocator.Unregister<IPlayerShield>(_shield);
            if (_hasStock)
            {
                ServiceLocator.Unregister<IShockwaveStock>(_shockwaveStock);
                ServiceLocator.Unregister<IShockwaveReadout>(_shockwaveStock);
            }
            _playerWatch?.Dispose();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_runDebug != null) ServiceLocator.Unregister(_runDebug);
#endif
        }
    }
}
