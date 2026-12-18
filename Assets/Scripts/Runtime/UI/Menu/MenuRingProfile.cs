using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>Tuning for the curved menu ring: how many glass slots go round it, the gap between them, how fast it turns.</summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/UI/Menu Ring Profile")]
    public sealed class MenuRingProfile : ScriptableObject
    {
        [Tooltip("Glass slots evenly round the whole cylinder, always all drawn. Empty ones show as glass frames. " +
                 "Each takes 360 / this degrees. The scene needs this many Panel Slots and menu image slots: after " +
                 "changing it, run Cylinder Shooter > UI > Create Or Reset Main Menu Scene.")]
        [SerializeField, Range(3, 12)] private int _slotCount = 6;
        [Tooltip("Degrees of empty ring between one slot's edge and the next. Each panel bends (360 / Slot Count) - " +
                 "this. Smaller = panels almost touch; bigger = narrower panels with more space between them.")]
        [SerializeField, Range(0f, 60f)] private float _gapDegrees = 6f;
        [Tooltip("Brightness of a slot one step from the front (0 = invisible, 1 = as bright as the front one). " +
                 "Slots further round are dimmer still; the ones behind show through the glass as faint frames.")]
        [SerializeField, Range(0f, 1f)] private float _neighbourBrightness = 0.4f;
        [Tooltip("How fast the ring turns to the chosen panel (per second). 9 closes about 60% of the gap in 0.1 s.")]
        [SerializeField, Min(0.1f)] private float _turnRate = 9f;
        [Tooltip("Metres from the front panel to the camera. With the ring's radius (Tuning/UI/Menu_Cylinder) it sets " +
                 "how big the ring looks: a bigger radius with the camera kept close makes a wider, bigger ring.")]
        [SerializeField, Min(1f)] private float _cameraDistance = 14f;
        [Tooltip("Slots further round the ring than this many degrees stop drawing their inside, so their frames don't " +
                 "show through the front panel. They fade out over the next 20 degrees as the ring turns. Slots at the " +
                 "sides (60 degrees) keep their look. 180 = never hide.")]
        [SerializeField, Range(60f, 180f)] private float _hideBackBeyondDegrees = 100f;

        public int SlotCount => Mathf.Max(3, _slotCount);
        public float GapDegrees => _gapDegrees;
        public float NeighbourBrightness => _neighbourBrightness;
        public float TurnRate => _turnRate;
        public float CameraDistance => _cameraDistance;
        public float HideBackBeyondDegrees => _hideBackBeyondDegrees;

        /// <summary>Degrees over which a slot's inside fades out past <see cref="HideBackBeyondDegrees"/>.</summary>
        public const float BackFadeDegrees = 20f;

        /// <summary>How much of the ring one panel covers: its share of the circle minus the gap.</summary>
        public float PanelBendDegrees => Mathf.Max(5f, 360f / SlotCount - _gapDegrees);
    }
}
