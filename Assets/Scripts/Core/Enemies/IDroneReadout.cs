namespace CylinderShooter.Core
{
    /// <summary>What a drone's pilot is doing right now, for the parts that show it (fins, lights, sound).</summary>
    public interface IDroneReadout
    {
        /// <summary>0 = not braking, 1 = as hard as it can.</summary>
        float Brake { get; }
        /// <summary>0 = no lunge coming, 1 = now.</summary>
        float Warning { get; }
    }
}
