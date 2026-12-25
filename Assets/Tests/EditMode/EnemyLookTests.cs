using System.Collections.Generic;
using CylinderShooter.Core;
using CylinderShooter.Effects;
using CylinderShooter.Enemies;
using CylinderShooter.Formations;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Tests
{
    /// <summary>The enemy models have to fit what the game does with them (dev log 13).</summary>
    public class EnemyLookTests
    {
        private static VoxelShape Shape(string enemy) => VoxelShape.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(
            $"Assets/Art/Enemies/{enemy}/{enemy}_Voxels.json").text);

        private static Bounds BoundsOf(string enemy)
        {
            var shape = Shape(enemy);
            var bounds = new Bounds(shape.Positions[0], Vector3.zero);
            foreach (var p in shape.Positions) bounds.Encapsulate(p);
            bounds.Expand(shape.VoxelSize);
            return bounds;
        }

        private static float Tuning(string enemy, string field) => new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(
            $"Assets/Tuning/Enemies/{enemy}Tuning.asset")).FindProperty(field).floatValue;

        [Test]
        public void Chaser_FitsBetweenItsNeighboursInEveryFormation()
        {
            float length = BoundsOf("Chaser").size.z;
            foreach (string name in new[] { "Grid", "HorizontalLine", "WaveQueue" })
            {
                var formation = new SerializedObject(AssetDatabase.LoadAssetAtPath<FormationDefinition>(
                    $"Assets/Tuning/Formations/{name}.asset"));
                Assert.Less(length, formation.FindProperty("_horizontalSpacing").floatValue, name);
            }
        }

        [Test]
        public void Bomber_LeavesAGapToTheNextOneHoweverItIsTurned()
        {
            float across = 0f;
            foreach (var p in Shape("Bomber").Positions) across = Mathf.Max(across, 2f * new Vector2(p.x, p.z).magnitude);
            Assert.Less(across, 1.65f);
            Assert.Less(BoundsOf("Bomber").size.y, 1.65f);
        }

        [Test]
        public void Gunner_ShotsLeaveFromTheTipOfItsBarrel() =>
            Assert.AreEqual(Tuning("Gunner", "_barrelLength"), BoundsOf("Gunner").max.z, 0.05f);

        [TestCase("Lancer")]
        [TestCase("Spitter")]
        public void RingEnemies_StandOnTheirFeet(string enemy) =>
            Assert.AreEqual(-Tuning(enemy, "_heightAboveDeck"), BoundsOf(enemy).min.y, 0.05f);

        [Test]
        public void Lancer_BeamLeavesBetweenItsBlades()
        {
            float half = Tuning("Lancer", "_beamHalfWidth"), muzzle = Tuning("Lancer", "_muzzleHeight");
            var shape = Shape("Lancer");
            foreach (var p in shape.Positions)
                if (p.y > muzzle + 0.35f) Assert.Greater(Mathf.Abs(p.z) - shape.VoxelSize * 0.5f, half, $"cube at {p}");
        }

        [Test]
        public void Gunner_LooksTheSameUpsideDown()
        {
            var cells = new HashSet<Vector3Int>();
            var shape = Shape("Gunner");
            foreach (var p in shape.Positions) cells.Add(Vector3Int.RoundToInt(p / shape.VoxelSize));
            foreach (var c in cells) Assert.IsTrue(cells.Contains(new Vector3Int(c.x, -c.y, c.z)), c.ToString());
        }

        [Test]
        public void ChaserPrefab_RollsInsteadOfDrilling()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Chaser.prefab");
            Assert.IsNull(prefab.GetComponent<ChaserVisualSpin>(), "it has a top now, so it must not drill");
            var roll = new SerializedObject(prefab.GetComponent<ChaserRoll>());
            var model = roll.FindProperty("_model").objectReferenceValue as Transform;
            Assert.IsNotNull(model);
            Assert.AreNotSame(prefab.transform, model);
            Assert.IsTrue(model.IsChildOf(prefab.transform));
            Assert.IsNotNull(roll.FindProperty("_tuning").objectReferenceValue);
        }

        [Test]
        public void UprightRoll_StaysWhereItWasThenRollsOver()
        {
            var roll = new UprightRoll();
            roll.Turned();
            Assert.AreEqual(180f, Mathf.Abs(roll.Angle), 0.01f, "nothing jumps in the frame the object turns");
            for (int i = 0; i < 60; i++) roll.Step(20f, 9f, 1f / 60f);
            Assert.AreEqual(20f, roll.Angle, 0.5f);
        }

        [Test]
        public void UprightRoll_IsTheSameAtEveryFrameRate()
        {
            UprightRoll slow = new(), fast = new();
            slow.Turned(); fast.Turned();
            for (int i = 0; i < 6; i++) slow.Step(0f, 9f, 1f / 30f);
            for (int i = 0; i < 24; i++) fast.Step(0f, 9f, 1f / 120f);
            Assert.AreEqual(slow.Angle, fast.Angle, 0.1f);
        }
    }
}
