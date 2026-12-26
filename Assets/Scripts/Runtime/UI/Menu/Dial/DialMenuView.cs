using System.Collections.Generic;
using CylinderShooter.Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// Draws the menu's words round the dial, the screen's name and the key hints. The elements are made in
    /// DialMenu.uxml; this only turns, scales and fades them.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class DialMenuView : MonoBehaviour
    {
        public const string DialName = "dial";
        public const string LaunchName = "launch";
        public const string LaunchWordName = "launch-word";
        public const string TitleName = "screen-title";
        public const string BackName = "hint-back";
        public const string UpName = "hint-up";
        public const string DownName = "hint-down";
        public const string ActionName = "hint-action";
        public const string ActionTextName = "action-text";
        public const string WordName = "word";
        public const string DetailName = "detail";
        private const string OffClass = "hint--off";
        private const string LockedClass = "hint--locked";

        [Tooltip("The Dial Menu.")]
        [SerializeField] private DialMenu _menu;
        [Tooltip("Every screen the menu has.")]
        [SerializeField] private List<DialScreen> _screens = new List<DialScreen>();

        private sealed class Word
        {
            public VisualElement Arm;
            public Label Text;
            public Label Detail;
        }

        private sealed class Page
        {
            public DialScreen Screen;
            public VisualElement Root;
            public Word[] Words;
            public DialScreenMotion Motion;
            public DialState Dial;
        }

        private readonly List<Page> _pages = new List<Page>();
        private VisualElement _dial;
        private VisualElement _launch;
        private Label _launchWord;
        private Label _title;
        private VisualElement _back;
        private VisualElement _up;
        private VisualElement _down;
        private VisualElement _action;
        private Label _actionText;
        private Page _open;
        private int _hintedIndex = -1;
        private bool _launching;

        /// <summary>The dial's circle on the UI: middle and radius, in UI units. The tunnel's camera is fitted to it.</summary>
        public Rect DialRect => _dial.worldBound;
        public Vector2 PanelSize => _dial.panel.visualTree.layout.size;
        public bool IsReady => _open != null && _dial.worldBound.width > 0f && PanelSize.x > 0f;

        private void Start()
        {
            string problem = _menu == null ? "'Menu' is empty: drag in the Dial Menu" :
                !_menu.enabled ? "the Dial Menu has a problem (see its error)" : FindElements();
            if (problem != null)
            {
                Debug.LogError($"{nameof(DialMenuView)}: {problem}.", this);
                enabled = false;
                return;
            }
            _menu.ScreenChanged += HandleScreenChanged;
            _menu.Activated += WriteDetails;
            _open = PageOf(_menu.Screen);
            _open.Dial = _menu.Dial;
            _open.Motion.ShowNow();
            ShowScreenTexts();
        }

        private void OnDestroy()
        {
            if (_menu == null) return;
            _menu.ScreenChanged -= HandleScreenChanged;
            _menu.Activated -= WriteDetails;
        }

        private string FindElements()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _dial = root.Q(DialName);
            _launch = root.Q(LaunchName);
            _launchWord = root.Q<Label>(LaunchWordName);
            _title = root.Q<Label>(TitleName);
            _back = root.Q(BackName);
            _up = root.Q(UpName);
            _down = root.Q(DownName);
            _action = root.Q(ActionName);
            _actionText = root.Q<Label>(ActionTextName);
            if (_dial == null || _launch == null || _launchWord == null || _title == null || _back == null ||
                _up == null || _down == null || _action == null || _actionText == null)
                return "an element is missing in DialMenu.uxml (dial, launch, launch-word, screen-title, hint-back, " +
                       "hint-up, hint-down, hint-action and action-text are needed)";
            _launch.style.display = DisplayStyle.None;

            foreach (var screen in _screens)
            {
                if (screen == null) return "'Screens' has an empty entry";
                if (screen.Problem != null) return $"{screen.Problem} on '{screen.name}'";
                var page = new Page
                {
                    Screen = screen,
                    Root = root.Q(screen.ElementName),
                    Words = new Word[screen.Items.Count],
                    Motion = new DialScreenMotion(_menu.Profile.DeepScale, _menu.Profile.NearScale)
                };
                if (page.Root == null) return $"DialMenu.uxml has no element '{screen.ElementName}' ('{screen.name}')";
                for (int i = 0; i < page.Words.Length; i++)
                {
                    var arm = page.Root.Q(screen.Items[i].ElementName);
                    var word = new Word { Arm = arm, Text = arm?.Q<Label>(WordName), Detail = arm?.Q<Label>(DetailName) };
                    if (word.Text == null || word.Detail == null)
                        return $"'{screen.Items[i].ElementName}' in '{screen.ElementName}' of DialMenu.uxml needs a label " +
                               $"'{WordName}' and a label '{DetailName}'";
                    page.Words[i] = word;
                }
                page.Root.style.display = DisplayStyle.None;
                _pages.Add(page);
            }
            return PageOf(_menu.Screen) == null ? $"'Screens' doesn't have '{_menu.Screen.name}'" : null;
        }

        private Page PageOf(DialScreen screen)
        {
            foreach (var page in _pages)
                if (page.Screen == screen) return page;
            return null;
        }

        private void HandleScreenChanged(bool goingIn)
        {
            var next = PageOf(_menu.Screen);
            if (next == null)
            {
                Debug.LogError($"{nameof(DialMenuView)}: 'Screens' doesn't have '{_menu.Screen.name}'.", this);
                return;
            }
            _open.Motion.Hide(!goingIn);        // going in, the old screen comes past the player
            _open = next;
            _open.Dial = _menu.Dial;
            _open.Motion.Show(goingIn);
            ShowScreenTexts();
        }

        private void ShowScreenTexts()
        {
            _title.text = _menu.Screen.Title;
            _hintedIndex = -1;
            WriteDetails();
        }

        private void WriteDetails()
        {
            for (int i = 0; i < _open.Words.Length; i++)
            {
                var detail = _open.Screen.Items[i].Detail;
                if (detail != null) _open.Words[i].Detail.text = detail.Detail;
            }
        }

        private void Update()
        {
            if (_menu.IsLaunching && !_launching) StartLaunch();
            foreach (var page in _pages) Place(page);
            if (_hintedIndex != _menu.Dial.Index && !_launching) ShowHints();
        }

        private void Place(Page page)
        {
            bool wasMoving = page.Motion.IsMoving;
            page.Motion.Tick(Time.unscaledDeltaTime, _menu.Profile.ScreenRate);
            if (!page.Motion.IsVisible)
            {
                if (wasMoving) page.Root.style.display = DisplayStyle.None;
                return;
            }
            if (page.Root.style.display != DisplayStyle.Flex) page.Root.style.display = DisplayStyle.Flex;
            page.Root.style.opacity = page.Motion.Presence;
            page.Root.style.scale = new Scale(Vector2.one * page.Motion.Scale);

            for (int i = 0; i < page.Words.Length; i++)
            {
                var word = page.Words[i];
                float offset = page.Dial.OffsetOf(i);
                float away = Mathf.Abs(offset);
                bool near = away < 1.5f;
                word.Arm.style.visibility = near ? Visibility.Visible : Visibility.Hidden;
                if (!near) continue;
                // Clockwise is positive, so the next word waits below the pointer.
                word.Arm.style.rotate = new Rotate(-offset * _menu.Profile.DegreesPerWord);
                word.Arm.style.opacity = Mathf.Clamp01((1.5f - away) * 2f);
                float chosen = Mathf.Clamp01(1f - away);
                word.Text.style.scale = new Scale(Vector2.one * Mathf.Lerp(_menu.Profile.NeighbourScale, 1f, chosen));
                word.Text.EnableInClassList("word--chosen", away < 0.5f);
                word.Detail.style.opacity = Mathf.Clamp01(chosen * 2f - 1f);
            }
        }

        private void ShowHints()
        {
            _hintedIndex = _menu.Dial.Index;
            string prompt = _menu.Chosen.Prompt;
            _back.style.display = _menu.CanGoBack ? DisplayStyle.Flex : DisplayStyle.None;
            _up.EnableInClassList(OffClass, !_menu.Dial.CanMove(-1));
            _down.EnableInClassList(OffClass, !_menu.Dial.CanMove(1));
            _action.style.display = string.IsNullOrEmpty(prompt) ? DisplayStyle.None : DisplayStyle.Flex;
            _action.EnableInClassList(LockedClass, _menu.Chosen.Action == null);
            _actionText.text = prompt;
        }

        private void StartLaunch()
        {
            _launching = true;
            _launchWord.text = _open.Words[_menu.Dial.Selected].Text.text;
            _launch.style.display = DisplayStyle.Flex;
            _open.Motion.Hide(false);
            _back.style.display = DisplayStyle.None;
            _up.style.display = DisplayStyle.None;
            _down.style.display = DisplayStyle.None;
            _action.style.display = DisplayStyle.None;
        }
    }
}
