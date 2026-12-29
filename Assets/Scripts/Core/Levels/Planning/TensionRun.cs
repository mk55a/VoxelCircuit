using System;
using System.Collections.Generic;
using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>
    /// One stage of one run: how the tension went, second by second. Tension is what the enemies alive cost together,
    /// so ten Chasers and two Lancers can be compared.
    /// </summary>
    [Serializable]
    public sealed class StageTrace
    {
        [SerializeField] private int _wave;
        [SerializeField] private int _stage;
        [SerializeField] private float _planned;
        [SerializeField] private float _seconds;
        [SerializeField] private bool _finished;
        [SerializeField] private bool _timedOut;
        [SerializeField] private List<Vector2> _samples = new List<Vector2>();
        [SerializeField] private List<string> _allowed = new List<string>();
        [SerializeField] private List<string> _appeared = new List<string>();

        public StageTrace(int wave, int stage, float planned)
        {
            _wave = wave;
            _stage = stage;
            _planned = planned;
        }

        public int Wave => _wave;
        public int Stage => _stage;

        /// <summary>Seconds it lasted (so far).</summary>
        public float Seconds => _seconds;

        /// <summary>It ended by its own rule. False when it was skipped, lost in, or is still being played.</summary>
        public bool Finished => _finished;

        /// <summary>It only ended because of its Max Duration.</summary>
        public bool TimedOut => _timedOut;

        /// <summary>Enemies the stage may send.</summary>
        public IReadOnlyList<string> Allowed => _allowed;

        /// <summary>Enemies it did send.</summary>
        public IReadOnlyList<string> Appeared => _appeared;

        public void Allow(string enemy)
        {
            if (!_allowed.Contains(enemy)) _allowed.Add(enemy);
        }

        public void Appear(string enemy)
        {
            if (!_appeared.Contains(enemy)) _appeared.Add(enemy);
        }

        public void Add(float seconds, float tension)
        {
            _samples.Add(new Vector2(seconds, tension));
            _seconds = seconds;
        }

        public void End(EndReason reason)
        {
            _finished = reason == EndReason.Completed || reason == EndReason.TimedOut;
            _timedOut = reason == EndReason.TimedOut;
        }

        /// <summary>
        /// Tension at a point of the stage (0 = start, 1 = end). False past the point where an unfinished stage was cut
        /// off: stretching five seconds over the whole stage would show a stage nobody played.
        /// </summary>
        public bool TryAt(float progress, out float tension)
        {
            tension = 0f;
            if (_samples.Count == 0) return false;
            float time = progress * (_finished ? _seconds : Mathf.Max(_planned, _seconds));
            if (time > _seconds + 1e-3f) return false;
            if (time <= _samples[0].x)
            {
                tension = _samples[0].y;
                return true;
            }
            int low = 0, high = _samples.Count - 1;
            while (high - low > 1)
            {
                int middle = (low + high) / 2;
                if (_samples[middle].x <= time) low = middle;
                else high = middle;
            }
            float span = _samples[high].x - _samples[low].x;
            float t = span > 0f ? Mathf.Clamp01((time - _samples[low].x) / span) : 1f;
            tension = Mathf.Lerp(_samples[low].y, _samples[high].y, t);
            return true;
        }
    }

    /// <summary>How many of one enemy came in a run, and how long they were alive together.</summary>
    [Serializable]
    public sealed class EnemyTally
    {
        [SerializeField] private string _name;
        [SerializeField] private int _spawned;
        [SerializeField] private float _aliveSeconds;

        public EnemyTally(string name) => _name = name;

        public string Name => _name;
        public int Spawned => _spawned;

        /// <summary>Average seconds one of them lived. 0 when none came.</summary>
        public float Lifetime => _spawned > 0 ? _aliveSeconds / _spawned : 0f;

        public void Spawn(int count) => _spawned += count;
        public void Live(int alive, float seconds) => _aliveSeconds += alive * seconds;
    }

    /// <summary>The tension of one whole run, played by a person or by the simulator. Can be saved by Unity.</summary>
    [Serializable]
    public sealed class TensionRun
    {
        [SerializeField] private List<StageTrace> _stages = new List<StageTrace>();
        [SerializeField] private List<EnemyTally> _enemies = new List<EnemyTally>();

        public IReadOnlyList<StageTrace> Stages => _stages;
        public IReadOnlyList<EnemyTally> Enemies => _enemies;

        public void Clear()
        {
            _stages.Clear();
            _enemies.Clear();
        }

        /// <summary>Adds a stage. Played before in this run (restarted, jumped to): the new try replaces the old one.</summary>
        public void Add(StageTrace trace)
        {
            for (int i = _stages.Count - 1; i >= 0; i--)
                if (_stages[i].Wave == trace.Wave && _stages[i].Stage == trace.Stage) _stages.RemoveAt(i);
            _stages.Add(trace);
        }

        public EnemyTally Tally(string enemy)
        {
            for (int i = 0; i < _enemies.Count; i++)
                if (_enemies[i].Name == enemy) return _enemies[i];
            var tally = new EnemyTally(enemy);
            _enemies.Add(tally);
            return tally;
        }
    }
}
