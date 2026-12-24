using System;
using System.Globalization;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Hud
{
    /// <summary>
    /// The in-game HUD: the rolling score (top right) and the bonus (top centre). The look is in UI/Hud/Hud.uxml and
    /// Hud.uss; this only reads the score service and changes text, USS classes and the bonus's scale. Each digit is
    /// its own label set from ten cached strings, so the rolling score builds no new strings while it counts.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudView : MonoBehaviour
    {
        /// <summary>Digit labels in Hud.uxml are named digit-0 (ones) to digit-6 (millions).</summary>
        public const int DigitCount = 7;
        public const string DigitPrefix = "digit-";
        public const string BonusName = "bonus";
        public const string LivesName = "lives";
        private const string LivesPrefix = "LIVES x";

        private const string IdleClass = "bonus--idle";
        private const string BuildingClass = "bonus--building";
        private const string WarningClass = "bonus--warning";
        private const string CriticalClass = "bonus--critical";
        private const string BlinkOffClass = "bonus--blink-off";

        private static readonly string[] DigitText = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        private static readonly string[] LivesText = new string[10];

        [Tooltip("How the HUD rolls, bounces and blinks (Tuning/UI/HudProfile).")]
        [SerializeField] private HudProfile _profile;

        private readonly Label[] _digits = new Label[DigitCount];
        private readonly RollingCounter _roll = new RollingCounter();
        private readonly BounceTrain _bounce = new BounceTrain();
        private IScoreReadout _score;
        private ILivesReadout _lives;
        private Label _bonus;
        private Label _livesLabel;
        private Action<int> _onRaised;
        private Action _onLost;
        private Action _onSpent;
        private Action<int> _onLivesChanged;
        private BonusPhase _phase = (BonusPhase)(-1);
        private bool _blinkOff;
        private float _lastScale = 1f;

        void Awake()
        {
            if (_profile != null) return;
            Debug.LogError($"{nameof(HudView)}: Profile is empty: use Tuning/UI/HudProfile.", this);
            enabled = false;
        }

        void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _bonus = root?.Q<Label>(BonusName);
            for (int i = 0; i < DigitCount; i++) _digits[i] = root?.Q<Label>(DigitPrefix + i);
            if (_bonus == null || Array.IndexOf(_digits, null) >= 0)
            {
                Debug.LogError($"{nameof(HudView)}: the UI Document needs Source Asset = UI/Hud/Hud (labels " +
                               $"'{BonusName}' and '{DigitPrefix}0' to '{DigitPrefix}{DigitCount - 1}').", this);
                enabled = false;
                return;
            }
            if (!ServiceLocator.TryGet(out _score))
            {
                Debug.LogError($"{nameof(HudView)}: no score service. Add a Score Service to the scene and drag it into " +
                               "GameInstaller's 'Score' field (Cylinder Shooter > UI > Add HUD To Open Scene does both).", this);
                enabled = false;
                return;
            }
            _onRaised = HandleRaised;
            _onLost = HandleLost;
            _onSpent = ShowBonusText;
            _score.BonusRaised += _onRaised;
            _score.BonusLost += _onLost;
            _score.BonusSpent += _onSpent;
            ShowDigits(0);
            ShowBonusText();

            // Lives are optional: a scene without a player life simply hides them.
            _livesLabel = root.Q<Label>(LivesName);
            if (_livesLabel != null && ServiceLocator.TryGet(out _lives))
            {
                _onLivesChanged = ShowLives;
                _lives.LivesChanged += _onLivesChanged;
                ShowLives(_lives.Lives);
            }
            else if (_livesLabel != null)
            {
                _livesLabel.style.display = DisplayStyle.None;
            }
        }

        void OnDestroy()
        {
            if (_lives != null && _onLivesChanged != null) _lives.LivesChanged -= _onLivesChanged;
            if (_score == null) return;
            _score.BonusRaised -= _onRaised;
            _score.BonusLost -= _onLost;
            _score.BonusSpent -= _onSpent;
        }

        /// <summary>"LIVES x3". Strings for 0-9 lives are made once and reused.</summary>
        private void ShowLives(int lives)
        {
            if (lives < 0) lives = 0;
            if (lives >= LivesText.Length)
            {
                _livesLabel.text = LivesPrefix + lives;
                return;
            }
            _livesLabel.text = LivesText[lives] ??= LivesPrefix + lives;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _roll.SetTarget(_score.Score);
            if (_roll.Tick(dt, _profile.RollMinSpeed, _profile.RollCatchUp, _profile.RollStep)) ShowDigits(_roll.Shown);

            ShowPhase(_score.Phase);

            float scale = _bounce.Tick(dt, _profile.BounceSeconds, _profile.BounceAmount);
            if (!Mathf.Approximately(scale, _lastScale))
            {
                _lastScale = scale;
                _bonus.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
            }
        }

        private void HandleRaised(int steps)
        {
            ShowBonusText();
            _bounce.Add(steps, _profile.StepsPerBounce);
        }

        private void HandleLost()
        {
            ShowBonusText();
            _bounce.Clear();
        }

        /// <summary>Called only when the bonus changes, so the one string it builds is not made every frame.</summary>
        private void ShowBonusText() =>
            _bonus.text = _score.Bonus.ToString("0.00", CultureInfo.InvariantCulture) + "x";

        private void ShowDigits(long value)
        {
            int needed = 1;
            for (long rest = value / 10; rest > 0 && needed < DigitCount; rest /= 10) needed++;
            int shown = Mathf.Max(_profile.MinDigits, needed);
            long rest2 = value;
            for (int i = 0; i < DigitCount; i++)
            {
                var label = _digits[i];
                label.text = DigitText[(int)(rest2 % 10)];
                rest2 /= 10;
                var display = i < shown ? DisplayStyle.Flex : DisplayStyle.None;
                if (label.style.display != display) label.style.display = display;
            }
        }

        private void ShowPhase(BonusPhase phase)
        {
            if (phase != _phase)
            {
                _phase = phase;
                _bonus.EnableInClassList(IdleClass, phase == BonusPhase.Idle);
                _bonus.EnableInClassList(BuildingClass, phase == BonusPhase.Building);
                _bonus.EnableInClassList(WarningClass, phase == BonusPhase.Warning);
                _bonus.EnableInClassList(CriticalClass, phase == BonusPhase.Critical);
            }
            bool blinkOff = phase == BonusPhase.Critical &&
                            Mathf.FloorToInt(Time.unscaledTime * _profile.BlinksPerSecond * 2f) % 2 == 1;
            if (blinkOff == _blinkOff) return;
            _blinkOff = blinkOff;
            _bonus.EnableInClassList(BlinkOffClass, blinkOff);
        }
    }
}
