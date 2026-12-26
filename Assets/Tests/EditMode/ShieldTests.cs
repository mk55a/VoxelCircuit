using CylinderShooter.Core;
using NUnit.Framework;

namespace CylinderShooter.Tests
{
    /// <summary>How long the player's shield lasts and how it shows that it is about to end.</summary>
    public sealed class ShieldTests
    {
        private sealed class Settings : IShieldSettings
        {
            public float GrowTime => 0.5f;
            public float WarnTime => 2f;
            public float BlinkPeriod => 0.4f;
            public float BlinkLow => 0.25f;
        }

        [Test]
        public void SwellsUp_Lasts_AndEndsOnce()
        {
            var state = new ShieldState(new Settings());
            Assert.IsFalse(state.IsUp);
            Assert.IsFalse(state.Tick(1f));
            state.Raise(8f);
            Assert.AreEqual(0f, state.Size, 1e-4f);
            state.Tick(0.25f);
            Assert.That(state.Size, Is.InRange(0.5f, 0.99f));
            state.Tick(0.3f);
            Assert.AreEqual(1f, state.Size, 1e-4f);
            Assert.IsFalse(state.Tick(7.4f));
            Assert.IsTrue(state.Tick(0.1f), "the tick in which it ends");
            Assert.IsFalse(state.Tick(0.1f));
            Assert.AreEqual(0f, state.Size);
        }

        [Test]
        public void BlinksOnlyBeforeTheEnd()
        {
            var state = new ShieldState(new Settings());
            state.Raise(8f);
            for (int i = 0; i < 59; i++)
            {
                state.Tick(0.1f);
                Assert.AreEqual(1f, state.Brightness, "steady while there is time left");
            }
            bool dark = false, bright = false;
            for (int i = 0; i < 18; i++)
            {
                state.Tick(0.1f);
                if (state.Brightness < 0.5f) dark = true; else bright = true;
            }
            Assert.IsTrue(state.IsEnding && dark && bright);
        }

        [Test]
        public void TakenAgainWhileUp_LastsLonger_WithoutSwellingAgain()
        {
            var state = new ShieldState(new Settings());
            state.Raise(8f);
            state.Tick(6f);
            state.Raise(8f);
            Assert.AreEqual(8f, state.Remaining, 1e-4f);
            Assert.AreEqual(1f, state.Size, 1e-4f);
            state.Raise(1f);
            Assert.AreEqual(8f, state.Remaining, 1e-4f, "never shorter");
            state.Lower();
            Assert.IsFalse(state.IsUp);
        }
    }
}
