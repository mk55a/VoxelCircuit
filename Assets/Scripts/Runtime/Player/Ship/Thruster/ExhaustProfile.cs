using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// How one kind of engine exhaust behaves ("Kestrel Exhaust", "Beetle Exhaust", later enemy engines).
    /// Colours and shape live in the flame material; this asset holds size, brightness and response.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Effects/Exhaust Profile")]
    public sealed class ExhaustProfile : ScriptableObject
    {
        [Header("Kind of flame")]
        [Tooltip("The flame's material: VoxelCircuit/Exhaust is a pointed flame, VoxelCircuit/Heavy Exhaust a thick column. Empty = the material in the prefab.")]
        [SerializeField] private Material _flame;
        [Tooltip("Height of the nozzle in metres, which is the thickness of the flame at a width of 1. 0 = the size in the prefab.")]
        [SerializeField, Min(0f)] private float _nozzleHeight;

        [Header("States")]
        [SerializeField] private ExhaustState _idle = new ExhaustState(0.35f, 0.8f, 1.1f, 0.4f);
        [SerializeField] private ExhaustState _cruise = new ExhaustState(0.9f, 1f, 1.8f, 1.2f);
        [SerializeField] private ExhaustState _boost = new ExhaustState(2.6f, 1.35f, 3.2f, 3.5f);

        [Header("Boost build-up")]
        [Tooltip("Length and width at full build-up, times the boost state. 1 = the flame only changes colour.")]
        [SerializeField, Min(1f)] private float _heatSize = 1.15f;
        [Tooltip("Brightness at full build-up, times the boost state. Keep the boost state dim: a flame that starts bright " +
                 "is white already, and its change of colour can't be seen.")]
        [SerializeField, Min(1f)] private float _heatBrightness = 1.25f;

        [Header("Moving gas")]
        [Tooltip("Metres per second at which the gas streams back inside the flame: X = normal, Y = at full build-up.")]
        [SerializeField] private Vector2 _gasSpeed = new Vector2(12f, 20f);

        [Tooltip("How much the flame leans along the path flown in a climb or a dive. 0 = always straight, 1 = completely.")]
        [SerializeField, Range(0f, 1f)] private float _lean = 0.6f;
        [Tooltip("How fast it gets there, per second.")]
        [SerializeField, Min(0f)] private float _leanRate = 14f;

        [Header("Response")]
        [Tooltip("How fast the exhaust grows towards a higher level, per second. Higher = snappier flare on boost.")]
        [SerializeField, Min(0f)] private float _riseRate = 14f;
        [Tooltip("How fast it shrinks back, per second. Lower = a longer, calmer settle after boost.")]
        [SerializeField, Min(0f)] private float _fallRate = 3.5f;

        public Material Flame => _flame;
        public float NozzleHeight => _nozzleHeight;
        public float HeatSize => _heatSize;
        public float HeatBrightness => _heatBrightness;
        public float GasSpeed(float heat) => Mathf.Lerp(_gasSpeed.x, _gasSpeed.y, heat);
        public float Lean => _lean;
        public float LeanRate => _leanRate;
        public float RiseRate => _riseRate;
        public float FallRate => _fallRate;

        /// <param name="level">0 = idle, 1 = cruise, 2 = boost (see <see cref="ThrusterMath"/>).</param>
        public ExhaustState Evaluate(float level) => ExhaustState.Evaluate(_idle, _cruise, _boost, level);
    }
}
