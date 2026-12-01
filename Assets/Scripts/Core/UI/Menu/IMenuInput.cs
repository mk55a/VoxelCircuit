namespace CylinderShooter.Core.UI
{
    /// <summary>
    /// The four menu commands. Each returns true once per key press, so a held key does not repeat. The menu reads
    /// only this, so keyboard, gamepad or a test can drive it.
    /// </summary>
    public interface IMenuInput
    {
        bool ConsumePrevious();
        bool ConsumeNext();
        bool ConsumeConfirm();
        bool ConsumeBack();
    }
}
