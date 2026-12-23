using CylinderShooter.Core.PowerUps;
using NUnit.Framework;

namespace CylinderShooter.Tests
{
    /// <summary>When a power-up's carrier comes, how high it is, and whether it comes again.</summary>
    public sealed class PowerUpTests
    {
        private sealed class Settings : IPowerUpDropSettings
        {
            public int KillsNeeded => 3;
            public int KillsBetween { get; set; }
            public float EntryHeight => 16f;
            public float EnterTime => 2f;
            public float LeaveTime => 1f;
            public float BobHeight => 0.5f;
            public float BobPeriod => 4f;
        }

        private readonly Settings _settings = new Settings();

        [Test]
        public void ComesAfterEnoughKills_FromAbove_AndSettles()
        {
            var state = new PowerUpDropState(_settings);
            Assert.IsFalse(state.AddKill());
            Assert.IsFalse(state.AddKill());
            Assert.IsFalse(state.IsVisible);
            Assert.IsTrue(state.AddKill(), "the third kill brings it");
            Assert.AreEqual(16f, state.HeightOffset, 1e-4f, "it starts above the screen");

            float before = state.HeightOffset;
            for (int i = 0; i < 19; i++)
            {
                state.Tick(0.1f);
                Assert.Less(state.HeightOffset, before, "always coming down");
                before = state.HeightOffset;
            }
            state.Tick(0.2f);
            Assert.AreEqual(PowerUpDropPhase.Hovering, state.Phase);
            Assert.AreEqual(0f, state.HeightOffset, 1e-3f, "no jump when it starts to hover");
            for (int i = 0; i < 600; i++)
            {
                state.Tick(1f);
                Assert.LessOrEqual(System.Math.Abs(state.HeightOffset), 0.5f + 1e-3f);
            }
            Assert.AreEqual(PowerUpDropPhase.Hovering, state.Phase, "it waits until it is taken");
        }

        [Test]
        public void TakenOnce_ThenLeaves_AndMoreKillsDontBringItBack()
        {
            var state = new PowerUpDropState(_settings);
            Assert.IsFalse(state.TryTake(), "not here yet");
            for (int i = 0; i < 3; i++) state.AddKill();
            state.Tick(3f);
            Assert.IsTrue(state.TryTake());
            Assert.IsFalse(state.TryTake());
            state.Tick(0.5f);
            Assert.AreEqual(PowerUpDropPhase.Leaving, state.Phase);
            state.Tick(0.6f);
            Assert.AreEqual(PowerUpDropPhase.Gone, state.Phase);
            for (int i = 0; i < 100; i++) Assert.IsFalse(state.AddKill());
            Assert.IsFalse(state.IsVisible);

            state.Reset();
            state.AddKill();
            state.AddKill();
            Assert.IsTrue(state.AddKill(), "a new run may bring it again");
        }

        [Test]
        public void WithKillsBetween_ItComesAgain_CountingOnlyAfterItHasLeft()
        {
            var state = new PowerUpDropState(new Settings { KillsBetween = 2 });
            for (int i = 0; i < 3; i++) state.AddKill();
            for (int i = 0; i < 50; i++) state.AddKill();       // while it hovers
            state.TryTake();
            state.Tick(1.1f);
            Assert.AreEqual(PowerUpDropPhase.Waiting, state.Phase);
            Assert.IsFalse(state.IsVisible);
            Assert.IsFalse(state.AddKill());
            Assert.IsTrue(state.AddKill(), "two more kills bring it back");
            state.TryTake();
            state.Tick(1.1f);

            state.Reset();
            state.AddKill();
            Assert.IsFalse(state.AddKill(), "a new run starts with the first number again");
            Assert.IsTrue(state.AddKill());
        }
    }
}
