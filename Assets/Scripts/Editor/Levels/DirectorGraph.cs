using System.Collections.Generic;
using CylinderShooter.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// The run as it actually played, in two charts that share a time axis, so the tuned numbers can be read straight
    /// off the picture instead of the text below it:
    /// <list type="bullet">
    /// <item>Credits: what the director has saved (orange), its cap (dashed) and the price of the group it is saving
    /// for (dashed yellow): it buys when orange reaches yellow.</item>
    /// <item>A strip of what the director was doing at each moment (saving, cooling down, full, stopped).</item>
    /// <item>Enemies alive (cyan, falling as they die), the limit in force (dashed red, marked where a stage changes
    /// it) and a marker per group spawned, sized and coloured by its enemy type.</item>
    /// <item>Stage boundaries with their names, and seconds along the bottom.</item>
    /// </list>
    /// Editor only (Level Debugger), so it builds its labels freely; it is not part of the game.
    /// </summary>
    public sealed class DirectorGraph : VisualElement
    {
        private const float LastSeconds = 60f;
        private const float MinSpan = 20f;
        private const float Pad = 6f;
        private const float RightPad = 58f;
        private const float CreditsTop = 16f;
        private const float CreditsHeight = 70f;
        private const float StripGap = 6f;
        private const float StripHeight = 10f;
        private const float AliveTop = CreditsTop + CreditsHeight + StripGap + StripHeight + 18f;
        private const float AliveHeight = 90f;
        private const float AxisTop = AliveTop + AliveHeight + 3f;

        private static readonly Color CreditColor = new Color(1f, 0.55f, 0.16f);
        private static readonly Color CapColor = new Color(1f, 0.55f, 0.16f, 0.55f);
        private static readonly Color PlanColor = new Color(1f, 0.9f, 0.3f);
        private static readonly Color AliveColor = new Color(0.49f, 0.98f, 1f);
        private static readonly Color LimitColor = new Color(1f, 0.35f, 0.35f);
        private static readonly Color StageColor = new Color(1f, 1f, 1f, 0.28f);
        private static readonly Color GridColor = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color[] EnemyPalette =
        {
            new Color(1f, 0.35f, 0.75f), new Color(0.55f, 1f, 0.45f), new Color(0.7f, 0.55f, 1f),
            new Color(1f, 1f, 1f), new Color(0.35f, 0.6f, 1f), new Color(1f, 0.75f, 0.55f)
        };

        private struct Sample
        {
            public float Time, Credits, Cap, PlanCost;
            public int Alive, Limit;
            public DirectorState State;
        }

        private struct Group
        {
            public float Time;
            public int Count;
            public Color Color;
        }

        private struct Mark
        {
            public float Time;
            public string Text;
        }

        private readonly List<Sample> _samples = new List<Sample>();
        private readonly List<Group> _groups = new List<Group>();
        private readonly List<Mark> _stages = new List<Mark>();
        private readonly Dictionary<string, Color> _enemyColors = new Dictionary<string, Color>();
        private readonly VisualElement _plot;
        private readonly VisualElement _enemyLegend;
        private readonly Toggle _followLast;
        private readonly List<Label> _labels = new List<Label>();
        private int _labelsUsed;
        private float _start, _span;

        public DirectorGraph()
        {
            AddToClassList("director-graph");
            _followLast = new Toggle($"Show only the last {LastSeconds:0} s") { value = false };
            _followLast.RegisterValueChangedCallback(_ => Refresh());
            Add(_followLast);

            _plot = new VisualElement();
            _plot.AddToClassList("graph");
            _plot.generateVisualContent += Draw;
            _plot.RegisterCallback<GeometryChangedEvent>(_ => Refresh());
            Add(_plot);

            var legend = new VisualElement();
            legend.AddToClassList("graph-legend");
            Add(legend);
            Key(legend, CreditColor, "credits");
            Key(legend, CapColor, "credit cap (dashed)");
            Key(legend, PlanColor, "next group's price (dashed): buys when orange reaches it");
            Key(legend, AliveColor, "enemies alive");
            Key(legend, LimitColor, "most allowed alive (dashed)");

            var states = new VisualElement();
            states.AddToClassList("graph-legend");
            Add(states);
            states.Add(new Label("Strip:"));
            Key(states, StateColor(DirectorState.Saving), "saving");
            Key(states, StateColor(DirectorState.CoolingDown), "cooling down");
            Key(states, StateColor(DirectorState.Spawned), "spawned");
            Key(states, StateColor(DirectorState.StageFull), "full (a limit is reached)");
            Key(states, StateColor(DirectorState.NoPlace), "no free place");
            Key(states, StateColor(DirectorState.TooExpensive), "stuck (too expensive / nothing on)");
            Key(states, StateColor(DirectorState.StoppedBuying), "stopped buying");
            Key(states, StateColor(DirectorState.PlayerGone), "no player");
            Key(states, StateColor(DirectorState.Watching), "situation being fought");

            _enemyLegend = new VisualElement();
            _enemyLegend.AddToClassList("graph-legend");
            Add(_enemyLegend);
        }

        public int SampleCount => _samples.Count;
        public int GroupCount => _groups.Count;
        public int StageCount => _stages.Count;
        public int EnemyTypeCount => _enemyColors.Count;

        public void Clear()
        {
            _samples.Clear();
            _groups.Clear();
            _stages.Clear();
            _enemyColors.Clear();
            _enemyLegend.Clear();
            Refresh();
        }

        /// <summary>One moment of the run. Time going backwards (a restarted run) starts a fresh picture.</summary>
        public void AddSample(float time, float credits, float cap, float planCost, int alive, int limit,
            DirectorState state)
        {
            if (_samples.Count > 0 && time < _samples[_samples.Count - 1].Time) Clear();
            _samples.Add(new Sample
            {
                Time = time, Credits = credits, Cap = cap, PlanCost = planCost, Alive = alive, Limit = limit,
                State = state
            });
            Refresh();
        }

        public void MarkGroup(float time, int count, string enemyName)
        {
            _groups.Add(new Group { Time = time, Count = count, Color = ColorOf(enemyName) });
        }

        public void MarkStage(float time, string name)
        {
            _stages.Add(new Mark { Time = time, Text = name });
        }

        private Color ColorOf(string enemyName)
        {
            if (_enemyColors.TryGetValue(enemyName, out var color)) return color;
            color = EnemyPalette[_enemyColors.Count % EnemyPalette.Length];
            _enemyColors.Add(enemyName, color);
            if (_enemyColors.Count == 1) _enemyLegend.Add(new Label("Groups:"));
            Key(_enemyLegend, color, enemyName);
            return color;
        }

        private static void Key(VisualElement parent, Color color, string text)
        {
            var key = new VisualElement();
            key.AddToClassList("graph-key");
            var swatch = new VisualElement();
            swatch.AddToClassList("graph-swatch");
            swatch.style.backgroundColor = color;
            key.Add(swatch);
            key.Add(new Label(text));
            parent.Add(key);
        }

        private static Color StateColor(DirectorState state)
        {
            switch (state)
            {
                case DirectorState.Saving: return new Color(1f, 0.55f, 0.16f, 0.55f);
                case DirectorState.CoolingDown: return new Color(0.35f, 0.55f, 1f, 0.8f);
                case DirectorState.Spawned: return new Color(1f, 1f, 1f, 0.9f);
                case DirectorState.StageFull: return new Color(1f, 0.3f, 0.3f, 0.85f);
                case DirectorState.NoPlace: return new Color(0.75f, 0.45f, 1f, 0.85f);
                case DirectorState.TooExpensive:
                case DirectorState.NothingEnabled: return new Color(0.6f, 0.1f, 0.1f, 1f);
                case DirectorState.PlayerGone: return new Color(0.2f, 0.8f, 0.75f, 0.8f);
                case DirectorState.Watching: return new Color(0.3f, 0.75f, 0.35f, 0.7f);
                case DirectorState.StoppedBuying: return new Color(0.5f, 0.5f, 0.5f, 0.8f);
                default: return new Color(0f, 0f, 0f, 0f);
            }
        }

        // Layout ------------------------------------------------------------------------------------------------

        private float Width => Mathf.Max(1f, _plot.contentRect.width - Pad - RightPad);
        private float X(float time) => Pad + (time - _start) / _span * Width;
        private bool Visible(float time) => time >= _start - 0.01f;

        private float CreditsMax()
        {
            float max = 1f;
            for (int i = 0; i < _samples.Count; i++)
            {
                if (!Visible(_samples[i].Time)) continue;
                max = Mathf.Max(max, Mathf.Max(_samples[i].Cap, Mathf.Max(_samples[i].Credits, _samples[i].PlanCost)));
            }
            return max * 1.1f;
        }

        private int AliveMax()
        {
            int max = 5;
            for (int i = 0; i < _samples.Count; i++)
            {
                if (!Visible(_samples[i].Time)) continue;
                max = Mathf.Max(max, Mathf.Max(_samples[i].Alive, _samples[i].Limit));
            }
            return Mathf.CeilToInt(max * 1.1f);
        }

        private void Refresh()
        {
            if (_samples.Count > 0)
            {
                float first = _samples[0].Time;
                float last = _samples[_samples.Count - 1].Time;
                _start = _followLast.value ? Mathf.Max(first, last - LastSeconds) : first;
                _span = Mathf.Max(MinSpan, last - _start);
            }
            PlaceLabels();
            _plot.MarkDirtyRepaint();
        }

        // Labels (text the painter can't draw) ------------------------------------------------------------------

        private void PlaceLabels()
        {
            _labelsUsed = 0;
            if (_samples.Count >= 2 && _plot.contentRect.width > 1f)
            {
                float creditsMax = CreditsMax();
                int aliveMax = AliveMax();
                var now = _samples[_samples.Count - 1];
                float right = Pad + Width + 3f;

                Text("CREDITS", Pad, 0f, CreditColor);
                Text("ENEMIES ALIVE", Pad, AliveTop - 16f, AliveColor);
                if (now.Cap > 0f) Text($"cap {now.Cap:0}", right, CreditY(now.Cap, creditsMax) - 7f, CapColor);
                if (now.PlanCost > 0f) Text($"next {now.PlanCost:0.#}", right, CreditY(now.PlanCost, creditsMax) - 7f, PlanColor);
                Text($"{now.Credits:0.#}", right, CreditY(now.Credits, creditsMax) - 7f, CreditColor);
                Text($"limit {now.Limit}", right, AliveY(now.Limit, aliveMax) - 7f, LimitColor);
                Text($"{now.Alive}", right, AliveY(now.Alive, aliveMax) - 7f, AliveColor);

                // Where the limit changes, the new value.
                for (int i = 1; i < _samples.Count; i++)
                {
                    if (_samples[i].Limit == _samples[i - 1].Limit || !Visible(_samples[i].Time)) continue;
                    Text($"limit {_samples[i].Limit}", X(_samples[i].Time) + 3f, AliveY(_samples[i].Limit, aliveMax) - 15f, LimitColor);
                }

                // Group sizes, skipped where markers would overlap.
                float lastX = float.NegativeInfinity;
                for (int i = 0; i < _groups.Count; i++)
                {
                    if (!Visible(_groups[i].Time)) continue;
                    float x = X(_groups[i].Time);
                    if (x - lastX < 14f) continue;
                    lastX = x;
                    Text(_groups[i].Count.ToString(), x - 4f, AliveTop + 1f, _groups[i].Color);
                }

                for (int i = 0; i < _stages.Count; i++)
                    if (Visible(_stages[i].Time)) Text(_stages[i].Text, X(_stages[i].Time) + 3f, CreditsTop - 1f, Color.white);

                float step = _span <= 40f ? 5f : _span <= 120f ? 10f : _span <= 300f ? 30f : 60f;
                for (float t = Mathf.Ceil(_start / step) * step; t <= _start + _span; t += step)
                    Text($"{t:0}s", X(t) - 6f, AxisTop, new Color(1f, 1f, 1f, 0.5f));
            }
            for (int i = _labelsUsed; i < _labels.Count; i++) _labels[i].style.display = DisplayStyle.None;
        }

        private void Text(string text, float x, float y, Color color)
        {
            Label label;
            if (_labelsUsed < _labels.Count) label = _labels[_labelsUsed];
            else
            {
                label = new Label();
                label.AddToClassList("graph-label");
                label.pickingMode = PickingMode.Ignore;
                _plot.Add(label);
                _labels.Add(label);
            }
            _labelsUsed++;
            label.text = text;
            label.style.display = DisplayStyle.Flex;
            label.style.left = x;
            label.style.top = y;
            label.style.color = color;
        }

        private static float CreditY(float value, float max) => CreditsTop + CreditsHeight * (1f - Mathf.Clamp01(value / max));
        private static float AliveY(float value, float max) => AliveTop + AliveHeight * (1f - Mathf.Clamp01(value / max));

        // Drawing -----------------------------------------------------------------------------------------------

        private void Draw(MeshGenerationContext context)
        {
            if (_samples.Count < 2 || _plot.contentRect.width < 1f) return;
            var painter = context.painter2D;
            float creditsMax = CreditsMax();
            int aliveMax = AliveMax();
            float left = Pad, right = Pad + Width;

            Box(painter, left, right, CreditsTop, CreditsHeight);
            Box(painter, left, right, AliveTop, AliveHeight);

            // Strip: what the director was doing.
            float stripTop = CreditsTop + CreditsHeight + StripGap;
            for (int i = 0; i < _samples.Count - 1; i++)
            {
                if (!Visible(_samples[i + 1].Time)) continue;
                var color = StateColor(_samples[i].State);
                if (color.a <= 0f) continue;
                float x0 = Mathf.Max(left, X(_samples[i].Time));
                float x1 = Mathf.Max(x0 + 1f, X(_samples[i + 1].Time));
                Rect(painter, x0, stripTop, x1 - x0, StripHeight, color);
            }

            // Stage boundaries through everything.
            for (int i = 0; i < _stages.Count; i++)
            {
                if (!Visible(_stages[i].Time)) continue;
                float x = X(_stages[i].Time);
                Segment(painter, new Vector2(x, CreditsTop), new Vector2(x, AliveTop + AliveHeight), StageColor, 1.5f);
            }

            // Credits: cap and next price (dashed), then the saved credits.
            Steps(painter, s => s.Cap, s => s.Cap > 0f, v => CreditY(v, creditsMax), CapColor, true);
            Steps(painter, s => s.PlanCost, s => s.PlanCost > 0f, v => CreditY(v, creditsMax), PlanColor, true);
            Steps(painter, s => s.Credits, _ => true, v => CreditY(v, creditsMax), CreditColor, false);

            // Enemies: limit (dashed) with a marker where it changes, then the alive count.
            Steps(painter, s => s.Limit, _ => true, v => AliveY(v, aliveMax), LimitColor, true);
            for (int i = 1; i < _samples.Count; i++)
            {
                if (_samples[i].Limit == _samples[i - 1].Limit || !Visible(_samples[i].Time)) continue;
                float x = X(_samples[i].Time);
                float y = AliveY(_samples[i].Limit, aliveMax);
                Triangle(painter, x, y, LimitColor);
            }
            Steps(painter, s => s.Alive, _ => true, v => AliveY(v, aliveMax), AliveColor, false);

            // A marker per group: a bar from the top of the chart, longer for bigger groups.
            for (int i = 0; i < _groups.Count; i++)
            {
                if (!Visible(_groups[i].Time)) continue;
                float x = X(_groups[i].Time);
                float length = Mathf.Clamp(_groups[i].Count / (float)aliveMax, 0.05f, 1f) * AliveHeight;
                Rect(painter, x - 1.5f, AliveTop + 14f, 3f, Mathf.Min(length, AliveHeight - 14f), _groups[i].Color);
            }
        }

        private void Steps(Painter2D painter, System.Func<Sample, float> value, System.Func<Sample, bool> shown,
            System.Func<float, float> toY, Color color, bool dashed)
        {
            painter.lineWidth = dashed ? 1.5f : 2f;
            painter.strokeColor = color;
            bool open = false;
            var previous = Vector2.zero;
            for (int i = 0; i < _samples.Count; i++)
            {
                var s = _samples[i];
                if (!Visible(s.Time) || !shown(s))
                {
                    open = false;
                    continue;
                }
                var point = new Vector2(X(s.Time), toY(value(s)));
                if (open)
                {
                    if (dashed)
                    {
                        // Hold the old value, then step: limits and prices change in jumps, not slopes.
                        Dash(painter, previous, new Vector2(point.x, previous.y));
                        if (!Mathf.Approximately(point.y, previous.y)) Dash(painter, new Vector2(point.x, previous.y), point);
                    }
                    else Segment(painter, previous, point, color, 2f);
                }
                previous = point;
                open = true;
            }
        }

        private static void Dash(Painter2D painter, Vector2 from, Vector2 to)
        {
            const float dash = 4f, gap = 3f;
            float length = Vector2.Distance(from, to);
            if (length < 0.5f) return;
            var direction = (to - from) / length;
            for (float d = 0f; d < length; d += dash + gap)
            {
                painter.BeginPath();
                painter.MoveTo(from + direction * d);
                painter.LineTo(from + direction * Mathf.Min(length, d + dash));
                painter.Stroke();
            }
        }

        private static void Segment(Painter2D painter, Vector2 from, Vector2 to, Color color, float width)
        {
            painter.lineWidth = width;
            painter.strokeColor = color;
            painter.BeginPath();
            painter.MoveTo(from);
            painter.LineTo(to);
            painter.Stroke();
        }

        private static void Rect(Painter2D painter, float x, float y, float width, float height, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(new Vector2(x, y));
            painter.LineTo(new Vector2(x + width, y));
            painter.LineTo(new Vector2(x + width, y + height));
            painter.LineTo(new Vector2(x, y + height));
            painter.ClosePath();
            painter.Fill();
        }

        private static void Triangle(Painter2D painter, float x, float y, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(new Vector2(x - 5f, y - 8f));
            painter.LineTo(new Vector2(x + 5f, y - 8f));
            painter.LineTo(new Vector2(x, y - 1f));
            painter.ClosePath();
            painter.Fill();
        }

        private void Box(Painter2D painter, float left, float right, float top, float height)
        {
            Rect(painter, left, top, right - left, height, GridColor);
        }
    }
}
