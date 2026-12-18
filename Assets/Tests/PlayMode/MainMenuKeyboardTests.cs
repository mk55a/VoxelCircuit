using System.Collections;
using CylinderShooter.Menu;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CylinderShooter.Tests
{
    /// <summary>
    /// The real MainMenuScene driven by key presses on a virtual keyboard, through the Input System, the same way a
    /// player's keyboard reaches it. (The other menu tests use a fake input and would miss a broken key binding.)
    /// </summary>
    public sealed class MainMenuKeyboardTests
    {
        private Keyboard _keyboard;
        private MenuRing _ring;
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
            SceneManager.LoadScene("MainMenuScene");
            for (int i = 0; i < 5; i++) yield return null;
            _ring = Object.FindFirstObjectByType<MenuRing>();
            Assert.IsNotNull(_ring, "MainMenuScene has a Menu Ring");
            Assert.IsTrue(_ring.enabled, "the Menu Ring started without errors (see the Console)");
        }

        [TearDown]
        public void TearDown()
        {
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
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
        }
    }
}
