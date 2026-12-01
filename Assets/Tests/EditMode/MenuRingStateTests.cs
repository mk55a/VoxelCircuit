using CylinderShooter.Core.UI;
using NUnit.Framework;

namespace CylinderShooter.Tests
{
    public sealed class MenuRingStateTests
    {
        [Test]
        public void Reset_StartsOnTheFirstPanel_Settled()
        {
            var ring = new MenuRingState();
            ring.Reset(3);
            Assert.AreEqual(0, ring.Index);
            Assert.AreEqual(0f, ring.Position);
            Assert.IsTrue(ring.IsSettled);
        }

        [Test]
        public void Move_StopsAtBothEnds()
        {
            var ring = new MenuRingState();
            ring.Reset(2);
            Assert.IsFalse(ring.Move(-1), "nothing before the first panel");
            Assert.IsTrue(ring.Move(1));
            Assert.IsFalse(ring.Move(1), "nothing after the last panel");
            Assert.AreEqual(1, ring.Index);
        }

        [Test]
        public void Move_OnAnEmptyRing_DoesNothing()
        {
            var ring = new MenuRingState();
            ring.Reset(0);
            Assert.IsFalse(ring.Move(1));
        }

        [Test]
        public void Tick_TurnsTowardTheChosenPanel_AndSettlesOnIt()
        {
            var ring = new MenuRingState();
            ring.Reset(3);
            ring.Move(1);
            ring.Tick(0.05f, 10f);
            Assert.That(ring.Position, Is.GreaterThan(0f).And.LessThan(1f));
            Assert.IsFalse(ring.IsSettled);
            for (int i = 0; i < 200; i++) ring.Tick(0.05f, 10f);
            Assert.AreEqual(1f, ring.Position);
            Assert.IsTrue(ring.IsSettled);
        }

        [Test]
        public void Tick_IsFrameRateIndependent()
        {
            var fast = new MenuRingState();
            var slow = new MenuRingState();
            fast.Reset(2); slow.Reset(2);
            fast.Move(1); slow.Move(1);
            for (int i = 0; i < 12; i++) fast.Tick(1f / 120f, 9f);
            for (int i = 0; i < 3; i++) slow.Tick(1f / 30f, 9f);
            Assert.AreEqual(slow.Position, fast.Position, 1e-4f);
        }

        [Test]
        public void AngleOf_PutsTheNextPanelScreenRight()
        {
            var ring = new MenuRingState();
            ring.Reset(3);
            Assert.AreEqual(0f, ring.AngleOf(0, 160f));
            Assert.AreEqual(-160f, ring.AngleOf(1, 160f), "negative angle = screen-right on the cylinder");
        }

        [Test]
        public void IsInView_OnlyTheChosenPanelAndTheOneTurningIn()
        {
            var ring = new MenuRingState();
            ring.Reset(3);
            Assert.IsTrue(ring.IsInView(0));
            Assert.IsFalse(ring.IsInView(1), "a neighbour at rest is round the back");
            ring.Move(1);
            ring.Tick(0.02f, 10f);
            Assert.IsTrue(ring.IsInView(0));
            Assert.IsTrue(ring.IsInView(1));
            Assert.IsFalse(ring.IsInView(2));
        }

        [Test]
        public void SpacingFor_IsTheBendPlusTheGap()
        {
            Assert.AreEqual(166f, MenuRingState.SpacingFor(66f, 100f));
        }

        [Test]
        public void TheDefaultMenu_KeepsNeighboursBeyondTheHorizon()
        {
            // Radius 6, camera 10.8 m in front of the panel: the camera sees about 69 degrees round the ring.
            float horizon = MenuRingState.HorizonDegrees(6f, 16.8f);
            Assert.AreEqual(69f, horizon, 1f);
            float nearEdge = MenuRingState.SpacingFor(66f, 100f) - 66f * 0.5f;
            Assert.Greater(nearEdge, horizon);
        }

        [Test]
        public void HorizonDegrees_IsZeroInsideTheRing()
        {
            Assert.AreEqual(0f, MenuRingState.HorizonDegrees(6f, 3f));
        }
    }
}
