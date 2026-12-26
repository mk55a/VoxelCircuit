using CylinderShooter.Ship;

namespace CylinderShooter.Menu
{
    /// <summary>What a word on the dial can ask the menu to do. <see cref="DialMenu"/> implements it.</summary>
    public interface IDialNavigator
    {
        void Open(DialScreen screen);
        void Back();
        /// <summary>Flies into the tunnel and starts a scene. The words stay on the screen as the title meanwhile.</summary>
        void Launch(string sceneName);
    }

    /// <summary>What happens when Enter is pressed on a word. A new kind is a new class and nothing else changes.</summary>
    public interface IDialAction
    {
        void Run(IDialNavigator navigator);
    }

    /// <summary>A line under a word that depends on something, such as the best score. Read when the screen opens and after Enter.</summary>
    public interface IDialDetail
    {
        string Detail { get; }
    }

    /// <summary>A word that stands for a ship: the ship in the tunnel changes to it.</summary>
    public interface IShipOffer
    {
        ShipDesign Design { get; }
    }
}
