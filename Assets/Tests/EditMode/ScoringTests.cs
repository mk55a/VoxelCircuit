using CylinderShooter.Core.Scoring;
using NUnit.Framework;

namespace CylinderShooter.Tests
{
    public sealed class ScoringTests
    {
        private sealed class Rules : IScoreSettings
        {
            public float BonusPerKill { get; set; } = 0.01f;
            public int RoundTo { get; set; } = 10;
            public float GreenSeconds { get; set; } = 5f;
            public float YellowSeconds { get; set; } = 7f;
            public float KeepSeconds { get; set; } = 10f;
        }

        // ---- rounding

        [TestCase(55.0, 60)]
        [TestCase(54.9, 50)]
        [TestCase(56.5, 60)]
        [TestCase(50.0, 50)]
        [TestCase(0.0, 0)]
        public void RoundToStep_RoundsToTheNearestTen_HalvesUp(double value, long expected)
        {
            Assert.AreEqual(expected, ScoreKeeper.RoundToStep(value, 10));
        }

        // ---- score

        [Test]
        public void AKill_AddsItsScoreTimesTheBonus_Rounded()
        {
            var keeper = new ScoreKeeper(new Rules());
            for (int i = 0; i < 10; i++) keeper.EndBatch(1);   // bonus 1.10x
            Assert.AreEqual(1.10, keeper.Bonus.Value, 1e-9);
            Assert.AreEqual(60, keeper.AddKill(50), "50 x 1.10 = 55, rounded to 60");
            Assert.AreEqual(60, keeper.Score);
        }

        [Test]
        public void KillsInOneBatch_AreScoredAtTheBonusTheyFound_ThenRaiseItTogether()
        {
            var keeper = new ScoreKeeper(new Rules());
            for (int i = 0; i < 20; i++) keeper.AddKill(50);
            keeper.EndBatch(20);
            Assert.AreEqual(1000, keeper.Score, "20 kills at 1.00x");
            Assert.AreEqual(1.20, keeper.Bonus.Value, 1e-9);
        }

        [Test]
        public void TheScoreStartsAtZero_AndResetClearsIt()
        {
            var keeper = new ScoreKeeper(new Rules());
            Assert.AreEqual(0, keeper.Score);
            keeper.AddKill(50);
            keeper.EndBatch(1);
            keeper.Reset();
            Assert.AreEqual(0, keeper.Score);
            Assert.AreEqual(1.0, keeper.Bonus.Value);
        }

        [Test]
        public void TheScoreCanPass99999()
        {
            var keeper = new ScoreKeeper(new Rules());
            for (int i = 0; i < 3000; i++) keeper.AddKill(50);
            Assert.AreEqual(150000, keeper.Score);
        }

        // ---- bonus

        [Test]
        public void TheBonus_HasNoCap_AndCountsExactly()
        {
            var bonus = new BonusMultiplier(new Rules());
            bonus.AddKills(500);
            Assert.AreEqual(6.0, bonus.Value, 1e-9);
        }

        [Test]
        public void ThePhase_FollowsTheTimeSinceTheLastKill()
        {
            var bonus = new BonusMultiplier(new Rules());
            Assert.AreEqual(BonusPhase.Idle, bonus.Phase);
            bonus.AddKills(1);
            Assert.AreEqual(BonusPhase.Building, bonus.Phase);
            bonus.Tick(5.5f);
            Assert.AreEqual(BonusPhase.Warning, bonus.Phase);
            bonus.Tick(2f);
            Assert.AreEqual(BonusPhase.Critical, bonus.Phase);
            Assert.IsTrue(bonus.Tick(3f), "lost at 10 s");
            Assert.AreEqual(BonusPhase.Idle, bonus.Phase);
            Assert.AreEqual(1.0, bonus.Value);
        }

        [Test]
        public void AKill_RefillsTheKeepTime()
        {
            var bonus = new BonusMultiplier(new Rules());
            bonus.AddKills(1);
            bonus.Tick(9f);
            bonus.AddKills(1);
            Assert.AreEqual(BonusPhase.Building, bonus.Phase);
            Assert.IsFalse(bonus.Tick(9f));
            Assert.AreEqual(2, bonus.Steps);
        }

        [Test]
        public void Reset_DropsToOne_AndAnIdleBonusNeverExpires()
        {
            var bonus = new BonusMultiplier(new Rules());
            bonus.AddKills(13);
            bonus.Reset();
            Assert.AreEqual(1.0, bonus.Value);
            Assert.IsFalse(bonus.Tick(100f));
        }

        // ---- rolling counter

        [Test]
        public void TheRoll_MovesInTens_AndLandsExactlyOnTheScore()
        {
            var roll = new RollingCounter();
            roll.SetTarget(50);
            long last = 0;
            for (int i = 0; i < 1000 && roll.IsRolling; i++)
            {
                roll.Tick(1f / 120f, 100f, 4f, 10);
                Assert.AreEqual(0, roll.Shown % 10);
                Assert.GreaterOrEqual(roll.Shown, last);
                last = roll.Shown;
            }
            Assert.AreEqual(50, roll.Shown);
        }

        [Test]
        public void TheRoll_IsFasterTheFurtherBehindItIs()
        {
            var small = new RollingCounter();
            var big = new RollingCounter();
            small.SetTarget(50);
            big.SetTarget(5000);
            small.Tick(0.05f, 100f, 4f, 10);
            big.Tick(0.05f, 100f, 4f, 10);
            Assert.Greater(big.Shown, small.Shown * 10);
        }

        [Test]
        public void TheRoll_SlowsDownAsItCatchesUp()
        {
            var roll = new RollingCounter();
            roll.SetTarget(10000);
            roll.Tick(0.05f, 100f, 4f, 10);
            long first = roll.Shown;
            for (int i = 0; i < 10; i++) roll.Tick(0.05f, 100f, 4f, 10);
            long before = roll.Shown;
            roll.Tick(0.05f, 100f, 4f, 10);
            Assert.Less(roll.Shown - before, first, "a later frame moves less than the first one");
        }

        [Test]
        public void ALowerTarget_IsShownAtOnce()
        {
            var roll = new RollingCounter();
            roll.SetTarget(500);
            for (int i = 0; i < 500; i++) roll.Tick(0.05f, 100f, 4f, 10);
            roll.SetTarget(0);
            Assert.AreEqual(0, roll.Shown);
            Assert.IsFalse(roll.Tick(0.1f, 100f, 4f, 10));
        }

        // ---- bounces

        [Test]
        public void Bounces_OnePerTwoSteps_AtLeastOne()
        {
            var train = new BounceTrain();
            train.Add(1, 2);
            Assert.AreEqual(1, train.Pending);
            train.Clear();
            train.Add(20, 2);
            Assert.AreEqual(10, train.Pending, "20 steps bounce 10 times");
        }

        [Test]
        public void ABounce_GrowsThenShrinksBackToOne()
        {
            var train = new BounceTrain();
            train.Add(1, 2);
            float middle = train.Tick(0.1f, 0.2f, 0.35f);
            Assert.AreEqual(1.35f, middle, 1e-3f);
            float end = train.Tick(0.1f, 0.2f, 0.35f);
            Assert.AreEqual(1f, end, 1e-3f);
            Assert.AreEqual(0, train.Pending);
        }

        [Test]
        public void Bounces_PlayOneAfterAnother()
        {
            var train = new BounceTrain();
            train.Add(4, 2);
            for (int i = 0; i < 3; i++) train.Tick(0.2f, 0.2f, 0.35f);
            Assert.AreEqual(0, train.Pending);
        }
    }
}
