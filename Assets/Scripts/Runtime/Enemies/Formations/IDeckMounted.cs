namespace CylinderShooter.Formations
{
    /// <summary>
    /// An enemy that stands on the arena's base ring instead of flying. The spawner puts it on the deck and ignores the
    /// height the director asked for, except that one that can hang goes to a beacon when the upper lane was asked for.
    /// </summary>
    public interface IDeckMounted
    {
        /// <summary>From its feet to its centre, in metres.</summary>
        float HeightAboveDeck { get; }

        /// <summary>Can it also hang upside down from a beacon at the top of the arena?</summary>
        bool CanHang { get; }
    }
}
