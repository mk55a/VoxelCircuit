using System.Linq;
using CylinderShooter.Core;
using CylinderShooter.Core.Arena;
using CylinderShooter.Effects;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;

namespace CylinderShooter.Tests
{
    public class DebrisTests
    {
        [Test]
        public void AwayAlongSurface_SourceAtLargerAngle_PointsTowardIncreasingAngle()
        {
            Vector3 away = DebrisMath.AwayAlongSurface(0f, 0.1f);
            Assert.Greater(Vector3.Dot(away, CylinderSpace.Tangent(0.1f)), 0.99f);
        }

        [Test]
        public void AwayAlongSurface_SourceAtSmallerAngle_PointsTowardDecreasingAngle()
        {
            Vector3 away = DebrisMath.AwayAlongSurface(0.1f, 0f);
            Assert.Less(Vector3.Dot(away, CylinderSpace.Tangent(0f)), -0.99f);
        }

        [Test]
        public void AwayAlongSurface_AcrossTheWrap_UsesTheShortWayRound()
        {
            // Player just past 0, enemy just before 2π: the enemy is "behind" (smaller angle) by 0.1 rad.
            float source = CylinderSpace.TwoPi - 0.05f;
            Vector3 away = DebrisMath.AwayAlongSurface(0.05f, source);
            Assert.Less(Vector3.Dot(away, CylinderSpace.Tangent(source)), -0.99f);
        }

        [TestCase(-6f, 2.1f)]
        [TestCase(6f, 2.1f)]
        [TestCase(0f, 0f)]
        public void KeepOutOfArena_TurnsInwardSpeedTowardTheCamera_AndLeavesTheRest(float across, float expected)
        {
            Vector3 outward = CylinderSpace.Outward(1f), along = CylinderSpace.Tangent(1f);
            Vector3 kept = DebrisMath.KeepOutOfArena(outward * across + along * 5f + Vector3.up * 3f, outward, 0.35f);
            Assert.AreEqual(expected, Vector3.Dot(kept, outward), 1e-3f);
            Assert.AreEqual(5f, Vector3.Dot(kept, along), 1e-3f);
            Assert.AreEqual(3f, kept.y, 1e-3f);
        }

        private const float Radius = 60f;
        private const float DeckTop = -7f;

        /// <summary>Drops a piece from 3 m above the deck and returns where it is after 3 seconds.</summary>
        private static Vector3 Drop(float angle, float radius, Vector3 velocity, float frame, out bool touched)
        {
            var landing = new DebrisLanding(0.3f, 0.4f, 8f, 0.8f);
            using var deck = new RingDeck(Radius, DeckTop, RingLayoutSettings.Default, Allocator.Temp);
            Vector3 position = CylinderSpace.ToWorld(angle, DeckTop + 3f, radius);
            touched = false;
            for (float t = 0f; t < 3f; t += frame)
            {
                velocity.y -= 13.7f * frame;
                position += velocity * frame;
                touched |= landing.Resolve(ref position, ref velocity, 0.05f, frame, deck);
            }
            return position;
        }

        private static float PieceAngle(bool withPlate) =>
            System.Array.IndexOf(ArenaRingLayout.Plates(RingLayoutSettings.Default), withPlate) * CylinderSpace.TwoPi /
            RingLayoutSettings.Default.Segments;

        [TestCase(1f / 120f)]
        [TestCase(1f / 15f)]
        public void Debris_OverAPlate_ComesToRestOnIt(float frame)
        {
            Vector3 end = Drop(PieceAngle(true), Radius, Vector3.zero, frame, out bool touched);
            Assert.IsTrue(touched);
            Assert.AreEqual(DeckTop + 0.05f, end.y, 0.01f);
        }

        [TestCase(Radius + 1.5f)]
        [TestCase(Radius - 1.5f)]
        public void Debris_BesideTheRing_FallsPastIt(float radius)
        {
            Vector3 end = Drop(PieceAngle(true), radius, Vector3.zero, 1f / 60f, out bool touched);
            Assert.IsFalse(touched);
            Assert.Less(end.y, DeckTop - 20f);
        }

        [Test]
        public void Debris_OverAMissingPlate_FallsThrough_ButTheRailsHoldIt()
        {
            float hole = PieceAngle(false);
            Assert.Less(Drop(hole, Radius, Vector3.zero, 1f / 60f, out _).y, DeckTop - 20f);
            Assert.AreEqual(DeckTop, Drop(hole, Radius + 1.1f, Vector3.zero, 1f / 60f, out _).y, 0.1f);
        }

        [Test]
        public void Debris_ThatBouncesOffTheFront_KeepsFalling()
        {
            float angle = PieceAngle(true);
            Vector3 end = Drop(angle, Radius + 0.5f, CylinderSpace.Outward(angle) * 1f, 1f / 60f, out bool touched);
            Assert.IsTrue(touched, "it lands on the ring first");
            Assert.Less(end.y, DeckTop - 5f, "then goes over the edge");
        }

        [Test]
        public void Plates_MatchTheOnesTheRingIsBuiltWith()
        {
            var settings = RingLayoutSettings.Default;
            var plates = ArenaRingLayout.Plates(settings);
            var built = ArenaRingLayout.Build(Radius, DeckTop, settings)
                .Where(b => b.RadiusOffset == 0f && b.Size.z == settings.DeckWidth).Select(b => b.Segment).ToArray();
            CollectionAssert.AreEqual(built, Enumerable.Range(0, plates.Length).Where(i => plates[i]).ToArray());
        }

        [TestCase(422, 120, 4)]
        [TestCase(100, 120, 1)]
        [TestCase(120, 120, 1)]
        [TestCase(121, 120, 2)]
        public void Stride_CapsThePieceCount(int voxels, int max, int expected)
        {
            int stride = DebrisMath.Stride(voxels, max);
            Assert.AreEqual(expected, stride);
            Assert.LessOrEqual(Mathf.CeilToInt(voxels / (float)stride), max);
        }

        [Test]
        public void VoxelShape_Parse_ReadsPositionsAndColours()
        {
            const string json = "{\"name\":\"T\",\"voxelSize\":0.1," +
                "\"palette\":[{\"name\":\"a\",\"hex\":\"#FF0000\",\"emissive\":false}," +
                "{\"name\":\"b\",\"hex\":\"#00FF00\",\"emissive\":true}]," +
                "\"voxels\":[{\"p\":[0.05,0.15,-0.25],\"c\":1}]}";
            var shape = VoxelShape.Parse(json);

            Assert.AreEqual(1, shape.Count);
            Assert.AreEqual(0.1f, shape.VoxelSize, 1e-6f);
            Assert.Less(Vector3.Distance(new Vector3(0.05f, 0.15f, -0.25f), shape.Positions[0]), 1e-5f);
            Assert.AreEqual(new Color32(0, 255, 0, 255), shape.Colors[0]);
        }

        [Test]
        public void VoxelShape_Parse_RejectsBadColourIndex()
        {
            const string json = "{\"name\":\"T\",\"voxelSize\":0.1," +
                "\"palette\":[{\"name\":\"a\",\"hex\":\"#FF0000\",\"emissive\":false}]," +
                "\"voxels\":[{\"p\":[0,0,0],\"c\":3}]}";
            Assert.Throws<System.FormatException>(() => VoxelShape.Parse(json));
        }
    }
}
