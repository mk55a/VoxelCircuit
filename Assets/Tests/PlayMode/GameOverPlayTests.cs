using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CylinderShooter.Combat;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
using CylinderShooter.GameOver;
using CylinderShooter.Hud;
using CylinderShooter.Scoring;
using CylinderShooter.Ship;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CylinderShooter.Tests
{
    /// <summary>The real HUD and game over prefabs, the shockwave stock and the ship's shockwave button.</summary>
    public sealed class GameOverPlayTests
    {
        private sealed class FakeKills : IKillReport
        {
            public event Action<int, DestructionCause> EnemyKilled;
            public void Kill(DestructionCause cause) => EnemyKilled?.Invoke(50, cause);
        }

        private sealed class FakeEmitter : IShockwaveEmitter
        {
            public int Fired;
            public bool IsActive { get; set; }
            public event Action Triggered { add { } remove { } }
            public event Action Released { add { } remove { } }
            public event Action Finished { add { } remove { } }
            public bool TryTrigger(CylinderPosition origin) { Fired++; return true; }
        }

        private sealed class Button : MonoBehaviour, IShockwaveInput
        {
            public bool Pressed;
            public bool ConsumeShockwave() { bool was = Pressed; Pressed = false; return was; }
        }

        private readonly List<Object> _created = new List<Object>();
        private readonly FakeKills _kills = new FakeKills();
        private string _bestKey;

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
            ServiceLocator.Register(Load<CylinderConfig>("Tuning/World/CylinderConfig.asset"));
            _bestKey = BestScoreBook.Key(SceneManager.GetActiveScene().name);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            for (int i = _created.Count - 1; i >= 0; i--)
                if (_created[i] != null) Object.DestroyImmediate(_created[i]);
            _created.Clear();
            ServiceLocator.Clear();
            PlayerPrefs.DeleteKey(_bestKey);    // the test scene's own best score, never a level's
        }

        [UnityTest]
        public IEnumerator Stock_LimitsTheButton_AndOnlyThePlayersKillsRefillIt()
        {
            var stock = Stock();
            var emitter = new FakeEmitter();
            ServiceLocator.Register<IShockwaveEmitter>(emitter);
            ServiceLocator.Register<IShockwaveStock>(stock);
            int refused = 0;
            stock.Refused += () => refused++;
            var ship = Ship();
            var button = ship.gameObject.AddComponent<Button>();
            var go = Track(new GameObject("Special move"));
            go.SetActive(false);
            var move = go.AddComponent<PlayerShockwave>();
            Set(move, "_ship", ship);
            Set(move, "_input", button);
            go.SetActive(true);
            yield return null;

            button.Pressed = true;
            yield return null;
            emitter.IsActive = true;
            button.Pressed = true;
            yield return null;
            Assert.AreEqual(1, emitter.Fired);
            Assert.AreEqual(1, stock.Count, "a press during a running wave costs nothing");
            emitter.IsActive = false;
            for (int i = 0; i < 2; i++)
            {
                button.Pressed = true;
                yield return null;
            }
            Assert.AreEqual(2, emitter.Fired, "started with 2, so the third press has none left");
            Assert.AreEqual(1, refused);

            for (int i = 0; i < 100; i++) _kills.Kill(DestructionCause.Contact);
            Assert.AreEqual(0, stock.Count, "crashes don't count");
            for (int i = 0; i < 50; i++) _kills.Kill(i % 2 == 0 ? DestructionCause.Shot : DestructionCause.Ram);
            Assert.AreEqual(1, stock.Count);
        }

        [UnityTest]
        public IEnumerator Hud_ShowsShipsAndShockwaves_AndTheBonusGrowsAndResets()
        {
            var ship = Ship();
            var life = ship.GetComponent<PlayerLife>();
            var stock = Stock();
            var score = Score();
            ServiceLocator.Register<ILivesReadout>(life);
            ServiceLocator.Register<IShockwaveReadout>(stock);
            var hud = Track(Object.Instantiate(Load<GameObject>("Prefabs/UI/Hud.prefab")));
            yield return null;
            var root = hud.GetComponent<UIDocument>().rootVisualElement;
            Assert.AreEqual(life.Lives.ToString(), root.Q<Label>(HudView.LivesName).text);
            Assert.AreEqual("2", root.Q<Label>(HudView.WavesName).text);

            life.RemoveLives(1);
            Assert.AreEqual(life.Lives.ToString(), root.Q<Label>(HudView.LivesName).text);
            Assert.IsTrue(root.Q(HudView.LivesBoxName).ClassListContains("stock--hurt"));
            stock.TryUse();
            stock.TryUse();
            Assert.AreEqual("0", root.Q<Label>(HudView.WavesName).text);
            Assert.IsTrue(root.Q(HudView.WavesBoxName).ClassListContains("stock--empty"));

            var bonus = root.Q<Label>(HudView.BonusName);
            float small = bonus.style.fontSize.value.value;
            for (int i = 0; i < 40; i++) _kills.Kill(DestructionCause.Shot);
            yield return null;
            yield return null;
            Assert.AreEqual("1.40x", bonus.text);
            Assert.Greater(bonus.style.fontSize.value.value, small + 10f);
            typeof(ScoreService).GetMethod("HandleHit", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(score, null);
            Assert.AreEqual("1.00x", bonus.text);
            Assert.AreEqual(small, bonus.style.fontSize.value.value);
            yield return new WaitForSecondsRealtime(2f);
            Assert.IsFalse(root.Q(HudView.LivesBoxName).ClassListContains("stock--hurt"));
        }

        [UnityTest]
        public IEnumerator GameOver_BringsInTheShipYouFlew_AndMovesTheCamera()
        {
            var ship = Ship();
            Score();
            _kills.Kill(DestructionCause.Shot);
            yield return null;
            var eye = Track(new GameObject("Eye", typeof(Camera)));
            eye.tag = "MainCamera";
            eye.transform.SetPositionAndRotation(CylinderSpace.ToWorld(ship.Position.Angle, 0f, 82f),
                Quaternion.LookRotation(-CylinderSpace.Outward(ship.Position.Angle)));
            var start = eye.transform.position;

            var death = Track(Object.Instantiate(Load<GameObject>("Prefabs/Player/PlayerDeath.prefab"), Holder())).GetComponent<PlayerDeathSequence>();
            Set(death, "_life", ship.GetComponent<PlayerLife>());
            var screen = Track(Object.Instantiate(Load<GameObject>("Prefabs/UI/GameOver.prefab"), Holder())).GetComponent<GameOverScreen>();
            Set(screen, "_death", death);
            screen.transform.parent.gameObject.SetActive(true);
            yield return null;
            var root = screen.GetComponent<UIDocument>().rootVisualElement;
            Assert.AreEqual(DisplayStyle.None, root.Q(GameOverScreen.RootName).style.display.value);

            screen.Show();
            Assert.AreEqual(1f, Time.timeScale, "the explosion still burns out");
            Assert.AreEqual(0f, root.Q(GameOverScreen.ChoicesName).style.opacity.value);
            yield return null;
            Assert.Less(Vector3.Distance(start, eye.transform.position), 3f, "the camera starts where the game left it");
            yield return new WaitForSecondsRealtime(3.2f);

            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(1f, root.Q(GameOverScreen.ChoicesName).style.opacity.value);
            Assert.AreEqual("00050", root.Q<Label>(GameOverScreen.ScoreName).text);
            Assert.AreSame(ship.GetComponent<ShipLook>().Design.Portrait, root.Q(GameOverScreen.ShipName).style.backgroundImage.value.texture);
            var end = Load<GameOverProfile>("Tuning/UI/GameOverProfile.asset").EndView(ship.Position.Angle);
            Assert.Less(Vector3.Distance(end.Position, eye.transform.position), 0.01f);
            Assert.AreEqual(end.FieldOfView, eye.GetComponent<Camera>().fieldOfView, 0.01f);
        }

        private ShipController Ship()
        {
            var holder = Holder();
            var ship = Object.Instantiate(Load<GameObject>("Prefabs/Player/Ship.prefab"), holder);
            Object.DestroyImmediate(ship.GetComponent<MainCannon>());       // needs the services of a whole level
            Object.DestroyImmediate(ship.GetComponent<PlayerContact>());
            holder.gameObject.SetActive(true);
            return ship.GetComponent<ShipController>();
        }

        private ShockwaveStock Stock()
        {
            var stock = Track(new GameObject("Stock")).AddComponent<ShockwaveStock>();
            Set(stock, "_profile", Load<ShockwaveSupplyProfile>("Tuning/Player/ShockwaveSupply.asset"));
            Assert.IsTrue(stock.Initialize(_kills));
            return stock;
        }

        private ScoreService Score()
        {
            var go = Track(new GameObject("Score"));
            go.SetActive(false);
            var score = go.AddComponent<ScoreService>();
            Set(score, "_profile", Load<ScoreProfile>("Tuning/Scoring/ScoreProfile.asset"));
            go.SetActive(true);
            score.Initialize(_kills, null);
            ServiceLocator.Register<IScoreReadout>(score);
            return score;
        }

        /// <summary>An inactive parent, so that references can be filled in before anything wakes up.</summary>
        private Transform Holder()
        {
            var holder = Track(new GameObject("Holder"));
            holder.SetActive(false);
            return holder.transform;
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>("Assets/" + path);
            Assert.IsNotNull(asset, path);
            return asset;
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
