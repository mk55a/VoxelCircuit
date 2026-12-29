using System;
using System.Collections.Generic;
using System.Diagnostics;
using CylinderShooter.Core;
using CylinderShooter.Levels;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Plays a level many times in every mode, a few milliseconds per editor frame, so the editor never freezes. On the
    /// main thread because the level assets are Unity objects, which other threads may not read.
    /// </summary>
    public sealed class LevelPlanJob
    {
        private readonly LevelSimulator[] _simulators;
        private readonly TensionCurveBuilder[] _builders;
        private readonly TensionCurve[] _curves;
        private readonly int _runs;
        private int _done;

        public LevelPlanJob(LevelDefinition level, IReadOnlyList<DifficultyProfile> modes, IEnemyLifetimes lifetimes, int runs)
        {
            _runs = Math.Max(1, runs);
            _simulators = new LevelSimulator[modes.Count];
            _builders = new TensionCurveBuilder[modes.Count];
            _curves = new TensionCurve[modes.Count];
            for (int i = 0; i < modes.Count; i++)
            {
                _simulators[i] = new LevelSimulator(level, level, modes[i], lifetimes);
                _builders[i] = new TensionCurveBuilder();
            }
        }

        public bool IsDone => _done >= _runs * _simulators.Length;
        public float Progress => _simulators.Length > 0 ? _done / (float)(_runs * _simulators.Length) : 1f;

        /// <summary>One curve per mode, in the order the modes were given. Only once <see cref="IsDone"/>.</summary>
        public IReadOnlyList<TensionCurve> Curves => _curves;

        /// <summary>Plays runs until the time is used up, at least one.</summary>
        public void Work(float milliseconds)
        {
            var clock = Stopwatch.StartNew();
            while (!IsDone)
            {
                int mode = _done / _runs;
                // The same seeds every time: a line that moved, moved because of the design and not because of luck.
                _builders[mode].Add(_simulators[mode].Play(_done % _runs));
                _done++;
                if (_done % _runs == 0) _curves[mode] = _builders[mode].Build();
                if (clock.Elapsed.TotalMilliseconds >= milliseconds) return;
            }
        }
    }
}
