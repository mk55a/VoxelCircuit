using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>
    /// Stands on the base ring and cuts the arena with a constant beam. When the player comes near, a thin line warns
    /// where the beam will be; then it fires and stays on until the Lancer is destroyed. The player can't cross the
    /// beam (other enemies can), so the way past is to fly low and shoot the body, or to slip by before it fires.
    /// </summary>
    public sealed class Lancer : MountedEnemy, IBeamHazard, IBeamSource, IFuseSource
    {
        [SerializeField] private LancerTuning _tuning;

        private ChargedBeam _beam;

        public override bool HasValidTuning => _tuning != null && _tuning.HitRadius > 0f && _tuning.Health > 0 &&
                                               _tuning.BeamHalfWidth > 0f && _tuning.FuseDuration > 0f;
        public override float Radius => _tuning.HitRadius;
        public override float HeightAboveDeck => _tuning.HeightAboveDeck;
        protected override int StartingHealth => _tuning.Health;

        public BeamState BeamState => _beam?.State ?? BeamState.Idle;
        public bool IsBeamDeadly => IsAlive && BeamState == BeamState.Firing;
        public CylinderPosition BeamStart => ContactPosition.Moved(0f, _tuning.MuzzleHeight);
        public Vector3 BeamOrigin => BeamStart.ToWorld(Cylinder.Radius);
        public float BeamFullLength =>
            Mathf.Max(0f, Cylinder.MaxHeight + _tuning.ReachAboveLimit - BeamStart.Height);
        public float BeamReach => _beam == null ? 0f : _beam.Extension * BeamFullLength;
        public float BeamHalfWidth => _tuning.BeamHalfWidth;

        // The lamps blink with the warning and stay lit while the beam is on.
        public bool IsArmed => BeamState != BeamState.Idle;
        public float FuseProgress => _beam?.ChargeProgress ?? 0f;
        public float BlinkLevel => _beam?.BlinkLevel ?? 0f;

        protected override string Prepare()
        {
            _beam = new ChargedBeam(_tuning);
            return null;
        }

        protected override void OnPlaced()
        {
            _beam.Reset();
            Hazards.RegisterBeam(this);
        }

        protected override void Attack(float deltaTime, float alongRing, bool playerTargetable) =>
            _beam.Tick(deltaTime, alongRing, playerTargetable);

        protected override void OnRemoved()
        {
            Hazards.UnregisterBeam(this);
            _beam.Reset();
        }
    }
}
