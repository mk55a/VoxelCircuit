using System;
using CylinderShooter.Core;
using NUnit.Framework;

namespace CylinderShooter.Tests
{
    public sealed class BlastFragmentTests
    {
        private sealed class Settings : IFragmentSettings
        {
            public int FewestFragments { get; set; } = 2;
            public int MostFragments { get; set; } = 5;
            public float BonusPerFragment { get; set; } = 0.5f;
            public float FragmentSpeed { get; set; } = 40f;
            public float FragmentDrag { get; set; } = 2.2f;
            public float FragmentGravity { get; set; } = 9.8f;
            public float FragmentBurnSeconds { get; set; } = 1f;
        }

        [TestCase(1.0, 2)]
        [TestCase(1.49, 2)]
        [TestCase(1.5, 3)]
        [TestCase(2.0, 4)]
        [TestCase(9.0, 5)]
        [TestCase(0.0, 2)]
        public void ABetterStreak_ThrowsMorePieces(double bonus, int pieces) =>
            Assert.AreEqual(pieces, BlastFragment.CountFor(bonus, new Settings()));

        [Test]
        public void WithoutBonusPerPiece_ItIsAlwaysTheFewest() =>
            Assert.AreEqual(2, BlastFragment.CountFor(50.0, new Settings { BonusPerFragment = 0f }));

        [Test]
        public void EveryPiece_GetsFartherThanTheBlast()
        {
            var settings = new Settings();
            for (int count = 2; count <= 5; count++)
            for (int i = 0; i < count; i++)
            for (float turn = 0f; turn < 1f; turn += 0.1f)
            for (float wobble = -1f; wobble <= 1f; wobble += 0.5f)
            {
                var piece = new BlastFragment(settings);
                piece.Throw(i, count, turn, wobble);
                double farthest = 0;
                for (int n = 0; n < 60; n++)
                {
                    piece.Tick(1f / 60f);
                    farthest = Math.Max(farthest, Math.Sqrt(piece.Along * piece.Along + piece.Up * piece.Up));
                }
                Assert.Greater(farthest, 11.0, $"piece {i} of {count}, turn {turn}, wobble {wobble}");
            }
        }

        [Test]
        public void TwoPieces_AlwaysFlyOutToBothSides()
        {
            var settings = new Settings();
            for (float turn = 0f; turn < 1f; turn += 0.05f)
            for (float wobble = -1f; wobble <= 1f; wobble += 0.5f)
            {
                BlastFragment a = new BlastFragment(settings), b = new BlastFragment(settings);
                a.Throw(0, 2, turn, wobble);
                b.Throw(1, 2, turn, -wobble);
                a.Tick(0.3f);
                b.Tick(0.3f);
                Assert.Less(a.Along * b.Along, 0f, "one left, one right");
                Assert.Greater(Math.Min(Math.Abs(a.Along), Math.Abs(b.Along)), 3f, $"turn {turn}, wobble {wobble}");
            }
        }

        [Test]
        public void ItBurnsOut_AndTheFlightIsTheSameAtAnyFrameRate()
        {
            BlastFragment slow = new BlastFragment(new Settings()), fast = new BlastFragment(new Settings());
            slow.Throw(0, 3, 0.2f, 0.5f);
            fast.Throw(0, 3, 0.2f, 0.5f);
            for (int i = 0; i < 24; i++) slow.Tick(1f / 30f);
            for (int i = 0; i < 96; i++) fast.Tick(1f / 120f);
            Assert.AreEqual(slow.Along, fast.Along, 0.01f);
            Assert.AreEqual(slow.Up, fast.Up, 0.01f);
            Assert.IsTrue(slow.IsBurning);
            slow.Tick(0.3f);
            Assert.IsFalse(slow.IsBurning);
            Assert.AreEqual(0f, slow.Heat);
        }
    }
}
