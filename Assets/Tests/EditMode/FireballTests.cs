using CylinderShooter.Core;
using NUnit.Framework;

namespace CylinderShooter.Tests
{
    public sealed class FireballTests
    {
        private sealed class Settings : IFireballSettings
        {
            public float CoolSeconds { get; set; } = 0.4f;
            public float AfterglowSeconds { get; set; } = 1.5f;
            public float RiseSpeed { get; set; } = 2f;
            public float Hollow { get; set; } = 0.8f;
        }

        private static FireballGas Burst(float seconds, float step = 0.01f)
        {
            var gas = new FireballGas(new Settings());
            gas.Ignite();
            for (float t = 0f; t < seconds - step * 0.5f; t += step) gas.Tick(step, true);
            return gas;
        }

        [Test]
        public void WhileItBuildsUp_ItStaysHotAndFull()
        {
            var gas = new FireballGas(new Settings());
            Assert.IsFalse(gas.IsVisible);
            gas.Ignite();
            gas.Tick(0.3f, false);
            Assert.IsTrue(gas.IsVisible);
            Assert.AreEqual(1f, gas.Heat);
            Assert.AreEqual(1f, gas.Amount);
            Assert.AreEqual(0f, gas.Hollow);
            Assert.AreEqual(0f, gas.Rise);
            Assert.AreEqual(0.3f, gas.Flow, 1e-5f, "but the gas already moves");
        }

        [Test]
        public void AfterTheBurst_TheFireDiesBeforeTheGlowDoes()
        {
            var gas = Burst(0.8f);
            Assert.Less(gas.Heat, 0.2f);
            Assert.Greater(gas.Amount, 0.4f);
            Assert.IsTrue(gas.IsVisible);
        }

        [Test]
        public void TheMiddleIsEmpty_WhenTheShipComesBack()
        {
            Assert.Greater(Burst(0.49f).Hollow, 0.7f);
        }

        [Test]
        public void HotGasRises_SlowlyAtFirst()
        {
            float early = Burst(0.1f).Rise, late = Burst(1.1f).Rise, later = Burst(1.2f).Rise;
            Assert.Greater(early, 0f);
            Assert.Less(early, 0.05f);
            Assert.AreEqual(0.2f, later - late, 0.03f, "close to its full 2 m/s after a second");
        }

        [Test]
        public void TheGlowEnds_AndANewDeathStartsOver()
        {
            var gas = Burst(1.6f);
            Assert.IsFalse(gas.IsVisible);
            gas.Ignite();
            Assert.IsTrue(gas.IsVisible);
            Assert.AreEqual(1f, gas.Heat);
        }

        [Test]
        public void ItLooksTheSame_AtAnyFrameRate()
        {
            var slow = Burst(0.6f, 0.05f);
            var fast = Burst(0.6f, 0.005f);
            Assert.AreEqual(slow.Heat, fast.Heat, 1e-3f);
            Assert.AreEqual(slow.Rise, fast.Rise, 1e-3f);
        }

        [Test]
        public void ThePattern_RepeatsWithoutASeam_AndUsesTheWholeRange()
        {
            float low = 1f, high = 0f;
            for (int i = 0; i < 4000; i++)
            {
                float x = i * 0.6180f % 1f, y = i * 0.7549f % 1f, z = i * 0.5698f % 1f;
                float value = BillowNoise.Sample(x, y, z);
                low = System.Math.Min(low, value);
                high = System.Math.Max(high, value);
                Assert.AreEqual(value, BillowNoise.Sample(x + 1f, y, z - 1f), 2e-3f);
            }
            Assert.GreaterOrEqual(low, 0f);
            Assert.LessOrEqual(high, 1f);
            Assert.Greater(high - low, 0.45f);
        }
    }
}
