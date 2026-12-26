using CylinderShooter.Core.UI;
using UnityEngine;

namespace CylinderShooter.GameOver
{
    /// <summary>When the parts of the game over screen come in, and where the camera goes behind it.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/UI/Game Over Profile")]
    public sealed class GameOverProfile : ScriptableObject, IGameOverTiming
    {
        [Header("Timing (X = seconds after the screen opens, Y = seconds it takes)")]
        [Tooltip("The camera swings from the game to the view along the ring.")]
        [SerializeField] private Vector2 _cameraMove = new Vector2(0f, 1.6f);
        [Tooltip("GAME OVER slides in.")]
        [SerializeField] private Vector2 _title = new Vector2(1.25f, 0.45f);
        [Tooltip("The ship flies in from the right.")]
        [SerializeField] private Vector2 _ship = new Vector2(1.35f, 0.7f);
        [Tooltip("The score counts up.")]
        [SerializeField] private Vector2 _score = new Vector2(1.5f, 0.9f);
        [Tooltip("The best score fades in.")]
        [SerializeField] private Vector2 _best = new Vector2(2.2f, 0.3f);
        [Tooltip("Try again and Exit fade in.")]
        [SerializeField] private Vector2 _choices = new Vector2(2.4f, 0.3f);
        [Tooltip("The game behind the screen slows down to a stop. Start it late enough for the explosion to burn out.")]
        [SerializeField] private Vector2 _freeze = new Vector2(1f, 1.7f);

        [Header("Slides (pixels on a 1920 x 1080 screen)")]
        [Tooltip("How far left of its place the title starts.")]
        [SerializeField] private float _titleSlide = 70f;
        [Tooltip("How far right of its place the ship starts.")]
        [SerializeField] private float _shipSlide = 420f;

        [Header("Camera (metres, seen from where the ship died)")]
        [Tooltip("Where the camera ends up. X = along the ring (minus = to the right on screen), Y = height, Z = distance " +
                 "from the middle of the city. The ring itself is at 60.")]
        [SerializeField] private Vector3 _cameraPosition = new Vector3(-27f, -1f, 77f);
        [Tooltip("The point it looks at, measured the same way.")]
        [SerializeField] private Vector3 _lookAt = new Vector3(34f, 5f, 52f);
        [Tooltip("How wide it sees at the end, in degrees. The game uses 47.")]
        [SerializeField, Range(10f, 100f)] private float _fieldOfView = 56f;

        public Vector2 CameraMove => _cameraMove;
        public Vector2 Title => _title;
        public Vector2 Ship => _ship;
        public Vector2 Score => _score;
        public Vector2 Best => _best;
        public Vector2 Choices => _choices;
        public Vector2 Freeze => _freeze;
        public float TitleSlide => _titleSlide;
        public float ShipSlide => _shipSlide;

        /// <summary>The last view, for a ship that died at this angle.</summary>
        public OrbitView EndView(float angle) =>
            OrbitView.From(OrbitView.Around(angle, _cameraPosition), OrbitView.Around(angle, _lookAt), _fieldOfView);
    }
}
