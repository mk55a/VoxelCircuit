using System.Collections.Generic;
using CylinderShooter.Core;
using CylinderShooter.Core.UI;
using NUnit.Framework;
using UnityEngine;

namespace CylinderShooter.Tests
{
    public sealed class DialMenuTests
    {
        private sealed class Settings : ITunnelSettings, IMenuShipSettings
        {
            public float CruiseSpeed { get; set; } = 1f;
            public float RingsPerScreen => 5f;
            public float FollowRate => 6f;
            public float DegreesPerWord => 24f;
            public float LaunchSpeed => 14f;
            public float LaunchSeconds => 2f;
            public Vector3 FlyingPlace => new Vector3(0.4f, -1.4f, 12f);
            public Vector2 FlyingSway => new Vector2(0.4f, 0.1f);
            public float FlyingRoll => 20f;
            public Vector3 ShowPlace => new Vector3(0f, -0.1f, 7f);
            public float ShowTurnSpeed => 30f;
            public float ShowStartAngle => -70f;
            public float Tilt => 17f;
            public float LaunchDistance => 160f;
        }

        private sealed class Memory : IShipChoiceStore
        {
            private readonly Dictionary<string, string> _saved = new Dictionary<string, string>();
            public string Load(string key) => _saved.TryGetValue(key, out string ship) ? ship : "";
            public void Save(string key, string ship) => _saved[key] = ship;
        }

        [Test]
        public void List_StopsAtBothEnds()
        {
            var dial = new DialState(3, false);
            Assert.IsFalse(dial.CanMove(-1));
            Assert.IsFalse(dial.Move(-1));
            Assert.IsTrue(dial.Move(1));
            Assert.IsTrue(dial.Move(1));
            Assert.IsFalse(dial.Move(1));
            Assert.AreEqual(2, dial.Selected);
        }

        [Test]
        public void Home_GoesRoundBothWays()
        {
            var dial = new DialState(6, true);
            Assert.IsTrue(dial.Move(-1));
            Assert.AreEqual(5, dial.Selected);
            for (int i = 0; i < 7; i++) dial.Move(1);
            Assert.AreEqual(0, dial.Selected);
        }

        [Test]
        public void Turn_IsTheSameAtEveryFrameRate()
        {
            var slow = new DialState(6, true);
            var fast = new DialState(6, true);
            slow.Move(1);
            fast.Move(1);
            for (int i = 0; i < 6; i++) slow.Tick(1f / 30f, 9f);
            for (int i = 0; i < 24; i++) fast.Tick(1f / 120f, 9f);
            Assert.AreEqual(slow.Position, fast.Position, 1e-4f);
            for (int i = 0; i < 300; i++) fast.Tick(1f / 120f, 9f);
            Assert.AreEqual(1f, fast.Position);
        }

        [Test]
        public void Words_KeepTheirShortestDistanceOverTheSeam()
        {
            var dial = new DialState(6, true);
            Assert.AreEqual(-1f, dial.OffsetOf(5), 1e-5f);
            Assert.AreEqual(1f, dial.OffsetOf(1), 1e-5f);
            Assert.AreEqual(2f, new DialState(3, false).OffsetOf(2), 1e-5f);
        }

        [Test]
        public void GoingIn_BringsTheScreenFromTheDepth_AndBackTheOtherWay()
        {
            var motion = new DialScreenMotion(0.4f, 1.7f);
            Assert.IsFalse(motion.IsVisible);
            motion.Show(true);
            motion.Tick(0.05f, 8f);
            Assert.That(motion.Scale, Is.InRange(0.4f, 1f));
            for (int i = 0; i < 200; i++) motion.Tick(0.05f, 8f);
            Assert.AreEqual(1f, motion.Scale);
            motion.Hide(false);
            motion.Tick(0.05f, 8f);
            Assert.Greater(motion.Scale, 1f);
            for (int i = 0; i < 200; i++) motion.Tick(0.05f, 8f);
            Assert.IsFalse(motion.IsVisible);
        }

        [Test]
        public void QuickBackPress_DoesNotMakeTheScreenJump()
        {
            var motion = new DialScreenMotion(0.4f, 1.7f);
            motion.Show(true);
            motion.Tick(0.05f, 8f);
            float before = motion.Scale;
            motion.Hide(false);
            Assert.AreEqual(before, motion.Scale, 1e-5f);
        }

