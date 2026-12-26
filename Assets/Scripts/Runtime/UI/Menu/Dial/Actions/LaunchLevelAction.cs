using System.Globalization;
using CylinderShooter.Core.Scoring;
using CylinderShooter.Scoring;
using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>Starts a level, and shows the best score made in it.</summary>
    public sealed class LaunchLevelAction : MonoBehaviour, IDialAction, IDialDetail
    {
        [Tooltip("Scene name as listed in File > Build Profiles > Scene List, e.g. GameDirector.")]
        [SerializeField] private string _sceneName = "";
        [Tooltip("The line under the level's name. {0} is the best score.")]
        [SerializeField] private string _bestText = "Best {0}";
        [Tooltip("The same line before the level has been played.")]
        [SerializeField] private string _noScoreText = "Not played yet";

        private readonly BestScoreBook _scores = new BestScoreBook(new PlayerPrefsBestScoreStore());

        public string Detail
        {
            get
            {
                long best = _scores.Best(_sceneName);
                return best > 0
                    ? string.Format(CultureInfo.InvariantCulture, _bestText, best.ToString("N0", CultureInfo.InvariantCulture))
                    : _noScoreText;
            }
        }

        private void Awake()
        {
            if (!string.IsNullOrEmpty(_sceneName) && Application.CanStreamedLevelBeLoaded(_sceneName)) return;
            Debug.LogError($"{nameof(LaunchLevelAction)} on '{name}' cannot load scene '{_sceneName}': type a scene name " +
                           "that is in File > Build Profiles > Scene List into 'Scene Name'.", this);
            enabled = false;
        }

        public void Run(IDialNavigator navigator)
        {
            if (enabled) navigator.Launch(_sceneName);
        }
    }
}
