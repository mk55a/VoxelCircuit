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
            public float RespawnAt { get; set; } = 0.7f;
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
            Assert.IsTrue(state.CompleteRespawn());
            state.Tick(3f);
            Assert.IsTrue(state.TryDestroy(), "dying on LIVES x1");
            Assert.AreEqual(0, state.Lives);
            Assert.AreEqual(PlayerStatus.Dead, state.Status);
            state.Tick(100f);
            Assert.AreEqual(PlayerStatus.Dead, state.Status, "no respawn after game over");
            Assert.IsFalse(state.CompleteRespawn());
            Assert.IsFalse(state.TryDestroy());
        }

        [Test]
        public void CompleteRespawn_BringsTheShipBackEarly_WithInvulnerability()
        {
            var state = new PlayerLifeState(3, 10f, 2f);
            state.TryDestroy();
            Assert.IsTrue(state.CompleteRespawn());
            Assert.AreEqual(PlayerStatus.Invulnerable, state.Status);
            state.Tick(2.1f);
            Assert.AreEqual(PlayerStatus.Alive, state.Status);
            Assert.IsFalse(state.CompleteRespawn(), "only while waiting to respawn");
        }

        // ---- death timeline

        [Test]
        public void TheSequence_SlowsTime_ThenSnapsBackAtTheBurst()
        {
            var death = new DeathSequenceState(new Timing());
            Assert.AreEqual(1f, death.TimeScale);
            death.Begin();
            Assert.AreEqual(0.2f, death.TimeScale, 1e-5f);
            death.Tick(0.2f, out bool released, out _, out _);
            Assert.IsFalse(released);
            Assert.AreEqual(DeathPhase.Charging, death.Phase);
            death.Tick(0.25f, out released, out _, out _);
            Assert.IsTrue(released, "the burst after 0.4 s");
            Assert.AreEqual(DeathPhase.Releasing, death.Phase);
            death.Tick(0.3f, out _, out _, out _);
            Assert.Greater(death.TimeScale, 0.95f, "speed is almost back soon after the burst");
        }

        [Test]
        public void TheShip_ReappearsOnce_WhileTheExplosionFades_ThenItFinishes()
        {
            var death = new DeathSequenceState(new Timing());
            death.Begin();
            int respawns = 0;
            bool finished = false;
            float time = 0f, respawnTime = -1f;
            for (int i = 0; i < 200 && !finished; i++)
            {
                death.Tick(0.01f, out _, out bool respawn, out finished);
                time += 0.01f;
                if (respawn) { respawns++; respawnTime = time; }
            }
            Assert.AreEqual(1, respawns);
            Assert.AreEqual(0.4f + 0.7f, respawnTime, 0.02f, "70% into the burst");
            Assert.IsTrue(finished);
            Assert.AreEqual(1.4f, time, 0.02f);
            Assert.IsFalse(death.IsActive);
            Assert.AreEqual(1f, death.TimeScale);
        }

        [Test]
        public void ALongFrame_StillReportsTheBurstTheRespawnAndTheEnd()
        {
            var death = new DeathSequenceState(new Timing());
            death.Begin();
            death.Tick(5f, out bool released, out bool respawn, out bool finished);
            Assert.IsTrue(released);
            Assert.IsTrue(respawn);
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
