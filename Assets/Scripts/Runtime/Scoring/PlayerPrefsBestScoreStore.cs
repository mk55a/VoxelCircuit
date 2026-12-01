using CylinderShooter.Core.Scoring;
using UnityEngine;

namespace CylinderShooter.Scoring
{
    /// <summary>
    /// Keeps best scores on the player's machine with PlayerPrefs (the registry on Windows). Stored as text, because
    /// PlayerPrefs has no 64-bit number type.
    /// </summary>
    public sealed class PlayerPrefsBestScoreStore : IBestScoreStore
    {
        public long Load(string key) => long.TryParse(PlayerPrefs.GetString(key, "0"), out long value) ? value : 0;

        public void Save(string key, long score)
        {
            PlayerPrefs.SetString(key, score.ToString(System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }
    }
}
