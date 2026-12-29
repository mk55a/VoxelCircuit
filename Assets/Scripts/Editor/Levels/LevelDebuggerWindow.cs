using System.Collections.Generic;
using System.Text;
using CylinderShooter.Core;
using CylinderShooter.Debugging;
using CylinderShooter.Enemies;
using CylinderShooter.Levels;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Play mode control of the running level: where it is, what the spawn director is doing (credits, plan, the
    /// player's lane and streak), and skip, finish, jump, restart, pause and spawn. Talks only to <see cref="IRunDebug"/>.
    /// Outside Play mode it offers to keep or revert director assets changed while playing.
    /// </summary>
    public sealed class LevelDebuggerWindow : EditorWindow
    {
        private const long RefreshMilliseconds = 100;
        private const int LogLines = 30;

        private readonly List<string> _log = new List<string>();
        private readonly List<Button> _jumpButtons = new List<Button>();
        private readonly List<Vector2Int> _jumpTargets = new List<Vector2Int>();
        private IRunDebug _debug;
        private VisualElement _playing;
        private VisualElement _changes;
        private VisualElement _compare;
        private VisualElement _jumpList;
        private DirectorGraph _graph;
        private Label _director;
        private Toggle _freezeCredits;
        private int _graphStage = -1;
        private int _graphWave = -1;
        private float _graphTime = -1f;
        private Label _notice;
        private Label _changesLabel;
        private Label _headline;
        private Label _status;
        private Label _logLabel;
        private Toggle _pause;
        private PopupField<EnemyDefinition> _enemyPicker;
        private PopupField<SituationDefinition> _situationPicker;
        private VisualElement _formationHolder;
        private PopupField<EnemyFormationOption> _formationPicker;
        private IntegerField _count;
        private Toggle _ignoreStageList;
        private Label _spawnMessage;
        private Slider _timeScale;

        [MenuItem("Cylinder Shooter/Debug/Level Debugger")]
        public static void Open() => GetWindow<LevelDebuggerWindow>("Level Debugger");

        public void CreateGUI()
        {
            rootVisualElement.Clear();
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(ProjectPaths.LevelDebuggerStyle);
            if (style != null) rootVisualElement.styleSheets.Add(style);

            var scroll = new ScrollView();
            scroll.AddToClassList("debugger");
            rootVisualElement.Add(scroll);

            _notice = AddLabel(scroll, "notice");
            BuildChanges(scroll);
            // Outside the play-only part: a run is worth comparing most when it is over.
            _compare = Row(scroll);
            _compare.Add(new Button(() => LevelPlanWindow.Compare(RunRecorder.Copy()))
            {
                text = "Compare this run with the plan",
                tooltip = "Draws the run (so far) over its difficulty mode in the Level Plan window."
            });
            _playing = new VisualElement();
            scroll.Add(_playing);
            BuildOverview();
            BuildTimeline();
            BuildDirector(Section(_playing, "Enemy spawning",
                "Push the director while it runs: credits, its planned group, earning on or off."));
            BuildStageAndWave();
            BuildRunAndTime(Section(_playing, "Run and time",
                "The whole run, the enemies on screen, and the clocks."));
            BuildSituations(Section(_playing, "Play a situation now",
                "Free and at full strength, with the enemies the running stage has switched on."));
            BuildSpawn(Section(_playing, "Spawn a group now",
                "Free, just off-screen, in the player's lane. Doesn't touch the director's credits or plan."));
            _logLabel = AddLabel(Section(_playing, "Log", "Newest first."), "log");

            rootVisualElement.schedule.Execute(Refresh).Every(RefreshMilliseconds);
            Refresh();
        }

        private void OnEnable() => EditorApplication.playModeStateChanged += HandlePlayModeChanged;

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeChanged;
            Bind(null);
        }

        private void HandlePlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                Time.timeScale = 1f;
                Bind(null);
            }
            if (_notice != null) Refresh();
        }

        private void BuildChanges(VisualElement parent)
        {
            _changes = new VisualElement();
            parent.Add(_changes);
            _changesLabel = AddLabel(_changes, "notice");
            var row = Row(_changes);
            row.Add(new Button(() => { DirectorTuningSnapshot.Keep(); Refresh(); }) { text = "Keep changes" });
            row.Add(new Button(() => { DirectorTuningSnapshot.Revert(); Refresh(); }) { text = "Revert changes" });
        }

        /// <summary>Where the run is (left) and the stages to jump to (right), side by side at the top.</summary>
        private void BuildOverview()
        {
            var overview = new VisualElement();
            overview.AddToClassList("overview");
            _playing.Add(overview);

            var where = new VisualElement();
            where.AddToClassList("overview-column");
            overview.Add(where);
            _headline = AddLabel(where, "headline");
            _status = AddLabel(where, "status");

            var jump = Section(overview, "Jump to", "Start any wave or stage now.");
            jump.AddToClassList("overview-column");
            _jumpList = new VisualElement();
            jump.Add(_jumpList);
        }

        private void BuildTimeline()
        {
            var timeline = Section(_playing, "Director timeline", "The whole run; restarting the run clears it.");
            _graph = new DirectorGraph();
            timeline.Add(_graph);
            _director = AddLabel(timeline, "status");
        }

        private void BuildDirector(VisualElement section)
        {
            var row = Row(section);
            row.Add(Director("Give 10 credits", d => { d.GiveCredits(10f); return true; }));
            row.Add(Director("Spawn plan now", d => d.SpawnPlanNow()));
            row.Add(Director("New plan", d => { d.NewPlan(); return true; }));
            _freezeCredits = new Toggle("Freeze credits") { tooltip = "Stop earning credits, to watch one moment." };
            _freezeCredits.RegisterValueChangedCallback(e =>
            {
                if (_debug?.Director != null) _debug.Director.FreezeCredits = e.newValue;
            });
            section.Add(_freezeCredits);
        }

        private Button Director(string text, System.Func<SpawnDirector, bool> command)
        {
            return new Button(() =>
            {
                var director = _debug?.Director;
                if (director == null) Log("This scene has no Enemy Spawner, so there is no director");
                else if (!command(director)) Log($"'{text}' isn't possible right now");
                Refresh();
            }) { text = text };
        }

        /// <summary>Stage and wave share one layout: Skip (move on, no rewards), Finish (as if the player did it), Restart.</summary>
        private void BuildStageAndWave()
        {
            var section = Section(_playing, "Stage and wave",
                "Skip = move on, no rewards.   Finish = end as if the player did it.   Restart = play it again.");
            var stage = Row(section);
            stage.Add(RowLabel("Stage"));
            stage.Add(Command("Skip stage", d => d.SkipStage()));
            stage.Add(Command("Finish stage", d => d.FinishStage()));
            stage.Add(Command("Restart stage", d => d.RestartStage()));

            var wave = Row(section);
            wave.Add(RowLabel("Wave"));
            wave.Add(Command("Skip wave", d => d.SkipWave()));
            wave.Add(Command("Finish wave", d => d.FinishWave()));
            // No restart of its own: jumping to the wave's first stage starts it again.
            wave.Add(Command("Restart wave", d => d.Run.State == RunState.Running && d.JumpTo(d.Run.WaveIndex, 0)));
        }

        private void BuildRunAndTime(VisualElement section)
        {
            var run = Row(section);
            run.Add(Command("Restart run", d => d.RestartRun()));
            run.Add(Command("Fail run", d => d.FailRun()));
            run.Add(Command("Clear enemies", d => { d.ClearEnemies(); return true; }));

            _pause = new Toggle("Pause level clock")
            {
                tooltip = "Stops the level's time. The game itself keeps running."
            };
            _pause.RegisterValueChangedCallback(e => { if (_debug != null) _debug.IsPaused = e.newValue; });
            section.Add(_pause);

            _timeScale = new Slider("Game speed", 0f, 4f) { value = 1f, showInputField = true };
            _timeScale.RegisterValueChangedCallback(e =>
            {
                if (EditorApplication.isPlaying) Time.timeScale = Mathf.Max(0f, e.newValue);
            });
            section.Add(_timeScale);
        }

        private void BuildSpawn(VisualElement section)
        {
            var enemies = new List<EnemyDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (enemy != null) enemies.Add(enemy);
            }
            if (enemies.Count == 0)
            {
                AddLabel(section, "status").text = "No enemy assets yet (Cylinder Shooter > Director > Create Spawn Test Level).";
                return;
            }
            _enemyPicker = new PopupField<EnemyDefinition>("Enemy", enemies, 0, e => e.DisplayName, e => e.DisplayName);
            _enemyPicker.RegisterValueChangedCallback(_ => BuildFormationPicker());
            section.Add(_enemyPicker);
            _formationHolder = new VisualElement();
            section.Add(_formationHolder);
            BuildFormationPicker();
            _count = new IntegerField("Count") { value = 8 };
            section.Add(_count);
            _ignoreStageList = new Toggle("Ignore the stage's enemy list")
            {
                tooltip = "Spawn it even where the stage doesn't switch this enemy on. The enemy's own limit and the " +
                          "level's limit still apply."
            };
            section.Add(_ignoreStageList);
            var row = Row(section);
            row.Add(new Button(SpawnSelected) { text = "Spawn" });
            _spawnMessage = AddLabel(section, "status");
        }

        private void BuildSituations(VisualElement section)
        {
            var situations = new List<SituationDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:SituationDefinition"))
            {
                var situation = AssetDatabase.LoadAssetAtPath<SituationDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (situation != null) situations.Add(situation);
            }
            if (situations.Count == 0)
            {
                AddLabel(section, "status").text =
                    "No situations yet (Cylinder Shooter > Director > Create Or Reset Situation Test Level).";
                return;
            }
            _situationPicker = new PopupField<SituationDefinition>("Situation", situations, 0, s => s.DisplayName, s => s.DisplayName);
            section.Add(_situationPicker);
            Row(section).Add(new Button(PlaySelectedSituation) { text = "Play now" });
        }

        private void PlaySelectedSituation()
        {
            var director = _debug?.Director;
            if (director == null || _situationPicker?.value == null) return;
            string problem = director.PlaySituation(_situationPicker.value);
            if (problem != null) Log($"'{_situationPicker.value.DisplayName}' can't play: {problem}");
            Refresh();
        }

        private void BuildFormationPicker()
        {
            _formationHolder.Clear();
            _formationPicker = null;
            var options = new List<EnemyFormationOption>();
            var enemy = _enemyPicker?.value;
            if (enemy != null)
                foreach (var option in enemy.FormationOptions)
                    if (option?.Formation != null) options.Add(option);
            if (options.Count == 0)
            {
                AddLabel(_formationHolder, "status").text = "This enemy has no formations (add some to its 'Formations').";
                return;
            }
            _formationPicker = new PopupField<EnemyFormationOption>("Formation", options, 0,
                o => o.DisplayName, o => o.DisplayName);
            _formationHolder.Add(_formationPicker);
        }

        private void SpawnSelected()
        {
            if (_debug == null || _enemyPicker?.value == null || _formationPicker?.value == null) return;
            var enemy = _enemyPicker.value;
            string problem = _debug.SpawnGroup(enemy, _formationPicker.value, Mathf.Max(1, _count.value),
                _ignoreStageList.value);
            string result = problem == null
                ? $"Spawned {_count.value} '{enemy.DisplayName}' in '{_formationPicker.value.DisplayName}'"
                : $"Not spawned: {problem}";
            _spawnMessage.text = result;
            Log(result);
        }

        private void Refresh()
        {
            IRunDebug current = null;
            if (EditorApplication.isPlaying) ServiceLocator.TryGet(out current);
            if (!ReferenceEquals(current, _debug)) Bind(current);

            SetVisible(_playing, _debug != null);
            SetVisible(_notice, _debug == null);
            SetVisible(_compare, RunRecorder.HasRun);
            RefreshChanges();
            if (_debug == null)
            {
                _notice.text = EditorApplication.isPlaying
                    ? "No level is running. The scene needs a Level Manager: stop Play, then use " +
                      "Cylinder Shooter > Director > Add Level Manager To Scene."
                    : "Press Play in a scene with a Level Manager.";
                return;
            }
            RefreshStatus();
        }

        private void RefreshChanges()
        {
            var changed = EditorApplication.isPlayingOrWillChangePlaymode ? null : DirectorTuningSnapshot.FindChanges();
            bool any = changed != null && changed.Count > 0;
            SetVisible(_changes, any);
            if (!any) return;
            var text = new StringBuilder("Director assets changed during Play:");
            foreach (string path in changed) text.Append("\n  ").Append(System.IO.Path.GetFileNameWithoutExtension(path));
            _changesLabel.text = text.ToString();
        }

        private void RefreshStatus()
        {
            var run = _debug.Run;
            var stage = run.CurrentStage;
            _headline.text = run.State == RunState.Running
                ? $"{run.Name}: wave {run.WaveIndex + 1}/{run.WaveCount} '{run.WaveName}'"
                : run.State == RunState.Ended ? $"{run.Name}: ended ({run.EndReason})" : $"{run.Name}: not started";

            var text = new StringBuilder();
            if (stage != null)
            {
                var settings = stage.Settings;
                text.Append($"Stage {run.CurrentWave.StageIndex + 1}/{run.CurrentWave.StageCount} '{settings.DisplayName}'\n");
                text.Append($"{stage.Elapsed:0.0} / {settings.Duration:0.0} s, ends: {Describe(stage)}\n");
            }
            text.Append($"Enemies alive {_debug.AliveEnemies}\n");
            text.Append($"Run time {run.RunTime:0.0} s");
            if (run.WasSkipped) text.Append(" (parts skipped, not a real playthrough)");
            _status.text = text.ToString();

            _pause.SetValueWithoutNotify(_debug.IsPaused);
            _timeScale.SetValueWithoutNotify(Time.timeScale);
            RefreshDirector(run, stage);
            int stageIndex = run.CurrentWave?.StageIndex ?? -1;
            for (int i = 0; i < _jumpButtons.Count; i++)
                _jumpButtons[i].EnableInClassList("jump-button--current", run.State == RunState.Running &&
                    _jumpTargets[i].x == run.WaveIndex && _jumpTargets[i].y == stageIndex);
        }

        private void RefreshDirector(LevelRunner run, StageRunner stage)
        {
            var director = _debug.Director;
            if (director == null)
            {
                _director.text = "No director: this scene has no Enemy Spawner (Cylinder Shooter > Director > Add Spawning To Scene).";
                return;
            }
            _freezeCredits.SetValueWithoutNotify(director.FreezeCredits);
            int waveIndex = run.WaveIndex;
            int stageIndex = run.CurrentWave?.StageIndex ?? -1;
            // As the mode plays it, not as designed: these are the numbers the director works with.
            var settings = director.Stage;
            if (settings != null && run.State == RunState.Running)
            {
                int limit = settings.MaxAlive > 0
                    ? Mathf.Min(settings.MaxAlive, director.MaxEnemiesAlive)
                    : director.MaxEnemiesAlive;
                float planCost = director.Plan.IsSet ? director.Plan.Cost : 0f;
                if (run.RunTime < _graphTime)
                {
                    // A restarted run: the graph starts over, so the first stage needs its mark again.
                    _graphWave = -1;
                    _graphStage = -1;
                }
                _graphTime = run.RunTime;
                _graph.AddSample(run.RunTime, director.Credits, settings.CreditCap, planCost, _debug.AliveEnemies,
                    limit, director.State);
                if (waveIndex != _graphWave || stageIndex != _graphStage)
                {
                    _graph.MarkStage(run.RunTime, settings.DisplayName);
                    _graphWave = waveIndex;
                    _graphStage = stageIndex;
                }
            }

            var text = new StringBuilder();
            text.Append($"Mode: {director.Difficulty?.DisplayName ?? "as designed"}\n");
            text.Append($"Credits {director.Credits:0.0}");
            if (settings != null && settings.CreditCap > 0f) text.Append($" / {settings.CreditCap:0}");
            text.Append($", earning {director.EarnRate:0.0}/s");
            if (director.IsHot) text.Append(" (HOT STREAK bonus)");
            if (settings != null && !Mathf.Approximately(settings.PressureAtStart, settings.PressureAtEnd))
                text.Append($", pressure {Mathf.Lerp(settings.PressureAtStart, settings.PressureAtEnd, stage.Progress) * 100f:0}%");
            text.Append($"\nDoing: {Describe(director)}");
            AppendSituation(text, director);
            var plan = director.Plan;
            if (plan.IsSet)
            {
                text.Append($"\nPlan: {plan.Count} {plan.Enemy.DisplayName} in {plan.Formation.DisplayName}, ");
                text.Append($"{plan.Cost:0.#} credits, {LaneName(plan.Lane)} lane, from the ");
                text.Append(plan.ScreenSide > 0 ? "right" : "left");
                if (plan.Entry != null && plan.Entry.Style == EntryStyle.AtDistance)
                    text.Append($", {plan.Entry.Distance:0} m away");
                text.Append($", waited {plan.Age:0.0} s");
            }
            var lanes = director.Lanes;
            int favourite = lanes.Favourite;
            text.Append($"\nPlayer: favourite lane {LaneName(favourite)} ({lanes.Share(favourite) * 100f:0}% of recent time), ");
            text.Append(settings is { StreakCounts: false }
                ? "no streak in this stage"
                : $"streak {director.Streak.Score:0.0} of {director.StreakGoal:0.0} credits killed lately");
            if (director.LastProblem != null) text.Append($"\nLast problem: {director.LastProblem}");
            _director.text = text.ToString();
        }

        private static void AppendSituation(StringBuilder text, SpawnDirector director)
        {
            var running = director.Situations.Current;
            if (running.Situation != null)
            {
                text.Append($"\nSituation: {Describe(running)}, ");
                text.Append(running.HasNext
                    ? $"{running.Handled} of {running.Groups.Count} groups sent"
                    : $"{director.Situations.Cleared * 100f:0}% cleared, {director.Situations.Age:0.0} s old");
            }
            if (director.UsesSituations && director.Situations.Planner.TooExpensive != null)
                text.Append($"\nWaiting for credits for: {director.Situations.Planner.TooExpensive.DisplayName}");
        }

        private static string Describe(SituationPlan plan) =>
            $"{plan.Situation.DisplayName} ({plan.Strength * 100f:0}% strong; left {plan.CostFrom(-1):0.#}, " +
            $"right {plan.CostFrom(1):0.#} credits)";

        private static string Describe(SpawnDirector director)
        {
            switch (director.State)
            {
                case DirectorState.Idle: return "nothing (no stage running)";
                case DirectorState.PlayerGone: return "waiting for the player's next ship";
                case DirectorState.StoppedBuying: return "stopped buying; waiting for the stage to be cleared";
                case DirectorState.NothingEnabled: return "nothing to buy: no enemy is on with a weight, formations and a cost";
                case DirectorState.StageFull: return "waiting for room (a limit is reached)";
                case DirectorState.TooExpensive: return "nothing affordable: the smallest group costs more than the credit cap";
                case DirectorState.Saving: return director.UsesSituations ? "saving for a situation" : "saving for the plan";
                case DirectorState.Watching: return "waiting until the situation is nearly cleared";
                case DirectorState.CoolingDown: return $"cooling down ({director.CooldownLeft:0.0} s)";
                case DirectorState.NoPlace: return "can afford the plan, looking for a free place";
                default: return "spawned a group";
            }
        }

        private static string LaneName(int lane) => lane <= 0 ? "bottom" : lane == 1 ? "middle" : "top";

        private static string Describe(StageRunner stage)
        {
            switch (stage.Settings.EndMode)
            {
                case StageEndMode.AllCleared: return $"all cleared (limit {Limit(stage):0} s)";
                case StageEndMode.TimeUpThenCleared: return $"time up, then cleared (limit {Limit(stage):0} s)";
                default: return "time up";
            }
        }

        private static float Limit(StageRunner stage) => Mathf.Max(stage.Settings.MaxDuration, stage.Settings.Duration);

        private void Bind(IRunDebug debug)
        {
            if (_debug != null)
            {
                var old = _debug.Run;
                old.RunStarted -= LogRunStarted;
                old.WaveStarted -= LogWaveStarted;
                old.StageStarted -= LogStageStarted;
                old.StageEnded -= LogStageEnded;
                old.WaveEnded -= LogWaveEnded;
                old.RunEnded -= LogRunEnded;
                if (_debug.Director != null)
                {
                    _debug.Director.GroupSpawned -= LogGroupSpawned;
                    _debug.Director.SituationStarted -= LogSituationStarted;
                }
            }
            _debug = debug;
            _log.Clear();
            if (_logLabel != null) _logLabel.text = string.Empty;
            BuildJumpList();
            if (_debug == null) return;
            var run = _debug.Run;
            run.RunStarted += LogRunStarted;
            run.WaveStarted += LogWaveStarted;
            run.StageStarted += LogStageStarted;
            run.StageEnded += LogStageEnded;
            run.WaveEnded += LogWaveEnded;
            run.RunEnded += LogRunEnded;
            if (_debug.Director != null)
            {
                _debug.Director.GroupSpawned += LogGroupSpawned;
                _debug.Director.SituationStarted += LogSituationStarted;
            }
            _graph?.Clear();
            _graphWave = -1;
            _graphStage = -1;
            _graphTime = -1f;
        }

        private void BuildJumpList()
        {
            if (_jumpList == null) return;
            _jumpList.Clear();
            _jumpButtons.Clear();
            _jumpTargets.Clear();
            if (_debug == null) return;
            var waves = _debug.Run.Waves;
            for (int w = 0; w < waves.Count; w++)
            {
                AddLabel(_jumpList, "status").text = $"{w + 1}. {waves[w].DisplayName}";
                if (waves[w] is IStagedWaveSettings staged)
                {
                    for (int s = 0; s < staged.Stages.Count; s++)
                        AddJump(w, s, $"{w + 1}.{s + 1}  {staged.Stages[s].DisplayName}");
                }
                else
                {
                    AddJump(w, 0, $"{w + 1}  Start wave");
                }
            }
        }

        private void AddJump(int wave, int stage, string text)
        {
            var button = Command(text, d => d.JumpTo(wave, stage));
            button.AddToClassList("jump-button");
            _jumpList.Add(button);
            _jumpButtons.Add(button);
            _jumpTargets.Add(new Vector2Int(wave, stage));
        }

        private Button Command(string text, System.Func<IRunDebug, bool> command)
        {
            return new Button(() =>
            {
                if (_debug == null) return;
                if (!command(_debug)) Log($"'{text}' isn't possible right now");
                Refresh();
            }) { text = text };
        }

        private void LogRunStarted() => Log("Run started");
        private void LogWaveStarted(WaveInfo wave) => Log($"Wave '{wave.Name}' started");
        private void LogStageStarted(StageInfo stage) => Log($"  Stage '{stage.Name}' started");

        private void LogSituationStarted(SituationPlan plan) => Log($"  > {Describe(plan)}");

        private void LogGroupSpawned(GroupPlan plan)
        {
            _graph?.MarkGroup(_debug != null ? _debug.Run.RunTime : 0f, plan.Count, plan.Enemy.DisplayName);
            Log($"    {plan.Count} {plan.Enemy.DisplayName} in {plan.Formation.DisplayName} ({plan.Cost:0.#} credits), " +
                $"{LaneName(plan.Lane)} lane, {(plan.ScreenSide > 0 ? "right" : "left")}");
        }
        private void LogStageEnded(StageInfo stage, EndReason reason) => Log($"  Stage '{stage.Name}' ended: {reason}");
        private void LogWaveEnded(WaveInfo wave, EndReason reason) => Log($"Wave '{wave.Name}' ended: {reason}");
        private void LogRunEnded(EndReason reason) => Log($"Run ended: {reason}");

        private void Log(string line)
        {
            _log.Insert(0, $"{(_debug != null ? _debug.Run.RunTime : 0f):0.0}s  {line}");
            if (_log.Count > LogLines) _log.RemoveAt(_log.Count - 1);
            if (_logLabel != null) _logLabel.text = string.Join("\n", _log);
        }

        /// <summary>A titled, spaced box of related controls, so the title is what you scan for.</summary>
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

        private static Label RowLabel(string text)
        {
            var label = new Label(text);
            label.AddToClassList("row-label");
            return label;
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

        private static void SetVisible(VisualElement element, bool visible) =>
            element.EnableInClassList("hidden", !visible);
    }
}
