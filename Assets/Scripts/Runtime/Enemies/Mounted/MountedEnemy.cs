using CylinderShooter.Core;
using CylinderShooter.Formations;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>An enemy fixed to the arena's border: it stands on the base ring, or hangs from a beacon if it can.</summary>
    public abstract class MountedEnemy : PooledEnemy, IDeckMounted
    {
        public abstract float HeightAboveDeck { get; }
        public virtual bool CanHang => false;

        /// <summary>True while it hangs upside down from a beacon.</summary>
        public bool IsHanging => HangsAt(ContactPosition);

        /// <summary>Side-on to the camera, feet on whatever it is fixed to.</summary>
        protected override Quaternion FacingAt(CylinderPosition position) => Quaternion.LookRotation(
            -CylinderSpace.Tangent(position.Angle), HangsAt(position) ? Vector3.down : Vector3.up);

        private bool HangsAt(CylinderPosition position) => CanHang && position.Height > 0f;
    }
}
