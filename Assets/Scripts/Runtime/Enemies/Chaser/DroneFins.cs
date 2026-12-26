using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>
    /// Shows what a drone's pilot is doing: the fins open when it brakes and before it lunges, and it trembles just before.
    /// Looks only; the pilot decides where it flies.
    /// </summary>
    [DefaultExecutionOrder(50)]     // after the drone has moved
    public sealed class DroneFins : MonoBehaviour
    {
        private const float SmallestTurn = 0.05f;      // degrees; less can't be seen, so nothing has to move

        [Tooltip("The script that flies the drone, e.g. Chaser.")]
        [SerializeField] private MonoBehaviour _drone;
        [Tooltip("The whole model inside this object: it trembles before a lunge.")]
        [SerializeField] private Transform _model;
        [Tooltip("The fins, placed folded. Each one opens round its own X axis.")]
        [SerializeField] private Transform[] _fins;
        [Tooltip("Assets/Tuning/Enemies/ChaserFins.")]
        [SerializeField] private DroneFinsProfile _profile;

        private IDroneReadout _readout;
        private Quaternion[] _folded;
        private Vector3 _still;
        private DampedSpring _opening;
        private float _shown;
        private bool _trembles;

        private void OnValidate()
        {
            if (_drone != null && _drone is not IDroneReadout && _drone.TryGetComponent(out IDroneReadout found))
                _drone = found as MonoBehaviour;
        }

        private void Awake()
        {
            _readout = _drone as IDroneReadout;
            bool finsMissing = _fins == null || _fins.Length == 0 || System.Array.IndexOf(_fins, null) >= 0;
            if (_readout == null || _model == null || _profile == null || finsMissing)
            {
                Debug.LogError("DroneFins needs 'Drone' (the Chaser on this object), 'Model' (the model inside it), 'Fins' " +
                               "(every fin, none empty) and 'Profile' (Assets/Tuning/Enemies/ChaserFins).", this);
                enabled = false;
                return;
            }
            _still = _model.localPosition;
            _folded = new Quaternion[_fins.Length];
            for (int i = 0; i < _fins.Length; i++) _folded[i] = _fins[i].localRotation;
        }

        private void OnEnable()
        {
            if (_folded == null) return;
            _opening = default;         // folded, like the shape that just formed
            Show(0f);
        }

        private void LateUpdate()
        {
            float warning = _readout.Warning;
            float open = Mathf.Max(_readout.Brake * _profile.BrakeAngle, warning > 0f ? _profile.WarningAngle : 0f);
            _opening.Step(open, _profile.Stiffness, _profile.Damping, Time.deltaTime);
            if (Mathf.Abs(_opening.Value - _shown) > SmallestTurn) Show(_opening.Value);

            if (warning <= 0f && !_trembles) return;
            _trembles = warning > 0f;
            float t = Time.time;
            _model.localPosition = _still +
                                   new Vector3(0f, Mathf.Sin(t * 144f), Mathf.Cos(t * 186f)) * (_profile.Tremble * warning);
        }

        private void Show(float degrees)
        {
            _shown = degrees;
            var turn = Quaternion.Euler(degrees, 0f, 0f);
            for (int i = 0; i < _fins.Length; i++) _fins[i].localRotation = _folded[i] * turn;
        }

        private void OnDisable()
        {
            if (_folded == null) return;
            Show(0f);
            _model.localPosition = _still;
            _trembles = false;
        }
    }
}
