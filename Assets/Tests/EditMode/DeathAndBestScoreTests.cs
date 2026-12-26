using System.Collections.Generic;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
using NUnit.Framework;

namespace CylinderShooter.Tests
{
    public sealed class DeathAndBestScoreTests
    {
        private sealed class Timing : IDeathSettings
        {
            public float SlowScale { get; set; } = 0.2f;
            public float ChargeSeconds { get; set; } = 0.4f;
            public float ReleaseSeconds { get; set; } = 1f;
            public float RecoverRate { get; set; } = 12f;
        }

        private sealed class MemoryStore : IBestScoreStore
        {
            public readonly Dictionary<string, long> Saved = new Dictionary<string, long>();
            public long Load(string key) => Saved.TryGetValue(key, out long v) ? v : 0;
            public void Save(string key, long score) => Saved[key] = score;
        }

        // ---- lives

        [Test]
        public void LivesCountShips_DyingOnLivesX1_EndsTheRun()
        {
            var state = new PlayerLifeState(2, 10f, 2f, endWhenOutOfLives: true);
            Assert.IsTrue(state.TryDestroy());
            Assert.AreEqual(PlayerStatus.Respawning, state.Status, "LIVES x2 -> x1: the last ship comes in");
            Assert.AreEqual(1, state.Lives);
            state.Tick(10f);
            state.Tick(3f);
            Assert.IsTrue(state.TryDestroy(), "dying on LIVES x1");
            Assert.AreEqual(0, state.Lives);
            Assert.AreEqual(PlayerStatus.Dead, state.Status);
            state.Tick(100f);
            Assert.AreEqual(PlayerStatus.Dead, state.Status, "no respawn after game over");
            Assert.AreEqual(0f, state.RespawnRemaining, "no ship is on its way");
            Assert.IsFalse(state.TryDestroy());
        }

        [Test]
        public void RespawnRemaining_CountsDownToTheNextShip_WhichStartsInvulnerable()
        {
            var state = new PlayerLifeState(3, 5f, 5f);
            Assert.AreEqual(0f, state.RespawnRemaining);
            state.TryDestroy();
            Assert.AreEqual(5f, state.RespawnRemaining);
            state.Tick(4f);
            Assert.AreEqual(1f, state.RespawnRemaining, 1e-4f);
            Assert.AreEqual(PlayerStatus.Respawning, state.Status);
            state.Tick(1.1f);
            Assert.AreEqual(PlayerStatus.Invulnerable, state.Status);
            Assert.AreEqual(0f, state.RespawnRemaining, "that countdown is over; the protection is another one");
            state.Tick(4.9f);
            Assert.AreEqual(PlayerStatus.Invulnerable, state.Status);
            state.Tick(0.2f);
            Assert.AreEqual(PlayerStatus.Alive, state.Status);
        }

        // ---- death timeline

        [Test]
        public void TheSequence_SlowsTime_ThenSnapsBackAtTheBurst()
        {
            var death = new DeathSequenceState(new Timing());
            Assert.AreEqual(1f, death.TimeScale);
            death.Begin();
            Assert.AreEqual(0.2f, death.TimeScale, 1e-5f);
            death.Tick(0.2f, out bool released, out _);
            Assert.IsFalse(released);
            Assert.AreEqual(DeathPhase.Charging, death.Phase);
            death.Tick(0.25f, out released, out _);
            Assert.IsTrue(released, "the burst after 0.4 s");
            Assert.AreEqual(DeathPhase.Releasing, death.Phase);
            death.Tick(0.3f, out _, out _);
            Assert.Greater(death.TimeScale, 0.95f, "speed is almost back soon after the burst");
        }

        [Test]
        public void TheSequence_BurstsOnce_ThenFinishesAtNormalSpeed()
        {
            var death = new DeathSequenceState(new Timing());
            death.Begin();
            int bursts = 0;
            bool finished = false;
            float time = 0f;
            for (int i = 0; i < 200 && !finished; i++)
            {
                death.Tick(0.01f, out bool released, out finished);
                time += 0.01f;
                if (released) bursts++;
            }
            Assert.AreEqual(1, bursts);
            Assert.IsTrue(finished);
            Assert.AreEqual(1.4f, time, 0.02f);
            Assert.IsFalse(death.IsActive);
            Assert.AreEqual(1f, death.TimeScale);
        }

        [Test]
        public void ALongFrame_StillReportsTheBurstAndTheEnd()
        {
            var death = new DeathSequenceState(new Timing());
            death.Begin();
            death.Tick(5f, out bool released, out bool finished);
            Assert.IsTrue(released);
            Assert.IsTrue(finished);
        }

        // ---- best score

        [Test]
        public void BestScore_IsSaved_OnlyWhenBeaten()
        {
            var store = new MemoryStore();
            var book = new BestScoreBook(store);
            Assert.IsTrue(book.Record("GameDirector", 1200, out long best));
            Assert.AreEqual(1200, best);
            Assert.IsFalse(book.Record("GameDirector", 800, out best));
            Assert.AreEqual(1200, best);
            Assert.IsTrue(book.Record("GameDirector", 5000, out best));
            Assert.AreEqual(5000, store.Saved[BestScoreBook.Key("GameDirector")]);
        }

        [Test]
        public void BestScore_IsPerLevel_AndZeroIsNeverABest()
        {
            var book = new BestScoreBook(new MemoryStore());
            book.Record("Level1", 900, out _);
            Assert.AreEqual(0, book.Best("Level2"));
            Assert.IsFalse(book.Record("Level2", 0, out _));
        }
    }
}
