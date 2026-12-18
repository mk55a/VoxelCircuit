using CylinderShooter.Editor;
using CylinderShooter.Menu;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace CylinderShooter.Tests
{
    /// <summary>
    /// The scene finds screens and panels by element name in the UXML. These tests catch a rename in the UI Builder
    /// that the scene does not know about.
    /// </summary>
    public sealed class MainMenuUxmlTests
    {
        private static VisualElement CloneMenu()
        {
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ProjectPaths.MenuUxml);
            Assert.IsNotNull(uxml, ProjectPaths.MenuUxml);
            return uxml.CloneTree();
        }

        [Test]
        public void EveryScreenAndPanelTheSceneUses_ExistsInTheUxml()
        {
            var root = CloneMenu();
            var home = root.Q(MainMenuBuilder.HomeScreen);
            var play = root.Q(MainMenuBuilder.PlayScreen);
            Assert.IsNotNull(home, MainMenuBuilder.HomeScreen);
            Assert.IsNotNull(play, MainMenuBuilder.PlayScreen);
            foreach (string panel in MainMenuBuilder.HomePanels) Assert.IsNotNull(home.Q(panel), panel);
            foreach (string panel in MainMenuBuilder.PlayPanels) Assert.IsNotNull(play.Q(panel), panel);
        }

        [Test]
        public void EveryScreen_HasTheScreenClass_AndFitsTheImageSlots()
        {
            var root = CloneMenu();
            var screens = root.Query(className: MenuRing.ScreenClass).ToList();
            Assert.AreEqual(2, screens.Count);
            foreach (var screen in screens) Assert.LessOrEqual(screen.childCount, MainMenuBuilder.MaxPanelsPerScreen, screen.name);
        }

        [Test]
        public void LevelHeaders_AreOverriddenPerCopy()
        {
            var play = CloneMenu().Q(MainMenuBuilder.PlayScreen);
            for (int i = 0; i < MainMenuBuilder.PlayPanels.Length; i++)
                Assert.AreEqual($"LEVEL {i + 1}", play.Q(MainMenuBuilder.PlayPanels[i]).Q<Label>("header").text);
        }

        [Test]
        public void KeyHints_HaveTheBackHint()
        {
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ProjectPaths.KeyHintsUxml);
            Assert.IsNotNull(uxml.CloneTree().Q(MainMenuBuilder.BackHint));
        }
    }
}
