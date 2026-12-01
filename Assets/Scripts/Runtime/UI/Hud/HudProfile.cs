using UnityEngine;

namespace CylinderShooter.Hud
{
    /// <summary>How the HUD presents the score: how fast the number rolls and how the bonus bounces and blinks.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/UI/Hud Profile")]
    public sealed class HudProfile : ScriptableObject
    {
        [Header("Score roll")]
        [Tooltip("The shown score moves in steps of this many points (10 = it counts 0, 10, 20...).")]
        [SerializeField, Min(1)] private int _rollStep = 10;
        [Tooltip("Slowest roll, in points per second (used when the shown score is only a little behind).")]
        [SerializeField, Min(1f)] private float _rollMinSpeed = 100f;
        [Tooltip("How fast the roll catches up: points per second = how far behind x this. 4 = a gap of 1000 rolls at " +
                 "4000 points per second at first, then slows down as it closes.")]
        [SerializeField, Min(0f)] private float _rollCatchUp = 4f;
        [Tooltip("Digits always shown, with leading zeros (5 = 00000). Bigger scores show more digits.")]
        [SerializeField, Range(1, 7)] private int _minDigits = 5;

        [Header("Bonus")]
        [Tooltip("Bonus steps per bounce. 2 = a rise of 0.20x (20 kills) bounces 10 times; a single kill always bounces once.")]
        [SerializeField, Min(1)] private int _stepsPerBounce = 2;
        [Tooltip("Seconds one bounce takes (grow and shrink back).")]
        [SerializeField, Min(0.02f)] private float _bounceSeconds = 0.16f;
        [Tooltip("How much bigger the text gets at the top of a bounce. 0.35 = 35% bigger.")]
        [SerializeField, Range(0f, 1f)] private float _bounceAmount = 0.35f;
        [Tooltip("Blinks per second while the bonus is red (about to be lost).")]
        [SerializeField, Min(0.5f)] private float _blinksPerSecond = 4f;

        public int RollStep => _rollStep;
        public float RollMinSpeed => _rollMinSpeed;
        public float RollCatchUp => _rollCatchUp;
        public int MinDigits => _minDigits;
        public int StepsPerBounce => _stepsPerBounce;
        public float BounceSeconds => _bounceSeconds;
        public float BounceAmount => _bounceAmount;
        public float BlinksPerSecond => _blinksPerSecond;
    }
}