        [Test]
        public void Tunnel_PushesAheadWhenAScreenOpens_AndRepeats()
        {
            var tunnel = new TunnelMotion(new Settings { CruiseSpeed = 0f });
            for (int i = 0; i < 300; i++) tunnel.Tick(1f / 60f, 1, 2);
            Assert.AreEqual(5f, tunnel.Travel, 0.01f);
            Assert.AreEqual(48f, tunnel.Turn, 0.05f);
            for (int i = 0; i < 300; i++) tunnel.Tick(1f / 60f, 0, 0);
            float travel = tunnel.Travel;
            Assert.IsTrue(travel < 0.01f || travel > TunnelMotion.Repeat - 0.01f, travel.ToString());

            var longRun = new TunnelMotion(new Settings());
            for (int i = 0; i < 3000; i++) longRun.Tick(1f, 0, 0);
            Assert.That(longRun.Travel, Is.InRange(0f, (float)TunnelMotion.Repeat));
        }

        [Test]
        public void Launch_TakesItsTimeAndGetsFaster()
        {
            var tunnel = new TunnelMotion(new Settings());
            tunnel.StartLaunch();
            tunnel.Tick(1f, 0, 0);
            float first = tunnel.Travel;
            Assert.AreEqual(0.5f, tunnel.Launch, 1e-4f);
            tunnel.Tick(1f, 0, 0);
            Assert.AreEqual(1f, tunnel.Launch, 1e-4f);
            Assert.Greater(tunnel.Travel - first, first);
        }

        [Test]
        public void Ship_NeverJumpsBetweenFlyingShowingAndDiving()
        {
            var settings = new Settings();
            var last = MenuShipPose.At(settings, 0f, 0f, 0f, 0f);
            for (int i = 1; i <= 100; i++)
            {
                var now = MenuShipPose.At(settings, 0f, i / 100f, 0f, 0f);
                Assert.Less(Vector3.Distance(last.Position, now.Position), 0.2f);
                Assert.Less(Quaternion.Angle(last.Rotation, now.Rotation), 3f);
                last = now;
            }
            var away = MenuShipPose.At(settings, 3f, 0f, 0f, 1f);
            Assert.Greater(away.Position.z, 150f);
            Assert.AreEqual(0f, away.Position.x, 1e-4f);
            Assert.Less(Quaternion.Angle(away.Rotation, Quaternion.identity), 0.1f);
        }

        [TestCase(1920f, 1080f)]
        [TestCase(2217f, 935f)]
        [TestCase(1663f, 1247f)]
        public void Tunnel_LinesUpWithTheDialOnEveryScreen(float width, float height)
        {
            var centre = new Vector2(width - 420f, height * 0.5f);
            var view = DialProjection.Fit(new Vector2(width, height), centre, 700f, 4.72f, 10f, 0.3f, 200f);
            Vector2 Pixel(Vector3 metres)
            {
                // Unity cameras look along -Z in view space.
                var clip = view * new Vector4(metres.x, metres.y, -metres.z, 1f);
                return new Vector2((clip.x / clip.w * 0.5f + 0.5f) * width, (0.5f - clip.y / clip.w * 0.5f) * height);
            }
            Assert.Less(Vector2.Distance(centre, Pixel(new Vector3(0f, 0f, 60f))), 0.05f);
            Assert.Less(Vector2.Distance(centre + new Vector2(-700f, 0f), Pixel(new Vector3(-4.72f, 0f, 10f))), 0.05f);
            Assert.Less(Vector2.Distance(centre + new Vector2(0f, -700f), Pixel(new Vector3(0f, 4.72f, 10f))), 0.05f);
        }

        [Test]
        public void Swap_TakesTheOldApartFirst_AndTurnsRoundHalfway()
        {
            var swap = new SwapProgress<string>();
            swap.Tick("a", 1f, 0.5f, 1f);
            Assert.IsTrue(swap.IsWhole);
            swap.Tick("b", 0.25f, 0.5f, 1f);
            Assert.AreEqual("a", swap.Shown);
            Assert.AreEqual(0.5f, swap.Progress, 1e-5f);
            swap.Tick("a", 0.25f, 0.5f, 1f);        // changed their mind
            Assert.AreEqual("a", swap.Shown);
            Assert.AreEqual(0.75f, swap.Progress, 1e-5f);
            swap.Tick("b", 1f, 0.5f, 1f);
            Assert.AreEqual("b", swap.Shown);
            Assert.AreEqual(0f, swap.Progress);
        }

        [Test]
        public void ShipChoice_IsKeptPerPlayer()
        {
            var book = new ShipChoiceBook(new Memory());
            Assert.AreEqual("", book.ShipOf(0));
            book.Choose(0, "Ship_Beetle");
            book.Choose(1, "Ship_Kestrel");
            Assert.AreEqual("Ship_Beetle", book.ShipOf(0));
            Assert.AreEqual("Ship_Kestrel", book.ShipOf(1));
        }
    }
}
