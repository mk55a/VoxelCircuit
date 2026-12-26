using CylinderShooter.Combat;
using CylinderShooter.Core;
using CylinderShooter.Effects;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// Turns the player's ship into one of the <see cref="ShipDesign"/>s when the level starts. To fly another ship, put
    /// its design here; nothing else in the scene has to change. When the level was started from the main menu, the ship
    /// chosen there is flown instead.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]    // the ship's other components read their tuning and cubes in their own Awake
    [RequireComponent(typeof(ShipController), typeof(ShatterOnDestroyed))]
    public sealed class ShipLook : MonoBehaviour
    {
        [Tooltip("The ship to fly (Tuning/Player/Ships): Ship_Shard, Ship_Beetle or Ship_Kestrel. Read when the level starts. " +
                 "A level started from the main menu flies the ship chosen there.")]
        [SerializeField] private ShipDesign _design;

        [Header("Parts")]
        [Tooltip("The mesh of the model under 'Model'.")]
        [SerializeField] private MeshFilter _model;
        [Tooltip("The 'Exhaust' object under 'Model'.")]
        [SerializeField] private Transform _nozzle;
        [Tooltip("The 'Wing Streak Right Emitter' under 'Model'.")]
        [SerializeField] private Transform _rightWingTip;
        [Tooltip("The 'Wing Streak Left Emitter' under 'Model'.")]
        [SerializeField] private Transform _leftWingTip;

        [Tooltip("The Mesh Renderer of 'Engine Vapour' on the ship. Only needed for designs with their own Engine Vapour.")]
        [SerializeField] private MeshRenderer _engineVapour;

        public ShipDesign Design => _design;

        private void Awake()
        {
            if (ServiceLocator.TryGet<IShipChoice>(out var choice))
            {
                var chosen = choice.DesignOf(ShipChoiceBook.FirstPlayer);
                if (chosen != null) _design = chosen;
            }
            string problem =
                _design == null ? "'Design' is empty: use one of Tuning/Player/Ships" :
                _design.MissingField != null ? $"'{_design.MissingField}' is empty on the design '{_design.name}'" :
                _model == null ? "'Model' is empty: drag in the model under 'Model'" :
                !_model.TryGetComponent<MeshRenderer>(out _) ? $"'{_model.name}' (field 'Model') has no Mesh Renderer" :
                _nozzle == null ? "'Nozzle' is empty: drag in 'Exhaust'" :
                _rightWingTip == null ? "'Right Wing Tip' is empty: drag in 'Wing Streak Right Emitter'" :
                _leftWingTip == null ? "'Left Wing Tip' is empty: drag in 'Wing Streak Left Emitter'" :
                _design.Exhaust != null && !_nozzle.TryGetComponent<ThrusterExhaust>(out _)
                    ? $"'{_nozzle.name}' (field 'Nozzle') has no Thruster Exhaust for the design's 'Exhaust'" :
                _design.EngineVapour != null && _engineVapour == null
                    ? "'Engine Vapour' is empty: drag in 'Engine Vapour'" : null;
            if (problem != null)
            {
                Debug.LogError($"{nameof(ShipLook)} on '{name}': {problem}. The ship stays as it is in the prefab.", this);
                enabled = false;
                return;
            }
            GetComponent<ShipController>().UseTuning(_design.Tuning);
            GetComponent<ShatterOnDestroyed>().UseVoxels(_design.Voxels);
            _model.sharedMesh = _design.Model;
            _model.GetComponent<MeshRenderer>().sharedMaterial = _design.Material;
            _nozzle.localPosition = _design.Nozzle;
            _rightWingTip.localPosition = _design.WingTip;
            _leftWingTip.localPosition = Vector3.Scale(_design.WingTip, new Vector3(-1f, 1f, 1f));

            // Empty on a design = what the prefab has.
            if (_design.Exhaust != null) _nozzle.GetComponent<ThrusterExhaust>().UseProfile(_design.Exhaust);
            if (_design.EngineVapour != null) _engineVapour.sharedMaterial = _design.EngineVapour;
            if (_design.Bullets != null && TryGetComponent<MainCannon>(out var cannon)) cannon.UseBullets(_design.Bullets);
        }
    }
}
