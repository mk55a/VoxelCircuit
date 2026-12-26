using System;
using Unity.Collections;
using UnityEngine;

namespace CylinderShooter.Core.Arena
{
    /// <summary>
    /// Where the base ring is solid. Lets anything that falls (debris) land on the ring the player sees, and fall past it
    /// everywhere else, including through its missing plates. Holds native memory, so a job can read it: dispose it.
    /// </summary>
    public struct RingDeck : IDisposable
    {
        private readonly float _radius;
        private readonly float _deckTop;
        private readonly float _plateReach;
        private readonly float _segmentsPerRadian;
        [ReadOnly] private NativeArray<bool> _plates;

        public RingDeck(float radius, float deckTop, in RingLayoutSettings settings, Allocator allocator)
        {
            bool[] plates = ArenaRingLayout.Plates(settings);
            _radius = radius;
            _deckTop = deckTop;
            _plateReach = settings.DeckWidth * 0.5f;
            _segmentsPerRadian = plates.Length / CylinderSpace.TwoPi;
            _plates = new NativeArray<bool>(plates, allocator);
        }

        /// <summary>Is there ring under this point? If so, <paramref name="top"/> is the height of its surface.</summary>
        public bool TryGetTop(float x, float z, out float top)
        {
            float offset = Mathf.Abs(Mathf.Sqrt(x * x + z * z) - _radius);
            float halfRail = ArenaRingLayout.RailWidth * 0.5f;
            top = _deckTop;
            if (offset > _plateReach + halfRail) return false;

            if (offset <= _plateReach)
            {
                // Pieces are centred on their angle, so the nearest one is the one underneath.
                int segment = Mathf.RoundToInt(CylinderSpace.WrapAngle(Mathf.Atan2(x, z)) * _segmentsPerRadian);
                if (_plates[segment % _plates.Length]) return true;
            }
            top = _deckTop - ArenaRingLayout.RailDrop;
            return offset >= _plateReach - halfRail;
        }

        public void Dispose()
        {
            if (_plates.IsCreated) _plates.Dispose();
        }
    }
}
