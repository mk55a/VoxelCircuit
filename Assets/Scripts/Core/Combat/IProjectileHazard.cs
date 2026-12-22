namespace CylinderShooter.Core
{
    /// <summary>
    /// Marks a hazard that is a shot, not an enemy: it hurts by touch like any other, but doesn't count as alive when a
    /// stage waits for the arena to be cleared.
    /// </summary>
    public interface IProjectileHazard : IContactHazard
    {
    }
}
