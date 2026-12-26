using CylinderShooter.Core;
using NUnit.Framework;
using UnityEngine;

namespace CylinderShooter.Tests
{
    public class ShockwaveBoundsTests
    {
        private const float Radius = 60f;
        private const float Drawn = 60.6f;
        private const float Margin = 1.5f;

        /// <summary>The same sum as ShockwaveStripWS in ShockwaveCommon.hlsl, in the wave object's own space.</summary>
        private static Vector3 StripPoint(float behind, float height, int side)
        {
            float angle = behind / Radius;
            float towardsAxis = Drawn * (1f - Mathf.Cos(angle)) * side;
            return new Vector3(-Drawn * Mathf.Sin(angle), height, towardsAxis);
        }

        [Test]
        public void Box_HoldsTheWholeShapedStrip([Values(1, -1)] int side, [Values(1.2f, 4f, 13f)] float reachUp,
            [Values(5f, 27f, 80f)] float reach)
        {
            var bounds = ShockwaveBounds.Local(reach, Margin, Radius, Drawn, 13f);
            bounds.Expand(1e-3f);
            for (int i = 0; i <= 20; i++)
            {
                float behind = Mathf.Lerp(-Margin, reach, i / 20f);
                Assert.IsTrue(bounds.Contains(StripPoint(behind, reachUp + Margin, side)), $"top, {behind} m behind");
                Assert.IsTrue(bounds.Contains(StripPoint(behind, -reachUp - Margin, side)), $"bottom, {behind} m behind");
            }
        }

        [Test]
        public void Box_IsMuchBiggerThanTheFlatStrip_ButNotTheWholeCylinder()
        {
            var bounds = ShockwaveBounds.Local(27f, Margin, Radius, Drawn, 13f);
            Assert.Greater(bounds.size.x, 27f, "the flat strip is 1 m long: its box would vanish with the front");
            Assert.Less(bounds.size.x, Radius);
        }
    }
}
