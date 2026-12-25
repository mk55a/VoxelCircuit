using CylinderShooter.Core;
using CylinderShooter.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Tests
{
    public class DronePilotTests
    {
        private const float Radius = 60f;
        private static readonly PilotTraits Average = new(0.5f, 0.5f, 0.5f, 0.6f, 0.5f);
        private ChaserTuning _settings;

        [SetUp] public void SetUp() => _settings = ScriptableObject.CreateInstance<ChaserTuning>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(_settings);

        private static CylinderPosition At(float right, float up) => new(-right / Radius, up);
        private static float Right(CylinderPosition p) => -CylinderSpace.ShortestDelta(0f, p.Angle) * Radius;

        private void Set(string field, object value) => typeof(ChaserTuning).GetField(field,
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(_settings, value);

        private DronePilot Pilot(PilotTraits traits, float heading = 0f)
        {
            var pilot = new DronePilot();
            pilot.TakeOver(traits, heading, _settings);
            return pilot;
        }

        private CylinderPosition Fly(DronePilot pilot, CylinderPosition p, CylinderPosition target, bool hasTarget = true,
            float dt = 1f / 60f, bool mayLunge = true) => pilot.Fly(p, target, hasTarget, mayLunge, _settings, Radius, -6f, 6f, dt);

        [TestCase(15f, 3f), TestCase(-15f, -3f), TestCase(-12f, 5f)]
        public void ReachesAShipThatStandsStill(float right, float up)
        {
            var pilot = Pilot(Average);
            var p = At(0f, 0f);
            float closest = 99f;
            for (int i = 0; i < 360; i++)
            {
                p = Fly(pilot, p, At(right, up));
                closest = Mathf.Min(closest, CylinderSpace.SurfaceDistance(p, At(right, up), Radius));
            }
            Assert.Less(closest, 0.6f);
        }

        [Test]
        public void ReachesAShipAcrossTheSeam()
        {
            var pilot = Pilot(Average, 180f);
            CylinderPosition p = new(CylinderSpace.TwoPi - 0.05f, 0f), target = new(0.05f, 0f);
            float closest = 99f;
            for (int i = 0; i < 240; i++)
            {
                p = Fly(pilot, p, target);
                closest = Mathf.Min(closest, CylinderSpace.SurfaceDistance(p, target, Radius));
                Assert.Less(CylinderSpace.SurfaceDistance(p, target, Radius), 20f, "went the short way");
            }
            Assert.Less(closest, 0.6f);
        }

        [Test]
        public void TurningBack_ItBrakesDriftsOn_ThenComesBack()
        {
            Set("_lungeRange", 0f);
            var pilot = Pilot(Average);
            var p = At(0f, 0f);
            float furthest = 0f, slowest = 99f, brake = 0f;
            for (int i = 0; i < 120; i++)
            {
                p = Fly(pilot, p, At(-12f, 0f));
                furthest = Mathf.Max(furthest, Right(p));
                slowest = Mathf.Min(slowest, pilot.Velocity.magnitude);
                brake = Mathf.Max(brake, pilot.Brake);
            }
            Assert.Greater(furthest, 0.5f, "it can't turn on the spot");
            Assert.Less(slowest, 3f);
            Assert.Greater(brake, 0.8f, "the fins have something to show");
            Assert.Less(Right(p), -3f, "it came back");
        }

        [Test]
        public void TwoPilots_DontFlyAlike()
        {
            DronePilot a = Pilot(new PilotTraits(0f, 0f, 0f, 0.1f, 0f)), b = Pilot(new PilotTraits(1f, 1f, 1f, 0.9f, 1f));
            CylinderPosition pa = At(0f, 0f), pb = pa;
            for (int i = 0; i < 60; i++)
            {
                pa = Fly(a, pa, At(14f, 0f));
                pb = Fly(b, pb, At(14f, 0f));
            }
            Assert.Greater(CylinderSpace.SurfaceDistance(pa, pb, Radius), 1f);
        }

        [Test]
        public void Lunge_WarnsFirst_FliesStraight_ThenHasToRecover()
        {
            var pilot = Pilot(Average);
            CylinderPosition p = At(0f, 0f), target = At(6f, 0f);
            float warned = 0f, fastest = 0f;
            Vector2 dash = Vector2.zero;
            bool recovered = false;
            for (int i = 0; i < 600 && !recovered; i++)
            {
                target = At(Right(p) + 6f, 0f);                             // stays in reach, so that a lunge must come
                if (pilot.Phase == PilotPhase.Lunging) target = At(Right(p), 6f);   // dodges upwards
                p = Fly(pilot, p, target);
                if (pilot.Warning > 0f) warned += 1f / 60f;
                if (pilot.Phase == PilotPhase.Lunging)
                {
                    fastest = Mathf.Max(fastest, pilot.Velocity.x);
                    if (fastest > 15f) dash = pilot.Velocity.normalized;
                    Assert.AreEqual(0f, pilot.Warning);
                }
                recovered = pilot.Phase == PilotPhase.Recovering;
            }
            Assert.IsTrue(recovered, "it lunged");
            Assert.AreEqual(_settings.LungeWarning, warned, 0.04f);
            Assert.Greater(fastest, 15f);
            Assert.Less(Mathf.Abs(dash.y), 0.15f, "it can't follow the dodge");
        }

        [Test]
        public void LungeRangeZero_NeverLunges()
        {
            Set("_lungeRange", 0f);
            var pilot = Pilot(Average);
            var p = At(0f, 0f);
            for (int i = 0; i < 900; i++)
            {
                p = Fly(pilot, p, At(5f * Mathf.Sin(i * 0.02f), 3f));
                Assert.AreEqual(PilotPhase.Hunting, pilot.Phase);
            }
        }

        [Test]
        public void NotItsTurn_ItKeepsHunting_AndStaysReady()
        {
            var pilot = Pilot(Average);
            var p = At(0f, 0f);
            for (int i = 0; i < 400; i++)
            {
                p = Fly(pilot, p, At(Right(p) + 6f, 0f), mayLunge: false);
                Assert.IsFalse(pilot.IsAttacking);
            }
            Assert.IsTrue(pilot.IsReadyToLunge);
            for (int i = 0; i < 3; i++) p = Fly(pilot, p, At(Right(p) + 6f, 0f));
            Assert.IsTrue(pilot.IsAttacking, "now it may");
        }

        [TestCase(0f), TestCase(90f), TestCase(-90f), TestCase(150f)]
        public void NobodyToChase_ItFliesOn_ForgetsTheLunge_AndStaysInside(float heading)
        {
            var pilot = Pilot(Average, heading);
            var p = At(0f, 0f);
            for (int i = 0; i < 300; i++)
            {
                p = Fly(pilot, p, At(3f, 0f), false);
                Assert.That(p.Height, Is.InRange(-6f, 6f));
                Assert.AreEqual(PilotPhase.Hunting, pilot.Phase);
            }
            Assert.Greater(Mathf.Abs(Right(p)), 8f, "it didn't stop");
        }

        [Test]
        public void NeverLeavesTheArena_HoweverLongAFrameTakes([Values(1f / 144f, 1f / 30f, 0.33f)] float dt)
        {
            for (int n = 0; n < 5; n++)
            {
                var pilot = Pilot(new PilotTraits(n * 0.25f, 1f - n * 0.25f, n * 0.2f, n * 0.25f, n * 0.2f), n * 70f);
                var p = At(0f, 0f);
                for (int i = 0; i < 400; i++)
                {
                    p = Fly(pilot, p, At(8f * Mathf.Sin(i * dt * 2f), 6f * Mathf.Sin(i * dt * 3f)), true, dt);
                    Assert.That(p.Height, Is.InRange(-6f, 6f));
                    Assert.Less(pilot.Velocity.magnitude, _settings.LungeSpeed + 2f);
                    Assert.IsFalse(float.IsNaN(pilot.NoseDegrees));
                }
            }
        }

        [Test]
        public void Spring_PassesItsGoalAndSettles_TheSameAtEveryFrameRate()
        {
            DampedSpring slow = new(0f), fast = new(0f);
            float highest = 0f;
            for (int i = 0; i < 6; i++) slow.Step(10f, 20f, 0.4f, 1f / 30f);
            for (int i = 0; i < 24; i++)
            {
                fast.Step(10f, 20f, 0.4f, 1f / 120f);
                highest = Mathf.Max(highest, fast.Value);
            }
            Assert.AreEqual(slow.Value, fast.Value, 0.01f);
            Assert.Greater(highest, 11f);
            for (int i = 0; i < 240; i++) fast.Step(10f, 20f, 0.4f, 1f / 120f);
            Assert.AreEqual(10f, fast.Value, 0.01f);
        }

        [Test]
        public void SpringAngle_GoesTheShortWayRound()
        {
            var spring = new DampedSpring(170f);
            spring.StepAngle(-170f, 11f, 0.9f, 0.05f);
            Assert.IsTrue(spring.Value > 170f || spring.Value < -170f, spring.Value.ToString());
        }

        [Test]
        public void ProjectTuning_GivesAWarning_AndCanBeOutrun()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<ChaserTuning>("Assets/Tuning/Enemies/ChaserTuning.asset");
            Assert.GreaterOrEqual(tuning.LungeWarning, 0.25f, "a player needs about that long to react");
            Assert.Less(tuning.Speed * (1f + tuning.SpeedVariation) * tuning.Sprint, 22f, "the ship is faster");
            Assert.Less(tuning.LungeSpeed, 22f, "even a lunge can be outrun");
        }
    }
}
