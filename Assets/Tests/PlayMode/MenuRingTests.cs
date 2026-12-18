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
    /// Controls; Play: Level 1, Level 2 locked) on a ring of six glass slots.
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
        private VisualElement _arrowLeft;
        private VisualElement _arrowRight;
        private VisualElement _level1Element;
        private Transform _turntable;
        private const int SlotCount = 6;
        private readonly List<MenuPanelSurface> _surfaces = new List<MenuPanelSurface>();

        [SetUp]
        public void SetUp()
        {
            var root = Track(new GameObject("Menu Test"));
            root.SetActive(false);   // fill every field first, then wake everything up together

            var panelSettings = Track(ScriptableObject.CreateInstance<PanelSettings>());
            panelSettings.targetTexture = Track(new RenderTexture(60, 10, 0));

            var ui = new GameObject("Menu UI");
            ui.transform.SetParent(root.transform);
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            var capture = ui.AddComponent<MenuCapture>();
            Set(capture, "_slots", SlotCount);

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
            for (int i = 0; i < SlotCount; i++)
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
            _turntable = new GameObject("Turntable").transform;
            _turntable.SetParent(root.transform);
            Set(_ring, "_turntable", _turntable);
            root.SetActive(true);

            // The visual trees exist once the documents are on; give them the elements the UXML would have.
            _homeElement = Element(document.rootVisualElement, "screen-home", MenuRing.ScreenClass);
            Element(_homeElement, "panel-play");
            Element(_homeElement, "panel-controls");
            _playElement = Element(document.rootVisualElement, "screen-play", MenuRing.ScreenClass);
            _level1Element = Element(_playElement, "panel-level-1");
            _level2Element = Element(_playElement, "panel-level-2");
            _backHint = Element(hintsDocument.rootVisualElement, "hint-back");
            _arrowLeft = Element(hintsDocument.rootVisualElement, "arrow-left");
            _arrowRight = Element(hintsDocument.rootVisualElement, "arrow-right");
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
        public IEnumerator Starts_OnHome_WithEverySlotOfTheRingDrawn()
        {
            yield return null;
            Assert.AreSame(_home, _ring.Current);
            Assert.IsTrue(Shown(_homeElement));
            Assert.IsFalse(Shown(_playElement), "screens other than the first start hidden");
            for (int i = 0; i < SlotCount; i++) Assert.IsTrue(Visible(i), $"slot {i} is part of the ring");
            Assert.AreEqual(1f, _surfaces[1].BackVisible, "a side slot keeps its inside");
            Assert.AreEqual(0f, _surfaces[3].BackVisible, "the slot right behind the front panel hides its inside");
            Assert.AreEqual(0f, _surfaces[2].BackVisible, "so do the slots behind at 120 degrees (default limit 100)");
            Assert.AreEqual(0f, Angle(0), 0.1f, "Play in front");
            Assert.AreEqual(-60f, Angle(1), 0.1f, "Controls waits on the right");
            Assert.IsFalse(Shown(_backHint), "nothing to go back to on Home");
            Assert.IsFalse(Shown(_arrowLeft), "nothing to the left of Play");
            Assert.IsTrue(Shown(_arrowRight), "Controls is to the right");
        }

        [UnityTest]
        public IEnumerator Next_TurnsTheRing_AndSettlesOnTheNextSlot()
        {
            yield return null;
            _input.Next = true;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual(1, _ring.State.Index);
            Assert.IsTrue(_ring.State.IsSettled);
            Assert.AreEqual(0f, Angle(1), 0.1f, "Controls faces the camera");
            Assert.AreEqual(60f, Angle(0), 0.1f, "Play has turned to the left, still on the ring");
            Assert.AreEqual(60f, Mathf.DeltaAngle(0f, _turntable.localEulerAngles.y), 0.1f,
                "the centrepiece turned with the ring");
            Assert.IsTrue(Shown(_arrowLeft));
            Assert.IsFalse(Shown(_arrowRight), "Home has nothing after Controls");
        }

        [UnityTest]
        public IEnumerator Enter_OnPlay_TurnsToTheLevels_InTheNextSlots_AndBackspaceTurnsBack()
        {
            yield return null;
            _input.Confirm = true;
            yield return null;
            Assert.AreSame(_play, _ring.Current);
            Assert.AreEqual(2, _ring.State.First, "the levels go in the slots after Home's two");
            Assert.IsTrue(Shown(_playElement));
            Assert.IsTrue(Shown(_homeElement), "Home stays visible while the ring turns away from it");
            Assert.AreEqual(2f * 10f, _level1Element.style.left.value.value, 0.01f, "Level 1 drawn in slot 2's region");
            Assert.IsTrue(Shown(_backHint));

            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual(0f, Angle(2), 0.1f, "Level 1's slot is in front");
            Assert.IsFalse(Shown(_homeElement), "Home is cleared once the turn ends");
            Assert.IsFalse(Shown(_arrowLeft), "Level 1 is the first level");
            Assert.IsTrue(Shown(_arrowRight));

            _input.Back = true;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreSame(_home, _ring.Current);
            Assert.AreEqual(0f, Angle(0), 0.1f, "back on Play");
            Assert.IsFalse(Shown(_backHint));
            Assert.IsFalse(Shown(_playElement));
        }

        [UnityTest]
        public IEnumerator ALockedPanel_GetsTheLockedClass_AndIgnoresEnter()
        {
            yield return null;
            _input.Confirm = true;            // open Play
            yield return new WaitForSecondsRealtime(1.5f);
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

        private float Angle(int surface) => Mathf.DeltaAngle(0f, _surfaces[surface].transform.localEulerAngles.y);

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
