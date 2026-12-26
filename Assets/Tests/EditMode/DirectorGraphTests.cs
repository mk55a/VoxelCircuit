using CylinderShooter.Core;
using CylinderShooter.Editor;
using NUnit.Framework;

namespace CylinderShooter.Tests
{
    public sealed class DirectorGraphTests
    {
        [Test]
        public void KeepsTheWholeRun_AndColoursEachEnemyTypeOnce()
        {
            var graph = new DirectorGraph();
            graph.MarkStage(0f, "WarmUp");
            for (int i = 0; i < 300; i++)
                graph.AddSample(i * 0.5f, i % 10, 30f, 7f, i % 20, i < 150 ? 25 : 40, DirectorState.Saving);
            graph.MarkGroup(3f, 7, "Chaser");
            graph.MarkGroup(9f, 4, "Bomber");
            graph.MarkGroup(12f, 5, "Chaser");
            graph.MarkStage(75f, "Mines");

            Assert.AreEqual(300, graph.SampleCount, "150 s of samples: nothing dropped, the whole run is kept.");
            Assert.AreEqual(3, graph.GroupCount);
            Assert.AreEqual(2, graph.StageCount);
            Assert.AreEqual(2, graph.EnemyTypeCount);
        }

        [Test]
        public void TimeGoingBackwards_StartsAFreshPicture()
        {
            var graph = new DirectorGraph();
            graph.MarkStage(0f, "WarmUp");
            graph.AddSample(0f, 0f, 30f, 0f, 0, 25, DirectorState.Saving);
            graph.AddSample(10f, 5f, 30f, 7f, 3, 25, DirectorState.CoolingDown);
            graph.MarkGroup(5f, 3, "Chaser");

            graph.AddSample(0.1f, 6f, 30f, 0f, 0, 25, DirectorState.Saving);

            Assert.AreEqual(1, graph.SampleCount);
            Assert.AreEqual(0, graph.GroupCount);
            Assert.AreEqual(0, graph.StageCount);
            Assert.AreEqual(0, graph.EnemyTypeCount);
        }
    }
}
