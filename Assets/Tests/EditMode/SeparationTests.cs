using CylinderShooter.Core;
using CylinderShooter.Enemies;
using CylinderShooter.Formations;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Tests
{
    public class SeparationTests
    {
        private const float Radius = 60f, Gap = 1f, Dt = 1f / 60f;

        private static CylinderPosition At(float along, float height) => new(along / Radius, height);

        private static CylinderPosition Step(CylinderPosition self, CylinderPosition other, bool first, float min = -6f, float max = 6f)
        {
            var separation = new Separation(self, Gap, Radius);
            separation.Add(other, first);
            return separation.Apply(5f, Dt, min, max);
        }

        [Test]
        public void FarEnoughApart_NothingMoves()
        {
            var self = At(0f, 0f);
            Assert.AreEqual(self.Angle, Step(self, At(1.01f, 0f), true).Angle);
            Assert.AreEqual(self.Height, Step(self, At(0f, 1.01f), true).Height);
        }

        [Test]
        public void ExactlyTheSamePlace_TheyGoOppositeWays()
        {
            Assert.Greater(Step(At(0f, 0f), At(0f, 0f), true).Height, 0f);
            Assert.Less(Step(At(0f, 0f), At(0f, 0f), false).Height, 0f);
        }

        [Test]
        public void MovesAway_AlsoAcrossTheSeam()
        {
            var self = At(0.2f, 0f);
            var other = At(-0.2f, 0f);      // just before the full circle
            Assert.Greater(CylinderSpace.SurfaceDistance(Step(self, other, true), other, Radius), 0.4f);
        }

        [Test]
        public void NeverFasterThanItsSpeed_HoweverManyNeighbours()
        {
            var separation = new Separation(At(0f, 0f), Gap, Radius);
            for (int i = 0; i < 20; i++) separation.Add(At(0.1f, 0.01f * i), true);
            float moved = CylinderSpace.SurfaceDistance(At(0f, 0f), separation.Apply(5f, Dt, -6f, 6f), Radius);
            Assert.LessOrEqual(moved, 5f * Dt + 0.0001f);
        }

        [Test]
        public void StaysInsideTheArena() =>
            Assert.AreEqual(6f, Step(At(0f, 6f), At(0f, 5.8f), true).Height, 0.0001f);

        [Test]
        public void Chasers_KeepLessDistanceThanTheirFormationsDo()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<ChaserTuning>("Assets/Tuning/Enemies/ChaserTuning.asset");
            Assert.Greater(tuning.KeepApart, 0f, "it is switched on");
            foreach (string name in new[] { "Grid", "HorizontalLine", "VerticalLine", "WaveQueue" })
            {
                var formation = new SerializedObject(AssetDatabase.LoadAssetAtPath<FormationDefinition>(
                    $"Assets/Tuning/Formations/{name}.asset"));
                Assert.Less(tuning.KeepApart, formation.FindProperty("_horizontalSpacing").floatValue, name);
                Assert.Less(tuning.KeepApart, formation.FindProperty("_verticalSpacing").floatValue, name);
            }
        }
    }
}
