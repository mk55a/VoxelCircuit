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
        public void Chaser_LooksTheSameFromAllFourSides_SoItNeedsNoTop()
        {
            var shape = Shape("Chaser");
            for (int i = 0; i < shape.Count; i++)
            {
                Vector3 p = shape.Positions[i], turned = new(-p.y, p.x, p.z);           // a quarter turn round the nose
                int match = System.Array.FindIndex(shape.Positions, q => (q - turned).sqrMagnitude < 0.0001f);
                Assert.GreaterOrEqual(match, 0, $"no cube at {turned}");
                Assert.AreEqual(shape.Colors[i], shape.Colors[match], $"other paint at {turned}");
            }
        }

        [Test]
        public void ChaserPrefab_ItsPartsMakeUpItsDebris_AndTheShapeThatForms()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Chaser.prefab");
            var parts = prefab.GetComponent<VoxelParts>().Parts;
            Assert.AreEqual(5, parts.Count, "a body and four fins");
            var cubes = new List<Vector3>();
            foreach (var part in parts)
                foreach (var p in VoxelShape.Parse(part.Voxels.text).Positions) cubes.Add(part.Transform.TransformPoint(p));

            var debris = Shape("Chaser").Positions;
            Assert.AreEqual(cubes.Count, debris.Length);
            foreach (var p in debris)
                Assert.IsTrue(cubes.Exists(c => (c - p).sqrMagnitude < 0.0001f), $"no cube of the prefab at {p}: the fins in " +
                    "enemies.py and on the prefab are in different places");

            var formed = new List<Vector3>();
            AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Enemies/SpawnIn/Chaser_SpawnIn.asset").GetUVs(0, formed);
            Assert.IsNotEmpty(formed);
            foreach (var centre in new HashSet<Vector3>(formed))
                Assert.IsTrue(cubes.Exists(c => (c - centre).sqrMagnitude < 0.0001f),
                    "baked from another shape: run Cylinder Shooter > Enemies > Set Up Spawn-In Effect");
        }

        [Test]
        public void ChaserPrefab_IsConnected_AndNothingRollsItOver()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Chaser.prefab");
            Assert.IsNull(prefab.GetComponent<ChaserVisualSpin>(), "only its nose turns: no drilling");
            foreach (var component in prefab.GetComponentsInChildren<Component>(true))
                Assert.IsNotNull(component, "no missing scripts left behind");
            Assert.IsInstanceOf<ChaserTuning>(new SerializedObject(prefab.GetComponent<Chaser>())
                .FindProperty("_tuning").objectReferenceValue);

            var mover = new SerializedObject(prefab.GetComponent<DroneFins>());
            foreach (string field in new[] { "_drone", "_model", "_profile" })
                Assert.IsNotNull(mover.FindProperty(field).objectReferenceValue, field);
            Assert.AreEqual(4, mover.FindProperty("_fins").arraySize);
            var renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            Assert.AreEqual(5, renderers.Length);
            foreach (var renderer in renderers)
            {
                Assert.AreEqual("Chaser_Toon", renderer.sharedMaterial.name, renderer.name);
                Assert.AreEqual(prefab.layer, renderer.gameObject.layer, "the outline only draws this layer");
            }
        }
    }
}
