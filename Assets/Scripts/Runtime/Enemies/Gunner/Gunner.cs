using CylinderShooter.Combat;
using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>
    /// Drifts slowly with its formation, turns to face the player and fires bursts at it. The shots are slow, so they
    /// rarely hit a moving ship; what they do is fill the space round the player and take ways out away.
    /// </summary>
    public sealed class Gunner : PooledEnemy, IFuseSource
    {
        [SerializeField] private GunnerTuning _tuning;

        private IEnemyShotPool _shots;
        private VolleyCycle _burst;
        private EnemyShot _charging;
        private float _aimDegrees;

        public override bool HasValidTuning => _tuning != null && _tuning.HitRadius > 0f && _tuning.Health > 0 &&
                                               _tuning.FuseDuration > 0f && _tuning.Shot != null;
        public override float Radius => _tuning.HitRadius;
        protected override int StartingHealth => _tuning.Health;

        /// <summary>Where the barrel points: 0 = screen-right, 90 = up.</summary>
        public float AimDegrees => _aimDegrees;

        public bool IsArmed => _burst != null && _burst.IsCharging;
        public float FuseProgress => _burst?.ChargeProgress ?? 0f;
        public float BlinkLevel => _burst?.BlinkLevel ?? 0f;

        /// <summary>The model is the same upside down, so it never has to flip when it aims past vertical.</summary>
        protected override Quaternion Facing
        {
            get
            {
                Vector2 aim = AimMath.Direction(_aimDegrees);
                float angle = ContactPosition.Angle;
                Vector3 forward = -CylinderSpace.Tangent(angle) * aim.x + Vector3.up * aim.y;
                return Quaternion.LookRotation(forward, Vector3.Cross(forward, CylinderSpace.Outward(angle)));
            }
        }

        protected override string Prepare()
        {
            if (!ServiceLocator.TryGet(out _shots))
                return "needs an Enemy Shot Pool in the scene (Cylinder Shooter > Enemies > Build Gunner And Add To Open Scene)";
            _burst = new VolleyCycle(_tuning);
            return null;
        }

        protected override void OnPlaced()
        {
            _burst.Reset();
            _aimDegrees = AimMath.DegreesTowards(ContactPosition, PlayerPosition, Cylinder.Radius);
        }

        protected override void Attack(float deltaTime, float alongRing, bool playerTargetable)
        {
            float wanted = AimMath.DegreesTowards(ContactPosition, PlayerPosition, Cylinder.Radius);
            _aimDegrees = Mathf.MoveTowardsAngle(_aimDegrees, wanted, _tuning.TurnSpeed * deltaTime);
            Vector2 aim = AimMath.Direction(_aimDegrees);
            var muzzle = AimMath.Ahead(ContactPosition, aim, _tuning.BarrelLength, Cylinder.Radius);

            var step = _burst.Tick(deltaTime, alongRing, playerTargetable);
            // The first shot of a burst grew at the barrel; the others leave at once.
            if (step != VolleyStep.None && _charging == null)
            {
                _charging = _shots.Get();
                _charging.Hold(_tuning.Shot, muzzle, aim);
            }
            if (_charging == null) return;
            _charging.MoveHeld(muzzle, aim);
            if (step == VolleyStep.Fired)
            {
                _charging.Launch();
                _charging = null;
            }
            else _charging.SetCharge(_burst.ChargeProgress);
        }

        protected override void OnRemoved()
        {
            _burst.Reset();
            if (_charging != null) _charging.Remove();
            _charging = null;
        }
    }
}
