using System;
using System.Collections.Generic;
using UnityEngine;

namespace CylinderShooter.Core.Arena
{
    /// <summary>Colour slots of the arena border's palette, in the order Tools/VoxelModels/beacon.py writes them.</summary>
    public enum RingSlot
    {
        Steel,
        Dark,
        Light,
        Lamp
    }

    /// <summary>One block of the base ring. Size: x along the ring, y up, z outward (toward the camera).</summary>
    public readonly struct RingBox
    {
        public RingBox(int segment, float angle, float height, float radiusOffset, Vector3 size, RingSlot slot)
        {
            Segment = segment;
            Angle = angle;
            Height = height;
            RadiusOffset = radiusOffset;
            Size = size;
            Slot = slot;
        }

        public int Segment { get; }
        public float Angle { get; }
        /// <summary>Height of the block's centre.</summary>
        public float Height { get; }
        /// <summary>Distance of the block's centre from the flight surface.</summary>
        public float RadiusOffset { get; }
        public Vector3 Size { get; }
        public RingSlot Slot { get; }
    }

    [Serializable]
    public struct RingLayoutSettings
    {
        [Tooltip("Straight pieces round the ring. More = rounder, but more blocks.")]
        [Range(48, 480)] public int Segments;
        [Tooltip("Width of the deck, from its inner to its outer edge, in metres.")]
        [Range(0.5f, 6f)] public float DeckWidth;
        [Tooltip("Chance (0-1) that a deck plate is missing, so the ring looks old.")]
        [Range(0f, 0.6f)] public float MissingPlates;
        [Tooltip("A lamp on every this many pieces. 0 = no lamps.")]
        [Range(0, 20)] public int LampEvery;
        [Tooltip("A leg on every this many pieces. 0 = no legs.")]
        [Range(0, 60)] public int LegEvery;
        [Tooltip("How far the legs reach down, in metres. They should end below the city's ground or in the fog.")]
        [Range(1f, 120f)] public float LegLength;
        [Tooltip("The same seed always builds the same ring.")]
        public int Seed;

        public static RingLayoutSettings Default => new RingLayoutSettings
        {
            Segments = 240, DeckWidth = 2.2f, MissingPlates = 0.14f, LampEvery = 2, LegEvery = 15, LegLength = 40f,
            Seed = 3
        };
    }

    /// <summary>
    /// Decides where every block of the base ring goes: deck plates (some missing), two rails that hold them, lamps on
    /// the outer edge, and legs. Pure data, so the ring can be tested and baked into meshes by an editor tool.
    /// </summary>
    public static class ArenaRingLayout
    {
        private const float PlateThickness = 0.35f;
        internal const float RailWidth = 0.4f;
        private const float RailHeight = 0.75f;
        /// <summary>The rails' top is this far below the plates, so the two never flicker through each other.</summary>
        internal const float RailDrop = 0.08f;

        /// <summary>Nothing is higher than <paramref name="deckTop"/>, so the ring never reaches into the flight area.</summary>
        public static List<RingBox> Build(float radius, float deckTop, in RingLayoutSettings settings)
        {
            int segments = SegmentCount(settings);
            float step = CylinderSpace.TwoPi / segments;
            float railOffset = settings.DeckWidth * 0.5f;
            float outerEdge = railOffset + RailWidth * 0.5f;
            // The outside of a curve is longer than the middle, so pieces are sized for the outer edge: no gaps.
            float railLength = 2f * (radius + outerEdge) * Mathf.Tan(step * 0.5f);
            float plateLength = step * radius * 0.96f;
            var random = new System.Random(settings.Seed);
            var boxes = new List<RingBox>(segments * 4);

            for (int i = 0; i < segments; i++)
            {
                float angle = i * step;
                bool hasPlate = NextPlate(random, settings, out int look);

                float railHeight = deckTop - RailDrop - RailHeight * 0.5f;
                var railSize = new Vector3(railLength, RailHeight, RailWidth);
                boxes.Add(new RingBox(i, angle, railHeight, railOffset, railSize, RingSlot.Dark));
                boxes.Add(new RingBox(i, angle, railHeight, -railOffset, railSize, RingSlot.Dark));

                if (hasPlate)
                    boxes.Add(new RingBox(i, angle, deckTop - PlateThickness * 0.5f, 0f,
                        new Vector3(plateLength, PlateThickness, settings.DeckWidth), (RingSlot)look));

                if (settings.LampEvery > 0 && i % settings.LampEvery == 0)
                    boxes.Add(new RingBox(i, angle, railHeight, outerEdge + 0.03f, new Vector3(0.45f, 0.13f, 0.08f),
                        RingSlot.Lamp));

                if (settings.LegEvery > 0 && i % settings.LegEvery == settings.LegEvery / 2)
                {
                    float footTop = railHeight - RailHeight * 0.5f;
                    boxes.Add(new RingBox(i, angle, footTop - 0.55f, 0f,
                        new Vector3(3.4f, 1.1f, settings.DeckWidth + 0.4f), RingSlot.Steel));
                    boxes.Add(new RingBox(i, angle, footTop - 1.1f - settings.LegLength * 0.5f, 0f,
                        new Vector3(1.2f, settings.LegLength, 1.2f), RingSlot.Dark));
                }
            }
            return boxes;
        }

        /// <summary>Which pieces of the ring have a deck plate; the same ones <see cref="Build"/> makes.</summary>
        public static bool[] Plates(in RingLayoutSettings settings)
        {
            var random = new System.Random(settings.Seed);
            var plates = new bool[SegmentCount(settings)];
            for (int i = 0; i < plates.Length; i++) plates[i] = NextPlate(random, settings, out _);
            return plates;
        }

        private static int SegmentCount(in RingLayoutSettings settings) => Mathf.Max(3, settings.Segments);

        private static bool NextPlate(System.Random random, in RingLayoutSettings settings, out int look)
        {
            // Always draw both numbers, so changing one setting doesn't reshuffle the whole ring.
            double missing = random.NextDouble();
            look = random.Next(3);
            return missing >= settings.MissingPlates;
        }
    }
}
