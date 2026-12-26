using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>How many shockwaves the player starts with, can hold, and how they are earned.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Player/Shockwave Supply Profile")]
    public sealed class ShockwaveSupplyProfile : ScriptableObject, IShockwaveSupplySettings
    {
        [Tooltip("Shockwaves the player has when a run starts.")]
        [SerializeField, Min(0)] private int _startCount = 2;
        [Tooltip("The most the player can hold. Kills made while full don't count toward the next one.")]
        [SerializeField, Min(1)] private int _maxCount = 3;
        [Tooltip("Kills that earn one more (shots, shockwave and ramming). 0 = none are earned during the run.")]
        [SerializeField, Min(0)] private int _killsPerShockwave = 50;

        public int StartCount => _startCount;
        public int MaxCount => _maxCount;
        public int KillsPerShockwave => _killsPerShockwave;
    }
}
