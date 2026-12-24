using CylinderShooter.Core;
using CylinderShooter.Effects;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// Shows the player's next ship forming out of its own cubes, where the last one was lost, with the effect enemies
    /// materialise with. It fills the last part of the respawn wait, so the ship is whole at the moment it can be flown.
    /// Only a look: when the ship is back is decided by <see cref="PlayerLife"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShipReforming : MonoBehaviour
    {
        [Tooltip("Draws the cubes: the child 'Forming Ship' (Spawn In Effect with the Ship_Spawn_In material).")]
        [SerializeField] private SpawnInEffect _effect;
        [Tooltip("The ship as loose cubes. Only used when the ship has no Ship Look: otherwise its design has the shape.")]
        [SerializeField] private Mesh _shape;

        private PlayerLife _life;
        private float _formSeconds;

        public bool IsForming { get; private set; }

        /// <summary>Called once by the death sequence, which knows the player.</summary>
        public void Initialize(PlayerLife life, float formSeconds)
        {
            string problem = _effect == null ? "Effect is empty: drag the child 'Forming Ship'." :
                _shape == null ? "Shape is empty: use Art/Ships/Ship_SpawnIn." : null;
            if (problem != null)
            {
                Debug.LogError($"{nameof(ShipReforming)}: {problem} (Cylinder Shooter > Player > Set Up Ship Re-Forming " +
                               "fills in both.)", this);
                enabled = false;
                return;
            }
            _life = life;
            if (life.TryGetComponent<ShipLook>(out var look) && look.Design != null && look.Design.FormingShape != null)
                _shape = look.Design.FormingShape;
            _formSeconds = formSeconds;
            _effect.Initialize();
            // The real ship appears in this same event, so the two are never drawn together and there is no gap.
            _life.OnStatusChanged += HandleStatusChanged;
        }

        private void OnDestroy()
        {
            if (_life != null) _life.OnStatusChanged -= HandleStatusChanged;
        }

        private void Update()
        {
            if (_life == null || _life.Status != PlayerStatus.Respawning) return;
            float left = _life.RespawnRemaining;
            if (left >= _formSeconds) return;
            if (!IsForming)
            {
                IsForming = true;
                var ship = _life.Ship.transform;
                _effect.Show(_shape, ship.position, ship.rotation);
            }
            _effect.SetProgress(1f - left / _formSeconds);
        }

        private void HandleStatusChanged(PlayerStatus status)
        {
            if (!IsForming) return;
            IsForming = false;
            _effect.Hide();
        }
    }
}
