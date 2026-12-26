using System;
using System.Globalization;
using CylinderShooter.Core.Scoring;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Hud
{
    /// <summary>
    /// The bonus, top centre. It grows with its value, bounces with every kill, turns green, yellow and blinking
    /// red as its time runs out, and goes back to a small white 1.00x when it is lost.
    /// </summary>
    internal sealed class BonusView
    {
        private const string IdleClass = "bonus--idle";
        private const string BuildingClass = "bonus--building";
        private const string WarningClass = "bonus--warning";
        private const string CriticalClass = "bonus--critical";
        private const string BlinkOffClass = "bonus--blink-off";

        private readonly Label _label;
        private readonly HudProfile _profile;
        private readonly IScoreReadout _score;
        private readonly BounceTrain _bounce = new BounceTrain();
        private BonusPhase _phase = (BonusPhase)(-1);
        private bool _blinkOff;
        private float _lastScale = 1f;

        public BonusView(Label label, HudProfile profile, IScoreReadout score)
        {
            _label = label;
            _profile = profile;
            _score = score;
            _score.BonusRaised += HandleRaised;
            _score.BonusLost += HandleLost;
            _score.BonusSpent += ShowText;
            ShowText();
        }

        public void Dispose()
        {
            _score.BonusRaised -= HandleRaised;
            _score.BonusLost -= HandleLost;
            _score.BonusSpent -= ShowText;
        }

        public void Tick(float deltaTime)
        {
            ShowPhase(_score.Phase);

            float scale = _bounce.Tick(deltaTime, _profile.BounceSeconds, _profile.BounceAmount);
            if (!Mathf.Approximately(scale, _lastScale))
            {
                _lastScale = scale;
                _label.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
            }
        }

        private void HandleRaised(int steps)
        {
            ShowText();
            _bounce.Add(steps, _profile.StepsPerBounce);
        }

        private void HandleLost()
        {
            ShowText();
            _bounce.Clear();
        }

        /// <summary>Called only when the bonus changes, so the one string it builds is not made every frame.</summary>
        private void ShowText()
        {
            double bonus = _score.Bonus;
            _label.text = bonus.ToString("0.00", CultureInfo.InvariantCulture) + "x";
            _label.style.fontSize = Mathf.Round(_profile.BonusSizeAt(bonus));
        }

        private void ShowPhase(BonusPhase phase)
        {
            if (phase != _phase)
            {
                _phase = phase;
                _label.EnableInClassList(IdleClass, phase == BonusPhase.Idle);
                _label.EnableInClassList(BuildingClass, phase == BonusPhase.Building);
                _label.EnableInClassList(WarningClass, phase == BonusPhase.Warning);
                _label.EnableInClassList(CriticalClass, phase == BonusPhase.Critical);
            }
            bool blinkOff = phase == BonusPhase.Critical &&
                            Mathf.FloorToInt(Time.unscaledTime * _profile.BlinksPerSecond * 2f) % 2 == 1;
            if (blinkOff == _blinkOff) return;
            _blinkOff = blinkOff;
            _label.EnableInClassList(BlinkOffClass, blinkOff);
        }
    }
}
