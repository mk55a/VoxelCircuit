using System;
using UnityEngine;

namespace CylinderShooter.Core.UI
{
    /// <summary>
    /// Which word of a menu screen the dial's pointer is on. The choice changes at once; <see cref="Position"/> follows
    /// it smoothly, so quick presses are never lost while the dial is still turning. The home screen goes round and
    /// round, the shorter lists stop at their ends.
    /// </summary>
    public sealed class DialState
    {
        private const float SettleDistance = 0.0005f;

        public DialState(int count, bool wraps)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count), "A dial needs at least one word.");
            Count = count;
            Wraps = wraps;
        }

        public int Count { get; }
        public bool Wraps { get; }

        /// <summary>The chosen place, counted on without going back to 0, so the dial can keep turning the same way.</summary>
        public int Index { get; private set; }

        /// <summary>Where the dial is now, in words: 1.5 is halfway from word 1 to word 2.</summary>
        public float Position { get; private set; }

        /// <summary>The chosen word, 0 to Count - 1.</summary>
        public int Selected => ((Index % Count) + Count) % Count;

        public bool CanMove(int direction) =>
            direction != 0 && Count > 1 && (Wraps || (direction > 0 ? Index < Count - 1 : Index > 0));

        /// <summary>One word further (+1) or back (-1). Returns false at an end, where nothing happens.</summary>
        public bool Move(int direction)
        {
            if (!CanMove(direction)) return false;
            Index += direction > 0 ? 1 : -1;
            return true;
        }

        /// <summary>Puts the pointer on a word without turning there.</summary>
        public void JumpTo(int word)
        {
            Index = Mathf.Clamp(word, 0, Count - 1);
            Position = Index;
        }

        public void Tick(float deltaTime, float rate)
        {
            Position += (Index - Position) * (1f - Mathf.Exp(-Mathf.Max(0f, rate) * Mathf.Max(0f, deltaTime)));
            if (Mathf.Abs(Index - Position) < SettleDistance) Position = Index;
        }

        /// <summary>How many words a word is from the pointer now: 0 = on it, 1 = the next one, -1 = the one before.</summary>
        public float OffsetOf(int word)
        {
            float offset = word - Position;
            return Wraps ? offset - Count * Mathf.Round(offset / Count) : offset;
        }
    }
}
