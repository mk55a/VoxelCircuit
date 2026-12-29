using System;
using System.Collections.Generic;

namespace CylinderShooter.Core
{
    /// <summary>
    /// Watches a run and writes down its tension. The simulator and a real run use this same class, so a difference
    /// between the plan and the play is never a difference in measuring.
    /// </summary>
    public sealed class TensionRecorder : IDisposable
    {
        private readonly LevelRunner _run;
        private readonly SpawnDirector _director;
        private readonly List<IEnemyType> _types = new List<IEnemyType>();
        private readonly List<EnemyTally> _tallies = new List<EnemyTally>();
        private StageRunner _stage;
        private StageTrace _trace;
        private float _lastTime;

        public TensionRecorder(LevelRunner run, SpawnDirector director)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
            _director = director ?? throw new ArgumentNullException(nameof(director));
            for (int w = 0; w < run.Waves.Count; w++)
            {
                if (!(run.Waves[w] is IStagedWaveSettings wave)) continue;
                for (int s = 0; s < wave.Stages.Count; s++) CollectTypes(wave.Stages[s]);
            }
            FindTallies();
            _run.StageEnded += HandleStageEnded;
            _director.GroupSpawned += HandleGroupSpawned;
        }

        public TensionRun Run { get; } = new TensionRun();

        public void Dispose()
        {
            _run.StageEnded -= HandleStageEnded;
            _director.GroupSpawned -= HandleGroupSpawned;
        }

        /// <summary>Writes down this moment. Does nothing while the level's clock stands still.</summary>
        public void Sample()
        {
            Follow();
            float passed = _run.RunTime - _lastTime;
            if (passed <= 0f) return;
            _lastTime = _run.RunTime;
            float tension = 0f;
            for (int i = 0; i < _types.Count; i++)
            {
                int alive = _director.Census.AliveOf(_types[i]);
                if (alive == 0) continue;
                _tallies[i].Live(alive, passed);
                if (_director.Costs != null && _director.Costs.TryGetCost(_types[i], out float cost)) tension += alive * cost;
            }
            _trace?.Add(_stage.Elapsed, tension);
        }

        /// <summary>Notices a new stage, or a run that started over.</summary>
        private void Follow()
        {
            if (_run.RunTime < _lastTime)
            {
                Run.Clear();
                FindTallies();
                _lastTime = 0f;
                _stage = null;
                _trace = null;
            }
            var stage = _run.CurrentStage;
            if (ReferenceEquals(stage, _stage)) return;
            _stage = stage;
            _trace = null;
            if (stage == null) return;
            _trace = new StageTrace(_run.WaveIndex, _run.CurrentWave.StageIndex, stage.Settings.Duration);
            var rows = stage.Settings.Enemies;
            for (int i = 0; rows != null && i < rows.Count; i++)
                if (rows[i] is { Enabled: true, Enemy: not null } && rows[i].Weight > 0f) _trace.Allow(rows[i].Enemy.DisplayName);
            Run.Add(_trace);
        }

        private void HandleGroupSpawned(GroupPlan plan)
        {
            Follow();
            _trace?.Appear(plan.Enemy.DisplayName);
            Run.Tally(plan.Enemy.DisplayName).Spawn(plan.Count);
        }

        private void HandleStageEnded(StageInfo info, EndReason reason)
        {
            _trace?.End(reason);
            _trace = null;
        }

        private void CollectTypes(IStageSettings stage)
        {
            var rows = stage.Enemies;
            for (int i = 0; rows != null && i < rows.Count; i++)
                if (rows[i]?.Enemy != null && !_types.Contains(rows[i].Enemy)) _types.Add(rows[i].Enemy);
        }

        private void FindTallies()
        {
            _tallies.Clear();
            for (int i = 0; i < _types.Count; i++) _tallies.Add(Run.Tally(_types[i].DisplayName));
        }
    }
}
