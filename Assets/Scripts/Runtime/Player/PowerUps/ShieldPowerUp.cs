using CylinderShooter.Core;
using CylinderShooter.Ship;
using UnityEngine;

namespace CylinderShooter.PowerUps
{
    /// <summary>Puts the scene's shield round the ship for a while.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Power-Ups/Shield")]
    public sealed class ShieldPowerUp : PowerUpEffect
    {
        [Tooltip("Seconds the shield lasts, blinking at the end included. How it looks: Tuning/Player/Player_Shield.")]
        [SerializeField, Min(0.5f)] private float _duration = 8f;

        public override string Needs => "a working 'Shield' on GameInstaller";

        public override bool Apply(ShipController ship) =>
            ServiceLocator.TryGet<IPlayerShield>(out var shield) && shield.Raise(_duration);

        public override void Remove(ShipController ship)
        {
            if (ServiceLocator.TryGet<IPlayerShield>(out var shield)) shield.Lower();
        }
    }
}
