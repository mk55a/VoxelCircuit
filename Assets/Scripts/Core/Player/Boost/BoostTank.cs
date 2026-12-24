using System;
using CylinderShooter.Core.Scoring;

namespace CylinderShooter.Core
{
    /// <summary>The numbers of the boost tank. Amounts are shares of a full tank (1 = full).</summary>
    public interface IBoostSettings
    {
        /// <summary>Seconds of boost in a full tank.</summary>
        float BoostFullSeconds { get; }

        /// <summary>A boost lasts at least this long, so a tap is a real little hop. Less than this left = empty.</summary>
        float BoostSmallestSeconds { get; }

        /// <summary>Seconds to refill an empty tank at a bonus of 1.00x.</summary>
        float BoostRefillSeconds { get; }

        /// <summary>A higher bonus than this doesn't refill any faster.</summary>
        float BoostRefillBonusCap { get; }

        /// <summary>Given back per rammed enemy.</summary>
        float BoostRamRefund { get; }

        /// <summary>Most that ramming can give back in one boost, so a boost can't feed itself.</summary>
        float BoostRamRefundLimit { get; }

        /// <summary>Bonus spent per second while boosting on credit.</summary>
        float BoostCreditCost { get; }
    }

    /// <summary>
    /// The ship's boost as an amount that drains while it is held and refills slowly, faster with a higher score bonus.
    /// When it runs dry the boost stops; a new press then boosts on credit, which spends the bonus itself. It takes a new
    /// press so that nobody burns the bonus by accident.
    /// </summary>
    public sealed class BoostTank
    {
        private readonly IBoostSettings _settings;
        private readonly IBonusAccount _bonus;
        private float _elapsed;
        private float _refunded;

        /// <param name="bonus">Null in scenes without a score: it refills as at 1.00x and there is no credit.</param>
        public BoostTank(IBoostSettings settings, IBonusAccount bonus = null)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _bonus = bonus;
        }

        public event Action<bool> OnActiveChanged;

        /// <summary>0 = empty, 1 = full.</summary>
        public float Fuel { get; private set; } = 1f;
        public bool IsActive { get; private set; }

        /// <summary>This boost is being paid for with the bonus.</summary>
        public bool OnCredit { get; private set; }

        private bool HasBonus => _bonus != null && _bonus.Bonus > 1.0;
        private float SmallestShare => _settings.BoostSmallestSeconds / _settings.BoostFullSeconds;

        /// <summary>A new press. False when the tank is empty and there is no bonus to spend either.</summary>
        public bool TryActivate()
        {
            if (IsActive) return false;
            bool hasFuel = Fuel > 0f && Fuel >= SmallestShare;
            if (!hasFuel && !HasBonus) return false;
            OnCredit = !hasFuel;
            _elapsed = 0f;
            _refunded = 0f;
            IsActive = true;
            OnActiveChanged?.Invoke(true);
            return true;
        }

        /// <summary>Stops now, whatever is held (the ship was destroyed).</summary>
        public void Interrupt() => Stop();

        /// <param name="held">The boost button is still down.</param>
        public void Tick(float dt, bool held)
        {
            if (!IsActive)
            {
                Fuel = Math.Min(1f, Fuel + RefillPerSecond(_bonus?.Bonus ?? 1.0) * dt);
                return;
            }

            _elapsed += dt;
            bool canGoOn;
            if (OnCredit)
            {
                canGoOn = _bonus.Spend(_settings.BoostCreditCost * dt);
            }
            else
            {
                Fuel = Math.Max(0f, Fuel - dt / _settings.BoostFullSeconds);
                canGoOn = Fuel > 0f;
            }
            if (!canGoOn || (!held && _elapsed >= _settings.BoostSmallestSeconds)) Stop();
        }

        /// <summary>An enemy was rammed. On credit there is nothing to refill: the tank stays empty until you let go.</summary>
        public void RefundRam()
        {
            if (!IsActive || OnCredit) return;
            float refund = Math.Min(_settings.BoostRamRefund, _settings.BoostRamRefundLimit - _refunded);
            if (refund <= 0f) return;
            _refunded += refund;
            Fuel = Math.Min(1f, Fuel + refund);
        }

        /// <summary>Share of a full tank that comes back per second at this bonus (1.0 = no bonus).</summary>
        public float RefillPerSecond(double bonus)
        {
            // TODO(human): decide how much a higher bonus is worth. Now: twice the bonus = twice as fast, up to the cap.
            float speedUp = (float)Math.Min(bonus, _settings.BoostRefillBonusCap);
            return speedUp / _settings.BoostRefillSeconds;
        }

        private void Stop()
        {
            if (!IsActive) return;
            IsActive = false;
            OnCredit = false;
            OnActiveChanged?.Invoke(false);
        }
    }
}
