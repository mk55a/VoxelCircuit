using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CylinderShooter.Arena;
using CylinderShooter.Core.UI;
using CylinderShooter.Menu;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CylinderShooter.Tests
{
    /// <summary>A fake keyboard: set a flag and the menu sees one key press.</summary>
    internal sealed class FakeMenuInput : MonoBehaviour, IMenuInput
    {
        public bool Previous, Next, Confirm, Back;
        public bool ConsumePrevious() => Take(ref Previous);
        public bool ConsumeNext() => Take(ref Next);
        public bool ConsumeConfirm() => Take(ref Confirm);
        public bool ConsumeBack() => Take(ref Back);
        private static bool Take(ref bool flag) { bool was = flag; flag = false; return was; }
    }

    /// <summary>
    /// The menu ring with a fake keyboard and a small UI Toolkit tree built in code: two screens (Home: Play,
    /// Controls; Play: Level 1, Level 2 locked), two glass surfaces, a small menu image.
    /// </summary>
    public sealed class MenuRingTests
    {
        private readonly List<Object> _created = new List<Object>();
        private FakeMenuInput _input;
        private MenuRing _ring;
        private MenuScreen _home;
        private MenuScreen _play;
        private VisualElement _homeElement;
        private VisualElement _playElement;
        private VisualElement _level2Element;
        private VisualElement _backHint;
        private readonly List<MenuPanelSurface> _surfaces = new List<MenuPanelSurface>();

        [SetUp]
        public void SetUp()
        {
            var root = Track(new GameObject("Menu Test"));
            root.SetActive(false);   // fill every field first, then wake everything up together

            var panelSettings = Track(ScriptableObject.CreateInstance<PanelSettings>());
            panelSettings.targetTexture = Track(new RenderTexture(64, 20, 0));

            var ui = new GameObject("Menu UI");
            ui.transform.SetParent(root.transform);
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            var capture = ui.AddComponent<MenuCapture>();
            Set(capture, "_slots", 2);

            _home = MakeScreen(ui, "Home", "screen-home");
            _play = MakeScreen(ui, "Play", "screen-play");
            var playPanel = Panel(_home, "Play", "panel-play");
            var open = playPanel.gameObject.AddComponent<OpenScreenAction>();
            Set(open, "_screen", _play);
            Set(playPanel, "_action", open);
            Panel(_home, "Controls", "panel-controls");
            Panel(_play, "Level 1", "panel-level-1");
            Set(Panel(_play, "Level 2", "panel-level-2"), "_locked", true);

            var cylinder = Track(ScriptableObject.CreateInstance<CylinderConfig>());
            for (int i = 0; i < 2; i++)
            {
                var slot = new GameObject($"Slot {i}", typeof(MeshFilter), typeof(MeshRenderer));
                slot.transform.SetParent(root.transform);
                var band = slot.AddComponent<CylinderBand>();
                Set(band, "_cylinder", cylinder);
                _surfaces.Add(slot.AddComponent<MenuPanelSurface>());
            }

            var hintsObject = new GameObject("Key Hints");
            hintsObject.transform.SetParent(root.transform);
            var hintsDocument = hintsObject.AddComponent<UIDocument>();
            hintsDocument.panelSettings = panelSettings;
            var hints = hintsObject.AddComponent<MenuKeyHints>();

            _input = root.AddComponent<FakeMenuInput>();
            _ring = root.AddComponent<MenuRing>();
            Set(_ring, "_profile", Track(ScriptableObject.CreateInstance<MenuRingProfile>()));
            Set(_ring, "_input", _input);
            Set(_ring, "_capture", capture);
            Set(_ring, "_surfaces", new List<MenuPanelSurface>(_surfaces));
            Set(_ring, "_firstScreen", _home);
            Set(_ring, "_keyHints", hints);
            root.SetActive(true);

            // The visual trees exist once the documents are on; give them the elements the UXML would have.
            _homeElement = Element(document.rootVisualElement, "screen-home", MenuRing.ScreenClass);
            Element(_homeElement, "panel-play");
            Element(_homeElement, "panel-controls");
            _playElement = Element(document.rootVisualElement, "screen-play", MenuRing.ScreenClass);
            Element(_playElement, "panel-level-1");
            _level2Element = Element(_playElement, "panel-level-2");
            _backHint = Element(hintsDocument.rootVisualElement, "hint-back");
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
                if (_created[i] != null) Object.Destroy(_created[i]);
            _created.Clear();
            _surfaces.Clear();
        }

        [UnityTest]
        public IEnumerator Starts_OnHome_WithOnlyTheFirstPanelShown()
        {
            yield return null;
            Assert.AreSame(_home, _ring.Current);
            Assert.IsTrue(Shown(_homeElement));
            Assert.IsFalse(Shown(_playElement), "screens other than the first start hidden");
            Assert.IsTrue(Visible(0));
            Assert.IsFalse(Visible(1), "a neighbour at rest is round the back of the ring");
            Assert.IsFalse(Shown(_backHint), "nothing to go back to on Home");
        }

        [UnityTest]
        public IEnumerator Next_TurnsTheRing_AndSettlesOnTheNextPanel()
        {
            yield return null;
            _input.Next = true;
            yield return null;
            yield return null;
            Assert.IsTrue(Visible(0) && Visible(1), "both panels show while the ring turns");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual(1, _ring.State.Index);
            Assert.IsTrue(_ring.State.IsSettled);
            Assert.IsFalse(Visible(0), "the old panel has gone round the back");
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, _surfaces[1].transform.localEulerAngles.y), 0.1f,
                "the chosen panel faces the camera");
        }

        [UnityTest]
        public IEnumerator Enter_OnPlay_OpensTheLevels_AndBackspaceReturns()
        {
            yield return null;
            _input.Confirm = true;
            yield return null;
            Assert.AreSame(_play, _ring.Current);
            Assert.IsTrue(Shown(_playElement));
            Assert.IsFalse(Shown(_homeElement));
            Assert.IsTrue(Shown(_backHint));

            _input.Back = true;
            yield return null;
            Assert.AreSame(_home, _ring.Current);
            Assert.IsTrue(Shown(_homeElement));
            Assert.IsFalse(Shown(_backHint));
        }

        [UnityTest]
        public IEnumerator ALockedPanel_GetsTheLockedClass_AndIgnoresEnter()
        {
            yield return null;
            _input.Confirm = true;            // open Play
            yield return null;
            Assert.IsTrue(_level2Element.ClassListContains(MenuPanel.LockedClass));
            Assert.IsFalse(_play.Panels[1].Activate(_ring));
            Assert.AreSame(_play, _ring.Current);

            _play.Panels[1].SetLocked(false);
            Assert.IsFalse(_level2Element.ClassListContains(MenuPanel.LockedClass), "unlocking updates the look");
        }

        [UnityTest]
        public IEnumerator Backspace_OnHome_DoesNothing()
        {
            yield return null;
            _input.Back = true;
            yield return null;
            Assert.AreSame(_home, _ring.Current);
        }

        private bool Visible(int surface) => _surfaces[surface].GetComponent<MeshRenderer>().enabled;

        private static bool Shown(VisualElement element) => element.style.display != DisplayStyle.None;

        private static VisualElement Element(VisualElement parent, string name, string className = null)
        {
            var element = new VisualElement { name = name };
            if (className != null) element.AddToClassList(className);
            parent.Add(element);
            return element;
        }

        private static MenuScreen MakeScreen(GameObject parent, string name, string element)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform);
            var screen = go.AddComponent<MenuScreen>();
            Set(screen, "_elementName", element);
            return screen;
        }

        private static MenuPanel Panel(MenuScreen screen, string name, string element)
        {
            var go = new GameObject(name);
            go.transform.SetParent(screen.transform);
            var panel = go.AddComponent<MenuPanel>();
            Set(panel, "_elementName", element);
            ((List<MenuPanel>)Get(screen, "_panels")).Add(panel);
            return panel;
        }

        private T Track<T>(T thing) where T : Object
        {
            _created.Add(thing);
            return thing;
        }

        private static FieldInfo Field(object target, string name) =>
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);

        private static void Set(object target, string name, object value) => Field(target, name).SetValue(target, value);
        private static object Get(object target, string name) => Field(target, name).GetValue(target);
    }
}
