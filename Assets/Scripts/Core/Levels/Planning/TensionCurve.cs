using System;
using System.Collections.Generic;
using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>One stage of a <see cref="TensionCurve"/>.</summary>
    [Serializable]
    public sealed class StageCurve
    {
        [SerializeField] private int _wave;
        [SerializeField] private int _stage;
        [SerializeField] private float _seconds;
        [SerializeField] private float _timedOut;
        [SerializeField] private float[] _average;
        [SerializeField] private float[] _low;
        [SerializeField] private float[] _high;
        [SerializeField] private List<string> _rare;

        public StageCurve(int wave, int stage, float seconds, float timedOut, float[] average, float[] low, float[] high,
            List<string> rare)
        {
            _wave = wave;
            _stage = stage;
            _seconds = seconds;
            _timedOut = timedOut;
            _average = average;
            _low = low;
            _high = high;
            _rare = rare;
        }

        public int Wave => _wave;
        public int Stage => _stage;

        /// <summary>Average seconds the stage really lasted.</summary>
        public float Seconds => _seconds;

        /// <summary>0 to 1: how often it only ended because of its Max Duration.</summary>
        public float TimedOutShare => _timedOut;

        /// <summary>Enemies the stage may send, but that came in few of the runs.</summary>
        public IReadOnlyList<string> Rare => _rare;

        /// <summary>Average tension at each of <see cref="TensionCurve.Points"/> points; negative = not played.</summary>
        public IReadOnlyList<float> Average => _average;

        /// <summary>One run in ten is below this.</summary>
        public IReadOnlyList<float> Low => _low;

        /// <summary>One run in ten is above this.</summary>
        public IReadOnlyList<float> High => _high;

        /// <summary>Average over the played part of the stage, or negative when none of it was played.</summary>
        public float Mean
        {
            get
            {
                float sum = 0f;
                int count = 0;
                for (int i = 0; i < _average.Length; i++)
                {
                    if (_average[i] < 0f) continue;
                    sum += _average[i];
                    count++;
                }
                return count > 0 ? sum / count : TensionCurve.NotPlayed;
            }
        }
    }

    /// <summary>
    /// The tension of a level over many runs: the average, and the range most runs stay in. Runs are lined up stage by
    /// stage, not second by second, because a stage that waits for a clear lasts longer in one run than in another.
    /// </summary>
    [Serializable]
    public sealed class TensionCurve
    {
        /// <summary>Points per stage, the first at its start and the last at its end.</summary>
        public const int Points = 49;
        public const float NotPlayed = -1f;

        [SerializeField] private List<StageCurve> _stages;

        public TensionCurve(List<StageCurve> stages) => _stages = stages;

        public IReadOnlyList<StageCurve> Stages => _stages;

        public StageCurve Find(int wave, int stage)
        {
            for (int i = 0; i < _stages.Count; i++)
                if (_stages[i].Wave == wave && _stages[i].Stage == stage) return _stages[i];
            return null;
        }
    }

    /// <summary>Collects runs and turns them into one <see cref="TensionCurve"/>.</summary>
    public sealed class TensionCurveBuilder
    {
        private const float RareShare = 0.2f;

        private readonly List<Slot> _slots = new List<Slot>();

        private sealed class Slot
        {
            public int Wave, Stage, Runs, TimedOut;
            public float Seconds;
            public readonly List<float>[] Values = new List<float>[TensionCurve.Points];
            public readonly Dictionary<string, int> Seen = new Dictionary<string, int>();
        }

        public void Add(TensionRun run)
        {
            for (int s = 0; s < run.Stages.Count; s++)
            {
                var trace = run.Stages[s];
                var slot = SlotFor(trace.Wave, trace.Stage);
                slot.Runs++;
                slot.Seconds += trace.Seconds;
                if (trace.TimedOut) slot.TimedOut++;
                for (int i = 0; i < TensionCurve.Points; i++)
                    if (trace.TryAt(i / (TensionCurve.Points - 1f), out float tension)) slot.Values[i].Add(tension);
                for (int i = 0; i < trace.Allowed.Count; i++)
                {
                    slot.Seen.TryGetValue(trace.Allowed[i], out int seen);
                    slot.Seen[trace.Allowed[i]] = seen + (Contains(trace.Appeared, trace.Allowed[i]) ? 1 : 0);
                }
            }
        }

        public TensionCurve Build()
        {
            var stages = new List<StageCurve>();
            foreach (var slot in _slots)
            {
                var average = new float[TensionCurve.Points];
                var low = new float[TensionCurve.Points];
                var high = new float[TensionCurve.Points];
                for (int i = 0; i < TensionCurve.Points; i++)
                {
                    var values = slot.Values[i];
                    if (values.Count == 0)
                    {
                        average[i] = low[i] = high[i] = TensionCurve.NotPlayed;
                        continue;
                    }
                    values.Sort();
                    float sum = 0f;
                    for (int v = 0; v < values.Count; v++) sum += values[v];
                    average[i] = sum / values.Count;
                    low[i] = values[Mathf.RoundToInt((values.Count - 1) * 0.1f)];
                    high[i] = values[Mathf.RoundToInt((values.Count - 1) * 0.9f)];
                }
                var rare = new List<string>();
                foreach (var seen in slot.Seen)
                    if (seen.Value < slot.Runs * RareShare) rare.Add(seen.Key);
                stages.Add(new StageCurve(slot.Wave, slot.Stage, slot.Seconds / slot.Runs,
                    slot.TimedOut / (float)slot.Runs, average, low, high, rare));
            }
            return new TensionCurve(stages);
        }

        private Slot SlotFor(int wave, int stage)
        {
            for (int i = 0; i < _slots.Count; i++)
                if (_slots[i].Wave == wave && _slots[i].Stage == stage) return _slots[i];
            var slot = new Slot { Wave = wave, Stage = stage };
            for (int i = 0; i < slot.Values.Length; i++) slot.Values[i] = new List<float>();
            _slots.Add(slot);
            return slot;
        }

        private static bool Contains(IReadOnlyList<string> names, string name)
        {
            for (int i = 0; i < names.Count; i++)
                if (names[i] == name) return true;
            return false;
        }
    }
}
