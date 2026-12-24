using System;
using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>One burst that is still to be seen. Everything about it follows from these few numbers.</summary>
    public struct Burst
    {
        public Vector3 Position;
        /// <summary>Where it is blown to (unit length, or zero for evenly to all sides).</summary>
        public Vector3 Push;
        /// <summary>Size of what was destroyed, in metres.</summary>
        public float Radius;
        /// <summary>0 to 1: makes every burst look different.</summary>
        public float Seed;
        /// <summary>Seconds since it started.</summary>
        public float Age;
    }

    /// <summary>
    /// The bursts of one kind that are playing now, in an array of fixed size: nothing is allocated per kill, and a kill too
    /// many replaces the oldest burst, which has almost faded anyway. So the cost has a ceiling, however many enemies die.
    /// </summary>
    public sealed class LiveBursts
    {
        private readonly Burst[] _bursts;
        private float _seed;

        public LiveBursts(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            _bursts = new Burst[capacity];
        }

        public int Count { get; private set; }
        public int Capacity => _bursts.Length;
        public Burst this[int index] => _bursts[index];

        public void Add(Vector3 position, float radius, Vector3 push)
        {
            int slot = Count < _bursts.Length ? Count++ : Oldest();
            // Steps of the golden ratio: neighbours always differ a lot, without touching the game's random numbers.
            _seed = Mathf.Repeat(_seed + 0.618034f, 1f);
            _bursts[slot] = new Burst { Position = position, Radius = radius, Push = push, Seed = _seed };
        }

        /// <summary>Ages all bursts and forgets those older than <paramref name="lifetime"/> seconds.</summary>
        public void Tick(float deltaTime, float lifetime)
        {
            for (int i = Count - 1; i >= 0; i--)
            {
                _bursts[i].Age += Mathf.Max(0f, deltaTime);
                if (_bursts[i].Age >= lifetime) _bursts[i] = _bursts[--Count];
            }
        }

        private int Oldest()
        {
            int oldest = 0;
            for (int i = 1; i < Count; i++)
                if (_bursts[i].Age > _bursts[oldest].Age) oldest = i;
            return oldest;
        }
    }
}
