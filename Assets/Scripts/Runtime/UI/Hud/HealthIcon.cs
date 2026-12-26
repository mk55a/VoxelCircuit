using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Hud
{
    /// <summary>
    /// The slanted health cross (the shape on the health pickup). Drawn as a shape instead of a picture, so it is sharp
    /// at every screen size; its colour is the element's USS <c>color</c>.
    /// </summary>
    [UxmlElement]
    public sealed partial class HealthIcon : VisualElement
    {
        // The corners in a 54 x 54 box.
        private static readonly Vector2[] Corners =
        {
            new Vector2(20f, 4f), new Vector2(38f, 4f), new Vector2(35.6f, 18f), new Vector2(50f, 18f), new Vector2(47f, 36f),
            new Vector2(32.6f, 36f), new Vector2(30.2f, 50f), new Vector2(12.2f, 50f), new Vector2(14.6f, 36f), new Vector2(2f, 36f),
            new Vector2(5f, 18f), new Vector2(17.6f, 18f)
        };

        public HealthIcon()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            float size = contentRect.width / 54f;
            Fill(painter, size, HudIcons.Shadow, HudIcons.ShadowDrop);
            Fill(painter, size, resolvedStyle.color, 0f);
        }

        private static void Fill(Painter2D painter, float size, Color color, float drop)
        {
            painter.fillColor = color;
            painter.BeginPath();
            for (int i = 0; i < Corners.Length; i++)
            {
                var point = new Vector2(Corners[i].x, Corners[i].y + drop) * size;
                if (i == 0) painter.MoveTo(point);
                else painter.LineTo(point);
            }
            painter.ClosePath();
            painter.Fill();
        }
    }

    /// <summary>What the HUD's drawn icons share.</summary>
    internal static class HudIcons
    {
        /// <summary>The same dark drop shadow as the numbers, so white stays readable in front of lit windows.</summary>
        internal static readonly Color Shadow = new Color(0.043f, 0.047f, 0.094f, 1f);
        internal const float ShadowDrop = 3f;
    }
}
