using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Hud
{
    /// <summary>
    /// The shockwave: a dot with the wave's two halves round it, <c>( • )</c>. The halves can move apart like the real one.
    /// Its colour is the element's USS <c>color</c>.
    /// </summary>
    [UxmlElement]
    public sealed partial class ShockwaveIcon : VisualElement
    {
        private float _spread;

        public ShockwaveIcon()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>How far each half has moved out, in pixels.</summary>
        public float Spread
        {
            get => _spread;
            set
            {
                if (Mathf.Approximately(_spread, value)) return;
                _spread = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            float size = contentRect.width / 66f;       // drawn in a 66 x 54 box
            Draw(painter, size, HudIcons.Shadow, HudIcons.ShadowDrop);
            Draw(painter, size, resolvedStyle.color, 0f);
        }

        private void Draw(Painter2D painter, float size, Color color, float drop)
        {
            painter.strokeColor = painter.fillColor = color;
            painter.lineWidth = 7f * size;
            painter.lineCap = LineCap.Round;
            for (int side = -1; side <= 1; side += 2)
            {
                float middle = 33f + side * _spread;
                painter.BeginPath();
                painter.MoveTo(new Vector2(middle + side * 15f, 5f + drop) * size);
                painter.BezierCurveTo(new Vector2(middle + side * 28f, 16f + drop) * size, new Vector2(middle + side * 28f, 38f + drop) * size,
                    new Vector2(middle + side * 15f, 49f + drop) * size);
                painter.Stroke();
            }
            painter.BeginPath();
            painter.Arc(new Vector2(33f, 27f + drop) * size, 7f * size, 0f, 360f);
            painter.Fill();
        }
    }
}
