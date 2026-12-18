using System.Linq;
using CylinderShooter.Core.UI;
using NUnit.Framework;

namespace CylinderShooter.Tests
{
    public sealed class HelixLayoutTests
    {
        [Test]
        public void BothStrands_GetTheSameEvenlySpacedCubes()
        {
            var cubes = HelixLayout.Build(10, 0, 0, 0, 1);
            Assert.AreEqual(20, cubes.Count);
            var strand0 = cubes.Where(c => c.Strand == 0).Select(c => c.Phase).ToArray();
            var strand1 = cubes.Where(c => c.Strand == 1).Select(c => c.Phase).ToArray();
            CollectionAssert.AreEqual(strand0, strand1, "the strands pair up, cube for cube");
            Assert.AreEqual(0.1f, strand0[1] - strand0[0], 1e-5f);
        }

        [Test]
        public void Rungs_SitBetweenTheStrands_EveryFewCubes()
        {
            var cubes = HelixLayout.Build(10, 2, 3, 0, 1);
            var rungs = cubes.Where(c => c.Kind == HelixCubeKind.Rung).ToList();
            Assert.AreEqual(5 * 3, rungs.Count, "a rung on cubes 0, 2, 4, 6, 8, three cubes across");
            Assert.That(rungs.All(c => c.Extra > 0f && c.Extra < 1f), "strictly between the two strands");
        }

        [Test]
        public void Strays_HaveStartsAndSeedsBetweenZeroAndOne_AndTheSameSeedGivesTheSameHelix()
        {
            var a = HelixLayout.Build(4, 0, 0, 30, 7).Where(c => c.Kind == HelixCubeKind.Stray).ToList();
            var b = HelixLayout.Build(4, 0, 0, 30, 7).Where(c => c.Kind == HelixCubeKind.Stray).ToList();
            Assert.AreEqual(30, a.Count);
            Assert.That(a.All(c => c.Phase >= 0f && c.Phase < 1f && c.Extra >= 0f && c.Extra < 1f));
            CollectionAssert.AreEqual(a.Select(c => c.Phase), b.Select(c => c.Phase));
        }
    }
}
