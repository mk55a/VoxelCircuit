using UnityEngine;

namespace CylinderShooter.Core
{
    public enum PilotPhase { Hunting, Warning, Lunging, Recovering }

    /// <summary>What makes one pilot different from the next. All 0 to 1: where it is in the ranges of the settings.</summary>
    public readonly struct PilotTraits
    {
        public readonly float Pace, Reaction, Grip, Side, Patience;

        public PilotTraits(float pace, float reaction, float grip, float side, float patience)
        {
            Pace = pace;
            Reaction = reaction;
            Grip = grip;
            Side = side;
            Patience = patience;
        }
    }

    /// <summary>
    /// Flies a drone the way a person at the controls would, instead of by a formula: sees the target late, aims ahead of it,
    /// brakes for turns, drifts past, speeds up on a clear run, and now and then pulls back and lunges. The mistakes are the
    /// point: they make it look alive, and they can be baited.
    /// Directions here are as on the screen: x = right, y = up.
    /// </summary>
    public sealed class DronePilot
    {
        /// <summary>Metres away at which it aims the full look-ahead: the target is this many metres per second closer.</summary>
        private const float ClosingSpeed = 25f;
        /// <summary>From here on (metres) it comes straight in; the full side step is this much further out.</summary>
        private const float StraightInFrom = 2.5f, SideStepOver = 7f;
        /// <summary>Slowing down this hard (m/s per second) counts as full braking.</summary>
        private const float FullBrake = 14f;
        /// <summary>Speed allowed towards the top or bottom edge, per metre that is left.</summary>
        private const float EdgeSlowdown = 4f;
        private const float PullBackSpeed = 2.2f, PullBackGrip = 7f, LungeGrip = 12f, LungeStiffness = 26f;
        private const float RecoverySpeed = 1.5f;

        private PilotTraits _traits;
        private CylinderPosition _seen;
        private bool _hasSeen;
        private DampedSpring _nose;
        private Vector2 _dash;
        private float _time;
        private float _phaseTime;
        private float _rest;

        public Vector2 Velocity { get; private set; }
        /// <summary>Where the nose points, in degrees: 0 = right, 90 = up.</summary>
        public float NoseDegrees => _nose.Value;
        public PilotPhase Phase { get; private set; }
        /// <summary>Has rested enough and only needs the target in reach and its turn.</summary>
        public bool IsReadyToLunge => Phase == PilotPhase.Hunting && _rest <= 0f;
        /// <summary>Pulling back or darting: it takes one of the turns.</summary>
        public bool IsAttacking => Phase == PilotPhase.Warning || Phase == PilotPhase.Lunging;
        /// <summary>0 = not braking, 1 = as hard as it can.</summary>
        public float Brake { get; private set; }
        /// <summary>0 = no lunge coming, 1 = now.</summary>
        public float Warning { get; private set; }

        /// <summary>Takes over a drone that is already flying.</summary>
        public void TakeOver(PilotTraits traits, float headingDegrees, IPilotSettings settings)
        {
            _traits = traits;
            Velocity = Direction(headingDegrees) * settings.Speed;
            _nose = new DampedSpring(headingDegrees);
            _hasSeen = false;
            _time = traits.Patience * 100f;                 // their hands shake at different moments
            _rest = RestSeconds(settings);
            Phase = PilotPhase.Hunting;
            Brake = Warning = 0f;
        }

        /// <param name="hasTarget">False while the player is waiting for the next ship: it flies on and forgets the lunge.</param>
        /// <param name="mayLunge">False while enough others are attacking.</param>
        public CylinderPosition Fly(CylinderPosition position, CylinderPosition target, bool hasTarget, bool mayLunge,
            IPilotSettings settings, float radius, float minHeight, float maxHeight, float deltaTime)
        {
            if (deltaTime <= 0f) return position;
            _time += deltaTime;
            float grip = Mathf.Lerp(settings.Grip.x, settings.Grip.y, _traits.Grip);
            float acceleration = settings.Acceleration;
            Vector2 want, face;
            if (hasTarget)
            {
                want = Hunt(position, target, mayLunge, settings, radius, deltaTime, ref grip, ref acceleration);
                Vector2 look = Offset(position, target, radius);      // the eyes are quicker than the hands
                face = Phase == PilotPhase.Lunging ? _dash : look.normalized * 0.65f + Velocity / 14f;
            }
            else
            {
                Enter(PilotPhase.Hunting);
                Warning = 0f;
                _hasSeen = false;
                want = face = KeepGoing() * Pace(settings);
            }

            Steer(want + Hands() * settings.Unsteadiness, grip, acceleration, deltaTime);
            float up = Mathf.Max(0f, (maxHeight - position.Height) * EdgeSlowdown);
            float down = Mathf.Max(0f, (position.Height - minHeight) * EdgeSlowdown);
            Velocity = new Vector2(Velocity.x, Mathf.Clamp(Velocity.y, -down, up));

            if (face.sqrMagnitude > 0.0001f)
                _nose.StepAngle(Mathf.Atan2(face.y, face.x) * Mathf.Rad2Deg,
                    Phase == PilotPhase.Lunging ? LungeStiffness : settings.NoseStiffness, settings.NoseDamping, deltaTime);
            var next = position.Moved(-Velocity.x * deltaTime / radius, Velocity.y * deltaTime);
            return next.WithHeight(Mathf.Clamp(next.Height, minHeight, maxHeight));
        }

