using System;
using System.Collections.Generic;
using System.Text;
using CylinderShooter.Core;
using CylinderShooter.Enemies;
using CylinderShooter.Levels;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// A level's tension before anybody plays it: one curve per difficulty mode, redrawn when a stage, wave, cost or mode
    /// changes. A real run can be drawn over the mode it was played in (Compare, in the Level Debugger).
    /// </summary>
    public sealed class LevelPlanWindow : EditorWindow
    {
        private const double CheckInterval = 0.5;
        private const float WorkMilliseconds = 8f;
        private const float WorkMillisecondsInPlay = 2f;

        // Told apart by colour-blind people too, on the editor's dark grey (checked, dev log).
        private static readonly Color[] ModeColors =
        {
            new Color32(0x19, 0x9e, 0x70, 0xff), new Color32(0x39, 0x87, 0xe5, 0xff), new Color32(0xd5, 0x51, 0x81, 0xff)
        };
        private static readonly Color BeforeColor = new Color(1f, 1f, 1f, 0.45f);
        private static readonly Color RunColor = Color.white;

        /// <summary>A mode with the curves worked out for it. Saved with the window, so they survive entering Play.</summary>
        [Serializable]
        private sealed class ModePlan
        {
            public DifficultyProfile Mode;
            public TensionCurve Now;
            public TensionCurve Before;
            public string Name => Mode != null ? Mode.DisplayName : "As designed";
        }

        [SerializeField] private LevelDefinition _level;
        [SerializeField] private List<ModePlan> _plans = new List<ModePlan>();
        [SerializeField] private int _chosen;
        [SerializeField] private RecordedRun _run;
        [SerializeField] private bool _hasRun;
        [SerializeField] private string _planned;

        private LevelPlanProfile _profile;
        private TensionCurve _runCurve;
        private LevelPlanJob _job;
        private string _jobKey;
        private string _seenKey;
        private double _nextCheck;
        private ObjectField _levelField;
        private Label _status;
        private TensionChart _chart;
        private VisualElement _legend;
        private VisualElement _table;
        private VisualElement _runBox;
        private Label _runLabel;
        private Label _notes;
        private VisualElement _lifetimes;
        private Button _measured;

        [MenuItem("Cylinder Shooter/Director/Level Plan")]
        public static LevelPlanWindow Open()
        {
            var window = GetWindow<LevelPlanWindow>("Level Plan");
            window.minSize = new Vector2(480f, 320f);
            return window;
        }

        /// <summary>Opens the window with this run drawn over the mode it was played in.</summary>
        public static void Compare(RecordedRun run)
        {
            if (run != null) Open().SetRun(run);
        }

        /// <summary>True while curves are being worked out.</summary>
        public bool IsWorking => _job != null;
        public TensionChart Chart => _chart;

        public void SetRun(RecordedRun run)
        {
            _run = run;
            _hasRun = true;
            _runCurve = null;
            if (run.Level != _level) SetLevel(run.Level);
            FindModes();
            _chosen = Mathf.Max(0, _plans.FindIndex(p => p.Mode == run.Mode));
            Redraw();
        }

        public void SetLevel(LevelDefinition level)
        {
            if (_level == level) return;
            _level = level;
            _plans.Clear();
            _planned = null;
            _job = null;
            if (_hasRun && _run.Level != level) _hasRun = false;
            _levelField?.SetValueWithoutNotify(level);
            FindModes();
            BuildLifetimes();
            Redraw();
        }

        public void CreateGUI()
        {
            _profile = DirectorSetup.LoadOrCreate<LevelPlanProfile>(ProjectPaths.LevelPlanProfile, out bool created);
            if (created) AssetDatabase.SaveAssets();
            if (_level == null) _level = FindLevel();
            FindModes();

            rootVisualElement.Clear();
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(ProjectPaths.LevelDebuggerStyle);
            if (style != null) rootVisualElement.styleSheets.Add(style);
            var scroll = new ScrollView();
            scroll.AddToClassList("debugger");
            rootVisualElement.Add(scroll);

            _levelField = new ObjectField("Level") { objectType = typeof(LevelDefinition), allowSceneObjects = false, value = _level };
            _levelField.RegisterValueChangedCallback(e => SetLevel(e.newValue as LevelDefinition));
            scroll.Add(_levelField);
            _status = AddLabel(scroll, "section-hint");

            var plan = Section(scroll, "Tension", "What the enemies on screen cost together. Click a mode to see its range and its line from before.");
            _legend = new VisualElement();
            _legend.AddToClassList("graph-legend");
            plan.Add(_legend);
            _chart = new TensionChart();
            plan.Add(_chart);
            var row = Row(plan);
            row.Add(new Button(KeepAsBefore)
            {
                text = "Start comparing from here",
                tooltip = "Makes the curves as they are now the grey 'before' line. Changes after this show as the difference."
            });
            _table = new VisualElement();
            plan.Add(_table);

            _runBox = Section(scroll, "Your run", null);
            _runLabel = AddLabel(_runBox, "status");
            Row(_runBox).Add(new Button(() => { _hasRun = false; Redraw(); }) { text = "Remove this run" });

            _notes = AddLabel(Section(scroll, "Worth a look", null), "status");

            var guess = Section(scroll, "Seconds an enemy lives",
                "The plan has no player, so it has to be told how fast enemies are destroyed. These are guesses until you " +
                "compare a real run and take over its times.");
            _lifetimes = new VisualElement();
            guess.Add(_lifetimes);
            _measured = new Button(UseMeasured) { text = "Use the times of my run" };
            Row(guess).Add(_measured);
            BuildLifetimes();
            Redraw();
        }

        private void OnFocus() => _nextCheck = 0;

        private void Update()
        {
            if (_chart == null || _level == null || _profile == null) return;
            if (EditorApplication.timeSinceStartup >= _nextCheck)
            {
                _nextCheck = EditorApplication.timeSinceStartup + CheckInterval;
                Check();
            }
            if (_job == null) return;
            _job.Work(EditorApplication.isPlaying ? WorkMillisecondsInPlay : WorkMilliseconds);
            if (_job.IsDone) Finish();
            else _status.text = $"Working it out... {_job.Progress * 100f:0}%";
        }

        /// <summary>Starts over when anything the plan depends on is different, and has been left alone for a moment.</summary>
        private void Check()
        {
            FindModes();
            string key = Key();
            bool settled = key == _seenKey;
            _seenKey = key;
            if (!settled || key == (_job != null ? _jobKey : _planned)) return;
            if (!_level.Validate(out string reason))
            {
                _job = null;
                _status.text = reason;
                return;
            }
            _jobKey = key;
            _job = new LevelPlanJob(_level, _plans.ConvertAll(p => p.Mode), _profile, _profile.Runs);
        }

        private void Finish()
        {
            for (int i = 0; i < _plans.Count && i < _job.Curves.Count; i++)
            {
                _plans[i].Now = _job.Curves[i];
                if (!HasStages(_plans[i].Before)) _plans[i].Before = _plans[i].Now;
            }
            _planned = _jobKey;
            _job = null;
            Redraw();
        }

        private void KeepAsBefore()
        {
            foreach (var plan in _plans) plan.Before = plan.Now;
            Redraw();
        }

        /// <summary>Everything the plan reads, as one text. Reading beats listening: undo and revert are noticed too.</summary>
        private string Key()
        {
            var text = new StringBuilder();
            var enemies = new List<EnemyDefinition>();
            _level.CollectEnemies(enemies);
            Append(text, _level);
            if (_level.CostTable != null) Append(text, _level.CostTable);
            foreach (var wave in _level.Waves)
            {
                if (!(wave is WaveDefinition definition) || definition == null) continue;
                Append(text, definition);
                foreach (var stage in definition.StageDefinitions)
                    if (stage != null) Append(text, stage);
            }
            foreach (var enemy in enemies) Append(text, enemy);
            foreach (var plan in _plans)
                if (plan.Mode != null) Append(text, plan.Mode);
            Append(text, _profile);
            return Hash128.Compute(text.ToString()).ToString();
        }

        private static void Append(StringBuilder text, Object asset) => text.Append(EditorJsonUtility.ToJson(asset));

        /// <summary>
        /// The modes in the project, easiest first. Without any, the level as designed; also when the compared run was
        /// played without one.
        /// </summary>
        private void FindModes()
        {
            var modes = new List<DifficultyProfile>();
            foreach (string guid in AssetDatabase.FindAssets("t:DifficultyProfile"))
            {
                var mode = AssetDatabase.LoadAssetAtPath<DifficultyProfile>(AssetDatabase.GUIDToAssetPath(guid));
                if (mode != null) modes.Add(mode);
            }
            modes.Sort((a, b) => a.Income.CompareTo(b.Income));
            if (modes.Count == 0 || (_hasRun && _run.Mode == null)) modes.Add(null);

            bool same = modes.Count == _plans.Count;
            for (int i = 0; same && i < modes.Count; i++) same = _plans[i].Mode == modes[i];
            if (same) return;
            var old = new List<ModePlan>(_plans);
            var chosen = _chosen < old.Count ? old[_chosen].Mode : null;
            _plans.Clear();
            foreach (var mode in modes) _plans.Add(old.Find(p => p.Mode == mode) ?? new ModePlan { Mode = mode });
            // At first the middle one: with three modes, the level as it was designed.
            _chosen = old.Count > 0 ? Mathf.Max(0, _plans.FindIndex(p => p.Mode == chosen)) : _plans.Count / 2;
            _planned = null;
            Redraw();
        }

        /// <summary>The level of the open scene, otherwise any level there is.</summary>
        private static LevelDefinition FindLevel()
        {
            var manager = Object.FindFirstObjectByType<LevelManager>();
            if (manager != null && manager.Level != null) return manager.Level;
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinition"))
                return AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            return null;
        }

        // Unity fills empty saved fields with empty objects, so "no curve" can be null or a curve without stages.
        private static bool HasStages(TensionCurve curve) => curve?.Stages != null && curve.Stages.Count > 0;

        private static Color ColorOf(int mode) => ModeColors[Mathf.Min(mode, ModeColors.Length - 1)];

        private bool ShowsBefore(ModePlan plan)
        {
            if (!HasStages(plan.Now) || !HasStages(plan.Before)) return false;
            if (plan.Now.Stages.Count != plan.Before.Stages.Count) return true;
            for (int s = 0; s < plan.Now.Stages.Count; s++)
                for (int i = 0; i < TensionCurve.Points; i++)
                    if (Mathf.Abs(plan.Now.Stages[s].Average[i] - plan.Before.Stages[s].Average[i]) > 0.01f) return true;
            return false;
        }

        // Drawing -----------------------------------------------------------------------------------------------

        private void Redraw()
        {
            if (_chart == null) return;
            if (_hasRun && _runCurve == null)
            {
                var builder = new TensionCurveBuilder();
                builder.Add(_run.Tension);
                _runCurve = builder.Build();
            }

            var lines = new List<TensionChart.Line>();
            _legend.Clear();
            var chosen = _chosen < _plans.Count ? _plans[_chosen] : null;
            if (chosen != null && ShowsBefore(chosen))
            {
                lines.Add(new TensionChart.Line { Name = $"{chosen.Name} before", Curve = chosen.Before, Color = BeforeColor, Dashed = true });
            }
            for (int i = 0; i < _plans.Count; i++)
            {
                var color = ColorOf(i);
                bool isChosen = i == _chosen;
                int index = i;
                AddKey(color, _plans[i].Name, isChosen, () => { _chosen = index; Redraw(); });
                if (!HasStages(_plans[i].Now)) continue;
                // With a run on top, the other modes step back: the run is about one mode.
                if (_hasRun && !isChosen) color.a = 0.35f;
                lines.Add(new TensionChart.Line { Name = _plans[i].Name, Curve = _plans[i].Now, Color = color, Range = isChosen });
            }
            if (lines.Count > 0 && lines[0].Dashed) AddKey(BeforeColor, "before your changes (dashed)", false, null);
            if (_hasRun)
            {
                lines.Add(new TensionChart.Line { Name = "Your run", Curve = _runCurve, Color = RunColor, Width = 2.5f });
                AddKey(RunColor, "your run", false, null);
            }
            _legend.Add(new Label("Shaded: 8 of 10 runs stay in here."));
            _chart.Show(_level, lines);

            BuildTable();
            _runBox.EnableInClassList("hidden", !_hasRun);
            if (_hasRun) _runLabel.text = DescribeRun();
            _measured.SetEnabled(_hasRun);
            RefreshNotes();
            RefreshMeasured();
            if (_job == null)
                _status.text = _level == null
                    ? "Choose a level."
                    : HasStages(chosen?.Now)
                        ? $"The game's own director, played {_profile.Runs} times per mode. The stand-in player never loses a ship."
                        : string.Empty;
        }

        private void AddKey(Color color, string text, bool chosen, Action clicked)
        {
            var key = new VisualElement();
            key.AddToClassList("graph-key");
            var swatch = new VisualElement();
            swatch.AddToClassList("graph-swatch");
            swatch.style.backgroundColor = color;
            key.Add(swatch);
            key.Add(new Label(text));
            if (clicked != null)
            {
                key.AddToClassList("mode-key");
                key.EnableInClassList("mode-key--chosen", chosen);
                key.RegisterCallback<ClickEvent>(_ => clicked());
            }
            _legend.Add(key);
        }

        private void BuildTable()
        {
            _table.Clear();
            if (_level == null || !_level.Validate(out _)) return;
            var header = TableRow("table-header");
            Cell(header, "Average tension (seconds)");
            foreach (var plan in _plans) Cell(header, plan.Name);
            if (_hasRun) Cell(header, "Your run");
            for (int w = 0; w < _level.Waves.Count; w++)
            {
                if (!(_level.Waves[w] is IStagedWaveSettings wave)) continue;
                for (int s = 0; s < wave.Stages.Count; s++)
                {
                    var row = TableRow("table-row");
                    Cell(row, $"{w + 1}.{s + 1}  {wave.Stages[s].DisplayName}");
                    foreach (var plan in _plans) Cell(row, Describe(HasStages(plan.Now) ? plan.Now.Find(w, s) : null));
                    if (_hasRun) Cell(row, Describe(_runCurve.Find(w, s)));
                }
            }
        }

        private static string Describe(StageCurve stage) =>
            stage == null || stage.Mean < 0f ? "-" : $"{stage.Mean:0}  ({stage.Seconds:0} s)";

        /// <summary>How much of the run stayed inside the range of its mode: the plan fits the player, or it doesn't.</summary>
        private string DescribeRun()
        {
            var plan = _chosen < _plans.Count && _plans[_chosen].Mode == _run.Mode ? _plans[_chosen] : null;
            if (plan == null || !HasStages(plan.Now)) return _run.Summary + ".";
            int below = 0, above = 0, all = 0;
            foreach (var played in _runCurve.Stages)
            {
                var planned = plan.Now.Find(played.Wave, played.Stage);
                if (planned == null) continue;
                for (int i = 0; i < TensionCurve.Points; i++)
                {
                    if (played.Average[i] < 0f || planned.Average[i] < 0f) continue;
                    all++;
                    if (played.Average[i] > planned.High[i]) above++;
                    else if (played.Average[i] < planned.Low[i]) below++;
                }
            }
            if (all == 0) return _run.Summary + ".";
            return $"{_run.Summary}.\nInside the planned range {100f * (all - below - above) / all:0}% of the time, above it " +
                   $"{100f * above / all:0}%, below it {100f * below / all:0}%.";
        }

        private void RefreshNotes()
        {
            var notes = new List<string>();
            if (_level != null && _level.Validate(out _))
            {
                foreach (var plan in _plans)
                {
                    _level.CollectWarnings(notes, plan.Mode);
                    if (HasStages(plan.Now)) LevelPlanNotes.Collect(_level, plan.Now, plan.Name, notes);
                }
            }
            _notes.text = notes.Count > 0 ? string.Join("\n", notes) : "Nothing stands out.";
        }

        // Lifetimes ---------------------------------------------------------------------------------------------

        private void BuildLifetimes()
        {
            if (_lifetimes == null) return;
            _lifetimes.Clear();
            if (_level == null) return;
            var enemies = new List<EnemyDefinition>();
            _level.CollectEnemies(enemies);
            foreach (var enemy in enemies)
            {
                var row = new VisualElement { userData = enemy };
                row.AddToClassList("graph-legend");
                var field = new FloatField(enemy.DisplayName) { value = _profile.SecondsAlive(enemy), isDelayed = true };
                field.AddToClassList("lifetime-field");
                field.RegisterValueChangedCallback(e =>
                {
                    Undo.RecordObject(_profile, "Change enemy lifetime");
                    _profile.SetLifetime(enemy, e.newValue);
                    EditorUtility.SetDirty(_profile);
                    field.SetValueWithoutNotify(_profile.SecondsAlive(enemy));
                });
                row.Add(field);
                row.Add(new Label());
                _lifetimes.Add(row);
            }
        }

        private void RefreshMeasured()
        {
            foreach (var row in _lifetimes.Children())
            {
                float seconds = Measured((EnemyDefinition)row.userData);
                ((Label)row[1]).text = !_hasRun ? string.Empty : seconds > 0f ? $"your run: {seconds:0.0} s" : "your run: none came";
            }
        }

        private float Measured(EnemyDefinition enemy)
        {
            if (!_hasRun) return 0f;
            foreach (var tally in _run.Tension.Enemies)
                if (tally.Name == enemy.DisplayName) return tally.Lifetime;
            return 0f;
        }

        private void UseMeasured()
        {
            Undo.RecordObject(_profile, "Use measured enemy lifetimes");
            foreach (var row in _lifetimes.Children())
            {
                var enemy = (EnemyDefinition)row.userData;
                float seconds = Measured(enemy);
                if (seconds > 0f) _profile.SetLifetime(enemy, Mathf.Round(seconds * 10f) / 10f);
            }
            EditorUtility.SetDirty(_profile);
            BuildLifetimes();
            RefreshMeasured();
        }

        // Small pieces ------------------------------------------------------------------------------------------

        private VisualElement TableRow(string className)
        {
            var row = new VisualElement();
            row.AddToClassList("table-line");
            row.AddToClassList(className);
            _table.Add(row);
            return row;
        }

        private static void Cell(VisualElement row, string text)
        {
            var cell = new Label(text);
            cell.AddToClassList("table-cell");
            row.Add(cell);
        }

        private static VisualElement Section(VisualElement parent, string title, string hint)
        {
            var section = new VisualElement();
            section.AddToClassList("section");
            var label = new Label(title);
            label.AddToClassList("section-title");
            section.Add(label);
            if (!string.IsNullOrEmpty(hint)) AddLabel(section, "section-hint").text = hint;
            parent.Add(section);
            return section;
        }

        private static Label AddLabel(VisualElement parent, string className)
        {
            var label = new Label();
            label.AddToClassList(className);
            parent.Add(label);
            return label;
        }

        private static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            parent.Add(row);
            return row;
        }
    }
}
