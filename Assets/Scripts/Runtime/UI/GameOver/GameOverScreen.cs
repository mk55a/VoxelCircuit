using System;
using System.Globalization;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
using CylinderShooter.Core.UI;
using CylinderShooter.Hud;
using CylinderShooter.Scoring;
using CylinderShooter.Ship;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CylinderShooter.GameOver
{
    /// <summary>
    /// Shown when the run ends (the death sequence finished on the last life). The camera swings round to a view along
    /// the ring, then the title, the ship that was flown, the score and the best score for this level (saved on the
    /// player's machine) come in one after another, and at last Try again / Exit to main menu, chosen with Left/Right and
    /// Enter like the main menu. The game behind it slows down to a stop, so everything here runs on real time. The look is
    /// UI/GameOver/GameOver.uxml + .uss, the timing is <see cref="GameOverTimeline"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameOverScreen : MonoBehaviour
    {
        public const string RootName = "game-over";
        public const string ScoreName = "final-score";
        public const string BestName = "best-score";
        public const string NewBestName = "new-best";
        public const string ReplayName = "choice-replay";
        public const string MenuName = "choice-menu";
        public const string TitleName = "title";
        public const string ShipName = "ship";
        public const string ScoreBoxName = "score-box";
        public const string BestBoxName = "best-box";
        public const string BestCaptionName = "best-caption";
        public const string ChoicesName = "choices";
        private const string SelectedClass = "choice--selected";

        [Tooltip("The scene's Player Death object: the screen appears when it finishes on the last life.")]
        [SerializeField] private PlayerDeathSequence _death;
        [Tooltip("Menu keys (Input System Menu Input on this object). Switched on only while the screen shows.")]
        [SerializeField] private MonoBehaviour _input;
        [Tooltip("Scene the Menu choice loads (must be in the build's scene list).")]
        [SerializeField] private string _menuScene = "MainMenuScene";

        [Tooltip("When the parts come in and where the camera goes (Tuning/UI/GameOverProfile).")]
        [SerializeField] private GameOverProfile _profile;
        [Tooltip("Optional: moves the camera behind the screen (on this object).")]
        [SerializeField] private GameOverCamera _camera;
        [Tooltip("Optional: the scene's HUD, hidden while this screen shows.")]
        [SerializeField] private HudView _hud;

        private IMenuInput _menuInput;
        private GameOverTimeline _timeline;
        private VisualElement _root;
        private Label _score;
        private Label _best;
        private VisualElement _newBest;
        private VisualElement _replay;
        private VisualElement _menu;
        private VisualElement _title;
        private VisualElement _ship;
        private VisualElement _scoreBox;
        private VisualElement _bestBox;
        private VisualElement _bestCaption;
        private VisualElement _choices;
        private long _finalScore;
        private long _shownScore = -1;
        private Action<bool> _onFinished;
        private int _choice;

        public bool IsShowing { get; private set; }

        void Awake()
        {
            _menuInput = _input as IMenuInput;
            if (_death == null || _menuInput == null || _profile == null)
            {
                Debug.LogError($"{nameof(GameOverScreen)}: needs Death (the scene's Player Death), Input (Input " +
                               "System Menu Input on this object) and Profile (Tuning/UI/GameOverProfile).", this);
                enabled = false;
                return;
            }
            _input.enabled = false;
            _onFinished = HandleFinished;
            _death.Finished += _onFinished;
        }

        void OnValidate()
        {
            if (_input != null && !(_input is IMenuInput) && _input.TryGetComponent(out IMenuInput found))
                _input = found as MonoBehaviour;
        }

        void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _root = root?.Q(RootName);
            _score = root?.Q<Label>(ScoreName);
            _best = root?.Q<Label>(BestName);
            _newBest = root?.Q(NewBestName);
            _replay = root?.Q(ReplayName);
            _menu = root?.Q(MenuName);
            _title = root?.Q(TitleName);
            _ship = root?.Q(ShipName);
            _scoreBox = root?.Q(ScoreBoxName);
            _bestBox = root?.Q(BestBoxName);
            _bestCaption = root?.Q(BestCaptionName);
            _choices = root?.Q(ChoicesName);
            if (_root == null || _score == null || _best == null || _newBest == null || _replay == null || _menu == null ||
                _title == null || _ship == null || _scoreBox == null || _bestBox == null || _bestCaption == null || _choices == null)
            {
                Debug.LogError($"{nameof(GameOverScreen)}: the UI Document needs Source Asset = UI/GameOver/GameOver.", this);
                enabled = false;
                return;
            }
            _root.style.display = DisplayStyle.None;
        }

        void OnDestroy()
        {
            if (_death != null && _onFinished != null) _death.Finished -= _onFinished;
            if (IsShowing) Time.timeScale = 1f;
        }

        private void HandleFinished(bool runOver)
        {
            if (runOver && enabled && _root != null) Show();
        }

        /// <summary>Starts bringing the screen in, over a game that slows down to a stop.</summary>
        public void Show()
        {
            long score = ServiceLocator.TryGet(out IScoreReadout readout) ? readout.Score : 0;
            var book = new BestScoreBook(new PlayerPrefsBestScoreStore());
            bool newBest = book.Record(SceneManager.GetActiveScene().name, score, out long best);

            _finalScore = score;
            _best.text = Digits(best);
            _newBest.style.display = newBest ? DisplayStyle.Flex : DisplayStyle.None;
            _bestCaption.style.display = newBest ? DisplayStyle.None : DisplayStyle.Flex;
            ShowShip();
            _root.style.display = DisplayStyle.Flex;
            Select(0);
            IsShowing = true;
            _input.enabled = true;
            if (_hud != null) _hud.SetVisible(false);
            if (_camera != null) MoveCamera();
            _timeline = new GameOverTimeline(_profile);
            Apply();
        }

        /// <summary>The portrait of the ship that was flown. A ship without one leaves the place empty.</summary>
        private void ShowShip()
        {
            var look = _death.Life.GetComponent<ShipLook>();
            var portrait = look != null && look.Design != null ? look.Design.Portrait : null;
            _ship.style.display = portrait != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (portrait != null) _ship.style.backgroundImage = new StyleBackground(portrait);
        }

        private void MoveCamera()
        {
            var ship = _death.Life.Ship;
            float distance = Camera.main != null ? Vector3.Distance(Camera.main.transform.position, ship.transform.position) : 1f;
            _camera.Begin(_profile.EndView(ship.Position.Angle), distance);
        }

        void Update()
        {
            if (!IsShowing) return;
            bool wasDone = _timeline.IsDone;
            if (!wasDone)
            {
                _timeline.Tick(Time.unscaledDeltaTime);
                Apply();
            }
            if (_menuInput.ConsumePrevious()) Select(0);
            if (_menuInput.ConsumeNext()) Select(1);
            _menuInput.ConsumeBack();
            if (!_menuInput.ConsumeConfirm()) return;
            if (!wasDone)
            {
                _timeline.Skip();       // the first press only hurries the screen along, so nobody leaves it by accident
                Apply();
                return;
            }
            Time.timeScale = 1f;
            SceneManager.LoadScene(_choice == 0 ? SceneManager.GetActiveScene().name : _menuScene);
        }

        private void Apply()
        {
            Time.timeScale = _timeline.GameSpeed;
            if (_camera != null) _camera.SetProgress(_timeline.Camera);
            _title.style.opacity = _timeline.Title;
            _title.style.translate = new StyleTranslate(new Translate(-_profile.TitleSlide * (1f - _timeline.Title), 0f));
            _ship.style.opacity = Mathf.Clamp01(_timeline.Ship * 2f);
            _ship.style.translate = new StyleTranslate(new Translate(_profile.ShipSlide * (1f - _timeline.Ship), 0f));
            _scoreBox.style.opacity = _timeline.ScoreVisible;
            _bestBox.style.opacity = _timeline.Best;
            _choices.style.opacity = _timeline.Choices;

            long shown = _timeline.CountedScore(_finalScore);
            if (shown == _shownScore) return;
            _shownScore = shown;
            _score.text = Digits(shown);
        }

        private void Select(int choice)
        {
            _choice = choice;
            _replay.EnableInClassList(SelectedClass, choice == 0);
            _menu.EnableInClassList(SelectedClass, choice == 1);
        }

        private static string Digits(long value) => value.ToString("D5", CultureInfo.InvariantCulture);
    }
}
