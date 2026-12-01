namespace CylinderShooter.Menu
{
    /// <summary>What a panel can ask the menu to do. <see cref="MenuRing"/> implements it.</summary>
    public interface IMenuNavigator
    {
        void Open(MenuScreen screen);
        void Back();
    }

    /// <summary>
    /// The one thing a panel does when Enter is pressed on it. Each action is its own small component, so a new kind
    /// (settings, quit) is a new class and nothing else changes.
    /// </summary>
    public interface IMenuPanelAction
    {
        void Run(IMenuNavigator navigator);
    }
}
