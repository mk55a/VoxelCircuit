using CylinderShooter.Core.Arena;
using UnityEngine;

namespace CylinderShooter.Arena
{
    /// <summary>
    /// The arena's borders: the solid ring below, the beacons and the hidden field above. The field's values can be tuned
    /// while playing; the ring and beacons are baked, so after changing those run
    /// Cylinder Shooter > Arena > Add Arena Border To Open Scene again.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/World/Arena Border Profile")]
    public sealed class ArenaBorderProfile : ScriptableObject
    {
        [Header("Top: field (live)")]
        [Tooltip("Metres between the ship's highest position and the line. The ship's body needs about 0.5.")]
        [SerializeField, Range(0f, 3f)] private float _lineAboveLimit = 0.9f;
        [Tooltip("The field starts to light up when the ship is this close to its highest position, in metres.")]
        [SerializeField, Range(0.1f, 10f)] private float _revealDistance = 2.5f;
        [Tooltip("How quickly the field lights up and fades, per second. Higher = snappier.")]
        [SerializeField, Range(0.5f, 30f)] private float _revealSpeed = 8f;
        [Tooltip("How far the lit patch reaches to each side of the ship, in metres.")]
        [SerializeField, Range(1f, 15f)] private float _patchReach = 4.3f;
        [Tooltip("How tall the field is above the line, in metres.")]
        [SerializeField, Range(0.5f, 6f)] private float _fieldHeight = 2.5f;

        [Header("Top: beacons (baked)")]
        [Tooltip("Beacons round the whole ring. 32 is one every 12 m, so two or three are on screen.")]
        [SerializeField, Range(0, 96)] private int _beaconCount = 32;
        [Tooltip("How far a beacon's centre floats above the line, in metres.")]
        [SerializeField, Range(-1f, 3f)] private float _beaconLift = 0.3f;

        [Tooltip("Where a beacon's underside is, in metres from its centre. Enemies that hang from beacons are fixed here.")]
        [SerializeField, Range(-1f, 1f)] private float _beaconUnderside = -0.25f;

        [Header("Bottom: ring (baked)")]
        [Tooltip("Metres between the ship's lowest position and the top of the deck. 1 matches the floor debris lands on.")]
        [SerializeField, Range(0.5f, 5f)] private float _deckBelowLimit = 1f;
        [SerializeField] private RingLayoutSettings _ring = RingLayoutSettings.Default;

        public float LineAboveLimit => _lineAboveLimit;
        public float RevealDistance => _revealDistance;
        public float RevealSpeed => _revealSpeed;
        public float PatchReach => _patchReach;
        public float FieldHeight => _fieldHeight;
        public int BeaconCount => _beaconCount;
        public float BeaconLift => _beaconLift;
        /// <summary>Metres from the ship's highest position up to the underside of the beacons.</summary>
        public float HangPointAboveLimit => _lineAboveLimit + _beaconLift + _beaconUnderside;
        public float DeckBelowLimit => _deckBelowLimit;
        public RingLayoutSettings Ring => _ring;
    }
}
