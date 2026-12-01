using System;

namespace CylinderShooter.Core.Scoring
{
    /// <summary>Where best scores are kept between plays (PlayerPrefs in the game, memory in tests).</summary>
    public interface IBestScoreStore
    {
        long Load(string key);
        void Save(string key, long score);
    }

    /// <summary>
    /// Best score per level. At the end of a run it compares the run's score with the stored best, saves the new best
    /// if it was beaten, and says whether it was.
    /// </summary>
    public sealed class BestScoreBook
    {
        private readonly IBestScoreStore _store;

        public BestScoreBook(IBestScoreStore store) => _store = store ?? throw new ArgumentNullException(nameof(store));

        public long Best(string level) => Math.Max(0, _store.Load(Key(level)));

        /// <summary>Records a finished run. Returns true when it is a new best (a score of 0 never is).</summary>
        public bool Record(string level, long score, out long best)
        {
            best = Best(level);
            if (score <= best) return false;
            best = score;
            _store.Save(Key(level), score);
            return true;
        }

        public static string Key(string level) => "BestScore." + (level ?? "");
    }
}
