using System;
using CylinderShooter.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Hud
{
    /// <summary>
    /// The top-left corner: the ships and the shockwaves the player has left, one icon and one number each. A lost ship
    /// flashes red and jumps; a used or earned shockwave opens its icon; an empty stock is dim and shakes when asked.
    /// </summary>
    internal sealed class StockView
    {
        private const string HurtClass = "stock--hurt";
        private const string EmptyClass = "stock--empty";
        private static readonly string[] Numbers = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        private readonly HudProfile _profile;
        private readonly VisualElement _lifeBox;
        private readonly VisualElement _lifeIcon;
        private readonly Label _lifeNumber;
        private readonly VisualElement _waveBox;
        private readonly ShockwaveIcon _waveIcon;
        private readonly Label _waveNumber;
        private readonly ILivesReadout _lives;
        private readonly IShockwaveReadout _waves;
        private int _shownLives;
        private float _hurt;        // 1 just after it happened, down to 0
        private float _waved;
        private float _refused;

        /// <summary>Either readout may be null: a scene without it doesn't show that pair.</summary>
        public StockView(VisualElement root, HudProfile profile, ILivesReadout lives, IShockwaveReadout waves)
        {
            _profile = profile;
            _lifeBox = root.Q(HudView.LivesBoxName);
            _lifeIcon = root.Q(HudView.LivesIconName);
            _lifeNumber = root.Q<Label>(HudView.LivesName);
            _waveBox = root.Q(HudView.WavesBoxName);
            _waveIcon = root.Q<ShockwaveIcon>(HudView.WavesIconName);
            _waveNumber = root.Q<Label>(HudView.WavesName);

            bool showLives = lives != null && _lifeBox != null && _lifeIcon != null && _lifeNumber != null;
            bool showWaves = waves != null && _waveBox != null && _waveIcon != null && _waveNumber != null;
            if (_lifeBox != null && !showLives) _lifeBox.style.display = DisplayStyle.None;
            if (_waveBox != null && !showWaves) _waveBox.style.display = DisplayStyle.None;
            if (showLives)
            {
                _lives = lives;
                _lives.LivesChanged += ShowLives;
                _shownLives = _lives.Lives;
                ShowLives(_lives.Lives);
            }
            if (!showWaves) return;
            _waves = waves;
            _waves.Used += HandleWave;
            _waves.Gained += HandleWave;
            _waves.Refused += HandleRefused;
            ShowWaves();
        }

        public void Dispose()
        {
            if (_lives != null) _lives.LivesChanged -= ShowLives;
            if (_waves == null) return;
            _waves.Used -= HandleWave;
            _waves.Gained -= HandleWave;
            _waves.Refused -= HandleRefused;
        }

        public void Tick(float deltaTime)
        {
            if (_hurt > 0f)
            {
                _hurt = Mathf.Max(0f, _hurt - deltaTime / _profile.HurtSeconds);
                float scale = 1f + _profile.HurtPop * _hurt;
                _lifeIcon.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
                if (_hurt <= 0f) _lifeBox.RemoveFromClassList(HurtClass);
            }
            if (_waved > 0f)
            {
                _waved = Mathf.Max(0f, _waved - deltaTime / _profile.WaveSeconds);
                _waveIcon.Spread = Mathf.Sin(Mathf.PI * _waved) * _profile.WaveSpread;
            }
            if (_refused > 0f)
            {
                _refused = Mathf.Max(0f, _refused - deltaTime * 3f);
                _waveBox.style.translate = new StyleTranslate(new Translate(Mathf.Sin(_refused * 18f) * _refused * _profile.RefusedShake, 0f));
            }
        }

        private void ShowLives(int lives)
        {
            if (lives < _shownLives)
            {
                _hurt = 1f;
                _lifeBox.AddToClassList(HurtClass);
            }
            _shownLives = lives;
            _lifeNumber.text = NumberText(lives);
        }

        private void HandleWave()
        {
            _waved = 1f;
            ShowWaves();
        }

        private void HandleRefused() => _refused = 1f;

        private void ShowWaves()
        {
            _waveNumber.text = NumberText(_waves.Count);
            _waveBox.EnableInClassList(EmptyClass, _waves.Count == 0);
        }

        private static string NumberText(int value) =>
            value >= 0 && value < Numbers.Length ? Numbers[value] : Math.Max(0, value).ToString();
    }
}
