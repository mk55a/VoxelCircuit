using System.Linq;
using CylinderShooter.Effects;
using CylinderShooter.Ship;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Tests
{
    /// <summary>Every ship the player can fly: complete, and the size the gauge, shield and hit area are made for.</summary>
    public sealed class ShipDesignTests
    {
        private const string Folder = "Assets/Tuning/Player/Ships/";
        private static readonly string[] Names = { "Shard", "Beetle", "Kestrel" };

        private static ShipDesign Load(string ship) => AssetDatabase.LoadAssetAtPath<ShipDesign>($"{Folder}Ship_{ship}.asset");

        [TestCaseSource(nameof(Names))]
        public void Design_IsComplete(string ship)
        {
            Assert.IsNotNull(Load(ship));
            Assert.IsNull(Load(ship).MissingField);
        }

        [TestCaseSource(nameof(Names))]
        public void Design_IsAsBigAsTheFirstShip(string ship)
        {
            var size = Load(ship).Model.bounds.size;
            Assert.AreEqual(2.2f, size.z, 0.05f, "length");
            Assert.LessOrEqual(size.y, 0.95f, "height");
            Assert.LessOrEqual(size.x, 1.5f, "width");
        }

        [TestCaseSource(nameof(Names))]
        public void CubesItBreaksInto_FillTheModel(string ship)
        {
            var design = Load(ship);
            var shape = VoxelShape.Parse(design.Voxels.text);
            var bounds = new Bounds(shape.Positions[0], Vector3.zero);
            foreach (var p in shape.Positions) bounds.Encapsulate(p);
            bounds.Expand(shape.VoxelSize);
            Assert.Less(Vector3.Distance(bounds.min, design.Model.bounds.min), 0.01f);
            Assert.Less(Vector3.Distance(bounds.max, design.Model.bounds.max), 0.01f);
        }

        [TestCaseSource(nameof(Names))]
        public void Flame_StartsAtTheHull(string ship)
        {
            var design = Load(ship);
            var shape = VoxelShape.Parse(design.Voxels.text);
            float nearest = shape.Positions.Min(p => Vector3.Distance(p, design.Nozzle));
            Assert.Less(nearest, shape.VoxelSize * 1.5f);
        }

        /// <summary>Drag limits the speed to thrust / drag, so a weak engine would never reach the top speed it is given.</summary>
        [TestCaseSource(nameof(Names))]
        public void Engine_IsStrongEnoughForTheTopSpeed(string ship)
        {
            var tuning = Load(ship).Tuning;
            Assert.Greater(tuning.Thrust / tuning.Drag, tuning.MaxSpeed);
            Assert.Greater(tuning.VerticalThrust / tuning.Drag, tuning.MaxVerticalSpeed);
        }

        [Test]
        public void Beetle_IsSlowerThanTheShard()
        {
            var beetle = Load("Beetle").Tuning;
            var shard = Load("Shard").Tuning;
            Assert.Less(beetle.MaxSpeed, shard.MaxSpeed);
            Assert.Less(beetle.MaxVerticalSpeed, shard.MaxVerticalSpeed);
            Assert.Greater(beetle.TurnTime, shard.TurnTime);
        }
    }
}
