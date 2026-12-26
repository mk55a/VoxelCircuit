using System.Collections;
<<<<<<< HEAD
using CylinderShooter.Menu;
=======
using CylinderShooter.Core;
using CylinderShooter.Menu;
using CylinderShooter.Ship;
>>>>>>> juice
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
<<<<<<< HEAD
=======
using UnityEngine.UIElements;
>>>>>>> juice

namespace CylinderShooter.Tests
{
    /// <summary>
    /// The real MainMenuScene driven by key presses on a virtual keyboard, through the Input System, the same way a
<<<<<<< HEAD
    /// player's keyboard reaches it. (The other menu tests use a fake input and would miss a broken key binding.)
    /// </summary>
    public sealed class MainMenuKeyboardTests
    {
        private Keyboard _keyboard;
        private MenuRing _ring;
=======
    /// player's keyboard reaches it.
    /// </summary>
    public sealed class MainMenuKeyboardTests
    {
        private static readonly string ChoiceKey = ShipChoiceBook.Key(ShipChoiceBook.FirstPlayer);

        private Keyboard _keyboard;
        private DialMenu _menu;
        private string _savedChoice;
>>>>>>> juice
        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Test runs have no window focus, and the Input System ignores devices without focus: let it through.
            _background = InputSystem.settings.backgroundBehavior;
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _keyboard = InputSystem.AddDevice<Keyboard>();
<<<<<<< HEAD
            SceneManager.LoadScene("MainMenuScene");
            for (int i = 0; i < 5; i++) yield return null;
            _ring = Object.FindFirstObjectByType<MenuRing>();
            Assert.IsNotNull(_ring, "MainMenuScene has a Menu Ring");
            Assert.IsTrue(_ring.enabled, "the Menu Ring started without errors (see the Console)");
=======
            _savedChoice = PlayerPrefs.GetString(ChoiceKey, "");
            PlayerPrefs.DeleteKey(ChoiceKey);
            SceneManager.LoadScene("MainMenuScene");
            for (int i = 0; i < 5; i++) yield return null;
            _menu = Object.FindFirstObjectByType<DialMenu>();
            Assert.IsNotNull(_menu, "MainMenuScene has a Dial Menu");
>>>>>>> juice
        }

        [TearDown]
        public void TearDown()
        {
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
<<<<<<< HEAD
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator RightAndLeftArrows_TurnTheRing()
        {
            Assert.AreEqual(0, _ring.State.Index);
            yield return Press(Key.RightArrow);
            Assert.AreEqual(1, _ring.State.Index, "right arrow chooses Controls");
            yield return Press(Key.LeftArrow);
            Assert.AreEqual(0, _ring.State.Index, "left arrow back to Play");
        }

        [UnityTest]
        public IEnumerator Enter_OpensPlay_AndBackspaceReturns()
        {
            var home = _ring.Current;
            yield return Press(Key.Enter);
            Assert.AreNotSame(home, _ring.Current, "Enter on Play opens the level screen");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Press(Key.Backspace);
            Assert.AreSame(home, _ring.Current, "Backspace goes back to Home");
=======
            if (_savedChoice == "") PlayerPrefs.DeleteKey(ChoiceKey);
            else PlayerPrefs.SetString(ChoiceKey, _savedChoice);
            PlayerPrefs.Save();
            // The choice outlives the menu on purpose; the other tests must not fly it.
            if (ServiceLocator.TryGet<IShipChoice>(out var choice)) ServiceLocator.Unregister(choice);
        }

        private IEnumerator Press(params Key[] keys)
        {
            foreach (var key in keys)
            {
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator EveryPart_StartsWithoutAProblem()
        {
            yield return null;
            Assert.IsTrue(_menu.enabled);
            Assert.IsTrue(Object.FindFirstObjectByType<DialMenuView>().IsReady);
            Assert.IsTrue(Object.FindFirstObjectByType<MenuTunnel>().enabled);
            Assert.AreEqual("Ship_Shard", Object.FindFirstObjectByType<MenuShip>().Shown.name);
        }

        [UnityTest]
        public IEnumerator UpAndDown_GoRoundTheHomeScreen()
        {
            yield return Press(Key.DownArrow);
            Assert.AreEqual("ships", _menu.Chosen.ElementName);
            yield return Press(Key.UpArrow, Key.UpArrow);
            Assert.AreEqual("exit", _menu.Chosen.ElementName);
            yield return Press(Key.DownArrow);
            Assert.AreEqual("play", _menu.Chosen.ElementName);
        }

        [UnityTest]
        public IEnumerator Backspace_ReturnsToTheSameWord_AndDoesNothingAtHome()
        {
            var home = _menu.Screen;
            yield return Press(Key.Backspace);
            Assert.AreSame(home, _menu.Screen);
            yield return Press(Key.DownArrow, Key.DownArrow, Key.Enter);
            Assert.AreEqual("Controls", _menu.Screen.Title);
            yield return Press(Key.UpArrow);
            Assert.AreEqual(0, _menu.Dial.Selected, "short lists stop at the top");
            yield return Press(Key.Backspace);
            Assert.AreSame(home, _menu.Screen);
            Assert.AreEqual("controls", _menu.Chosen.ElementName);
        }

        [UnityTest]
        public IEnumerator LockedLevel_DoesNotStart()
        {
            yield return Press(Key.Enter, Key.DownArrow, Key.Enter);
            Assert.AreEqual("level-2", _menu.Chosen.ElementName);
            Assert.IsFalse(_menu.IsLaunching);
        }

        [UnityTest]
        public IEnumerator ChosenShip_IsShownAndFlownInTheLevel()
        {
            LogAssert.ignoreFailingMessages = true;     // the level has its own tests
            yield return Press(Key.DownArrow, Key.Enter, Key.DownArrow);
            yield return new WaitForSecondsRealtime(1f);
            var ship = Object.FindFirstObjectByType<MenuShip>();
            Assert.AreEqual("Ship_Beetle", ship.Shown.name);
            Assert.IsTrue(ship.IsWhole);

            yield return Press(Key.Enter);
            Assert.AreEqual("ships", _menu.Chosen.ElementName, "choosing goes back");
            Assert.AreEqual("Ship_Beetle", PlayerPrefs.GetString(ChoiceKey));
            var words = Object.FindFirstObjectByType<DialMenuView>().GetComponent<UIDocument>().rootVisualElement;
            Assert.AreEqual("Flying the Beetle", words.Q("ships").Q<Label>(DialMenuView.DetailName).text);

            yield return Press(Key.UpArrow, Key.Enter, Key.Enter);
            Assert.IsTrue(_menu.IsLaunching);
            for (float t = 0f; t < 20f && SceneManager.GetActiveScene().name != "GameDirector"; t += Time.unscaledDeltaTime)
                yield return null;
            Assert.AreEqual("GameDirector", SceneManager.GetActiveScene().name);
            Assert.AreEqual("Ship_Beetle", Object.FindFirstObjectByType<ShipLook>().Design.name);
>>>>>>> juice
        }
    }
}
