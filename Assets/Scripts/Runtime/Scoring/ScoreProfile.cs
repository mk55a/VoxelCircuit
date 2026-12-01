using CylinderShooter.Core.Scoring;
using UnityEngine;

namespace CylinderShooter.Scoring
{
    /// <summary>The scoring rules: how the bonus grows and how long it lasts. Kill scores are on each enemy definition.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Scoring/Score Profile")]
    public sealed class ScoreProfile : ScriptableObject, IScoreSettings
    {
        [Tooltip("Bonus added per kill. 0.01 = 1.00x, 1.01x, 1.02x... A shockwave that kills 50 adds 0.50 at once.")]
        [SerializeField, Min(0f)] private float _bonusPerKill = 0.01f;
        [Tooltip("Points are rounded to a multiple of this. 10 = the last digit is always 0 (50 x 1.10 = 55 gives 60).")]
        [SerializeField, Min(1)] private int _roundTo = 10;

        [Header("Keep time (seconds after the last kill; not shown on screen)")]
        [Tooltip("The bonus is green until this many seconds after the last kill.")]
        [SerializeField, Min(0f)] private float _greenSeconds = 5f;
        [Tooltip("Then yellow until this many seconds after the last kill.")]
        [SerializeField, Min(0f)] private float _yellowSeconds = 7f;
        [Tooltip("Then red and blinking until this many seconds, when it is lost and drops back to 1.00x.")]
        [SerializeField, Min(0.1f)] private float _keepSeconds = 10f;

        public float BonusPerKill => _bonusPerKill;
        public int RoundTo => _roundTo;
        public float GreenSeconds => _greenSeconds;
        public float YellowSeconds => Mathf.Max(_greenSeconds, _yellowSeconds);
        public float KeepSeconds => Mathf.Max(YellowSeconds, _keepSeconds);
    }
}
