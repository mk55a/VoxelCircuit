using CylinderShooter.Core;
using CylinderShooter.Effects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Tests
{
    public sealed class BurstTests
    {
        [Test]
        public void Bursts_AgeAndEnd_WithoutDisturbingTheOthers()
        {
            var bursts = new LiveBursts(4);
            bursts.Add(Vector3.right, 1f, Vector3.zero);
            bursts.Tick(0.3f, 0.5f);
            bursts.Add(Vector3.up, 2f, Vector3.left);
            Assert.AreEqual(2, bursts.Count);
            bursts.Tick(0.3f, 0.5f);
            Assert.AreEqual(1, bursts.Count, "the first is over");
            Assert.AreEqual(Vector3.up, bursts[0].Position);
            Assert.AreEqual(Vector3.left, bursts[0].Push);
            Assert.AreEqual(2f, bursts[0].Radius);
            Assert.AreEqual(0.3f, bursts[0].Age, 1e-5f);
        }

        [Test]
        public void OneTooMany_ReplacesTheOldest()
        {
            var bursts = new LiveBursts(3);
            for (int i = 0; i < 3; i++)
            {
                bursts.Add(new Vector3(i, 0f, 0f), 1f, Vector3.zero);
                bursts.Tick(0.1f, 10f);
            }
            bursts.Add(new Vector3(9f, 0f, 0f), 1f, Vector3.zero);
            Assert.AreEqual(3, bursts.Count);
            for (int i = 0; i < 3; i++) Assert.AreNotEqual(0f, bursts[i].Position.x, "number 0 was the oldest");
        }

        [Test]
        public void Neighbours_DoNotLookAlike()
        {
            var bursts = new LiveBursts(8);
            for (int i = 0; i < 8; i++) bursts.Add(Vector3.zero, 1f, Vector3.zero);
            for (int i = 0; i < 8; i++)
                for (int j = i + 1; j < 8; j++)
                    Assert.Greater(Mathf.Abs(bursts[i].Seed - bursts[j].Seed), 0.02f);
        }

        [Test]
        public void EnemyKills_ExplodeWhenShot_AndBurstIntoPlasmaWhenRammed()
        {
            var kill = Load("Pulse_Vaporize");
            Assert.AreSame(kill, kill.For(DestructionCause.Shot));
            Assert.AreEqual("VoxelCircuit/Enemy Explosion", kill.Burst.Material.shader.name);
            var rammed = kill.For(DestructionCause.Ram);
            Assert.AreEqual("VoxelCircuit/Plasma Burst", rammed.Burst.Material.shader.name);
            Assert.AreSame(rammed, kill.For(DestructionCause.Contact), "bursting on the shield is flying into it too");
            Assert.AreSame(rammed, rammed.For(DestructionCause.Ram));
        }

        [TestCase("Pulse_Vaporize")]
        [TestCase("Pulse_Ram")]
        [TestCase("Pulse_Blast")]
        public void Combat_HasNoWhiteRing(string name)
        {
            var pulse = Load(name);
            Assert.AreEqual(0f, pulse.RingSize);
            Assert.AreEqual(0f, pulse.FlashSize);
            Assert.IsTrue(pulse.Burst.IsComplete, "needs its mesh and a material with GPU instancing on");
        }

        private static PulseProfile Load(string name) =>
            AssetDatabase.LoadAssetAtPath<PulseProfile>($"Assets/Tuning/Effects/{name}.asset");
    }
}
