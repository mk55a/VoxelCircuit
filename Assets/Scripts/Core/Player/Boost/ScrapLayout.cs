using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>
    /// Where the few cubes sit that a boosting ship drags along: along the shock cone, from the nose back over the hull.
    /// Most of a rammed enemy flies away; one cube of each gets caught. Used for the baked mesh and for the cubes that
    /// drop when the boost ends, so they start exactly where they were seen. +x is ahead, metres from the ship's centre.
    /// </summary>
    public static class ScrapLayout
    {
        public const int CubesPerEnemy = 1;
        public const int CubeCount = 8;
        public const float CubeSize = 0.1f;
        private const float NoseTip = 1.3f;
        private const float NoseHeight = -0.1f;

        // The enemies' palette (CLAUDE.md, art direction): two parts body, one part orange, one part structure.
        private static readonly Color32[] Palette =
        {
            new Color32(0xD6, 0x24, 0x78, 255), new Color32(0xFF, 0x80, 0x28, 255),
            new Color32(0xD6, 0x24, 0x78, 255), new Color32(0x34, 0x32, 0x46, 255)
        };

        public static int CubesFor(int enemies) => Mathf.Min(CubeCount, enemies * CubesPerEnemy);

        public static Vector3 PositionOf(int cube)
        {
            int arm = cube % 2 == 0 ? 1 : -1;
            float uneven = cube * 5 % 7 / 7f;                               // so they don't sit in a neat row
            float back = 0.25f + 0.27f * (cube / 2) + 0.12f * uneven + (arm < 0 ? 0.1f : 0f);
            // The curve of the Shock Cone shader (roundness 0.15, round the nose), a little further out.
            float aside = Mathf.Sqrt(2f * 0.15f * back) + 0.1f + 0.08f * uneven;
            float depth = (cube * 7 % 5 - 2) * 0.05f;                       // a little uneven toward the camera
            return new Vector3(NoseTip - back, NoseHeight + arm * aside, depth);
        }

        // Cubes alternate between the arms, so the colour can't follow the number alone.
        public static Color32 ColorOf(int cube) => Palette[(cube + cube / 2) % Palette.Length];
    }
}
