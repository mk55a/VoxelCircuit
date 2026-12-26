using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// Which ship each player flies. The main menu registers it as a service, and it stays registered when a level is
    /// loaded. A level played on its own in the editor has none and uses the design on its Ship Look.
    /// </summary>
    public interface IShipChoice
    {
        /// <param name="player">0 = the first player.</param>
        ShipDesign DesignOf(int player);
        void Choose(int player, ShipDesign design);
    }

    public sealed class ShipChoice : IShipChoice
    {
        private readonly ShipRoster _roster;
        private readonly ShipChoiceBook _book;

        public ShipChoice(ShipRoster roster, IShipChoiceStore store)
        {
            _roster = roster;
            _book = new ShipChoiceBook(store);
        }

        public ShipDesign DesignOf(int player) => _roster.Find(_book.ShipOf(player));

        public void Choose(int player, ShipDesign design)
        {
            if (design != null) _book.Choose(player, design.name);
        }
    }

    /// <summary>Keeps the choice on the player's machine with PlayerPrefs (the registry on Windows).</summary>
    public sealed class PlayerPrefsShipChoiceStore : IShipChoiceStore
    {
        public string Load(string key) => PlayerPrefs.GetString(key, "");

        public void Save(string key, string ship)
        {
            PlayerPrefs.SetString(key, ship);
            PlayerPrefs.Save();
        }
    }
}
