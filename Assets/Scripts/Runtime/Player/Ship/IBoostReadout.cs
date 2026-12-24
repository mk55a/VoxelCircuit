namespace CylinderShooter.Ship
{
    /// <summary>What the boost's effects show.</summary>
    public interface IBoostReadout
    {
        /// <summary>0 = empty, 1 = full.</summary>
        float BoostFuel { get; }

        /// <summary>Boosting on an empty tank, paid for with the bonus.</summary>
        bool IsOnCredit { get; }

        /// <summary>How far the boost has built up, 0 to 1. Cools down after it.</summary>
        float BoostHeat { get; }
    }
}
