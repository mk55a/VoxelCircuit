using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>How a drone's fins move. Looks only.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Drone Fins Profile")]
    public sealed class DroneFinsProfile : ScriptableObject
    {
        [Tooltip("How far the fins open when it brakes as hard as it can, in degrees more than folded.")]
        [SerializeField, Range(0f, 90f)] private float _brakeAngle = 46f;
        [Tooltip("How far they open as a warning before it lunges, in degrees more than folded.")]
        [SerializeField, Range(0f, 90f)] private float _warningAngle = 50f;
        [Tooltip("How quickly they open and fold. 20 = in about a sixth of a second.")]
        [SerializeField, Min(0.1f)] private float _stiffness = 20f;
        [Tooltip("1 = they stop without swinging past, 0.4 = they flap a little.")]
        [SerializeField, Range(0f, 1f)] private float _damping = 0.4f;
        [Tooltip("How far the whole drone trembles just before it lunges, in metres.")]
        [SerializeField, Min(0f)] private float _tremble = 0.05f;

        public float BrakeAngle => _brakeAngle;
        public float WarningAngle => _warningAngle;
        public float Stiffness => _stiffness;
        public float Damping => _damping;
        public float Tremble => _tremble;
    }
}
