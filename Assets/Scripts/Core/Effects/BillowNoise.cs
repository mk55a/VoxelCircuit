using System;

namespace CylinderShooter.Core
{
    /// <summary>
    /// A 3D pattern of round, cauliflower-like lumps with smaller lumps on them, the shape real fire and smoke billow in.
    /// Every point's value depends on how far it is from the nearest of many scattered dots. The pattern repeats seamlessly
    /// after 1 in every direction, so a small texture of it fills any size. Baked by an editor tool, not used per frame.
    /// </summary>
    public static class BillowNoise
    {
        /// <summary>0 (a crease between lumps) to 1 (the middle of a lump).</summary>
        public static float Sample(float x, float y, float z) =>
            Lumps(x, y, z, 4, 0) * 0.6f + Lumps(x, y, z, 8, 1) * 0.27f + Lumps(x, y, z, 16, 2) * 0.13f;

        private static float Lumps(float x, float y, float z, int cells, int layer)
        {
            x = (x - (float)Math.Floor(x)) * cells;
            y = (y - (float)Math.Floor(y)) * cells;
            z = (z - (float)Math.Floor(z)) * cells;
            int cx = (int)x, cy = (int)y, cz = (int)z;
            float nearest = 1f;
            for (int i = cx - 1; i <= cx + 1; i++)
            for (int j = cy - 1; j <= cy + 1; j++)
            for (int k = cz - 1; k <= cz + 1; k++)
            {
                uint random = Hash(Wrap(i, cells), Wrap(j, cells), Wrap(k, cells), layer);
                float dx = i + (random & 1023) / 1023f - x;
                float dy = j + ((random >> 10) & 1023) / 1023f - y;
                float dz = k + ((random >> 20) & 1023) / 1023f - z;
                nearest = Math.Min(nearest, dx * dx + dy * dy + dz * dz);
            }
            return 1f - (float)Math.Sqrt(nearest);
        }

        private static int Wrap(int cell, int cells) => (cell + cells) % cells;

        private static uint Hash(int x, int y, int z, int layer)
        {
            unchecked
            {
                uint h = (uint)x * 73856093u ^ (uint)y * 19349663u ^ (uint)z * 83492791u ^ (uint)(layer + 1) * 2654435761u;
                h = (h ^ (h >> 15)) * 2246822519u;
                h = (h ^ (h >> 13)) * 3266489917u;
                return h ^ (h >> 16);
            }
        }
    }
}
