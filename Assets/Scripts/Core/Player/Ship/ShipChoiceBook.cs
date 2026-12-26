using System;

namespace CylinderShooter.Core
{
    /// <summary>Where the players' ship choices are kept between plays (PlayerPrefs in the game, memory in tests).</summary>
    public interface IShipChoiceStore
    {
        /// <summary>The saved text, or an empty one.</summary>
        string Load(string key);
        void Save(string key, string ship);
    }

    /// <summary>
    /// Which ship each player chose last. Kept per player from the start, so that a second player only needs a second
    /// number and not another way of saving.
    /// </summary>
    public sealed class ShipChoiceBook
    {
        public const int FirstPlayer = 0;

        private readonly IShipChoiceStore _store;

        public ShipChoiceBook(IShipChoiceStore store) => _store = store ?? throw new ArgumentNullException(nameof(store));

        /// <param name="player">0 = the first player.</param>
        public string ShipOf(int player) => _store.Load(Key(player)) ?? "";

        public void Choose(int player, string ship) => _store.Save(Key(player), ship ?? "");

        public static string Key(int player) => "ShipChoice." + player;
    }
}
