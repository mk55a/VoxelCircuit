using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>
    /// One shockwave as pure state. It is an expanding ring centred on where it was triggered, measured on the
    /// unrolled cylinder surface (x = distance along the surface, y = height):
    ///   o  - a small ring around the player (build-up; it already destroys what it touches). The player is always its
    ///        centre; a border the ring touches stops that side,
    ///   O  - the ring is thrown outward and grows,
    ///  ( ) - on the way each half opens into a flatter bend from border to border. That shape is the same wherever the wave
    ///        was triggered: the height at which it is furthest out moves from the player to the middle of the wall.
    /// Each half is half of an ellipse: front(y) = D - c + c * sqrt(1 - (y / H)^2), where D is the distance of the
    /// middle of the front, H the half height and c the bend depth (c = D = H gives a circle). H can differ above and
    /// below that middle, while a border is in the way.
    /// Only the band just behind the front hits (swept between steps), so anything that appears where the wave has
    /// already passed is safe. The two halves meet on the far side of the cylinder.
    /// </summary>
    public sealed class ShockwaveFront
    {
        public const int Right = 1;
        public const int Left = -1;

        private IShockwaveSettings _settings;
        private float _radius;
        private float _previousCenterHeight;
        private float _previousReachUp;
        private float _previousReachDown;
        private float _previousCurveDepth;

        public bool IsActive { get; private set; }
        public float OriginAngle { get; private set; }

        /// <summary>Where the player was when it was triggered.</summary>
        public float OriginHeight { get; private set; }

        /// <summary>
        /// Height at which the front is furthest out right now: the player's, until the wave is thrown, then on its way to
        /// the middle of the wall.
        /// </summary>
        public float CenterHeight => Mathf.Lerp(OriginHeight, (Top + Bottom) * 0.5f, Opening);

        /// <summary>0 while the ring is round the player, 1 once both halves have opened into the "( )" from border to border.</summary>
        public float Opening
        {
            get
            {
                float travelled = Distance - _settings.FormDistance;
                if (!IsReleased || travelled <= 0f) return 0f;
                float needed = _settings.FlattenDistance - _settings.FormDistance;
                if (needed <= 0f) return 1f;
                float t = Mathf.Clamp01(travelled / needed);
                return t * t * (3f - 2f * t);
            }
        }

        /// <summary>The borders: lowest and highest point the wave can reach.</summary>
        public float Bottom { get; private set; }
        public float Top { get; private set; }

        /// <summary>Seconds since the wave was triggered.</summary>
        public float Elapsed { get; private set; }

        /// <summary>Distance the middle of the front has travelled from the origin along the surface, in metres.</summary>
        public float Distance { get; private set; }

        /// <summary>Distance at the previous step: the band between the two is swept this step.</summary>
        public float PreviousDistance { get; private set; }

        /// <summary>0 when triggered, 1 at the end of the build-up (eased).</summary>
        public float Formation { get; private set; }

        /// <summary>0 at release, 1 when the halves meet on the far side.</summary>
        public float ReleaseProgress { get; private set; }

        public bool IsReleased => Elapsed >= _settings.FormDuration;

        /// <summary>Half the space between the borders: the distance at which the ring fills it.</summary>
        public float FullHalfHeight => (Top - Bottom) * 0.5f;

        /// <summary>How far the ring reaches above CenterHeight right now, in metres.</summary>
        public float ReachUp => Reach(Top - OriginHeight);

        /// <summary>How far the ring reaches below CenterHeight right now, in metres.</summary>
        public float ReachDown => Reach(OriginHeight - Bottom);

        /// <summary>The ring's radius, until it fills the space between the borders.</summary>
        public float HalfHeight => Mathf.Max(0.01f, Mathf.Min(Distance, FullHalfHeight));

        /// <summary>Bend depth right now: a circle (equal to the radius) while growing, relaxing to the profile's depth.</summary>
        public float CurveDepth
        {
            get
            {
                float round = Mathf.Min(Distance, FullHalfHeight);
                if (Distance <= FullHalfHeight) return round;
                float relaxed = Mathf.Min(_settings.CurveDepth, round);
                if (_settings.FlattenDistance <= 0f) return relaxed;
                float t = Mathf.Clamp01((Distance - FullHalfHeight) / _settings.FlattenDistance);
                return Mathf.Lerp(round, relaxed, t * t * (3f - 2f * t));
            }
        }

        /// <summary>Half the circumference plus the bend, so the lagging ends also reach the far side.</summary>
        public float TravelDistance => Mathf.PI * _radius + _settings.CurveDepth;

        public void Start(IShockwaveSettings settings, float originAngle, float originHeight,
            float radius, float bottom, float top)
        {
            _settings = settings;
            _radius = radius;
            Bottom = bottom;
            Top = top;
            OriginHeight = Mathf.Clamp(originHeight, bottom, top);
            OriginAngle = CylinderSpace.WrapAngle(originAngle);
            Elapsed = 0f;
            IsActive = true;
            // The ring exists from the first frame, so whatever touches the player right now is already inside it.
            PreviousDistance = 0f;
            UpdateDistance();
            RememberShape();
        }

        /// <summary>Moves the front. The step that reaches the far side still counts; the one after ends the wave.</summary>
        public void Advance(float deltaTime)
        {
            if (!IsActive) return;
            if (Elapsed >= _settings.FormDuration + _settings.Duration)
            {
                IsActive = false;
                return;
            }

            Elapsed += Mathf.Max(0f, deltaTime);
            PreviousDistance = Distance;
            RememberShape();
            UpdateDistance();
        }

        /// <summary>
        /// How far the front lags behind its middle at this height (0 in the middle). Infinity above or below the ring.
        /// </summary>
        public float LagAt(float height) => Lag(height, CenterHeight, ReachUp, ReachDown, CurveDepth);

        /// <summary>A round ring reaches as far as its radius, until a border stops it. The open "( )" has no border in its way.</summary>
        private float Reach(float room) => Mathf.Max(0.01f, Mathf.Lerp(Mathf.Min(HalfHeight, room), HalfHeight, Opening));

        private static float Lag(float height, float center, float reachUp, float reachDown, float curveDepth)
        {
            float offset = height - center;
            float normalized = offset / (offset > 0f ? reachUp : reachDown);
            if (normalized * normalized > 1f) return float.PositiveInfinity;
            return curveDepth * (1f - Mathf.Sqrt(1f - normalized * normalized));
        }

        private void RememberShape()
        {
            _previousCenterHeight = CenterHeight;
            _previousReachUp = ReachUp;
            _previousReachDown = ReachDown;
            _previousCurveDepth = CurveDepth;
        }

        /// <summary>True if a target of this size touches the band the front swept during the last step.</summary>
        public bool Hits(float targetAngle, float targetHeight, float targetRadius)
        {
            if (!IsActive) return false;

            // Test the target's nearest point to the ring's centre line, so a big target at the ring's tip still counts.
            float nearestHeight = Mathf.MoveTowards(targetHeight, CenterHeight, targetRadius);
            float lag = LagAt(nearestHeight);
            if (float.IsPositiveInfinity(lag)) return false;

            float distance = Mathf.Abs(CylinderSpace.ShortestDelta(OriginAngle, targetAngle)) * _radius;
            float leadingEdge = Distance - lag;
            // Where the front was at this height one step ago. While the halves open, some heights are reached faster than the
            // middle travels; at a height it had not reached at all, everything inside the ring is new (minus infinity).
            float previousLag = Lag(nearestHeight, _previousCenterHeight, _previousReachUp, _previousReachDown, _previousCurveDepth);
            float trailingEdge = PreviousDistance - previousLag - _settings.Thickness;
            return distance - targetRadius <= leadingEdge && distance + targetRadius >= trailingEdge;
        }

        /// <summary>Angle of the middle of the front for one half. Screen-right is decreasing angle.</summary>
        public float FrontAngle(int side)
        {
            float travelled = CylinderSpace.ArcToAngle(Distance, _radius);
            return CylinderSpace.WrapAngle(side == Right ? OriginAngle - travelled : OriginAngle + travelled);
        }

        private void UpdateDistance()
        {
            float form = _settings.FormDuration > 0f ? Mathf.Clamp01(Elapsed / _settings.FormDuration) : 1f;
            Formation = 1f - (1f - form) * (1f - form);

            float release = _settings.Duration > 0f
                ? Mathf.Clamp01((Elapsed - _settings.FormDuration) / _settings.Duration)
                : 1f;
            ReleaseProgress = IsReleased ? release : 0f;

            if (!IsReleased)
            {
                Distance = Mathf.Lerp(_settings.FormRadius, _settings.FormDistance, Formation);
                return;
            }
            float start = _settings.FormDuration > 0f ? _settings.FormDistance : _settings.FormRadius;
            float thrown = 1f - Mathf.Pow(1f - ReleaseProgress, Mathf.Max(1f, _settings.EaseOut));
            Distance = Mathf.Lerp(start, TravelDistance, thrown);
        }
    }
}
