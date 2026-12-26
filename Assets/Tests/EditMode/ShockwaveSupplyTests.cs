using CylinderShooter.Core;
using NUnit.Framework;

namespace CylinderShooter.Tests
{
    public sealed class ShockwaveSupplyTests
    {
        private sealed class Settings : IShockwaveSupplySettings
        {
            public int StartCount { get; set; } = 2;
            public int MaxCount { get; set; } = 3;
            public int KillsPerShockwave { get; set; } = 50;
        }

        private static void Kill(ShockwaveSupply supply, int count)
        {
            for (int i = 0; i < count; i++) supply.AddKill();
        }

        [Test]
        public void Starts_WithTheStartCount_ButNeverMoreThanTheMaximum()
        {
            Assert.AreEqual(2, new ShockwaveSupply(new Settings()).Count);
            Assert.AreEqual(3, new ShockwaveSupply(new Settings { StartCount = 9 }).Count);
        }

        [Test]
        public void FiftyKills_EarnOne_AndTellTheHudOnce()
        {
            var supply = new ShockwaveSupply(new Settings());
            int gained = 0;
            supply.Gained += () => gained++;
            Kill(supply, 49);
            Assert.AreEqual(2, supply.Count);
            Kill(supply, 1);
            Assert.AreEqual(3, supply.Count);
            Assert.AreEqual(1, gained);
        }

        [Test]
        public void WhileFull_KillsDoNotCount()
        {
            var supply = new ShockwaveSupply(new Settings { StartCount = 3 });
            Kill(supply, 200);
            Assert.AreEqual(3, supply.Count);
            supply.TryUse();
            Kill(supply, 49);
            Assert.AreEqual(2, supply.Count, "the 200 earlier kills must not refill it at once");
            Kill(supply, 1);
            Assert.AreEqual(3, supply.Count);
        }

        [Test]
        public void Empty_RefusesAndSaysSo()
        {
            var supply = new ShockwaveSupply(new Settings { StartCount = 1 });
            int used = 0, refused = 0;
            supply.Used += () => used++;
            supply.Refused += () => refused++;
            Assert.IsTrue(supply.TryUse());
            Assert.IsFalse(supply.TryUse());
            Assert.AreEqual(0, supply.Count);
            Assert.AreEqual(1, used);
            Assert.AreEqual(1, refused);
        }

        [Test]
        public void ZeroKillsPerShockwave_EarnsNone()
        {
            var supply = new ShockwaveSupply(new Settings { KillsPerShockwave = 0 });
            Kill(supply, 500);
            Assert.AreEqual(2, supply.Count);
        }
    }
}
