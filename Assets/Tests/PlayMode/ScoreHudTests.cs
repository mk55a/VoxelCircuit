using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
using CylinderShooter.Hud;
using CylinderShooter.Scoring;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CylinderShooter.Tests
{
    /// <summary>The score service with fake kills and hits, and the HUD reading it.</summary>
    public sealed class ScoreHudTests
    {
        private sealed class FakeKills : IKillReport
        {
            public event Action<int, DestructionCause> EnemyKilled;
            public void Kill(int score, DestructionCause cause = DestructionCause.Shot) => EnemyKilled?.Invoke(score, cause);
        }

        private sealed class FakePlayer : IPlayerWatch
        {
            public float Height => 0f;
            public float FacingSign => 1f;
            public bool IsPresent => true;
            public event Action Hit;
            public void GetHit() => Hit?.Invoke();
        }

        private readonly List<Object> _created = new List<Object>();
        private readonly FakeKills _kills = new FakeKills();
        private readonly FakePlayer _player = new FakePlayer();
        private ScoreService _score;
        private ScoreProfile _profile;
        private int _raisedSteps;
        private int _lost;

        [SetUp]
        public void SetUp()
        {
            _raisedSteps = 0;   // NUnit reuses this object for every test
            _lost = 0;
            var go = Track(new GameObject("Score"));
            go.SetActive(false);
            _score = go.AddComponent<ScoreService>();
            _profile = Track(ScriptableObject.CreateInstance<ScoreProfile>());
            Set(_score, "_profile", _profile);
            go.SetActive(true);
            _score.Initialize(_kills, _player);
            _score.BonusRaised += steps => _raisedSteps += steps;
            _score.BonusLost += () => _lost++;
        }

        [TearDown]
        public void TearDown()
        {
            ServiceLocator.Unregister<IScoreReadout>(_score);
            for (int i = _created.Count - 1; i >= 0; i--)
                if (_created[i] != null) Object.Destroy(_created[i]);
            _created.Clear();
        }

        [UnityTest]
        public IEnumerator ShotKills_Score_AndRaiseTheBonusOncePerFrame()
        {
            for (int i = 0; i < 20; i++) _kills.Kill(50);
            yield return null;
            Assert.AreEqual(1000, _score.Score);
            Assert.AreEqual(1.20, _score.Bonus, 1e-9);
            Assert.AreEqual(20, _raisedSteps, "one rise of 20 steps");
            Assert.AreEqual(BonusPhase.Building, _score.Phase);
        }

        /// <summary>The real scene's order: GameInstaller (order -100) initializes the service before its Awake runs.</summary>
        [UnityTest]
        public IEnumerator InitializedBeforeItsAwake_StillScores()
        {
            var go = Track(new GameObject("Score (early)"));
            go.SetActive(false);
            var early = go.AddComponent<ScoreService>();
            Set(early, "_profile", _profile);
            var kills = new FakeKills();
            early.Initialize(kills, _player);   // before Awake, like GameInstaller does
            go.SetActive(true);
            kills.Kill(50);
            yield return null;
            Assert.AreEqual(50, early.Score);
            Assert.AreEqual(1.01, early.Bonus, 1e-9);
        }

        [UnityTest]
        public IEnumerator Crashes_AndSelfDetonations_DoNotScore()
        {
            _kills.Kill(50, DestructionCause.Contact);
            _kills.Kill(100, DestructionCause.Self);
            yield return null;
            Assert.AreEqual(0, _score.Score);
            Assert.AreEqual(1.0, _score.Bonus);
        }

        [UnityTest]
        public IEnumerator TheBonus_ScalesLaterKills_RoundedToTen()
        {
            for (int i = 0; i < 10; i++) _kills.Kill(50);
            yield return null;
            _kills.Kill(50);   // 50 x 1.10 = 55, rounds to 60
            yield return null;
            Assert.AreEqual(560, _score.Score);
        }

        [UnityTest]
        public IEnumerator GettingHit_DropsTheBonusToOne_ButKeepsTheScore()
        {
            _kills.Kill(50);
            yield return null;
            _player.GetHit();
            Assert.AreEqual(1.0, _score.Bonus);
            Assert.AreEqual(50, _score.Score);
            Assert.AreEqual(1, _lost);
        }

        [UnityTest]
        public IEnumerator TheHud_RollsTheScore_AndColoursTheBonus()
        {
            ServiceLocator.Register<IScoreReadout>(_score);
            var hudProfile = Track(ScriptableObject.CreateInstance<HudProfile>());
            var panel = Track(ScriptableObject.CreateInstance<PanelSettings>());
            panel.targetTexture = Track(new RenderTexture(64, 64, 0));
            var hudObject = Track(new GameObject("HUD"));
            hudObject.SetActive(false);
            var document = hudObject.AddComponent<UIDocument>();
            document.panelSettings = panel;
            var view = hudObject.AddComponent<HudView>();
            Set(view, "_profile", hudProfile);
            hudObject.SetActive(true);

            var root = document.rootVisualElement;
            var bonus = new Label { name = HudView.BonusName };
            root.Add(bonus);
            var digits = new Label[HudView.DigitCount];
            for (int i = 0; i < digits.Length; i++) root.Add(digits[i] = new Label { name = HudView.DigitPrefix + i });
            yield return null;   // HudView.Start finds the labels

            Assert.AreEqual("1.00x", bonus.text);
            Assert.IsTrue(bonus.ClassListContains("bonus--idle"));
            Assert.AreEqual(DisplayStyle.None, digits[5].style.display.value, "5 digits shown at 0");

            _kills.Kill(200);
            yield return null;   // score updates in LateUpdate
            yield return null;
            Assert.AreEqual("1.01x", bonus.text);
            Assert.IsTrue(bonus.ClassListContains("bonus--building"));
            yield return new WaitForSecondsRealtime(2f);
            Assert.AreEqual("2", digits[2].text, "200 rolled in");
            Assert.AreEqual("0", digits[1].text);
        }

        private T Track<T>(T thing) where T : Object
        {
            _created.Add(thing);
            return thing;
        }

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    }
}
