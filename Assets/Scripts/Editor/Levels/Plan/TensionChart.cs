using System.Collections.Generic;
using CylinderShooter.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Draws tension curves over a level's stages. Every stage is as wide as its designed Duration, and every curve is
    /// stretched to fit, so Peak is above Peak in every line. Hovering shows the values.
    /// </summary>
    public sealed class TensionChart : VisualElement
    {
        /// <summary>One curve and how it looks.</summary>
        public sealed class Line
        {
            public string Name;
            public TensionCurve Curve;
            public Color Color;
            public float Width = 2f;
            public bool Dashed;
            /// <summary>Also shade the range that 8 of 10 runs stay in.</summary>
            public bool Range;
        }

        private struct Slot
        {
            public int Wave, Stage;
            public string Name;
            public float Start, Length;
        }

        private const float Left = 34f, Right = 8f, Top = 34f, Bottom = 22f;

        private static readonly Color GridColor = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color StageColor = new Color(1f, 1f, 1f, 0.25f);
        private static readonly Color MutedText = new Color(1f, 1f, 1f, 0.5f);
        private static readonly Color StageText = new Color(1f, 1f, 1f, 0.85f);

        private readonly List<Slot> _slots = new List<Slot>();
        private readonly List<Line> _lines = new List<Line>();
        private readonly List<Label> _labels = new List<Label>();
        private readonly Label _tip;
        private readonly VisualElement _hair;
        private float _length = 1f;
        private float _max = 10f;
        private int _labelsUsed;

        public TensionChart()
        {
            AddToClassList("graph");
            AddToClassList("tension-chart");
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(_ => Refresh());
            RegisterCallback<PointerMoveEvent>(e => ShowTip(e.localPosition));
            RegisterCallback<PointerLeaveEvent>(_ => HideTip());

            _hair = new VisualElement { pickingMode = PickingMode.Ignore };
            _hair.AddToClassList("tension-hair");
            Add(_hair);
            _tip = new Label { pickingMode = PickingMode.Ignore };
            _tip.AddToClassList("tension-tip");
            Add(_tip);
            HideTip();
        }

        public int StageCount => _slots.Count;
        public int LineCount => _lines.Count;

        /// <summary>The top of the scale.</summary>
        public float Max => _max;

        public void Show(ILevelSettings level, IReadOnlyList<Line> lines)
        {
            _slots.Clear();
            _lines.Clear();
            _length = 0f;
            for (int w = 0; level != null && w < level.Waves.Count; w++)
            {
                if (!(level.Waves[w] is IStagedWaveSettings wave)) continue;
                for (int s = 0; s < wave.Stages.Count; s++)
                {
                    if (wave.Stages[s] == null) continue;
                    float length = Mathf.Max(1f, wave.Stages[s].Duration);
                    _slots.Add(new Slot { Wave = w, Stage = s, Name = wave.Stages[s].DisplayName, Start = _length, Length = length });
                    _length += length;
                }
            }
            _length = Mathf.Max(1f, _length);
            _lines.AddRange(lines);
            float max = 1f;
            foreach (var line in _lines)
                foreach (var stage in line.Curve.Stages)
                    for (int i = 0; i < TensionCurve.Points; i++)
                        max = Mathf.Max(max, line.Range ? stage.High[i] : stage.Average[i]);
            _max = max * 1.05f;
            Refresh();
        }

        private float Width => Mathf.Max(1f, contentRect.width - Left - Right);
        private float Height => Mathf.Max(1f, contentRect.height - Top - Bottom);
        private float X(float seconds) => Left + seconds / _length * Width;
        private float Y(float tension) => Top + Height * (1f - Mathf.Clamp01(tension / _max));

        /// <summary>A round distance between grid lines: 1, 2 or 5 times a power of ten.</summary>
        public static float NiceStep(float max)
        {
            float raw = Mathf.Max(1e-3f, max) / 4f;
            float power = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(raw)));
            float share = raw / power;
            return power * (share <= 1f ? 1f : share <= 2f ? 2f : share <= 5f ? 5f : 10f);
        }

        private void Refresh()
        {
            HideTip();
            _labelsUsed = 0;
            if (contentRect.width > 1f)
            {
                float step = NiceStep(_max);
                for (float value = 0f; value <= _max; value += step) Text($"{value:0.##}", 4f, Y(value) - 7f, MutedText);
                int lastWave = -1;
                foreach (var slot in _slots)
                {
                    float width = slot.Length / _length * Width;
                    if (slot.Wave != lastWave)
                    {
                        Text($"Wave {slot.Wave + 1}", X(slot.Start) + 4f, 2f, MutedText);
                        lastWave = slot.Wave;
                    }
                    // Too narrow for its name: hovering still tells it.
                    if (width >= slot.Name.Length * 6.2f + 6f) Text(slot.Name, X(slot.Start) + 4f, 16f, StageText);
                    if (width >= 30f) Text($"{slot.Length:0} s", X(slot.Start) + 4f, Top + Height + 4f, MutedText);
                }
            }
            for (int i = _labelsUsed; i < _labels.Count; i++) _labels[i].style.display = DisplayStyle.None;
            MarkDirtyRepaint();
        }

        private void Text(string text, float x, float y, Color color)
        {
            if (_labelsUsed == _labels.Count)
            {
                var created = new Label { pickingMode = PickingMode.Ignore };
                created.AddToClassList("graph-label");
                Insert(0, created);
                _labels.Add(created);
            }
            var label = _labels[_labelsUsed++];
            label.text = text;
            label.style.display = DisplayStyle.Flex;
            label.style.left = x;
            label.style.top = y;
            label.style.color = color;
        }

        private void ShowTip(Vector2 mouse)
        {
            float seconds = (mouse.x - Left) / Width * _length;
            foreach (var slot in _slots)
            {
                if (seconds < slot.Start || seconds >= slot.Start + slot.Length) continue;
                float progress = (seconds - slot.Start) / slot.Length;
                int point = Mathf.RoundToInt(progress * (TensionCurve.Points - 1));
                var text = new System.Text.StringBuilder($"{slot.Name}, {progress * 100f:0}% through");
                foreach (var line in _lines)
                {
                    var stage = line.Curve.Find(slot.Wave, slot.Stage);
                    if (stage == null || stage.Average[point] < 0f) continue;
                    text.Append($"\n{line.Name}: {stage.Average[point]:0}");
                    if (line.Range) text.Append($"  (8 of 10 runs: {stage.Low[point]:0} to {stage.High[point]:0})");
                }
                _tip.text = text.ToString();
                _tip.style.display = _hair.style.display = DisplayStyle.Flex;
                _hair.style.left = mouse.x;
                _hair.style.top = Top;
                _hair.style.height = Height;
                bool flip = mouse.x > contentRect.width * 0.55f;
                _tip.style.left = flip ? StyleKeyword.Auto : mouse.x + 12f;
                _tip.style.right = flip ? contentRect.width - mouse.x + 12f : StyleKeyword.Auto;
                _tip.style.top = Top + 4f;
                return;
            }
            HideTip();
        }

        private void HideTip() => _tip.style.display = _hair.style.display = DisplayStyle.None;

        private void Draw(MeshGenerationContext context)
        {
            if (contentRect.width < 1f) return;
            var painter = context.painter2D;
            float step = NiceStep(_max);
            for (float value = 0f; value <= _max; value += step)
                Segment(painter, new Vector2(Left, Y(value)), new Vector2(Left + Width, Y(value)), GridColor);
            foreach (var slot in _slots)
                Segment(painter, new Vector2(X(slot.Start), Top - 18f), new Vector2(X(slot.Start), Top + Height), StageColor);
            foreach (var line in _lines)
                if (line.Range) DrawRange(painter, line);
            foreach (var line in _lines) DrawLine(painter, line);
        }

        private void DrawRange(Painter2D painter, Line line)
        {
            var color = line.Color;
            color.a = 0.16f;
            painter.fillColor = color;
            foreach (var slot in _slots)
            {
                var stage = line.Curve.Find(slot.Wave, slot.Stage);
                if (stage == null || stage.Average[TensionCurve.Points - 1] < 0f) continue;
                painter.BeginPath();
                painter.MoveTo(At(slot, 0, stage.High[0]));
                for (int i = 1; i < TensionCurve.Points; i++) painter.LineTo(At(slot, i, stage.High[i]));
                for (int i = TensionCurve.Points - 1; i >= 0; i--) painter.LineTo(At(slot, i, stage.Low[i]));
                painter.ClosePath();
                painter.Fill();
            }
        }

        private void DrawLine(Painter2D painter, Line line)
        {
            painter.lineWidth = line.Width;
            painter.strokeColor = line.Color;
            painter.lineJoin = LineJoin.Round;
            bool open = false;
            painter.BeginPath();
            foreach (var slot in _slots)
            {
                var stage = line.Curve.Find(slot.Wave, slot.Stage);
                if (stage == null) open = false;
                for (int i = 0; stage != null && i < TensionCurve.Points; i++)
                {
                    if (stage.Average[i] < 0f)
                    {
                        open = false;
                        continue;
                    }
                    var point = At(slot, i, stage.Average[i]);
                    // Every other piece left out = dashes, which follow the curve.
                    if (open && !(line.Dashed && i % 2 == 0)) painter.LineTo(point);
                    else painter.MoveTo(point);
                    open = true;
                }
            }
            painter.Stroke();
        }

        private Vector2 At(in Slot slot, int point, float tension) =>
            new Vector2(X(slot.Start + slot.Length * point / (TensionCurve.Points - 1f)), Y(tension));

        private static void Segment(Painter2D painter, Vector2 from, Vector2 to, Color color)
        {
            painter.lineWidth = 1f;
            painter.strokeColor = color;
            painter.BeginPath();
            painter.MoveTo(from);
            painter.LineTo(to);
            painter.Stroke();
        }
    }
}
