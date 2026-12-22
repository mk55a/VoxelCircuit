using System.Linq;
using CylinderShooter.Core.Arena;
using NUnit.Framework;

namespace CylinderShooter.Tests
{
    public sealed class ArenaBorderTests
    {
        private const float Radius = 60f;
        private const float DeckTop = -7f;

        [Test]
        public void Ring_NeverReachesAboveItsDeck()
        {
            var boxes = ArenaRingLayout.Build(Radius, DeckTop, RingLayoutSettings.Default);
            Assert.That(boxes.All(b => b.Height + b.Size.y * 0.5f <= DeckTop + 1e-4f), "it must stay out of the flight area");
        }

        [Test]
        public void Rails_AreUnbroken_EvenWherePlatesAreMissing()
        {
            var settings = RingLayoutSettings.Default;
            settings.MissingPlates = 1f;
            settings.LampEvery = settings.LegEvery = 0;
            var boxes = ArenaRingLayout.Build(Radius, DeckTop, settings);
            Assert.AreEqual(settings.Segments * 2, boxes.Count, "only the two rails are left");
            float arc = 2f * UnityEngine.Mathf.PI * Radius / settings.Segments;
            Assert.That(boxes.All(b => b.Size.x >= arc), "each piece reaches the next one");
        }

        [Test]
        public void LampsAndLegs_ComeEveryFewPieces_AndZeroMeansNone()
        {
            var settings = RingLayoutSettings.Default;
            var boxes = ArenaRingLayout.Build(Radius, DeckTop, settings);
            Assert.AreEqual(settings.Segments / settings.LampEvery, boxes.Count(b => b.Slot == RingSlot.Lamp));
            Assert.AreEqual(settings.Segments / settings.LegEvery, boxes.Count(b => b.Size.y == settings.LegLength));
            settings.LampEvery = settings.LegEvery = 0;
            boxes = ArenaRingLayout.Build(Radius, DeckTop, settings);
            Assert.IsFalse(boxes.Any(b => b.Slot == RingSlot.Lamp || b.Size.y == settings.LegLength));
        }

        [Test]
        public void SameSeed_BuildsTheSameRing()
        {
            var a = ArenaRingLayout.Build(Radius, DeckTop, RingLayoutSettings.Default);
            var b = ArenaRingLayout.Build(Radius, DeckTop, RingLayoutSettings.Default);
            CollectionAssert.AreEqual(a, b);
        }

        [TestCase(0f, 0f)]
        [TestCase(3.5f, 0f)]
        [TestCase(4.75f, 0.5f)]
        [TestCase(6f, 1f)]
        [TestCase(7f, 1f)]
        public void Field_ShowsOnlyNearTheLimit(float height, float expected) =>
            Assert.AreEqual(expected, BorderProximity.Level(height, 6f, 2.5f), 1e-4f);

        [Test]
        public void Field_EasesTheSameAtAnyFrameRate_AndGoesFullyDark()
        {
            float slow = BorderProximity.Ease(0f, 1f, 8f, 0.1f), fast = 0f;
            for (int i = 0; i < 10; i++) fast = BorderProximity.Ease(fast, 1f, 8f, 0.01f);
            Assert.AreEqual(slow, fast, 1e-3f);
            float level = 1f;
            for (int i = 0; i < 200; i++) level = BorderProximity.Ease(level, 0f, 8f, 0.02f);
            Assert.AreEqual(0f, level);
        }
    }
}
