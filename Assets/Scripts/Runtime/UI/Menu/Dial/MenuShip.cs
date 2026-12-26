using CylinderShooter.Core;
using CylinderShooter.Core.UI;
using CylinderShooter.Effects;
using CylinderShooter.Ship;
using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// The player's ship in the menu: it flies ahead in the tunnel. While a ship is being chosen it comes close and turns,
    /// and changing it takes the old one apart into its cubes and forms the new one, as ships do in the game.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(10)]
    public sealed class MenuShip : MonoBehaviour
    {
        [SerializeField] private DialMenu _menu;
        [Tooltip("The mesh of the whole ship: the child 'Model'.")]
        [SerializeField] private MeshFilter _model;
        [Tooltip("The ship as loose cubes: the child 'Forming Ship'.")]
        [SerializeField] private SpawnInEffect _forming;
        [Tooltip("The light of the engine: the child 'Engine Glow'.")]
        [SerializeField] private Transform _engine;

        private readonly SwapProgress<ShipDesign> _swap = new SwapProgress<ShipDesign>();
        private MeshRenderer _modelRenderer;
        private IShipChoice _choice;
        private ShipDesign _drawn;
        private bool _drawnWhole;
        private float _show;
        private float _showTime;

        /// <summary>The ship to be seen now.</summary>
        public ShipDesign Shown => _swap.Shown;
        public bool IsWhole => _swap.IsWhole;

        private void Start()
        {
            string problem = _menu == null ? "'Menu' is empty: drag in the Dial Menu" :
                _model == null ? "'Model' is empty: drag in the child 'Model'" :
                !_model.TryGetComponent(out _modelRenderer) ? "'Model' has no Mesh Renderer" :
                _forming == null ? "'Forming' is empty: drag in the child 'Forming Ship'" :
                _engine == null ? "'Engine' is empty: drag in the child 'Engine Glow'" :
                !ServiceLocator.TryGet(out _choice) ? "nobody knows which ship is chosen: the scene needs a Menu Services object" :
                _choice.DesignOf(ShipChoiceBook.FirstPlayer) == null ? "the Ship Roster (Tuning/Player/Ships) is empty" : null;
            if (problem != null)
            {
                Debug.LogError($"{nameof(MenuShip)}: {problem}.", this);
                enabled = false;
                return;
            }
            _forming.Initialize();
        }

        private void LateUpdate()
        {
            if (!_menu.enabled) return;
            var profile = _menu.Profile;
            float deltaTime = Time.unscaledDeltaTime;
            var offered = _menu.Chosen.ShipOffer;
            bool onShow = offered != null;

            if (onShow) _showTime += deltaTime;
            _show += ((onShow ? 1f : 0f) - _show) * (1f - Mathf.Exp(-profile.ShowRate * deltaTime));
            if (!onShow && _show < 0.01f) _showTime = 0f;

            _swap.Tick(onShow ? offered.Design : _choice.DesignOf(ShipChoiceBook.FirstPlayer), deltaTime, profile.ApartSeconds, profile.FormSeconds);
            Draw();

            var pose = MenuShipPose.At(profile, Time.unscaledTime, _show, _showTime, _menu.Tunnel.Launch);
            transform.SetLocalPositionAndRotation(pose.Position, pose.Rotation);
        }

        private void Draw()
        {
            var design = _swap.Shown;
            bool whole = _swap.IsWhole;
            if (design != _drawn || whole != _drawnWhole)
            {
                _drawn = design;
                _drawnWhole = whole;
                _model.sharedMesh = design.Model;
                _modelRenderer.sharedMaterial = design.Material;
                _modelRenderer.enabled = whole;
                _engine.localPosition = design.Nozzle;
                _engine.gameObject.SetActive(whole);
                if (whole) _forming.Hide();
                else _forming.Show(design.FormingShape, transform.position, transform.rotation);
            }
            if (!whole) _forming.SetProgress(_swap.Progress);
        }
    }
}
