using UnityEngine;

namespace CylinderShooter.Hud
{
    /// <summary>How the HUD presents the score: how fast the number rolls and how the bonus grows, bounces and blinks, and how the icons react.</summary>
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
        [Tooltip("Text size with no bonus (X) and with a full-size bonus (Y), in pixels on a 1920 x 1080 screen.")]
        [SerializeField] private Vector2 _bonusSize = new Vector2(60f, 122f);
        [Tooltip("The bonus at which the text has its full size. 2 = at 2.00x.")]
        [SerializeField, Min(1.01f)] private float _fullSizeAt = 2f;

        [Header("Icons")]
        [Tooltip("Seconds the health icon is red after losing a ship.")]
        [SerializeField, Min(0.05f)] private float _hurtSeconds = 0.7f;
        [Tooltip("How much bigger the health icon jumps then. 0.35 = 35% bigger.")]
        [SerializeField, Range(0f, 1f)] private float _hurtPop = 0.35f;
        [Tooltip("Seconds the shockwave icon opens and closes when one is used or earned.")]
        [SerializeField, Min(0.05f)] private float _waveSeconds = 0.6f;
        [Tooltip("How far its two halves move apart, in pixels.")]
        [SerializeField, Min(0f)] private float _waveSpread = 9f;
        [Tooltip("How far it shakes when the button is pressed with none left, in pixels.")]
        [SerializeField, Min(0f)] private float _refusedShake = 7f;

        public int RollStep => _rollStep;
        public float RollMinSpeed => _rollMinSpeed;
        public float RollCatchUp => _rollCatchUp;
        public int MinDigits => _minDigits;
        public int StepsPerBounce => _stepsPerBounce;
        public float BounceSeconds => _bounceSeconds;
        public float BounceAmount => _bounceAmount;
        public float BlinksPerSecond => _blinksPerSecond;
        public float HurtSeconds => _hurtSeconds;
        public float HurtPop => _hurtPop;
        public float WaveSeconds => _waveSeconds;
        public float WaveSpread => _waveSpread;
        public float RefusedShake => _refusedShake;

        /// <summary>Text size for a bonus of this value (1.0 = none).</summary>
        public float BonusSizeAt(double bonus) =>
            Mathf.Lerp(_bonusSize.x, _bonusSize.y, Mathf.InverseLerp(1f, _fullSizeAt, (float)bonus));
    }
}
