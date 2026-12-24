using System.Collections.Generic;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
using CylinderShooter.Effects;
using CylinderShooter.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Tests
{
    public sealed class BoostTests
    {
        private const float Dt = 0.02f;

        private sealed class Settings : IBoostSettings, IBoostHeatSettings, IScoreSettings
        {
            public float BoostFullSeconds => 4f;
            public float BoostSmallestSeconds => 0.2f;
            public float BoostRefillSeconds => 360f;
            public float BoostRefillBonusCap => 3f;
            public float BoostRamRefund => 0.02f;
            public float BoostRamRefundLimit => 0.25f;
            public float BoostCreditCost => 0.3f;
            public float BoostHeatDistance => 90f;
            public float BoostCoolSeconds => 0.35f;
            public float BonusPerKill => 0.01f;
            public float GreenSeconds => 5f;
            public float YellowSeconds => 7f;
            public float KeepSeconds => 10f;
            public int RoundTo => 10;
        }

        private sealed class Account : IBonusAccount
        {
            public Account(int kills) => Multiplier.AddKills(kills);
            public BonusMultiplier Multiplier { get; } = new BonusMultiplier(new Settings());
            public double Bonus => Multiplier.Value;
            public bool Spend(float amount)
            {
                Multiplier.Spend(amount);
                return Multiplier.Steps > 0;
            }
        }

        private static float Hold(BoostTank tank, float limit = 60f)
        {
            float time = 0f;
            while (tank.IsActive && time < limit)
            {
                tank.Tick(Dt, true);
                time += Dt;
            }
            return time;
        }

        [Test]
        public void AFullTank_LastsItsSeconds_AndStopsByItself()
        {
            var tank = new BoostTank(new Settings());
            var changes = new List<bool>();
            tank.OnActiveChanged += changes.Add;
            Assert.IsTrue(tank.TryActivate());
            Assert.IsFalse(tank.TryActivate(), "It is boosting already.");
            Assert.AreEqual(4f, Hold(tank), 0.05f);
            Assert.AreEqual(0f, tank.Fuel);
            Assert.AreEqual(new[] { true, false }, changes.ToArray());
        }

        [Test]
        public void LettingGo_KeepsTheRest_AndATapIsTheSmallestBoost()
        {
            var tank = new BoostTank(new Settings());
            tank.TryActivate();
            for (int i = 0; i < 50; i++) tank.Tick(Dt, true);
            tank.Tick(Dt, false);
            Assert.IsFalse(tank.IsActive);
            Assert.AreEqual(0.745f, tank.Fuel, 0.01f);

            tank.TryActivate();
            int ticks = 0;
            while (tank.IsActive) { tank.Tick(Dt, false); ticks++; }
            Assert.AreEqual(0.2f, ticks * Dt, 0.021f);
        }

        [Test]
        public void RefillsInSixMinutes_OrThreeAtTwiceTheBonus()
        {
            foreach (var (kills, seconds) in new[] { (0, 360f), (100, 180f) })
            {
                var tank = new BoostTank(new Settings(), new Account(kills));
                tank.TryActivate();
                Hold(tank);
                tank.Tick(seconds * 0.5f, false);
                Assert.AreEqual(0.5f, tank.Fuel, 0.001f);
                tank.Tick(seconds, false);
                Assert.AreEqual(1f, tank.Fuel);
            }
        }

        [Test]
        public void Refill_NeverGetsSlowerWithMoreBonus_AndHasALimit()
        {
            var tank = new BoostTank(new Settings());
            float last = 0f;
            for (double bonus = 1.0; bonus < 12.0; bonus += 0.25)
            {
                float now = tank.RefillPerSecond(bonus);
                Assert.Greater(now, 0f);
                Assert.GreaterOrEqual(now, last);
                last = now;
            }
            Assert.AreEqual(tank.RefillPerSecond(20.0), tank.RefillPerSecond(200.0));
        }

        [Test]
        public void Empty_NeedsANewPress_ThenSpendsTheBonusUntilItIsGone()
        {
            var account = new Account(100);
            var tank = new BoostTank(new Settings(), account);
            tank.TryActivate();
            Hold(tank);
            Assert.AreEqual(2.0, account.Bonus, "The tank itself costs no bonus.");

            Assert.IsTrue(tank.TryActivate());
            Assert.IsTrue(tank.OnCredit);
            for (int i = 0; i < 50; i++) tank.Tick(Dt, true);
            Assert.AreEqual(1.70, account.Bonus, 0.011);
            Assert.AreEqual(2.33f, Hold(tank), 0.06f);
            Assert.AreEqual(1.0, account.Bonus);
            Assert.IsFalse(tank.OnCredit);
            Assert.IsFalse(tank.TryActivate(), "No fuel and no bonus.");
        }

        [Test]
        public void WithoutAScore_ThereIsNoCredit()
        {
            var tank = new BoostTank(new Settings());
            tank.TryActivate();
            Hold(tank);
            Assert.IsFalse(tank.TryActivate());
        }

        [Test]
        public void Ramming_GivesALittleBack_UpToALimitPerBoost_AndNothingOnCredit()
        {
            var tank = new BoostTank(new Settings(), new Account(100));
            tank.RefundRam();
            tank.TryActivate();
            for (int i = 0; i < 100; i++) tank.Tick(Dt, true);
            float before = tank.Fuel;
            tank.RefundRam();
            Assert.AreEqual(before + 0.02f, tank.Fuel, 1e-4f);
            for (int i = 0; i < 40; i++) tank.RefundRam();
            Assert.AreEqual(before + 0.25f, tank.Fuel, 1e-4f);

            Hold(tank);
            tank.TryActivate();
            tank.RefundRam();
            Assert.AreEqual(0f, tank.Fuel);
        }

        [Test]
        public void Bonus_IsSpentExactly_WhateverTheFrameRate()
        {
            foreach (int parts in new[] { 1, 7, 500 })
            {
                var bonus = new BonusMultiplier(new Settings());
                bonus.AddKills(100);
                for (int i = 0; i < parts; i++) bonus.Spend(0.35 / parts);
                Assert.AreEqual(1.65, bonus.Value, 0.0101, $"{parts} parts");
            }
        }

        [Test]
        public void Heat_GrowsWithDistance_NotTime_AndCoolsDown()
        {
            var heat = new BoostHeat(new Settings());
            heat.Tick(true, 0f, 5f);
            Assert.AreEqual(0f, heat.Value, "Standing still doesn't build up.");
            heat.Tick(true, 30f, Dt);
            heat.Tick(true, -15f, Dt);
            Assert.AreEqual(0.5f, heat.Value, 1e-4f);
            heat.Tick(true, 500f, Dt);
            Assert.AreEqual(1f, heat.Value);
            heat.Tick(false, 30f, 0.175f);
            Assert.AreEqual(0.5f, heat.Value, 1e-4f);
            heat.Tick(false, 0f, 1f);
            Assert.AreEqual(0f, heat.Value);
        }

        [TestCase("Kestrel"), TestCase("Shard"), TestCase("Beetle")]
        public void ScrapCubes_StayBetweenTheShipAndTheGauge_AndDontOverlap(string model)
        {
            Assert.AreEqual(ScrapLayout.CubeCount, ScrapLayout.CubesFor(500));
            float half = ScrapLayout.CubeSize * 0.5f;
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Art/Ships/{model}/{model}_Voxels.json");
            var ship = VoxelShape.Load(json);
            for (int i = 0; i < ScrapLayout.CubeCount; i++)
            {
                var p = ScrapLayout.PositionOf(i);
                float touching = half + ship.VoxelSize * 0.5f;
                foreach (var voxel in ship.Positions)       // seen from the side: the ship's nose is +z, the scrap's is +x
                    Assert.IsTrue(Mathf.Abs(p.x - voxel.z) > touching || Mathf.Abs(p.y - voxel.y) > touching,
                        $"cube {i} covers the ship");
                Assert.Less(new Vector2(p.x + half, Mathf.Abs(p.y) + half).magnitude, 2.26f, $"cube {i} crosses the gauge");
                for (int j = 0; j < i; j++)
                    Assert.Greater(Vector2.Distance(p, ScrapLayout.PositionOf(j)), ScrapLayout.CubeSize, $"cubes {i} and {j}");
            }
        }

        [Test]
        public void EveryEnemyTheDirectorCanSpawn_CanBeRammed()
        {
            string[] found = AssetDatabase.FindAssets("t:EnemyDefinition");
            Assert.Greater(found.Length, 0);
            foreach (string guid in found)
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (enemy.Prefab != null) Assert.IsInstanceOf<IRamTarget>(enemy.Prefab, enemy.name);
            }
        }

        [Test]
        public void ARamIsAKill_ACrashIsNot()
        {
            Assert.IsTrue(DestructionCause.Shot.IsKill());
            Assert.IsTrue(DestructionCause.Ram.IsKill());
            Assert.IsFalse(DestructionCause.Contact.IsKill());
            Assert.IsFalse(DestructionCause.Self.IsKill());
            Assert.IsFalse(DestructionCause.Blast.IsKill());
        }
    }
}
