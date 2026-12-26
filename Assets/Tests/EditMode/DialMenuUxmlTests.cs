using System.Collections.Generic;
using CylinderShooter.Editor;
using CylinderShooter.Menu;
using CylinderShooter.Ship;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Tests
{
    /// <summary>The scene finds the words by their names in the UXML: this catches a rename on either side.</summary>
    public sealed class DialMenuUxmlTests
    {
        private static VisualElement Clone() =>
            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ProjectPaths.DialMenuUxml).CloneTree();

        [Test]
        public void Uxml_HasEverythingTheViewNeeds()
        {
            var root = Clone();
            foreach (string name in new[]
                     {
                         DialMenuView.DialName, DialMenuView.LaunchName, DialMenuView.LaunchWordName, DialMenuView.TitleName,
                         DialMenuView.BackName, DialMenuView.UpName, DialMenuView.DownName, DialMenuView.ActionName,
                         DialMenuView.ActionTextName
                     })
                Assert.IsNotNull(root.Q(name), name);
        }

        [Test]
        public void EveryWordOfTheScene_IsInTheUxmlInTheSameOrder()
        {
            var root = Clone();
            var scene = EditorSceneManager.OpenScene(ProjectPaths.MainMenuScene, OpenSceneMode.Additive);
            try
            {
                var screens = new List<DialScreen>();
                foreach (var go in scene.GetRootGameObjects()) screens.AddRange(go.GetComponentsInChildren<DialScreen>());
                Assert.AreEqual(7, screens.Count);
                foreach (var screen in screens)
                {
                    Assert.IsNull(screen.Problem, screen.name);
                    var element = root.Q(screen.ElementName);
                    Assert.IsNotNull(element, screen.ElementName);
                    Assert.AreEqual(screen.Items.Count, element.childCount, screen.name);
                    for (int i = 0; i < screen.Items.Count; i++)
                    {
                        Assert.AreEqual(screen.Items[i].ElementName, element[i].name);
                        Assert.IsNotNull(element[i].Q<Label>(DialMenuView.WordName));
                        Assert.IsNotNull(element[i].Q<Label>(DialMenuView.DetailName));
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Roster_HasEveryShipAndFallsBackToTheFirst()
        {
            var roster = AssetDatabase.LoadAssetAtPath<ShipRoster>(ProjectPaths.ShipRoster);
            Assert.AreEqual(3, roster.Ships.Count);
            foreach (var ship in roster.Ships)
            {
                Assert.IsNull(ship.MissingField, ship.name);
                Assert.AreSame(ship, roster.Find(ship.name));
            }
            Assert.AreSame(roster.Ships[0], roster.Find(""));
            Assert.AreSame(roster.Ships[0], roster.Find("a ship that was renamed"));
        }
    }
}
