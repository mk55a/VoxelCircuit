using System;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Hud
{
    /// <summary>
    /// The in-game HUD: ships and shockwaves (top left, <see cref="StockView"/>), the bonus (top centre,
    /// <see cref="BonusView"/>) and the rolling score (top right). The look is in UI/Hud/Hud.uxml and Hud.uss; this only
    /// reads the services. Each digit is its own label set from ten cached strings, so the rolling score builds no new
    /// strings while it counts.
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
        public const string LivesBoxName = "lives-box";
        public const string LivesIconName = "lives-icon";
        public const string WavesName = "shockwaves";
        public const string WavesBoxName = "shockwaves-box";
        public const string WavesIconName = "shockwaves-icon";

        private static readonly string[] DigitText = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        [Tooltip("How the HUD rolls, grows, bounces and blinks (Tuning/UI/HudProfile).")]
        [SerializeField] private HudProfile _profile;

        private readonly Label[] _digits = new Label[DigitCount];
        private readonly RollingCounter _roll = new RollingCounter();
        private IScoreReadout _score;
        private VisualElement _root;
        private BonusView _bonus;
        private StockView _stock;

        void Awake()
        {
            if (_profile != null) return;
            Debug.LogError($"{nameof(HudView)}: Profile is empty: use Tuning/UI/HudProfile.", this);
            enabled = false;
        }

        void Start()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            var bonus = _root?.Q<Label>(BonusName);
            for (int i = 0; i < DigitCount; i++) _digits[i] = _root?.Q<Label>(DigitPrefix + i);
            if (bonus == null || Array.IndexOf(_digits, null) >= 0)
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
            ShowDigits(0);
            _bonus = new BonusView(bonus, _profile, _score);

            // Optional: a scene without a player life or a shockwave stock simply doesn't show them.
            ServiceLocator.TryGet(out ILivesReadout lives);
            ServiceLocator.TryGet(out IShockwaveReadout waves);
            _stock = new StockView(_root, _profile, lives, waves);
        }

        void OnDestroy()
        {
            _bonus?.Dispose();
            _stock?.Dispose();
        }

        /// <summary>Hides the whole HUD, for example behind the game over screen.</summary>
        public void SetVisible(bool visible)
        {
            if (_root != null) _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _roll.SetTarget(_score.Score);
            if (_roll.Tick(dt, _profile.RollMinSpeed, _profile.RollCatchUp, _profile.RollStep)) ShowDigits(_roll.Shown);
            _bonus.Tick(dt);
            _stock.Tick(dt);
        }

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
    }
}
