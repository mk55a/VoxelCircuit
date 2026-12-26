using CylinderShooter.Core.UI;
using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// How the tunnel dial menu feels: the dial, the screens, the tunnel and the ship in it. Colours of the tunnel are on
    /// Materials/UI/Menu_Tunnel, sizes and colours of the text in UI/Menu/DialMenu.uss.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/UI/Dial Menu Profile")]
    public sealed class DialMenuProfile : ScriptableObject, ITunnelSettings, IMenuShipSettings
    {
        [Header("Dial")]
        [Tooltip("Degrees between two words, and how far the tunnel turns with each.")]
        [SerializeField, Range(10f, 60f)] private float _degreesPerWord = 24f;
        [Tooltip("How quickly the dial follows a key press. 9 = there in about a third of a second.")]
        [SerializeField, Min(0.1f)] private float _turnRate = 9f;
        [Tooltip("Size of the words next to the chosen one (1 = as big).")]
        [SerializeField, Range(0.1f, 1f)] private float _neighbourScale = 0.5f;

        [Header("Going from screen to screen")]
        [Tooltip("How quickly the words of a screen come and go.")]
        [SerializeField, Min(0.1f)] private float _screenRate = 8f;
        [Tooltip("Size of a screen that is still deeper in the tunnel.")]
        [SerializeField, Range(0.05f, 1f)] private float _deepScale = 0.4f;
        [Tooltip("Size of a screen when you have flown past it.")]
        [SerializeField, Range(1f, 4f)] private float _nearScale = 1.7f;

        [Header("Tunnel")]
        [Tooltip("Radius of the ring that fits the dial's circle, in metres.")]
        [SerializeField, Min(0.5f)] private float _ringRadius = 4.72f;
        [Tooltip("How far that ring is from the camera, in metres. Smaller = a wider view, the depth is felt more.")]
        [SerializeField, Min(1f)] private float _ringDistance = 10f;
        [Tooltip("Rings per second while nothing happens.")]
        [SerializeField, Min(0f)] private float _cruiseSpeed = 0.9f;
        [Tooltip("Rings flown through when a screen opens, and back again.")]
        [SerializeField, Min(0f)] private float _ringsPerScreen = 5f;
        [Tooltip("How quickly the tunnel makes that move and follows the dial.")]
        [SerializeField, Min(0.1f)] private float _followRate = 6f;

        [Header("Starting a level")]
        [Tooltip("Seconds from Enter until the level may start. It starts later if loading takes longer.")]
        [SerializeField, Min(0f)] private float _launchSeconds = 1.6f;
        [Tooltip("Extra rings per second at the end of the dive.")]
        [SerializeField, Min(0f)] private float _launchSpeed = 14f;
        [Tooltip("How far the ship flies ahead during the dive, in metres.")]
        [SerializeField, Min(0f)] private float _launchDistance = 160f;

        [Header("Ship flying in the tunnel (metres from the camera, the tunnel's middle is 0, 0)")]
        [SerializeField] private Vector3 _flyingPlace = new Vector3(0.2f, -1.45f, 13f);
        [Tooltip("How far it sways sideways and up, in metres.")]
        [SerializeField] private Vector2 _flyingSway = new Vector2(0.45f, 0.12f);
        [Tooltip("How far it leans over while swaying, in degrees.")]
        [SerializeField, Range(0f, 60f)] private float _flyingRoll = 14f;
        [Tooltip("How far you look down on it, in degrees.")]
        [SerializeField, Range(0f, 45f)] private float _tilt = 17f;

        [Header("Ship on show (the Ships screen)")]
        [SerializeField] private Vector3 _showPlace = new Vector3(0f, 0f, 8f);
        [Tooltip("Degrees per second it turns.")]
        [SerializeField] private float _showTurnSpeed = 28f;
        [Tooltip("The side it shows first, in degrees. 0 = from behind, 90 = the nose to the right.")]
        [SerializeField, Range(-180f, 180f)] private float _showStartAngle = -70f;
        [Tooltip("How quickly it comes closer and goes back.")]
        [SerializeField, Min(0.1f)] private float _showRate = 5f;
        [Tooltip("Seconds in which the old ship falls apart into cubes.")]
        [SerializeField, Min(0f)] private float _apartSeconds = 0.2f;
        [Tooltip("Seconds in which the new ship forms.")]
        [SerializeField, Min(0f)] private float _formSeconds = 0.5f;

        public float DegreesPerWord => _degreesPerWord;
        public float TurnRate => _turnRate;
        public float NeighbourScale => _neighbourScale;
        public float ScreenRate => _screenRate;
        public float DeepScale => _deepScale;
        public float NearScale => _nearScale;
        public float RingRadius => _ringRadius;
        public float RingDistance => _ringDistance;
        public float CruiseSpeed => _cruiseSpeed;
        public float RingsPerScreen => _ringsPerScreen;
        public float FollowRate => _followRate;
        public float LaunchSeconds => _launchSeconds;
        public float LaunchSpeed => _launchSpeed;
        public float LaunchDistance => _launchDistance;
        public Vector3 FlyingPlace => _flyingPlace;
        public Vector2 FlyingSway => _flyingSway;
        public float FlyingRoll => _flyingRoll;
        public float Tilt => _tilt;
        public Vector3 ShowPlace => _showPlace;
        public float ShowTurnSpeed => _showTurnSpeed;
        public float ShowStartAngle => _showStartAngle;
        public float ShowRate => _showRate;
        public float ApartSeconds => _apartSeconds;
        public float FormSeconds => _formSeconds;
    }
}
