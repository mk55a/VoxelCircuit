using CylinderShooter.Core;
using CylinderShooter.Effects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Tests
{
    public sealed class VapourTrailTests
    {
        private sealed class Settings : IVapourSettings
        {
            public float Lifetime { get; set; } = 0.5f;
            public float Spacing { get; set; } = 0.5f;
            public float EjectSpeed { get; set; } = 8f;
            public float Turbulence { get; set; }
            public float Drag { get; set; } = 4f;
            public float StartWidth => 0.4f;
            public float EndWidth => 1.2f;
        }

        private static VapourTrail Fly(Settings settings, float seconds, float frame, float speed = 40f)
        {
            var trail = new VapourTrail(settings, 200);
            int frames = Mathf.RoundToInt(seconds / frame);
            for (int i = 0; i <= frames; i++) trail.Tick(new Vector3(i * frame * speed, 0f, 0f), 1f, frame);
            return trail;
        }

        [Test]
        public void PuffsStayInTheAir_AreEvenlySpaced_AndDie()
        {
            var trail = Fly(new Settings { EjectSpeed = 0f }, 1f, 1f / 120f);
            Assert.AreEqual(40f, trail[0].Position.x, 0.51f);
            Assert.AreEqual(0.5f, trail[3].Position.x - trail[4].Position.x, 1e-3f);
            Assert.AreEqual(0.5f * 40f / 0.5f, trail.Count, 2f, "only the last half second is left");
        }

        [Test]
        public void SameTrail_At30And120FramesPerSecond()
        {
            var slow = Fly(new Settings(), 0.4f, 1f / 30f);
            var fast = Fly(new Settings(), 0.4f, 1f / 120f);
            Assert.AreEqual(fast.Count, slow.Count, 1);
            for (int i = 0; i < 20; i++)
            {
                Assert.AreEqual(fast[i].Age, slow[i].Age, 0.01f, $"age of puff {i}");
                Assert.AreEqual(fast[i].Position.x, slow[i].Position.x, 0.1f, $"puff {i}");
            }
        }

        [Test]
        public void GasIsThrownBackward_AndStoppedByTheAir()
        {
            var trail = Fly(new Settings { Lifetime = 3f }, 0.1f, 1f / 60f);
            float start = trail[0].Position.x;
            for (int i = 0; i < 120; i++) trail.Tick(new Vector3(4f, 0f, 0f), 0f, 1f / 60f);
            var puff = trail[1];        // [0] is the empty puff that closed the trail
            Assert.AreEqual(-8f / 4f, puff.Position.x - start, 0.15f, "speed / drag is as far as it gets");
            Assert.Less(puff.Velocity.magnitude, 0.01f);
        }

        [Test]
        public void ANewTrail_IsNotJoinedToTheOldOne()
        {
            var trail = new VapourTrail(new Settings { Lifetime = 5f }, 50);
            for (int i = 0; i < 5; i++) trail.Tick(new Vector3(i, 0f, 0f), 1f, 0.02f);
            trail.Tick(new Vector3(5f, 0f, 0f), 0f, 0.02f);
            Assert.IsFalse(trail.IsEmitting);
            Assert.AreEqual(0f, trail[0].Strength);
            Assert.Less(trail[1].Strength, trail[4].Strength, "the end thins out");
            trail.Tick(new Vector3(9f, 0f, 0f), 1f, 0.02f);
            Assert.AreEqual(0f, trail[0].Strength, "starts empty too");
            trail.Tick(new Vector3(200f, 0f, 0f), 1f, 0.02f);
            Assert.IsFalse(trail.IsEmitting, "a jump is a respawn, not a flight");
        }

        [Test]
        public void AFullTrail_DropsItsOldestPuffs()
        {
            var trail = new VapourTrail(new Settings { Lifetime = 100f }, 10);
            for (int i = 0; i < 100; i++) trail.Tick(new Vector3(i, 0f, 0f), 1f, 0.02f);
            Assert.AreEqual(10, trail.Count);
            Assert.Greater(trail[0].Position.x, trail[9].Position.x);
        }

        [Test]
        public void GasSpreadsFastAtFirst()
        {
            var trail = new VapourTrail(new Settings(), 10);
            Assert.AreEqual(0.4f, trail.WidthAt(0f), 1e-4f);
            Assert.AreEqual(1.2f, trail.WidthAt(9f), 1e-4f);
            Assert.Greater(trail.WidthAt(0.125f), 0.75f);
        }

        [Test]
        public void ShipPrefab_LeavesVapourAndTwoWingStreaks()
        {
            var ship = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Ship.prefab");
            var trails = ship.GetComponentsInChildren<VapourTrailRenderer>(true);
            Assert.AreEqual(3, trails.Length);
            foreach (var trail in trails)
            {
                var so = new SerializedObject(trail);
                foreach (string field in new[] { "_thrusterSource", "_emitter", "_profile" })
                    Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, $"{trail.name}: {field}");
                Assert.IsNotNull(trail.GetComponent<MeshRenderer>().sharedMaterial, trail.name);
            }
        }
    }
}
