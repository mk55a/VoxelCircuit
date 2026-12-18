using UnityEngine;

namespace CylinderShooter.Core.UI
{
    /// <summary>
    /// Where the menu ring is. The ring is a cylinder with a fixed number of glass slots evenly round it, always all
    /// drawn. Slots are counted without wrapping (0, 1, 2 ... past the slot count), so the ring can keep turning the
    /// same way; a slot's place on the cylinder is that number modulo the slot count. The open screen's panels sit in
    /// a run of slots (<see cref="First"/>, <see cref="Count"/> of them); the player can choose only those, and the
    /// ring turns toward the chosen one. Pure maths, so it is unit tested without Unity.
    /// </summary>
    public sealed class MenuRingState
    {
        /// <summary>Below this distance from the chosen slot the turn is treated as finished.</summary>
        public const float SettleDistance = 0.0005f;

        /// <summary>First slot of the open screen (unwrapped).</summary>
        public int First { get; private set; }

        /// <summary>How many panels the open screen has.</summary>
        public int Count { get; private set; }

        /// <summary>The chosen slot (unwrapped). Left/Right change it at once; the ring then turns toward it.</summary>
        public int Index { get; private set; }

        /// <summary>The ring's position in slots: 1.5 means halfway from slot 1 to slot 2.</summary>
        public float Position { get; private set; }

        public bool IsSettled => Mathf.Abs(Index - Position) < SettleDistance;
        public bool CanTurnLeft => Index > First;
        public bool CanTurnRight => Index < First + Count - 1;

        /// <summary>The chosen panel within the open screen (0 = its first panel).</summary>
        public int PanelIndex => Index - First;

        /// <summary>Starts over at slot 0 with a screen of <paramref name="count"/> panels, no turn.</summary>
        public void Reset(int count)
        {
            Position = 0f;
            Show(0, count, 0);
        }

        /// <summary>
        /// Opens a screen whose panels sit in slots <paramref name="first"/> onward and chooses slot
        /// <paramref name="select"/>. The ring keeps its position and turns there.
        /// </summary>
        public void Show(int first, int count, int select)
        {
            First = first;
            Count = Mathf.Max(0, count);
            Index = Count == 0 ? first : Mathf.Clamp(select, first, first + Count - 1);
        }

        /// <summary>Chooses the next (+1) or previous (-1) panel. Returns false at either end, where nothing happens.</summary>
        public bool Move(int direction)
        {
            if (Count == 0 || direction == 0) return false;
            int next = Mathf.Clamp(Index + (direction > 0 ? 1 : -1), First, First + Count - 1);
            if (next == Index) return false;
            Index = next;
            return true;
        }

        /// <summary>Turns toward the chosen slot. Frame-rate independent: <c>1 - exp(-rate * dt)</c> of the gap closes per frame.</summary>
        public void Tick(float deltaTime, float turnRate)
        {
            float k = 1f - Mathf.Exp(-Mathf.Max(0f, turnRate) * Mathf.Max(0f, deltaTime));
            Position += (Index - Position) * k;
            if (IsSettled) Position = Index;
        }

        /// <summary>Degrees from one slot's centre to the next: the full circle shared by the slots.</summary>
        public static float SpacingFor(int slotCount) => 360f / Mathf.Max(1, slotCount);

        /// <summary>Which of the cylinder's slots an unwrapped slot number lands on (0 .. slotCount - 1).</summary>
        public static int WrapSlot(int slot, int slotCount)
        {
            int n = Mathf.Max(1, slotCount);
            return ((slot % n) + n) % n;
        }

        /// <summary>
        /// The ring angle of cylinder slot <paramref name="surface"/> now, in degrees between -180 and 180: 0 = in
        /// front, positive = screen-left (as everywhere on the cylinder), so the next slot waits on the right.
        /// </summary>
        public float AngleOfSurface(int surface, int slotCount) =>
            Mathf.DeltaAngle(0f, -(surface - Position) * SpacingFor(slotCount));

        /// <summary>How many slot steps round the ring a cylinder slot is from the front (0 = in front, 3 = behind for 6).</summary>
        public float StepsFromFront(int surface, int slotCount) =>
            Mathf.Abs(AngleOfSurface(surface, slotCount)) / SpacingFor(slotCount);

        /// <summary>How far round the ring (degrees) a camera at <paramref name="cameraDistanceFromCentre"/> can see.</summary>
        public static float HorizonDegrees(float radius, float cameraDistanceFromCentre) =>
            cameraDistanceFromCentre <= radius ? 0f : Mathf.Acos(radius / cameraDistanceFromCentre) * Mathf.Rad2Deg;
    }
}
