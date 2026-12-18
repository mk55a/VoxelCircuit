using CylinderShooter.Core.UI;
using NUnit.Framework;

namespace CylinderShooter.Tests
{
    public sealed class MenuRingStateTests
    {
        [Test]
        public void Reset_StartsOnSlotZero_Settled()
        {
            var ring = new MenuRingState();
            ring.Reset(3);
            Assert.AreEqual(0, ring.Index);
            Assert.AreEqual(0f, ring.Position);
            Assert.IsTrue(ring.IsSettled);
        }

        [Test]
        public void Move_StaysWithinTheOpenScreen()
        {
            var ring = new MenuRingState();
            ring.Reset(2);
            Assert.IsFalse(ring.Move(-1), "nothing before the first panel");
            Assert.IsTrue(ring.Move(1));
            Assert.IsFalse(ring.Move(1), "nothing after the last panel");
            Assert.AreEqual(1, ring.Index);
        }

        [Test]
        public void Move_OnAnEmptyScreen_DoesNothing()
        {
            var ring = new MenuRingState();
            ring.Reset(0);
            Assert.IsFalse(ring.Move(1));
        }

        [Test]
        public void Show_OpensAScreenFurtherRound_AndTheRingTurnsThere()
        {
            var ring = new MenuRingState();
            ring.Reset(2);                  // Home: slots 0-1
            ring.Show(2, 3, 2);             // Play: slots 2-4, Level 1 chosen
            Assert.AreEqual(0f, ring.Position, "it turns, it does not jump");
            Assert.AreEqual(0, ring.PanelIndex);
            Assert.IsFalse(ring.CanTurnLeft);
            Assert.IsTrue(ring.CanTurnRight);
            for (int i = 0; i < 200; i++) ring.Tick(0.05f, 10f);
            Assert.AreEqual(2f, ring.Position);
            Assert.IsFalse(ring.Move(-1), "Home's slots are not part of Play");
        }

        [Test]
        public void Tick_TurnsTowardTheChosenSlot_AndSettlesOnIt()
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
        public void TheNextSlot_WaitsOnTheRight_AndTheRingWrapsRound()
        {
            var ring = new MenuRingState();
            ring.Reset(1);
            Assert.AreEqual(0f, ring.AngleOfSurface(0, 6));
            Assert.AreEqual(-60f, ring.AngleOfSurface(1, 6), 1e-4f, "negative angle = screen-right on the cylinder");
            Assert.AreEqual(60f, ring.AngleOfSurface(5, 6), 1e-4f, "the last slot is on the left, round the ring");
            Assert.AreEqual(180f, UnityEngine.Mathf.Abs(ring.AngleOfSurface(3, 6)), 1e-4f, "directly behind");
            Assert.AreEqual(3f, ring.StepsFromFront(3, 6), 1e-4f);
        }

        [Test]
        public void SlotNumbers_WrapOntoTheCylinder()
        {
            Assert.AreEqual(1, MenuRingState.WrapSlot(7, 6));
            Assert.AreEqual(5, MenuRingState.WrapSlot(-1, 6));
            Assert.AreEqual(60f, MenuRingState.SpacingFor(6));
        }

        [Test]
        public void HorizonDegrees_IsWhatTheCameraSeesRoundTheRing()
        {
            Assert.AreEqual(69f, MenuRingState.HorizonDegrees(6f, 16.8f), 1f);
            Assert.AreEqual(0f, MenuRingState.HorizonDegrees(6f, 3f));
        }
    }
}
