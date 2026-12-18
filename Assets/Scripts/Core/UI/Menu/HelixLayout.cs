using System;
using System.Collections.Generic;

namespace CylinderShooter.Core.UI
{
    /// <summary>The three kinds of cube in the menu's voxel helix.</summary>
    public enum HelixCubeKind
    {
        /// <summary>Rides one of the two twisted strands.</summary>
        Strand = 0,
        /// <summary>Part of a rung joining the two strands (like DNA's base pairs).</summary>
        Rung = 1,
        /// <summary>A loose cube drifting round the helix, breaking off and rejoining.</summary>
        Stray = 2
    }

    /// <summary>
    /// One cube of the helix, as the shader needs it: which kind, which strand, where along the climb it starts
    /// (0..1, the shader adds time and wraps it, so the stream rises forever), and one extra value (for a rung: how far
    /// across from strand 0 to strand 1; for a stray: a random seed for its wobble).
    /// </summary>
    public readonly struct HelixCube
    {
        public HelixCube(HelixCubeKind kind, int strand, float phase, float extra)
        {
            Kind = kind;
            Strand = strand;
            Phase = phase;
            Extra = extra;
        }

        public HelixCubeKind Kind { get; }
        public int Strand { get; }
        public float Phase { get; }
        public float Extra { get; }
    }

    /// <summary>
    /// Lays out the cubes of the main menu's voxel double helix. Only the starting data: all motion (rising, twisting,
    /// fading at the ends) happens in the shader from time, so a still menu needs no script at all.
    /// </summary>
    public static class HelixLayout
    {
        /// <param name="cubesPerStrand">Cubes evenly spaced along each of the two strands.</param>
        /// <param name="rungEvery">A rung after every this many strand cubes (0 = no rungs).</param>
        /// <param name="cubesPerRung">Cubes across each rung, not counting the strand cubes at its ends.</param>
        /// <param name="strays">Loose cubes drifting round the helix.</param>
        /// <param name="seed">Seed for the strays' random values, so a rebuild gives the same helix.</param>
        public static List<HelixCube> Build(int cubesPerStrand, int rungEvery, int cubesPerRung, int strays, int seed)
        {
            cubesPerStrand = Math.Max(1, cubesPerStrand);
            var cubes = new List<HelixCube>();
            for (int i = 0; i < cubesPerStrand; i++)
            {
                float phase = i / (float)cubesPerStrand;
                cubes.Add(new HelixCube(HelixCubeKind.Strand, 0, phase, 0f));
                cubes.Add(new HelixCube(HelixCubeKind.Strand, 1, phase, 0f));
                if (rungEvery <= 0 || i % rungEvery != 0) continue;
                for (int r = 1; r <= cubesPerRung; r++)
                    cubes.Add(new HelixCube(HelixCubeKind.Rung, 0, phase, r / (float)(cubesPerRung + 1)));
            }

            var random = new Random(seed);
            for (int i = 0; i < Math.Max(0, strays); i++)
                cubes.Add(new HelixCube(HelixCubeKind.Stray, i % 2, (float)random.NextDouble(), (float)random.NextDouble()));
            return cubes;
        }
    }
}
