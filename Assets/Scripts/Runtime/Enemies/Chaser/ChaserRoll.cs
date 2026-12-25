using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>
    /// Keeps the Chaser's model the right way up: it rolls over smoothly when the Chaser turns back, and leans a little so
    /// the camera sees its roof and not only its thin side. Looks only; the Chaser decides where it points.
    /// </summary>
    [DefaultExecutionOrder(50)]     // after the Chaser has turned
    public sealed class ChaserRoll : MonoBehaviour
    {
        [Tooltip("The model inside this object (not the object itself).")]
        [SerializeField] private Transform _model;
        [Tooltip("Where the lean and the speed of the roll come from: Assets/Tuning/Enemies/ChaserTuning.")]
        [SerializeField] private ChaserTuning _tuning;

        private Quaternion _baseRotation;
        private bool _initialized;
        private UprightRoll _roll;
        private Vector3 _up;

        private void Awake()
        {
            if (_model == null || _model == transform || !_model.IsChildOf(transform) || _tuning == null)
            {
                Debug.LogError("ChaserRoll needs 'Model' (the model inside the Chaser, not the Chaser itself) and 'Tuning' " +
                               "(Assets/Tuning/Enemies/ChaserTuning).", this);
                enabled = false;
                return;
            }
            _baseRotation = _model.localRotation;
            _initialized = true;
        }

        private void OnEnable()
        {
            if (!_initialized) return;
            _roll.Reset();              // as it was built, so it matches the shape that just formed
            _up = Vector3.zero;
            _model.localRotation = _baseRotation;
        }

        private void LateUpdate()
        {
            Vector3 up = transform.up;
            if (Vector3.Dot(up, _up) < 0f) _roll.Turned();
            _up = up;

            // The camera looks at the ring from outside; which side of the model that is depends on where it is flying.
            Vector3 at = transform.position;
            bool cameraOnRight = Vector3.Dot(transform.right, new Vector3(at.x, 0f, at.z)) > 0f;
            _roll.Step(cameraOnRight ? -_tuning.Lean : _tuning.Lean, _tuning.RollRate, Time.deltaTime);
            _model.localRotation = _baseRotation * Quaternion.AngleAxis(_roll.Angle, Vector3.forward);
        }

        private void OnDisable()
        {
            if (_initialized && _model != null) _model.localRotation = _baseRotation;
        }
    }
}
