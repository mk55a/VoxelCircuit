using System.Collections.Generic;
using System.Linq;
using CylinderShooter.Core;
using CylinderShooter.Editor;
using CylinderShooter.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Tests
{
    public sealed class LevelPlanTests
    {
        private sealed class Lifetimes : IEnemyLifetimes
        {
            public float Seconds = 4f;
            public float SecondsAlive(IEnemyType type) => Seconds;
        }

        private sealed class BossWave : IWaveSettings
        {
            public string DisplayName => "Boss";
            public IWaveRunner CreateRunner(IBattlefield battlefield) => new BossRunner();
        }

        /// <summary>A wave without stages that never ends by itself.</summary>
        private sealed class BossRunner : IWaveRunner
        {
#pragma warning disable 67
            public event System.Action<int, IStageSettings> StageStarted;
            public event System.Action<int, IStageSettings, EndReason> StageEnded;
#pragma warning restore 67
            public bool IsComplete { get; private set; }
            public EndReason EndReason { get; private set; }
            public int StageCount => 0;
            public int StageIndex => -1;
            public StageRunner CurrentStage => null;
            public void Begin(int stageIndex) { }
            public float Tick(float deltaTime) => 0f;
            public void EndStage(EndReason reason) => End(reason);
            public void JumpToStage(int stageIndex) { }
            public void End(EndReason reason)
            {
                IsComplete = true;
                EndReason = reason;
            }
        }

        private sealed class LevelWithBoss : ILevelSettings
        {
            public LevelWithBoss(ILevelSettings level) => Waves = new[] { new BossWave() }.Concat(level.Waves).ToList();
            public string DisplayName => "With boss";
            public IReadOnlyList<IWaveSettings> Waves { get; }
        }

        private LevelDefinition _level;
        private Lifetimes _lifetimes;

        [SetUp]
        public void SetUp()
        {
            _level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(DirectorSpawnSetup.SpawnTestLevelPath);
            _lifetimes = new Lifetimes();
        }

        private static StageTrace Trace(float planned, params float[] tensions)
        {
            var trace = new StageTrace(0, 0, planned);
            for (int i = 0; i < tensions.Length; i++) trace.Add(i, tensions[i]);
            return trace;
        }

        private static TensionRun RunOf(StageTrace trace)
        {
            var run = new TensionRun();
            run.Add(trace);
            return run;
        }

        private TensionCurve Plan(IDifficultySettings mode, int runs = 20)
        {
            var simulator = new LevelSimulator(_level, _level, mode, _lifetimes);
            var builder = new TensionCurveBuilder();
            for (int seed = 0; seed < runs; seed++) builder.Add(simulator.Play(seed));
            return builder.Build();
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        [Test]
        public void Trace_AFinishedStageFillsItsWholeWidth()
        {
            var trace = Trace(20f, 0f, 10f, 20f);
            trace.End(EndReason.Completed);

            Assert.IsTrue(trace.TryAt(0.5f, out float middle));
            Assert.AreEqual(10f, middle, 0.01f, "It lasted 2 s, so half-way is 1 s, whatever was planned.");
            Assert.IsTrue(trace.TryAt(1f, out float end));
            Assert.AreEqual(20f, end, 0.01f);
        }

        [Test]
        public void Trace_ACutOffStageStopsWhereItWasCut()
        {
            var trace = Trace(4f, 0f, 10f, 20f);
            trace.End(EndReason.Failed);

            Assert.IsTrue(trace.TryAt(0.5f, out float last));
            Assert.AreEqual(20f, last, 0.01f, "2 s of 4 planned.");
            Assert.IsFalse(trace.TryAt(0.75f, out _), "Nobody played this part.");
        }

        [Test]
        public void Run_ARestartedStageReplacesTheOldTry()
        {
            var run = RunOf(Trace(2f, 1f));
            run.Add(Trace(2f, 5f, 6f));

            Assert.AreEqual(1, run.Stages.Count);
            Assert.AreEqual(1f, run.Stages[0].Seconds);
        }

        [Test]
        public void Curve_AveragesRunsAndShowsTheRange()
        {
            var builder = new TensionCurveBuilder();
            for (int i = 0; i <= 10; i++)
            {
                var trace = Trace(1f, i * 10f, i * 10f);
                trace.End(EndReason.Completed);
                builder.Add(RunOf(trace));
            }
            var stage = builder.Build().Find(0, 0);

            Assert.AreEqual(50f, stage.Average[0], 0.01f);
            Assert.AreEqual(10f, stage.Low[0], 0.01f);
            Assert.AreEqual(90f, stage.High[0], 0.01f);
            Assert.AreEqual(50f, stage.Mean, 0.01f);
        }

        [Test]
        public void Curve_SurvivesBeingSavedByUnity()
        {
            var builder = new TensionCurveBuilder();
            var trace = Trace(4f, 0f, 10f, 20f);
            trace.End(EndReason.Failed);
            builder.Add(RunOf(trace));
            var curve = JsonUtility.FromJson<TensionCurve>(JsonUtility.ToJson(builder.Build()));

            Assert.AreEqual(20f, curve.Find(0, 0).Average[TensionCurve.Points / 2], 0.01f);
            Assert.AreEqual(TensionCurve.NotPlayed, curve.Find(0, 0).Average[TensionCurve.Points - 1]);
        }

        [Test]
        public void Simulator_PlaysEveryStageOfTheRealLevel()
        {
            var run = new LevelSimulator(_level, _level, null, _lifetimes).Play(1);
            int stages = _level.Waves.OfType<IStagedWaveSettings>().Sum(w => w.Stages.Count);

            Assert.AreEqual(stages, run.Stages.Count);
            Assert.IsTrue(run.Stages.All(s => s.Finished));
            Assert.IsTrue(run.Enemies.Any(e => e.Spawned > 0));
        }

        [Test]
        public void Simulator_TheSameSeedIsTheSameRun()
        {
            var simulator = new LevelSimulator(_level, _level, null, _lifetimes);
            string first = JsonUtility.ToJson(simulator.Play(3));

            Assert.AreEqual(first, JsonUtility.ToJson(simulator.Play(3)));
            Assert.AreNotEqual(first, JsonUtility.ToJson(simulator.Play(4)));
        }

        [Test]
        public void Simulator_PassesAWaveWithoutStages()
        {
            var run = new LevelSimulator(new LevelWithBoss(_level), _level, null, _lifetimes).Play(1);

            Assert.IsTrue(run.Stages.Count > 0);
            Assert.IsTrue(run.Stages.All(s => s.Wave == 1), "The boss is wave 0 and has nothing to show.");
        }

        [Test]
        public void Simulator_MeasuresTheLifetimeItWasGiven()
        {
            var run = new LevelSimulator(_level, _level, null, _lifetimes).Play(1);
            var most = run.Enemies.OrderByDescending(e => e.Spawned).First();

            Assert.AreEqual(4f, most.Lifetime, 0.8f, "Measured by the same recorder that measures a real run.");
        }

        [Test]
        public void Plan_HarderModesAreTenser()
        {
            float Peak(string path) => Plan(Load<DifficultyProfile>(path)).Stages.Max(s => s.Mean);
            float easy = Peak(DifficultySetup.EasyPath);
            float experienced = Peak(DifficultySetup.ExperiencedPath);
            float hard = Peak(DifficultySetup.HardPath);

            Assert.Less(easy, experienced);
            Assert.Less(experienced, hard);
        }

        [Test]
        public void Notes_SayWhenAStageEndsLongBeforeItsDuration()
        {
            _lifetimes.Seconds = 1f;
            var notes = new List<string>();
            LevelPlanNotes.Collect(_level, Plan(null), "As designed", notes);

            Assert.IsTrue(notes.Any(n => n.Contains("All Cleared")), string.Join("\n", notes));
        }

        [Test]
        public void Job_WorksInSmallStepsAndGivesACurvePerMode()
        {
            var modes = new List<DifficultyProfile> { Load<DifficultyProfile>(DifficultySetup.EasyPath), null };
            var job = new LevelPlanJob(_level, modes, _lifetimes, 3);
            int steps = 0;
            while (!job.IsDone && steps < 100)
            {
                job.Work(0f);
                steps++;
            }

            Assert.AreEqual(6, steps, "At least one run per step, and no more once the time is used up.");
            Assert.AreEqual(2, job.Curves.Count);
            Assert.IsTrue(job.Curves.All(c => c != null && c.Stages.Count > 0));
        }

        [TestCase(10f, 5f)]
        [TestCase(60f, 20f)]
        [TestCase(4f, 1f)]
        public void Chart_GridStepsAreRound(float max, float step) =>
            Assert.AreEqual(step, TensionChart.NiceStep(max), 1e-4f);

        [Test]
        public void Chart_ShowsEveryStageAndFitsTheHighestLine()
        {
            var curve = Plan(null, 5);
            var chart = new TensionChart();
            chart.Show(_level, new[] { new TensionChart.Line { Name = "x", Curve = curve, Color = Color.white, Range = true } });

            Assert.AreEqual(_level.Waves.OfType<IStagedWaveSettings>().Sum(w => w.Stages.Count), chart.StageCount);
            Assert.GreaterOrEqual(chart.Max, curve.Stages.Max(s => s.High.Max()));
        }
    }
}
