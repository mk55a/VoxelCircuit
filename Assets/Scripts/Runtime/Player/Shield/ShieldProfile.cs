using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>Size and look of the player's shield. How long it lasts is on the power-up that gives it.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Player Shield Profile")]
    public sealed class ShieldProfile : ScriptableObject, IShieldSettings
    {
        [Tooltip("Metres from the ship's centre to the shield's edge. Enemies and shots burst on this edge. The ship is " +
                 "2.2 m long, so below 1.2 its nose sticks out.")]
        [SerializeField, Min(0.5f)] private float _radius = 1.5f;
        [Tooltip("Seconds it takes to swell to full size.")]
        [SerializeField, Min(0f)] private float _growTime = 0.25f;

        [Header("Ending")]
        [Tooltip("Seconds before the end in which it blinks, as a warning.")]
        [SerializeField, Min(0f)] private float _warnTime = 2f;
        [Tooltip("Seconds of one blink, on and off.")]
        [SerializeField, Min(0.05f)] private float _blinkPeriod = 0.3f;
        [Tooltip("Brightness in the dark half of a blink. 1 = no blinking.")]
        [SerializeField, Range(0f, 1f)] private float _blinkLow = 0.25f;
        [Tooltip("Seconds the ship still can't be hit after the shield is gone, so an enemy that is almost touching is fair.")]
        [SerializeField, Min(0f)] private float _grace = 0.25f;

        public float Radius => _radius;
        public float GrowTime => _growTime;
        public float WarnTime => _warnTime;
        public float BlinkPeriod => _blinkPeriod;
        public float BlinkLow => _blinkLow;
        public float Grace => _grace;
    }
}
