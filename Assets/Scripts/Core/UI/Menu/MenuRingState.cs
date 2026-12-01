using UnityEngine;

namespace CylinderShooter.Core.UI
{
    /// <summary>
    /// Where the menu ring is: which panel is chosen and how far the turn toward it has got. Panels are not fixed
    /// around the ring. Each one sits at <c>(its index - Position) * spacing</c> degrees, so with a spacing bigger than
    /// a panel's own bend the neighbours wait round the back of the ring, out of view, and only the chosen panel and
    /// the one turning in are ever on screen. Pure maths, so it is unit tested without Unity.
    /// </summary>
    public sealed class MenuRingState
    {
        /// <summary>Below this distance from the chosen panel the turn is treated as finished.</summary>
        public const float SettleDistance = 0.0005f;

        public int Count { get; private set; }

        /// <summary>The chosen panel. Left/Right change it at once; the ring then turns toward it.</summary>
        public int Index { get; private set; }

        /// <summary>The ring's position in panels: 1.5 means halfway from panel 1 to panel 2.</summary>
        public float Position { get; private set; }

        public bool IsSettled => Mathf.Abs(Index - Position) < SettleDistance;

        /// <summary>Shows a new list of panels, starting on the first, with no turn.</summary>
        public void Reset(int count)
        {
            Count = Mathf.Max(0, count);
            Index = 0;
            Position = 0f;
        }

        /// <summary>Chooses the next (+1) or previous (-1) panel. Returns false at either end, where nothing happens.</summary>
        public bool Move(int direction)
        {
            if (Count == 0 || direction == 0) return false;
            int next = Mathf.Clamp(Index + (direction > 0 ? 1 : -1), 0, Count - 1);
            if (next == Index) return false;
            Index = next;
            return true;
        }

        /// <summary>Turns toward the chosen panel. Frame-rate independent: <c>1 - exp(-rate * dt)</c> of the gap closes per frame.</summary>
        public void Tick(float deltaTime, float turnRate)
        {
            if (Count == 0) return;
            float k = 1f - Mathf.Exp(-Mathf.Max(0f, turnRate) * Mathf.Max(0f, deltaTime));
            Position += (Index - Position) * k;
            if (IsSettled) Position = Index;
        }

        /// <summary>The ring angle of a panel, in degrees. Positive is screen-left, as everywhere on the cylinder.</summary>
        public float AngleOf(int panel, float spacingDegrees) => -(panel - Position) * spacingDegrees;

        /// <summary>
        /// Only the chosen panel and the one turning in need to be drawn: anything a whole step or more away is
        /// round the back of the ring.
        /// </summary>
        public bool IsInView(int panel) => panel >= 0 && panel < Count && Mathf.Abs(panel - Position) < 1f;

        /// <summary>
        /// Degrees from one panel's centre to the next: the panel's own bend plus a gap. At rest a neighbour's near
        /// edge is then <c>bend / 2 + gap</c> round the ring. A camera outside the ring only sees the front up to its
        /// "horizon" (<c>acos(radius / camera distance from the centre)</c>, about 70 degrees in the menu), so any gap
        /// that puts the near edge past that keeps neighbours fully out of view.
        /// </summary>
        public static float SpacingFor(float panelBendDegrees, float gapDegrees) =>
            Mathf.Max(0f, panelBendDegrees) + Mathf.Max(0f, gapDegrees);

        /// <summary>How far round the ring (degrees) a camera at <paramref name="cameraDistanceFromCentre"/> can see.</summary>
        public static float HorizonDegrees(float radius, float cameraDistanceFromCentre) =>
            cameraDistanceFromCentre <= radius ? 0f : Mathf.Acos(radius / cameraDistanceFromCentre) * Mathf.Rad2Deg;
    }
}
