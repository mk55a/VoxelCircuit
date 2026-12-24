using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>How the gas behaves that a fast ship leaves behind.</summary>
    public interface IVapourSettings
    {
        /// <summary>Seconds until a puff has cooled down and is gone.</summary>
        float Lifetime { get; }
        /// <summary>Metres between two puffs.</summary>
        float Spacing { get; }
        /// <summary>Speed in metres per second, against the flight direction, with which a puff leaves the engine.</summary>
        float EjectSpeed { get; }
        /// <summary>Highest sideways speed in metres per second: turbulence.</summary>
        float Turbulence { get; }
        /// <summary>How quickly the air stops a puff, per second.</summary>
        float Drag { get; }
        float StartWidth { get; }
        float EndWidth { get; }
    }

    /// <summary>One bit of gas. It belongs to the air, not to the ship that made it.</summary>
    public struct VapourPuff
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Age;
        /// <summary>0 to 1: how much gas there was when it left the engine.</summary>
        public float Strength;
        /// <summary>Metres flown when it was made. It never changes, so a pattern drawn with it stays in the gas.</summary>
        public float Distance;
    }

    /// <summary>
    /// The gas a ship leaves behind. Every puff leaves the engine with its own speed, is stopped by the air, spreads out and
    /// cools down. That is why the trail bends, tears and drifts by itself instead of being a shape stuck to the ship.
    /// A ring buffer: nothing is allocated after the constructor, and when it is full the oldest puff makes room.
    /// </summary>
    public sealed class VapourTrail
    {
        // A longer jump in one step is a respawn or a teleport, not flying.
        private const float MaxStepMetres = 12f;
        private const int ThinEndPuffs = 8;

        private readonly VapourPuff[] _puffs;
        private readonly IVapourSettings _settings;
        private int _newest = -1;
        private Vector3 _last;
        private float _distance;
        private float _sinceLast;
        private bool _emitting;

        public VapourTrail(IVapourSettings settings, int capacity)
        {
            _settings = settings;
            _puffs = new VapourPuff[Mathf.Max(2, capacity)];
        }

        public int Capacity => _puffs.Length;
        public int Count { get; private set; }
        public float Distance => _distance;
        public bool IsEmitting => _emitting;

        /// <param name="index">0 = the newest puff.</param>
        public VapourPuff this[int index] => _puffs[(_newest - index + _puffs.Length) % _puffs.Length];

        public void Clear()
        {
            Count = 0;
            _emitting = false;
        }

        /// <summary>Moves the gas that is there, then adds what the engine made on its way to <paramref name="nozzle"/>.</summary>
        /// <param name="strength">0 = no gas.</param>
        public void Tick(Vector3 nozzle, float strength, float deltaTime)
        {
            if (deltaTime <= 0f) return;
            Drift(deltaTime);

            var step = nozzle - _last;
            float length = step.magnitude;
            if (strength <= 0f || length > MaxStepMetres)
            {
                if (_emitting) Close();
                _emitting = false;
                _last = nozzle;
                return;
            }
            if (!_emitting)
            {
                _emitting = true;
                _sinceLast = 0f;
                Add(nozzle, Vector3.zero, 0f, 0f);
                _last = nozzle;
                return;
            }
            if (length <= 1e-5f) return;

            // Several puffs in a slow frame, each as old as it would be at a high frame rate.
            var direction = step / length;
            float at = _settings.Spacing - _sinceLast;
            for (; at <= length; at += _settings.Spacing)
            {
                float share = at / length;
                _distance += _settings.Spacing;
                Add(_last + step * share, Kick(direction), strength, (1f - share) * deltaTime);
            }
            _sinceLast = length - (at - _settings.Spacing);
            _last = nozzle;
        }

        /// <summary>Width in metres. Gas spreads fast at first and then ever slower: with the root of its age.</summary>
        public float WidthAt(float age) =>
            Mathf.Lerp(_settings.StartWidth, _settings.EndWidth, Mathf.Sqrt(Mathf.Clamp01(age / _settings.Lifetime)));

        /// <summary>
        /// Lets the end thin out, because a ship that turns round loses its speed so fast that the trail would end in a
        /// straight cut. The last puff is empty, so nothing is drawn between this trail and the next one.
        /// </summary>
        private void Close()
        {
            for (int i = 0; i < Mathf.Min(ThinEndPuffs, Count); i++)
                _puffs[(_newest - i + _puffs.Length) % _puffs.Length].Strength *= (i + 1f) / (ThinEndPuffs + 1f);
            Add(_last, Vector3.zero, 0f, 0f);
        }

        private void Drift(float deltaTime)
        {
            // Worked out exactly, so the path is the same at 30 and at 120 frames per second.
            float drag = Mathf.Max(0.01f, _settings.Drag);
            float left = Mathf.Exp(-drag * deltaTime);
            float metresPerSpeed = (1f - left) / drag;
            int alive = 0;
            for (int i = 0; i < Count; i++)
            {
                ref var puff = ref _puffs[(_newest - i + _puffs.Length) % _puffs.Length];
                puff.Age += deltaTime;
                puff.Position += puff.Velocity * metresPerSpeed;
                puff.Velocity *= left;
                if (puff.Age < _settings.Lifetime) alive = i + 1;
            }
            Count = alive;
        }

        private Vector3 Kick(Vector3 flight)
        {
            // Slow waves over the metres flown: neighbours are pushed about the same way, so the trail billows. A push of its
            // own for every puff made a zigzag. And not Random: that is shared with the gameplay's dice.
            float m = _distance;
            float sideways = (Mathf.Sin(m * 0.83f) + Mathf.Sin(m * 1.71f + 1.3f) + Mathf.Sin(m * 0.37f + 4.1f)) / 3f;
            float upward = (Mathf.Sin(m * 0.71f + 2.2f) + Mathf.Sin(m * 1.93f + 0.4f) + Mathf.Sin(m * 0.31f + 5.3f)) / 3f;
            var side = Vector3.Cross(flight, Mathf.Abs(flight.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var up = Vector3.Cross(side, flight);
            return flight * -_settings.EjectSpeed + (side * sideways + up * upward) * _settings.Turbulence;
        }

        private void Add(Vector3 position, Vector3 velocity, float strength, float age)
        {
            _newest = (_newest + 1) % _puffs.Length;
            Count = Mathf.Min(Count + 1, _puffs.Length);
            float drag = Mathf.Max(0.01f, _settings.Drag);
            float left = Mathf.Exp(-drag * age);
            _puffs[_newest] = new VapourPuff
            {
                Position = position + velocity * ((1f - left) / drag),
                Velocity = velocity * left,
                Age = age,
                Strength = Mathf.Clamp01(strength),
                Distance = _distance
            };
        }
    }
}
