using CylinderShooter.Combat;
using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>
    /// Stands on the base ring or hangs from a beacon, and fires a volley from its fixed barrels again and again, from the
    /// moment it spawns until it is destroyed. The slow shots are moving obstacles: they are there to limit where the
    /// player can fly. They grow at the barrels first, so the player can read the gaps before anything moves.
    /// Destroying it while it charges removes those shots; shots already flying carry on.
    /// </summary>
    public sealed class Spitter : MountedEnemy, IFuseSource
    {
        [SerializeField] private SpitterTuning _tuning;

        private readonly EnemyShot[] _charging = new EnemyShot[VolleyPattern.Barrels];
        private IEnemyShotPool _shots;
        private VolleyCycle _volley;

        public override bool HasValidTuning => _tuning != null && _tuning.HitRadius > 0f && _tuning.Health > 0 &&
                                               _tuning.FuseDuration > 0f && _tuning.Shot != null;
        public override float Radius => _tuning.HitRadius;
        public override float HeightAboveDeck => _tuning.HeightAboveDeck;
        public override bool CanHang => true;
        protected override int StartingHealth => _tuning.Health;

        public bool IsArmed => _volley != null && _volley.IsCharging;
        public float FuseProgress => _volley?.ChargeProgress ?? 0f;
        public float BlinkLevel => _volley?.BlinkLevel ?? 0f;

        protected override string Prepare()
        {
            if (!ServiceLocator.TryGet(out _shots))
                return "needs an Enemy Shot Pool in the scene (Cylinder Shooter > Enemies > Build Spitter And Add To Open Scene)";
            _volley = new VolleyCycle(_tuning);
            return null;
        }

        protected override void OnPlaced() => _volley.Reset();

        protected override void Attack(float deltaTime, float alongRing, bool playerTargetable)
        {
            var step = _volley.Tick(deltaTime, 0f, true);
            if (step == VolleyStep.ChargeStarted) StartCharging(Random.Range(_tuning.MinShots, _tuning.MaxShots + 1));
            for (int i = 0; i < _charging.Length; i++)
            {
                if (_charging[i] == null) continue;
                if (step == VolleyStep.Fired)
                {
                    _charging[i].Launch();
                    _charging[i] = null;
                }
                else _charging[i].SetCharge(_volley.ChargeProgress);
            }
        }

        protected override void OnRemoved()
        {
            _volley.Reset();
            for (int i = 0; i < _charging.Length; i++)
            {
                if (_charging[i] != null) _charging[i].Remove();
                _charging[i] = null;
            }
        }

        private void StartCharging(int shots)
        {
            float up = IsHanging ? -1f : 1f;
            for (int i = 0; i < _charging.Length; i++)
            {
                if (!VolleyPattern.Fires(i, shots)) continue;
                float angle = (i - 1) * _tuning.SpreadAngle * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle) * up);
                var muzzle = AimMath.Ahead(ContactPosition.Moved(0f, -_tuning.PivotBelowCentre * up), direction,
                    _tuning.BarrelLength, Cylinder.Radius);
                _charging[i] = _shots.Get();
                _charging[i].Hold(_tuning.Shot, muzzle, direction);
            }
        }
    }
}
