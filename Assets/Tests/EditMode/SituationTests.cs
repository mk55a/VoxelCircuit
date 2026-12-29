using System;
using System.Collections.Generic;
using System.Linq;
using CylinderShooter.Core;
using CylinderShooter.Editor;
using CylinderShooter.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CylinderShooter.Tests
{
    /// <summary>How a situation is picked and filled, when the next one comes, and the eight situations of the game.</summary>
    public sealed class SituationTests
    {
        private sealed class Shape : IFormationOption, ISituationShape
        {
            public string DisplayName { get; set; } = "Shape";
            public int MinCount { get; set; } = 1;
            public int MaxCount { get; set; } = 20;
            public int CountStep { get; set; } = 1;
            public float Spacing { get; set; }
            public float HeightFor(int count) => (count - 1) * Spacing;
            public float Weight { get; set; } = 1f;
            public IEnemyType Enemy { get; set; }
            public IFormationOption Formation => this;
        }

        private sealed class Enemy : IEnemyType, IStageEnemy
        {
            public string DisplayName { get; set; }
            public int MaxAlive { get; set; }
            public EnemyJobs Jobs { get; set; }
            public float Cost { get; set; } = 1f;
            public List<IFormationOption> Shapes { get; } = new List<IFormationOption>();
            public IReadOnlyList<IFormationOption> Formations => Shapes;
            public IReadOnlyList<IEntryOption> Entries => Array.Empty<IEntryOption>();
            IEnemyType IStageEnemy.Enemy => this;
            public bool Enabled { get; set; } = true;
            public float Weight { get; set; } = 1f;
            int IStageEnemy.MaxAlive => 0;
        }

        private sealed class Situation : ISituation, IStageSituation
        {
            public string DisplayName { get; set; } = "Situation";
            public SituationSides Sides { get; set; } = SituationSides.Left;
            public EnemyJobs Jobs { get; set; } = EnemyJobs.Any;
            public float SmallestCredits { get; set; } = 4f;
            public float FullCredits { get; set; } = 20f;
            public List<ISituationShape> Own { get; } = new List<ISituationShape>();
            public IReadOnlyList<ISituationShape> Shapes => Own;
            ISituation IStageSituation.Situation => this;
            public float Weight { get; set; } = 1f;
        }

        /// <summary>A stage, wave, level, its rules and its costs in one, because every test uses exactly one of each.</summary>
        private sealed class Game : ILevelSettings, IWaveSettings, IStagedWaveSettings, IStageSettings, IDirectorSettings,
            ISituationRules, ICostTable, IEnemyCensus, IBattlefield, IEnemySpawner, IPlayerWatch
        {
            public readonly List<Enemy> Types = new List<Enemy>();
            public readonly List<Situation> Listed = new List<Situation>();
            public readonly List<SpawnRequest> Spawned = new List<SpawnRequest>();
            private readonly Dictionary<IEnemyType, int> _alive = new Dictionary<IEnemyType, int>();

            public string DisplayName => "Game";
            public IReadOnlyList<IWaveSettings> Waves => new IWaveSettings[] { this };
            public IWaveRunner CreateRunner(IBattlefield battlefield) => new StagedWaveRunner(this, battlefield);
            public IReadOnlyList<IStageSettings> Stages => new IStageSettings[] { this };

            public StageEndMode EndMode { get; set; } = StageEndMode.TimeUp;
            public float Duration { get; set; } = 100f;
            public float MaxDuration => 200f;
            public float StartingCredits { get; set; } = 20f;
            public float CreditsPerSecond { get; set; }
            public float PressureAtStart { get; set; } = 1f;
            public float PressureAtEnd { get; set; } = 1f;
            public float CreditCap { get; set; }
            public float GroupSize => 0.5f;
            public float Patience => 5f;
            public float Cooldown => 0f;
            public int MaxAlive { get; set; }
            public IReadOnlyList<IStageEnemy> Enemies => Types;
            public IReadOnlyList<IStageSituation> Situations => Listed;
            public SpawnSides Sides => SpawnSides.Either;
            public float LaneFocus => 0.5f;
            public bool AllowPincer => false;
            public bool StreakCounts => false;

            public int MaxEnemiesAlive => 150;
            public ICostTable Costs => this;
            public ISituationRules SituationRules => this;
            public float VarietyDip => 0.3f;
            public float VarietyRecovery => 8f;
            public float GroupSizeSpread => 0f;
            public float LaneMemory => 8f;
            public float PincerWindow => 6f;
            public float SideBalance => 1f;
            public float SideMemory => 12f;
            public float StreakShare => 0f;
            public float StreakWindow => 8f;
            public float StreakBonus => 1f;

            public float HandOver { get; set; } = 0.4f;
            public float LongestSeconds { get; set; } = 10f;
            public float LookAgainSeconds => 1.5f;
            public float GroupGap => 0.2f;
            public float GroupPatience => 1f;
            public int MaxGroupsPerSide => 4;
            public float HeavySide => 0.7f;
            public float WeakestStrength { get; set; } = 1f;
            public float RepeatChance { get; set; }

            public bool NoRoom { get; set; }
            public float Height => 0f;
            public float FacingSign => 1f;
            public bool IsPresent { get; set; } = true;
#pragma warning disable 67
            public event Action Hit;
#pragma warning restore 67

            public int AliveEnemies => TotalAlive;
            public int TotalAlive => _alive.Values.Sum();
            public int AliveOf(IEnemyType type) => _alive.TryGetValue(type, out int count) ? count : 0;
            public void RemoveAllEnemies() => _alive.Clear();
            public void Kill(IEnemyType type, int count) => _alive[type] -= count;
            public void Put(IEnemyType type, int count) => _alive[type] = AliveOf(type) + count;

            public bool TryGetCost(IEnemyType type, out float cost)
            {
                cost = ((Enemy)type).Cost;
                return true;
            }

            public SpawnOutcome TrySpawn(in SpawnRequest request, ISpawnApproval approval)
            {
                var verdict = approval.Approve(request.Enemy, request.Count);
                if (verdict != SpawnVerdict.Approved) return SpawnOutcome.Refused(verdict, null);
                if (NoRoom) return SpawnOutcome.NoRoom(null);
                Put(request.Enemy, request.Count);
                Spawned.Add(request);
                return SpawnOutcome.Spawned(request.Count);
            }

            public float CostFrom(int side) =>
                Spawned.Where(s => s.ScreenSide == side).Sum(s => s.Count * ((Enemy)s.Enemy).Cost);
        }

        private Game _game;
        private Enemy _chaser;
        private Enemy _bomber;
        private Enemy _gunner;
        private LevelRunner _run;
        private SpawnDirector _director;
        private List<string> _started;

        [SetUp]
        public void SetUp()
        {
            _game = new Game();
            _chaser = Add("Chaser", EnemyJobs.Chase, 1f, new Shape { MinCount = 3 });
            _bomber = Add("Bomber", EnemyJobs.Block, 2f, new Shape { MinCount = 2, MaxCount = 10 });
            _gunner = Add("Gunner", EnemyJobs.Shoot, 4f, new Shape { MaxCount = 2 });
            _started = new List<string>();
        }

        [TearDown]
        public void TearDown() => _director?.Dispose();

        private Enemy Add(string name, EnemyJobs jobs, float cost, Shape shape)
        {
            var enemy = new Enemy { DisplayName = name, Jobs = jobs, Cost = cost };
            enemy.Shapes.Add(shape);
            _game.Types.Add(enemy);
            return enemy;
        }

        private void Start(int seed, params Situation[] situations)
        {
            _director?.Dispose();
            _game.Listed.Clear();
            _game.Listed.AddRange(situations);
            _game.RemoveAllEnemies();
            _game.Spawned.Clear();
            _started.Clear();
            _run = new LevelRunner(_game, _game);
            _director = new SpawnDirector(_run, _game, new SpawnGate(_game, 150), _game, _game, new SeededRandom(seed),
                new LaneTracker(-6f, 6f), _game);
            _director.SituationStarted += plan => _started.Add(plan.Situation.DisplayName);
            _run.Begin();
        }

        private void Step(float seconds, float dt = 0.05f)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += dt)
            {
                _run.Tick(dt);
                _director.Tick(dt);
            }
        }

        private float TotalCost => _game.CostFrom(-1) + _game.CostFrom(1);

        [Test]
        public void LeftAndRight_ComeOnlyFromTheirSide([Values(0, 1, 2, 3, 4)] int seed)
        {
            Start(seed, new Situation { Sides = SituationSides.Left });
            Step(2f);
            Assert.Greater(_game.CostFrom(-1), 0f);
            Assert.AreEqual(0f, _game.CostFrom(1));

            Start(seed, new Situation { Sides = SituationSides.Right });
            Step(2f);
            Assert.Greater(_game.CostFrom(1), 0f);
            Assert.AreEqual(0f, _game.CostFrom(-1));
        }

        [Test]
        public void Both_IsEqual_AndLeaningLeans([Range(0, 19)] int seed)
        {
            _game.StartingCredits = 40f;
            Start(seed, new Situation { Sides = SituationSides.Both, FullCredits = 40f });
            Step(2.5f);
            Assert.Greater(_game.CostFrom(-1), 0f);
            Assert.AreEqual(_game.CostFrom(-1), _game.CostFrom(1), 4f, "equal, as far as whole enemies allow");

            Start(seed, new Situation { Sides = SituationSides.LeanLeft, FullCredits = 40f });
            Step(2.5f);
            Assert.Greater(_game.CostFrom(1), 0f);
            Assert.Greater(_game.CostFrom(-1), _game.CostFrom(1));

            Start(seed, new Situation { Sides = SituationSides.LeanRight, FullCredits = 40f });
            Step(2.5f);
            Assert.Greater(_game.CostFrom(-1), 0f);
            Assert.Greater(_game.CostFrom(1), _game.CostFrom(-1));
        }

        [Test]
        public void Both_SendsTheSidesInTurns()
        {
            var plan = new SituationPlan();
            plan.Begin(new Situation());
            foreach (int side in new[] { -1, -1, -1, 1, 1 })
                plan.Add().Set(_chaser, _chaser.Shapes[0], null, 3, 3, 1f, 0, side);
            plan.Alternate();
            CollectionAssert.AreEqual(new[] { -1, 1, -1, 1, -1 }, plan.Groups.Select(g => g.ScreenSide).ToArray());
        }

        [Test]
        public void Jobs_DecideWhoTakesPart([Values(0, 1, 2)] int seed)
        {
            Start(seed, new Situation { Jobs = EnemyJobs.Shoot });
            Step(2f);
            Assert.IsNotEmpty(_game.Spawned);
            Assert.IsTrue(_game.Spawned.All(s => s.Enemy == _gunner));

            Start(seed, new Situation { Jobs = EnemyJobs.Block | EnemyJobs.Chase });
            Step(2f);
            Assert.IsTrue(_game.Spawned.All(s => s.Enemy != _gunner));
        }

        [Test]
        public void Strength_NeverCostsMoreThanThereIs_AndNeverWaitsToSaveUp([Values(0, 1, 2, 3)] int seed)
        {
            _game.StartingCredits = 7f;
            Start(seed, new Situation { FullCredits = 50f });
            Step(0.05f);
            Assert.IsNotEmpty(_started, "a smaller version now, not the big one later");
            Step(2f);
            Assert.LessOrEqual(TotalCost, 7f + 1e-3f);
            Assert.Greater(TotalCost, 0f);
        }

        [Test]
        public void Strength_FollowsTheStagesPressure()
        {
            _game.StartingCredits = 1000f;
            float Average(float pressure)
            {
                _game.PressureAtStart = _game.PressureAtEnd = pressure;
                float sum = 0f;
                for (int seed = 0; seed < 20; seed++)
                {
                    Start(seed, new Situation { SmallestCredits = 5f, FullCredits = 40f });
                    Step(2f);
                    sum += TotalCost;
                }
                return sum / 20f;
            }
            Assert.Greater(Average(1f), Average(0.4f) * 1.4f);
        }

        [Test]
        public void Next_ComesWhenTheLastIsNearlyCleared()
        {
            var a = new Situation { DisplayName = "A", Jobs = EnemyJobs.Chase };
            var b = new Situation { DisplayName = "B", Jobs = EnemyJobs.Chase };
            _game.StartingCredits = 200f;
            Start(1, a, b);
            Step(2f);
            Assert.AreEqual(1, _started.Count);
            Assert.AreEqual(DirectorState.Watching, _director.State);
            int alive = _game.AliveOf(_chaser);

            _game.Kill(_chaser, alive / 2);
            Step(0.1f);
            Assert.AreEqual(1, _started.Count, "half of it is still alive, more than the hand-over");

            _game.Kill(_chaser, alive / 4);
            Step(0.1f);
            Assert.AreEqual(2, _started.Count);
            Assert.AreNotEqual(_started[0], _started[1], "not the same one again");
        }

        [Test]
        public void Next_DoesNotWaitWhileTheWalletIsFull()
        {
            _game.StartingCredits = 60f;
            _game.CreditsPerSecond = 15f;
            _game.CreditCap = 60f;
            Start(1, new Situation { Jobs = EnemyJobs.Chase, FullCredits = 20f });
            Step(4f);
            Assert.GreaterOrEqual(_started.Count, 2, "nothing was killed, but unspent credits are pressure that is missing");
            Assert.Less(_director.Credits, 60f);
        }

        [Test]
        public void WhileTheScreenIsBusy_ItSaves_AndSendsASmallerOneWhenItEmpties()
        {
            _game.StartingCredits = 25f;
            _game.CreditsPerSecond = 1f;
            Start(1, new Situation { Jobs = EnemyJobs.Chase, SmallestCredits = 4f, FullCredits = 20f });
            Step(2f);
            _game.Put(_gunner, 10);
            Step(9f);
            int alive = _game.AliveOf(_chaser);
            _game.Kill(_chaser, alive);
            Step(0.5f);
            Assert.AreEqual(1, _started.Count, "40 credits of Gunners are still there: time to save for a proper one");
            Assert.AreEqual(DirectorState.Saving, _director.State);
            _game.Kill(_gunner, 10);
            Step(0.1f);
            Assert.AreEqual(2, _started.Count, "the screen is empty: what is affordable, now");
        }

        [Test]
        public void Next_IsNotHeldUpByAnOldEnemyLeftAlive()
        {
            _game.StartingCredits = 200f;
            Start(1, new Situation { DisplayName = "A", Jobs = EnemyJobs.Chase, FullCredits = 10f });
            _game.Put(_gunner, 10);
            Step(2f);
            _game.Kill(_chaser, _game.AliveOf(_chaser));
            Step(0.1f);
            Assert.AreEqual(2, _started.Count, "40 credits of old Gunners are alive, but the situation is cleared");
        }

        [Test]
        public void Next_ComesAnywayAfterAWhile_SoonerUnderPressure()
        {
            _game.StartingCredits = 200f;
            Start(1, new Situation { Jobs = EnemyJobs.Chase });
            Step(9f);
            Assert.AreEqual(1, _started.Count);
            Step(3f);
            Assert.AreEqual(2, _started.Count);

            _game.PressureAtStart = _game.PressureAtEnd = 2f;
            Start(1, new Situation { Jobs = EnemyJobs.Chase });
            Step(8f);
            Assert.AreEqual(2, _started.Count);
        }

        [Test]
        public void TooFewCredits_WaitsAndThenChoosesAgain()
        {
            _game.StartingCredits = 3f;
            Start(0, new Situation { DisplayName = "Big", SmallestCredits = 50f, Weight = 1000f },
                new Situation { DisplayName = "Small", SmallestCredits = 3f, FullCredits = 5f, Weight = 100f });
            Step(1f);
            Assert.AreEqual(DirectorState.Saving, _director.State);
            Assert.AreEqual("Big", _director.Situations.Planner.TooExpensive.DisplayName);
            Assert.IsEmpty(_started);
            Step(90f);
            Assert.Contains("Small", _started, "it never gets 50 credits, so another one takes its place");
        }

        [Test]
        public void Impossible_IsSkippedForOneThatIsPossible([Values(0, 1, 2, 3)] int seed)
        {
            _gunner.Enabled = false;
            Start(seed, new Situation { DisplayName = "Shots", Jobs = EnemyJobs.Shoot, Weight = 100f },
                new Situation { DisplayName = "Chase", Jobs = EnemyJobs.Chase });
            Step(0.1f);
            CollectionAssert.AreEqual(new[] { "Chase" }, _started);
        }

        [Test]
        public void Limits_AreKept_WithEverythingPlannedCounted([Range(0, 9)] int seed)
        {
            _game.StartingCredits = 500f;
            _game.MaxAlive = 15;
            _gunner.MaxAlive = 1;
            Start(seed, new Situation { Sides = SituationSides.Both, FullCredits = 200f });
            Step(4f);
            Assert.LessOrEqual(_game.TotalAlive, 15);
            Assert.LessOrEqual(_game.AliveOf(_gunner), 1);
            Assert.AreEqual(_director.Situations.Current.Groups.Count, _game.Spawned.Count, "nothing planned was refused");
        }

        [Test]
        public void OwnShapes_ReplaceTheEnemysFormations_InWholeRows()
        {
            var wall = new Situation { Jobs = EnemyJobs.Block, SmallestCredits = 10f, FullCredits = 50f };
            var grid = new Shape { Enemy = _bomber, MinCount = 5, MaxCount = 25, CountStep = 5 };
            wall.Own.Add(grid);
            _game.StartingCredits = 37f;
            Start(3, wall);
            Step(2f);
            Assert.IsNotEmpty(_game.Spawned);
            foreach (var group in _game.Spawned)
            {
                Assert.AreSame(grid, group.Formation);
                Assert.AreEqual(0, group.Count % 5);
            }
        }

        [Test]
        public void TallFormations_BringAsManyAsFitTheArena()
        {
            var column = (Shape)_chaser.Shapes[0];
            column.Spacing = 1.8f;
            _game.StartingCredits = 100f;
            Start(0, new Situation { Jobs = EnemyJobs.Chase, SmallestCredits = 80f, FullCredits = 80f });
            Step(2f);
            Assert.AreEqual(7, _game.Spawned.Max(s => s.Count), "7 x 1.8 m fit in 12 m");
        }

        [Test]
        public void SameSituationTwice_LooksDifferent()
        {
            _game.StartingCredits = 20f;
            var looks = new HashSet<string>();
            for (int seed = 0; seed < 20; seed++)
            {
                Start(seed, new Situation());
                Step(2f);
                looks.Add(string.Join(",", _game.Spawned.Select(s => $"{s.Count}{s.Enemy.DisplayName}{s.Height:0}")));
            }
            Assert.Greater(looks.Count, 12);
        }

        [Test]
        public void NoPlace_GivesEveryGroupOneSecondChance()
        {
            var plan = new SituationPlan();
            plan.Begin(new Situation());
            for (int i = 1; i <= 3; i++) plan.Add().Set(_chaser, _chaser.Shapes[0], null, i, 1, 1f, 0, 1);
            Assert.IsTrue(plan.PostponeNext());
            CollectionAssert.AreEqual(new[] { 2, 3, 1 }, plan.Groups.Select(g => g.Count).ToArray());
            plan.MarkHandled();
            plan.MarkHandled();
            Assert.IsFalse(plan.PostponeNext(), "1 had its second chance");
        }

        [Test]
        public void NoPlace_LeavesTheGroupOutAfterItsPatience()
        {
            Start(0, new Situation());
            _game.NoRoom = true;
            Step(0.5f);
            Assert.AreEqual(DirectorState.NoPlace, _director.State);
            Step(20f);
            _game.NoRoom = false;
            Step(1f);
            Assert.IsNotEmpty(_game.Spawned, "it went on instead of waiting for ever");
        }

        [Test]
        public void PlayerGone_ForgetsTheRestOfTheSituation()
        {
            _game.StartingCredits = 60f;
            Start(2, new Situation { Sides = SituationSides.Both, FullCredits = 60f });
            Step(0.05f);
            int sent = _game.Spawned.Count;
            Assert.IsTrue(_director.Situations.Current.HasNext);
            _game.IsPresent = false;
            Step(5f);
            Assert.AreEqual(sent, _game.Spawned.Count);
            Assert.IsNull(_director.Situations.Current.Situation);
        }

        [Test]
        public void PlayNow_IsFreeAndFull_AlsoInAStageWithoutSituations()
        {
            _game.StartingCredits = 0f;
            Start(1);
            var situation = new Situation { Jobs = EnemyJobs.Chase };
            Assert.IsNull(_director.PlaySituation(situation));
            Step(2f);
            Assert.Greater(TotalCost, 10f);
            Assert.AreEqual(0f, _director.Credits);
            _gunner.Enabled = false;
            Assert.IsNotNull(_director.PlaySituation(new Situation { Jobs = EnemyJobs.Shoot }));
        }

        [Test]
        public void Director_MakesNoGarbageWhileASituationRuns()
        {
            _game.StartingCredits = 200f;
            Start(1, new Situation());
            Step(3f);
            Assert.AreEqual(DirectorState.Watching, _director.State);
            Assert.That(() => _director.Tick(0.01f), Is.Not.AllocatingGCMemory());
        }

        // ---- The game's own assets ----

        private static LevelDefinition TestLevel => AssetDatabase.LoadAssetAtPath<LevelDefinition>(SituationSetup.LevelPath);

        [Test]
        public void TestLevel_HasNoDesignMistakesInAnyMode()
        {
            var warnings = new List<string>();
            TestLevel.CollectWarnings(warnings);
            foreach (string guid in AssetDatabase.FindAssets("t:DifficultyProfile"))
                TestLevel.CollectWarnings(warnings,
                    AssetDatabase.LoadAssetAtPath<DifficultyProfile>(AssetDatabase.GUIDToAssetPath(guid)));
            Assert.IsEmpty(warnings, string.Join("\n", warnings));
        }

        [Test]
        public void TestLevel_FollowsTheDesignedPattern()
        {
            // I = intense, r = release: the opening, then two, two and three intense stages with a release after each run.
            var pattern = new System.Text.StringBuilder();
            foreach (var wave in TestLevel.Waves.Cast<IStagedWaveSettings>())
                foreach (var stage in wave.Stages) pattern.Append(stage.Situations.Count > 0 ? 'I' : 'r');
            Assert.AreEqual("IIIr" + "IIr" + "IIr" + "IIIr", pattern.ToString());
            Assert.AreEqual(7, TestLevel.Waves.Count);
        }

        [Test]
        public void TestLevel_EverySituationCanBePlayedInItsPeak()
        {
            var peak = TestLevel.Waves.OfType<IStagedWaveSettings>().First().Stages.OrderByDescending(s => s.Situations.Count).First();
            Assert.AreEqual(8, peak.Situations.Count);
            var plan = new SituationPlan();
            var groups = new GroupPlanner();
            foreach (var row in peak.Situations)
                for (int seed = 0; seed < 25; seed++)
                {
                    var failure = new SituationPlanner(groups).TryPlan(plan, peak, TestLevel, new Game(),
                        new LaneTracker(-6f, 6f), new SeededRandom(seed), seed * 20f, 0f, 1f, 0f, row.Situation);
                    Assert.AreEqual(PlanFailure.None, failure, row.Situation.DisplayName);
                    Assert.Greater(plan.Strength, 0.5f, $"{row.Situation.DisplayName}, seed {seed}");
                }
        }
    }
}
