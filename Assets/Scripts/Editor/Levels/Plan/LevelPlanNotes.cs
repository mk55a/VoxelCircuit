using System.Collections.Generic;
using CylinderShooter.Core;
using CylinderShooter.Levels;

namespace CylinderShooter.Editor
{
    /// <summary>What a designer would want to be told about a plan, but can't easily read off the curve.</summary>
    public static class LevelPlanNotes
    {
        private const float EndsEarly = 0.7f;
        private const float OftenTimedOut = 0.25f;

        public static void Collect(LevelDefinition level, TensionCurve curve, string mode, List<string> into)
        {
            for (int w = 0; w < level.Waves.Count; w++)
            {
                if (!(level.Waves[w] is IStagedWaveSettings wave)) continue;
                for (int s = 0; s < wave.Stages.Count; s++)
                {
                    var stage = wave.Stages[s];
                    var played = curve.Find(w, s);
                    if (played == null) continue;
                    string name = $"{mode}: {stage.DisplayName}";
                    if (played.Seconds < stage.Duration * EndsEarly)
                        into.Add($"{name} lasts about {played.Seconds:0} s instead of {stage.Duration:0} s, because it ends as " +
                                 "soon as everything is destroyed (End Mode: All Cleared).");
                    if (played.TimedOutShare > OftenTimedOut)
                        into.Add($"{name} is not cleared in time in {played.TimedOutShare * 100f:0}% of runs: its Max Duration " +
                                 $"({stage.MaxDuration:0} s) ends it.");
                    for (int i = 0; i < played.Rare.Count; i++)
                        into.Add($"{name} hardly ever sends a {played.Rare[i]}, although it is on (fewer than 1 run in 5).");
                }
            }
        }
    }
}
