using System;
using System.Globalization;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
using CylinderShooter.Core.UI;
using CylinderShooter.Scoring;
using CylinderShooter.Ship;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CylinderShooter.GameOver
{
    /// <summary>
    /// Shown when the run ends (the death sequence finished on the last life): the run's score, the best score for
    /// this level (saved on the player's machine, with NEW BEST when beaten), and Replay / Menu, chosen with Left/Right
    /// and Enter like the main menu. The game is frozen while it shows. The look is UI/GameOver/GameOver.uxml + .uss.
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
        private const string SelectedClass = "choice--selected";

        [Tooltip("The scene's Player Death object: the screen appears when it finishes on the last life.")]
        [SerializeField] private PlayerDeathSequence _death;
        [Tooltip("Menu keys (Input System Menu Input on this object). Switched on only while the screen shows.")]
        [SerializeField] private MonoBehaviour _input;
        [Tooltip("Scene the Menu choice loads (must be in the build's scene list).")]
        [SerializeField] private string _menuScene = "MainMenuScene";

        private IMenuInput _menuInput;
        private VisualElement _root;
        private Label _score;
        private Label _best;
        private VisualElement _newBest;
        private VisualElement _replay;
        private VisualElement _menu;
        private Action<bool> _onFinished;
        private int _choice;

        public bool IsShowing { get; private set; }

        void Awake()
        {
            _menuInput = _input as IMenuInput;
            if (_death == null || _menuInput == null)
            {
                Debug.LogError($"{nameof(GameOverScreen)}: needs Death (the scene's Player Death) and Input (Input " +
                               "System Menu Input on this object).", this);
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
            if (_root == null || _score == null || _best == null || _newBest == null || _replay == null || _menu == null)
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

        /// <summary>Shows the result and freezes the game.</summary>
        public void Show()
        {
            long score = ServiceLocator.TryGet(out IScoreReadout readout) ? readout.Score : 0;
            var book = new BestScoreBook(new PlayerPrefsBestScoreStore());
            bool newBest = book.Record(SceneManager.GetActiveScene().name, score, out long best);

            _score.text = Digits(score);
            _best.text = "BEST " + Digits(best);
            _newBest.style.display = newBest ? DisplayStyle.Flex : DisplayStyle.None;
            _root.style.display = DisplayStyle.Flex;
            Select(0);
            IsShowing = true;
            _input.enabled = true;
            Time.timeScale = 0f;
        }

        void Update()
        {
            if (!IsShowing) return;
            if (_menuInput.ConsumePrevious()) Select(0);
            if (_menuInput.ConsumeNext()) Select(1);
            _menuInput.ConsumeBack();
            if (!_menuInput.ConsumeConfirm()) return;
            Time.timeScale = 1f;
            SceneManager.LoadScene(_choice == 0 ? SceneManager.GetActiveScene().name : _menuScene);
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
