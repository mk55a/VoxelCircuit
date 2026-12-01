namespace CylinderShooter.Core
{
    /// <summary>Why something was destroyed. Scoring only rewards <see cref="Shot"/>.</summary>
    public enum DestructionCause
    {
        /// <summary>The player's weapons or shockwave (or a chain they started) destroyed it.</summary>
        Shot,
        /// <summary>It crashed into the player.</summary>
        Contact,
        /// <summary>It destroyed itself, e.g. a mine whose fuse ran out next to the player.</summary>
        Self,
        /// <summary>The player's death explosion cleared it: debris only, no pulse, no score.</summary>
        Blast
    }

    /// <summary>
    /// Something the player's death explosion can clear. It breaks apart quietly (debris, no pulse, no blast of its
    /// own) and does not score.
    /// </summary>
    public interface IBlastTarget
    {
        void DestroyByBlast();
    }

    /// <summary>
    /// Where something was destroyed, optionally what destroyed it (for direction-based effects), and why (for scoring).
    /// </summary>
    public readonly struct DestructionEvent
    {
        /// <summary>Destroyed with no known instigator: effects burst evenly.</summary>
        public DestructionEvent(CylinderPosition position, DestructionCause cause = DestructionCause.Shot)
            : this(position, false, 0f, cause) { }

        /// <summary>Destroyed by something at <paramref name="instigatorAngle"/>: effects are pushed away from it.</summary>
        public DestructionEvent(CylinderPosition position, float instigatorAngle, DestructionCause cause = DestructionCause.Shot)
            : this(position, true, instigatorAngle, cause) { }

        private DestructionEvent(CylinderPosition position, bool hasInstigator, float instigatorAngle, DestructionCause cause)
        {
            Position = position;
            HasInstigator = hasInstigator;
            InstigatorAngle = instigatorAngle;
            Cause = cause;
        }

        public CylinderPosition Position { get; }
        public bool HasInstigator { get; }
        public float InstigatorAngle { get; }
        public DestructionCause Cause { get; }
    }
}