        private Vector2 Hunt(CylinderPosition position, CylinderPosition target, bool mayLunge, IPilotSettings settings,
            float radius, float deltaTime, ref float grip, ref float acceleration)
        {
            float reaction = Mathf.Max(0.01f, Mathf.Lerp(settings.Reaction.x, settings.Reaction.y, _traits.Reaction));
            _seen = _hasSeen ? CylinderPosition.Lerp(_seen, target, 1f - Mathf.Exp(-deltaTime / reaction)) : target;
            _hasSeen = true;
            // What it sees trails the target by "reaction" seconds, so the gap between them also tells the target's speed.
            Vector2 targetVelocity = Offset(_seen, target, radius) / reaction;
            Vector2 toSeen = Offset(position, _seen, radius);
            float distance = toSeen.magnitude;
            Vector2 straight = distance > 0.001f ? toSeen / distance : Direction(NoseDegrees);

            Vector2 aim = toSeen + targetVelocity * Mathf.Min(settings.LookAhead, distance / ClosingSpeed);
            Vector2 across = new Vector2(-straight.y, straight.x) * SideStep(settings);
            aim += across * Mathf.Clamp01((distance - StraightInFrom) / SideStepOver);
            Vector2 way = aim.sqrMagnitude > 0.0001f ? aim.normalized : straight;

            _phaseTime += deltaTime;
            switch (Phase)
            {
                case PilotPhase.Hunting:
                    _rest -= deltaTime;
                    if (mayLunge && _rest <= 0f && distance < settings.LungeRange && distance > settings.LungeNearest)
                        Enter(PilotPhase.Warning);
                    break;
                case PilotPhase.Warning:
                    grip = PullBackGrip;
                    acceleration *= 1.5f;
                    Warning = settings.LungeWarning > 0f ? Mathf.Clamp01(_phaseTime / settings.LungeWarning) : 1f;
                    if (_phaseTime < settings.LungeWarning) return -straight * PullBackSpeed;
                    _dash = straight;                       // from here on it can't correct any more: that is how to dodge it
                    Enter(PilotPhase.Lunging);
                    Warning = 0f;
                    break;
                case PilotPhase.Lunging when _phaseTime >= settings.LungeSeconds:
                    Enter(PilotPhase.Recovering);
                    break;
                case PilotPhase.Recovering when _phaseTime >= settings.LungeRecovery:
                    Enter(PilotPhase.Hunting);
                    _rest = RestSeconds(settings);
                    break;
            }
            if (Phase == PilotPhase.Lunging)
            {
                grip = LungeGrip;
                acceleration *= 3.6f;
                return _dash * settings.LungeSpeed;
            }
            if (Phase == PilotPhase.Recovering) return way * RecoverySpeed;

            float aligned = Velocity.sqrMagnitude > 0.1f ? Vector2.Dot(Velocity.normalized, way) : 1f;
            float speed = Pace(settings) * Mathf.Lerp(settings.TurningSpeed, 1f, aligned * 0.5f + 0.5f);
            bool clearRun = aligned > 0.8f && Mathf.PerlinNoise(_traits.Side * 50f, _time * 0.55f) > 0.5f;
            return way * (clearRun ? speed * settings.Sprint : speed);
        }

        private void Steer(Vector2 want, float grip, float acceleration, float deltaTime)
        {
            Vector2 change = Vector2.ClampMagnitude((want - Velocity) * (1f - Mathf.Exp(-grip * deltaTime)),
                acceleration * deltaTime);
            float speed = Velocity.magnitude;
            Brake = speed > 0.1f ? Mathf.Clamp01(-Vector2.Dot(change, Velocity) / (speed * deltaTime * FullBrake)) : 0f;
            Velocity += change;
        }

        private Vector2 KeepGoing()
        {
            Vector2 course = Velocity.sqrMagnitude > 0.01f ? Velocity.normalized : Direction(NoseDegrees);
            if (Mathf.Abs(course.x) < 0.1f) course.x = _traits.Side < 0.5f ? -0.1f : 0.1f;      // not into the ceiling for ever
            return course.normalized;
        }

        private void Enter(PilotPhase phase)
        {
            if (Phase == phase) return;
            Phase = phase;
            _phaseTime = 0f;
        }

        private float Pace(IPilotSettings settings) =>
            settings.Speed * (1f + settings.SpeedVariation * (_traits.Pace * 2f - 1f));

        /// <summary>Half of them come in from one side, half from the other.</summary>
        private float SideStep(IPilotSettings settings)
        {
            float side = _traits.Side * 2f - 1f;
            return (side < 0f ? -1f : 1f) * Mathf.Lerp(settings.SideStep.x, settings.SideStep.y, Mathf.Abs(side));
        }

        private float RestSeconds(IPilotSettings settings) => Mathf.Lerp(settings.LungeRest.x, settings.LungeRest.y,
            Mathf.PerlinNoise(_traits.Patience * 40f, _time) * 0.5f + _traits.Patience * 0.5f);

        private Vector2 Hands() => new Vector2(Mathf.PerlinNoise(_traits.Grip * 70f, _time * 2.1f) - 0.5f,
            Mathf.PerlinNoise(_traits.Pace * 70f + 31f, _time * 2.6f) - 0.5f) * 2f;

        private static Vector2 Offset(CylinderPosition from, CylinderPosition to, float radius) =>
            new(-CylinderSpace.ShortestDelta(from.Angle, to.Angle) * radius, to.Height - from.Height);

        private static Vector2 Direction(float degrees) =>
            new(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
    }
}
