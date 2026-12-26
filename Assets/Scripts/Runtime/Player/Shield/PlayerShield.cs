using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>Puts a shield round the player's ship.</summary>
    public interface IPlayerShield
    {
        bool IsUp { get; }

        /// <summary>False when there is no ship that can be protected.</summary>
        bool Raise(float duration);

        void Lower();
    }

    /// <summary>
    /// A bubble round the ship. While it is up the ship can't be hit, and whatever touches the bubble's edge bursts, the
    /// same way as on an invulnerable ship. It is its own object that follows the ship, so the ship itself doesn't change.
    /// GameInstaller connects it. The object stays active; only its visual is shown and hidden.
    /// </summary>
    [DefaultExecutionOrder(120)]    // after the ship has moved, and after the drone that may raise it
    public sealed class PlayerShield : MonoBehaviour, IPlayerShield
    {
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");

        [Tooltip("Size and look (Tuning/Player/Player_Shield).")]
        [SerializeField] private ShieldProfile _profile;
        [Tooltip("The bubble: a child with a sphere of diameter 1 and the Shield material. Hidden while the shield is down.")]
        [SerializeField] private MeshRenderer _bubble;

        private ShieldState _state;
        private PlayerLife _life;
        private float _cylinderRadius;
        private MaterialPropertyBlock _properties;

        public bool IsUp => _state != null && _state.IsUp;

        /// <summary>Called by GameInstaller, before this object's own Awake. False when something is missing.</summary>
        public bool Initialize(PlayerLife life, float cylinderRadius)
        {
            string missing =
                _profile == null ? "its 'Profile' (Tuning/Player/Player_Shield)" :
                _bubble == null ? "its 'Bubble' (the child with the sphere)" :
                life == null ? "the player's life: set 'Player Life' on GameInstaller to the Ship" : null;
            if (missing != null)
            {
                Debug.LogError($"{nameof(PlayerShield)} '{name}' will not work: it needs {missing}.", this);
                enabled = false;
                return false;
            }
            _state = new ShieldState(_profile);
            _properties = new MaterialPropertyBlock();
            _life = life;
            _cylinderRadius = cylinderRadius;
            _bubble.gameObject.SetActive(false);
            return true;
        }

        public bool Raise(float duration)
        {
            if (_state == null || !_life.CanControl) return false;
            _state.Raise(duration);
            _life.GrantInvulnerability(_state.Remaining + _profile.Grace);
            _life.SetGuardRadius(_profile.Radius);
            _bubble.gameObject.SetActive(true);
            Show();
            return true;
        }

        /// <summary>Takes it away now. The ship's protection runs out by itself.</summary>
        public void Lower()
        {
            if (_state == null) return;
            _state.Lower();
            Hide();
        }

        private void LateUpdate()
        {
            if (!IsUp) return;
            if (_state.Tick(Time.deltaTime)) Hide();
            else Show();
        }

        private void Hide()
        {
            _life.SetGuardRadius(0f);
            _bubble.gameObject.SetActive(false);
        }

        private void Show()
        {
            var ship = _life.Ship.Position;
            transform.SetPositionAndRotation(ship.ToWorld(_cylinderRadius),
                Quaternion.LookRotation(CylinderSpace.Outward(ship.Angle), Vector3.up));
            _bubble.transform.localScale = Vector3.one * (2f * _profile.Radius * _state.Size);
            _properties.SetFloat(StrengthId, _state.Brightness);
            _bubble.SetPropertyBlock(_properties);
        }
    }
}
