using CylinderShooter.Core;
using CylinderShooter.Core.UI;
using CylinderShooter.GameOver;
using CylinderShooter.Hud;
using CylinderShooter.Ship;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Tests
{
    /// <summary>The game over screen's timeline and camera path, and the size of the bonus.</summary>
    public sealed class GameOverViewTests
    {
        private GameOverProfile _profile;

        [SetUp]
        public void SetUp() => _profile = ScriptableObject.CreateInstance<GameOverProfile>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_profile);

        [Test]
        public void Timeline_StartsWithNothing_AndEndsWithEverything()
        {
            var timeline = new GameOverTimeline(_profile);
            Assert.AreEqual(0f, timeline.Camera + timeline.Title + timeline.Ship + timeline.Best + timeline.Choices + timeline.ScoreVisible);
            Assert.AreEqual(0, timeline.CountedScore(41860));
            for (int i = 0; i < 200; i++) timeline.Tick(0.02f);
            Assert.IsTrue(timeline.IsDone);
            Assert.AreEqual(6f, timeline.Camera + timeline.Title + timeline.Ship + timeline.Best + timeline.Choices + timeline.ScoreVisible, 1e-4f);
            Assert.AreEqual(41860, timeline.CountedScore(41860));
        }

        [Test]
        public void Score_OnlyCountsUp_InTens()
        {
            var timeline = new GameOverTimeline(_profile);
            long last = 0;
            while (!timeline.IsDone)
            {
                timeline.Tick(1f / 60f);
                long shown = timeline.CountedScore(41860);
                Assert.GreaterOrEqual(shown, last);
                Assert.AreEqual(0, shown % 10);
                last = shown;
            }
            Assert.AreEqual(41860, last);
        }

        [Test]
        public void Skip_ShowsEverythingAtOnce()
        {
            var timeline = new GameOverTimeline(_profile);
            timeline.Tick(0.1f);
            timeline.Skip();
            Assert.IsTrue(timeline.IsDone);
            Assert.AreEqual(1f, timeline.Choices);
        }

        [Test]
        public void Camera_NeverGoesThroughTheCity([Values(0f, 0.05f, 2f, 6.2f)] float angle)
        {
            Vector3 play = CylinderSpace.ToWorld(angle, 2f, 82f);
            var from = OrbitView.From(play, CylinderSpace.ToWorld(angle, 2f, 60f), 47f);
            var to = _profile.EndView(angle);
            float widest = Mathf.Abs(CylinderSpace.ShortestDelta(from.Angle, to.Angle));
            for (int i = 0; i <= 50; i++)
            {
                var view = OrbitView.Blend(from, to, i / 50f);
                float radius = new Vector2(view.Position.x, view.Position.z).magnitude;
                Assert.Greater(radius, 75f, "the ring is at 60, and everything inside it is city");
                float turned = Mathf.Abs(CylinderSpace.ShortestDelta(from.Angle, view.Angle));
                Assert.LessOrEqual(turned, widest + 1e-3f, "the short way round, also across the seam");
            }
            Assert.Less(Vector3.Distance(play, OrbitView.Blend(from, to, 0f).Position), 1e-3f, "no jump at the start");
        }

        [Test]
        public void EveryShip_HasAPortrait()
        {
            foreach (string name in new[] { "Shard", "Beetle", "Kestrel" })
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<ShipDesign>($"Assets/Tuning/Player/Ships/Ship_{name}.asset").Portrait, name);
        }

        [Test]
        public void Bonus_GrowsWithItsValue_UpToTheFullSize()
        {
            var hud = ScriptableObject.CreateInstance<HudProfile>();
            Assert.AreEqual(60f, hud.BonusSizeAt(1.0), 0.01f);
            Assert.AreEqual(91f, hud.BonusSizeAt(1.5), 0.1f);
            Assert.AreEqual(122f, hud.BonusSizeAt(2.0), 0.01f);
            Assert.AreEqual(122f, hud.BonusSizeAt(7.5), 0.01f);
            Object.DestroyImmediate(hud);
        }
    }
}
