using System;
using System.Collections.Generic;

namespace CylinderShooter.Core
{
    /// <summary>How long an enemy lives before the player destroys it. A guess until it is measured in a real run.</summary>
    public interface IEnemyLifetimes
    {
        float SecondsAlive(IEnemyType type);
    }

    /// <summary>
    /// Plays a level without a scene: the real level, stages, gate and director, with stand-ins only for the enemies and
    /// the player. The rules are never copied, so the plan can't drift away from the game. The stand-in player destroys
    /// every enemy after about its lifetime and never loses a ship.
    /// </summary>
    public sealed class LevelSimulator
    {
        /// <summary>Seconds per step. Coarse, but the director thinks in seconds, not in frames.</summary>
        private const float Step = 0.1f;

        /// <summary>A level that never ends is a mistake; it must not hang the editor as well.</summary>
        private const float LongestRun = 3600f;

        private readonly ILevelSettings _level;
        private readonly IDirectorSettings _rules;
        private readonly IDifficultySettings _mode;
        private readonly IEnemyLifetimes _lifetimes;

        public LevelSimulator(ILevelSettings level, IDirectorSettings rules, IDifficultySettings mode,
            IEnemyLifetimes lifetimes)
        {
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _mode = mode;
            _lifetimes = lifetimes ?? throw new ArgumentNullException(nameof(lifetimes));
        }

        /// <summary>One whole run. The same seed gives the same run.</summary>
        public TensionRun Play(int seed)
        {
            var field = new StandInField(_lifetimes, new SeededRandom(seed * 2 + 1));
            var run = new LevelRunner(_level, field);
            using var director = new SpawnDirector(run, field, new SpawnGate(field, _rules.MaxEnemiesAlive), field, _rules,
                new SeededRandom(seed * 2), new LaneTracker(-1f, 1f), null, field, _mode);
            using var recorder = new TensionRecorder(run, director);
            run.Begin();
            while (run.State == RunState.Running && run.RunTime < LongestRun)
            {
                // A wave without stages (a boss) has nothing to simulate.
                if (run.CurrentStage == null)
                {
                    run.EndWave(EndReason.Completed);
                    continue;
                }
                run.Tick(Step);
                director.Tick(Step);
                field.Tick(Step);
                recorder.Sample();
            }
            return recorder.Run;
        }

        /// <summary>The arena without an arena: enemies are only a type and a time to die.</summary>
        private sealed class StandInField : IBattlefield, IEnemyCensus, IEnemySpawner, IKillFeed
        {
            // Some of a group die sooner, some later: between 0.6 and 1.4 times the lifetime.
            private const float Shortest = 0.6f, Spread = 0.8f;

            private readonly IEnemyLifetimes _lifetimes;
            private readonly IRandomSource _random;
            private readonly List<IEnemyType> _types = new List<IEnemyType>();
            private readonly List<float> _deaths = new List<float>();
            private readonly Dictionary<IEnemyType, int> _alive = new Dictionary<IEnemyType, int>();
            private float _now;

            public StandInField(IEnemyLifetimes lifetimes, IRandomSource random)
            {
                _lifetimes = lifetimes;
                _random = random;
            }

            public event Action<IEnemyType> KilledByPlayer;

            public int AliveEnemies => _types.Count;
            public int TotalAlive => _types.Count;
            public int AliveOf(IEnemyType type) => type != null && _alive.TryGetValue(type, out int count) ? count : 0;

            public void RemoveAllEnemies()
            {
                _types.Clear();
                _deaths.Clear();
                _alive.Clear();
            }

            public SpawnOutcome TrySpawn(in SpawnRequest request, ISpawnApproval approval)
            {
                var verdict = approval.Approve(request.Enemy, request.Count);
                if (verdict != SpawnVerdict.Approved) return SpawnOutcome.Refused(verdict, null);
                for (int i = 0; i < request.Count; i++)
                {
                    _types.Add(request.Enemy);
                    _deaths.Add(_now + _lifetimes.SecondsAlive(request.Enemy) * (Shortest + Spread * _random.Value()));
                }
                _alive[request.Enemy] = AliveOf(request.Enemy) + request.Count;
                return SpawnOutcome.Spawned(request.Count);
            }

            public void Tick(float deltaTime)
            {
                _now += deltaTime;
                for (int i = _types.Count - 1; i >= 0; i--)
                {
                    if (_deaths[i] > _now) continue;
                    var type = _types[i];
                    _types.RemoveAt(i);
                    _deaths.RemoveAt(i);
                    _alive[type]--;
                    KilledByPlayer?.Invoke(type);
                }
            }
        }
    }
}
