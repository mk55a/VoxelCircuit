using CylinderShooter.Editor;
using CylinderShooter.GameOver;
using CylinderShooter.Hud;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace CylinderShooter.Tests
{
    /// <summary>The HUD and game over scripts find their elements by name; these catch a rename in the UI Builder.</summary>
    public sealed class HudAndGameOverUxmlTests
    {
        private static VisualElement Clone(string path)
        {
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(path);
            Assert.IsNotNull(uxml, path);
            return uxml.CloneTree();
        }

        [Test]
        public void TheHud_HasEveryElementTheHudUses()
        {
            var root = Clone(ProjectPaths.HudUxml);
            Assert.IsNotNull(root.Q<Label>(HudView.LivesName));
            Assert.IsNotNull(root.Q(HudView.LivesBoxName));
            Assert.IsNotNull(root.Q<HealthIcon>(HudView.LivesIconName));
            Assert.IsNotNull(root.Q<Label>(HudView.WavesName));
            Assert.IsNotNull(root.Q(HudView.WavesBoxName));
            Assert.IsNotNull(root.Q<ShockwaveIcon>(HudView.WavesIconName));
            Assert.IsNotNull(root.Q<Label>(HudView.BonusName));
            for (int i = 0; i < HudView.DigitCount; i++)
                Assert.IsNotNull(root.Q<Label>(HudView.DigitPrefix + i), HudView.DigitPrefix + i);
        }

        [Test]
        public void GameOver_HasEveryElementTheScreenUses()
        {
            var root = Clone(ProjectPaths.GameOverUxml);
            Assert.IsNotNull(root.Q(GameOverScreen.RootName), GameOverScreen.RootName);
            Assert.IsNotNull(root.Q<Label>(GameOverScreen.ScoreName), GameOverScreen.ScoreName);
            Assert.IsNotNull(root.Q<Label>(GameOverScreen.BestName), GameOverScreen.BestName);
            Assert.IsNotNull(root.Q(GameOverScreen.NewBestName), GameOverScreen.NewBestName);
            Assert.IsNotNull(root.Q(GameOverScreen.ReplayName), GameOverScreen.ReplayName);
            Assert.IsNotNull(root.Q(GameOverScreen.MenuName), GameOverScreen.MenuName);
            foreach (string name in new[] { GameOverScreen.TitleName, GameOverScreen.ShipName, GameOverScreen.ScoreBoxName,
                         GameOverScreen.BestBoxName, GameOverScreen.BestCaptionName, GameOverScreen.ChoicesName })
                Assert.IsNotNull(root.Q(name), name);
        }
    }
}
