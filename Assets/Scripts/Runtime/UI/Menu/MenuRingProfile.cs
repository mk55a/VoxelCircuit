using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>Tuning for the curved menu ring: how much each panel bends, how far apart panels sit, how fast it turns.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/UI/Menu Ring Profile")]
    public sealed class MenuRingProfile : ScriptableObject
    {
        [Tooltip("How much of the ring one panel covers, in degrees. More = a more curved panel. The panel's height " +
                 "follows from this so the UI image is never stretched.")]
        [SerializeField, Range(10f, 150f)] private float _panelBendDegrees = 66f;
        [Tooltip("Extra degrees between one panel's edge and the next. Big enough that panels at rest are round the " +
                 "back of the ring, fully out of view (the camera sees about 70 degrees round the ring).")]
        [SerializeField, Range(0f, 180f)] private float _gapDegrees = 100f;
        [Tooltip("How fast the ring turns to the chosen panel (per second). 9 closes about 60% of the gap in 0.1 s.")]
        [SerializeField, Min(0.1f)] private float _turnRate = 9f;

        public float PanelBendDegrees => _panelBendDegrees;
        public float GapDegrees => _gapDegrees;
        public float TurnRate => _turnRate;
    }
}
