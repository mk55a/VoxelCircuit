using System;
using CylinderShooter.Core;
using CylinderShooter.Debugging;
using CylinderShooter.Levels;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CylinderShooter.Editor
{
    /// <summary>A run somebody really played, with the level and mode it was played in.</summary>
    [Serializable]
    public sealed class RecordedRun
    {
        [SerializeField] private LevelDefinition _level;
        [SerializeField] private DifficultyProfile _mode;
        [SerializeField] private TensionRun _tension;
        [SerializeField] private string _summary;

        public RecordedRun(LevelDefinition level, DifficultyProfile mode, TensionRun tension, string summary)
        {
            _level = level;
            _mode = mode;
            // A copy: the run may still be going on, and the picture must not change under the designer's eyes.
            _tension = JsonUtility.FromJson<TensionRun>(JsonUtility.ToJson(tension));
            _summary = summary;
        }

        public LevelDefinition Level => _level;

        /// <summary>Null = the level was played as designed, without a mode.</summary>
        public DifficultyProfile Mode => _mode;
        public TensionRun Tension => _tension;
        public string Summary => _summary;
    }

    /// <summary>
    /// Records every run played in the editor, whether or not a window is open, so a run can be compared after it is over.
    /// Ten looks a second; keeps only the last run.
    /// </summary>
    [InitializeOnLoad]
    public static class RunRecorder
    {
        private const double Interval = 0.1;

        private static IRunDebug _debug;
        private static LevelManager _manager;
        private static LevelDefinition _level;
        private static DifficultyProfile _mode;
        private static TensionRecorder _recorder;
        private static double _next;
        private static float _seconds;
        private static string _ending;
        private static bool _skipped;
        private static int _strangers;

        static RunRecorder() => EditorApplication.update += Update;

        public static bool HasRun => _recorder != null && _level != null && _recorder.Run.Stages.Count > 0;

        /// <summary>The last run, or what has been played of it so far. Null when nothing was played since Unity started.</summary>
        public static RecordedRun Copy()
        {
            if (!HasRun) return null;
            return new RecordedRun(_level, _mode, _recorder.Run,
                $"Your run on {(_mode != null ? _mode.DisplayName : "no mode (as designed)")}, {DateTime.Now:HH:mm}: " +
                $"{_seconds:0} s, {_ending}{(_skipped ? ", parts skipped" : string.Empty)}" +
                (_strangers > 0
                    ? $". Up to {_strangers} enemies were not sent by the director (placed in the scene, or spawned by a test tool): " +
                      "they are not in this line, but a stage that waits for a clear waits for them too"
                    : string.Empty));
        }

        private static void Update()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + Interval;
            if (!ServiceLocator.TryGet(out IRunDebug debug) || debug.Director == null) return;
            if (!ReferenceEquals(debug, _debug)) Follow(debug);
            if (_manager == null) return;
            _recorder.Sample();
            _seconds = debug.Run.RunTime;
            _strangers = Mathf.Max(_strangers, debug.AliveEnemies - debug.Director.Census.TotalAlive);
            _skipped = debug.Run.WasSkipped;
            _ending = debug.Run.State == RunState.Ended ? debug.Run.EndReason.ToString().ToLowerInvariant() : "not finished";
        }

        private static void Follow(IRunDebug debug)
        {
            _recorder?.Dispose();
            _debug = debug;
            _strangers = 0;
            _manager = Object.FindFirstObjectByType<LevelManager>();
            _level = _manager != null ? _manager.Level : null;
            _mode = _manager != null ? _manager.Difficulty : null;
            _recorder = new TensionRecorder(debug.Run, debug.Director);
        }
    }
}
