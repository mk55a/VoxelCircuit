using UnityEngine;

namespace CylinderShooter.Core
{
    public interface ISpawnInSettings
    {
        /// <summary>Seconds an enemy that comes alone takes to form.</summary>
        float Duration { get; }

        /// <summary>Seconds each member of a formation takes to form.</summary>
        float FormationMemberDuration { get; }

        /// <summary>Seconds between one member of a formation starting to form and the next.</summary>
        float FormationInterval { get; }

        /// <summary>Longest time, in seconds, a whole formation takes. Bigger ones shorten the interval to fit.</summary>
        float FormationMaxTime { get; }

        /// <summary>Metres the player must be from every member before the group wakes up.</summary>
        float SafeDistance { get; }

        /// <summary>Longest time, in seconds, a formed group waits for the player to move away.</summary>
        float MaxWait { get; }
    }

    /// <summary>
    /// The timing of enemies that are materialising. One alone just forms. A formation forms one member after another, and
    /// wakes up together once the last has formed and the player isn't on top of it.
    /// </summary>
    public static class SpawnInTimeline
    {
        /// <summary>0 = nothing there yet, 1 = just formed; above 1 it is formed and waiting for the others.</summary>
        public static float Progress(ISpawnInSettings settings, float elapsed, int member, int count)
        {
            float start = Interval(settings, count) * member;
            float duration = MemberTime(settings, count);
            if (duration <= 0f) return elapsed >= start ? 1f : 0f;
            return Mathf.Max(0f, (elapsed - start) / duration);
        }

        /// <summary>Seconds from the start until every member of a group has formed.</summary>
        public static float FormTime(ISpawnInSettings settings, int count) =>
            MemberTime(settings, count) + Interval(settings, count) * (count - 1);

        private static float MemberTime(ISpawnInSettings settings, int count) =>
            count > 1 ? settings.FormationMemberDuration : settings.Duration;

        private static float Interval(ISpawnInSettings settings, int count)
        {
            if (count <= 1) return 0f;
            float longest = Mathf.Max(0f, settings.FormationMaxTime - settings.FormationMemberDuration) / (count - 1);
            return Mathf.Min(settings.FormationInterval, longest);
        }

        public static bool IsReady(ISpawnInSettings settings, float elapsed, int count, float nearestToPlayer)
        {
            float formed = FormTime(settings, count);
            if (elapsed < formed) return false;
            return nearestToPlayer >= settings.SafeDistance || elapsed >= formed + settings.MaxWait;
        }
    }

    /// <summary>Enemies that are still materialising. They can't be hit yet, but a stage has to know about them.</summary>
    public interface IFormingEnemies
    {
        int FormingCount { get; }

        /// <summary>Removes them all, when the arena is cleared.</summary>
        void CancelForming();
    }
}
