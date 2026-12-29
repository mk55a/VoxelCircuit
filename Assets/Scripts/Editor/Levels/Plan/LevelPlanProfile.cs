using System;
using System.Collections.Generic;
using CylinderShooter.Core;
using CylinderShooter.Enemies;
using UnityEngine;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// What the Level Plan window has to assume, because it has no player: how long each enemy lives. An editor asset,
    /// not part of the game. Shown and changed in the window.
    /// </summary>
    public sealed class LevelPlanProfile : ScriptableObject, IEnemyLifetimes
    {
        [Tooltip("Runs averaged into one curve. More = smoother, but slower to redraw.")]
        [SerializeField, Range(10, 500)] private int _runs = 100;
        [Tooltip("Seconds an enemy lives when it isn't in the list below.")]
        [SerializeField, Min(0.1f)] private float _defaultLifetime = 5f;
        [Tooltip("Seconds each enemy lives, from appearing to being destroyed, on average.")]
        [SerializeField] private List<EnemyLifetime> _lifetimes = new List<EnemyLifetime>();

        public int Runs => Mathf.Clamp(_runs, 10, 500);

        public float SecondsAlive(IEnemyType type)
        {
            for (int i = 0; i < _lifetimes.Count; i++)
                if (_lifetimes[i] != null && _lifetimes[i].Enemy != null && ReferenceEquals(_lifetimes[i].Enemy, type))
                    return Mathf.Max(0.1f, _lifetimes[i].Seconds);
            return Mathf.Max(0.1f, _defaultLifetime);
        }

        public void SetLifetime(EnemyDefinition enemy, float seconds)
        {
            seconds = Mathf.Max(0.1f, seconds);
            for (int i = 0; i < _lifetimes.Count; i++)
            {
                if (_lifetimes[i] == null || _lifetimes[i].Enemy != enemy) continue;
                _lifetimes[i].Seconds = seconds;
                return;
            }
            _lifetimes.Add(new EnemyLifetime(enemy, seconds));
        }
    }

    [Serializable]
    public sealed class EnemyLifetime
    {
        [SerializeField] private EnemyDefinition _enemy;
        [SerializeField, Min(0.1f)] private float _seconds = 5f;

        public EnemyLifetime() { }

        public EnemyLifetime(EnemyDefinition enemy, float seconds)
        {
            _enemy = enemy;
            _seconds = seconds;
        }

        public EnemyDefinition Enemy => _enemy;

        public float Seconds
        {
            get => _seconds;
            set => _seconds = value;
        }
    }
}
