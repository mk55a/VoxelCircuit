namespace CylinderShooter.Core
{
    /// <summary>
    /// A deadly upright line, such as the Lancer's beam. Separate from <see cref="IContactHazard"/> because touching it
    /// costs the player a life but does nothing to the beam. Enemies are never tested against it, so they fly through.
    /// </summary>
    public interface IBeamHazard
    {
        /// <summary>False while the beam is only a warning.</summary>
        bool IsBeamDeadly { get; }

        /// <summary>Where the beam starts (its lowest point).</summary>
        CylinderPosition BeamStart { get; }

        /// <summary>How far up it reaches right now, in metres.</summary>
        float BeamReach { get; }

        float BeamHalfWidth { get; }
    }
}
