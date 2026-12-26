using CylinderShooter.Combat;
using CylinderShooter.Effects;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// Everything that makes one of the player's ships different from the others: how it flies and how it looks. The ship
    /// object in the scene is always the same one, because the camera, the enemies and the effects all refer to it;
    /// <see cref="ShipLook"/> puts a design on it when the level starts.
    /// </summary>
    [CreateAssetMenu(menuName = "Cylinder Shooter/Ship Design")]
    public sealed class ShipDesign : ScriptableObject
    {
        [Tooltip("The ship's name as players read it, e.g. Shard.")]
        [SerializeField] private string _displayName = "";

        [Header("Flying")]
        [Tooltip("Speed, turning and boost of this ship.")]
        [SerializeField] private ShipTuning _tuning;

        [Header("Look")]
        [Tooltip("The mesh inside the model's .obj file (Art/Ships/<ship>). Keep every ship about 2.2 m long: the boost gauge, the shield and the hit area are made for that size.")]
        [SerializeField] private Mesh _model;
        [Tooltip("The ship's toon material (Materials/Player).")]
        [SerializeField] private Material _material;
        [Tooltip("The model's *_Voxels.json: the cubes it breaks into.")]
        [SerializeField] private TextAsset _voxels;
        [Tooltip("The model as loose cubes, for forming again after a death. Made by Cylinder Shooter > Player > Set Up Ship Designs.")]
        [SerializeField] private Mesh _formingShape;

        [Tooltip("Picture for the game over screen. Made by Cylinder Shooter > Player > Take Ship Portraits. Empty = no ship is shown there.")]
        [SerializeField] private Texture2D _portrait;

        [Header("Engine")]
        [Tooltip("Where the flame leaves the ship, in metres from its middle (Z = forward, so this is negative).")]
        [SerializeField] private Vector3 _nozzle = new Vector3(0f, -0.05f, -1.154f);
        [Tooltip("Where the right wing leaves its streak at high speed. The left one is mirrored.")]
        [SerializeField] private Vector3 _wingTip = new Vector3(0.6f, -0.2f, -0.8f);

        [Tooltip("How the flame burns: shape, size and colours. Empty = the exhaust on the Ship prefab.")]
        [SerializeField] private ExhaustProfile _exhaust;
        [Tooltip("Colours of the gas the engine leaves behind while boosting. Empty = the material on the Ship prefab.")]
        [SerializeField] private Material _engineVapour;

        [Header("Gun")]
        [Tooltip("How this ship's bullets look. Empty = the look on the Bullet prefab. Damage and speed are on WeaponTuning.")]
        [SerializeField] private BoltVapourProfile _bullets;

        public string DisplayName => string.IsNullOrEmpty(_displayName) ? name : _displayName;
        public ShipTuning Tuning => _tuning;
        public Mesh Model => _model;
        public Material Material => _material;
        public TextAsset Voxels => _voxels;
        public Mesh FormingShape => _formingShape;
        public Texture2D Portrait => _portrait;
        public Vector3 Nozzle => _nozzle;
        public Vector3 WingTip => _wingTip;
        public ExhaustProfile Exhaust => _exhaust;
        public Material EngineVapour => _engineVapour;
        public BoltVapourProfile Bullets => _bullets;

        /// <summary>The first empty field that a ship can't do without, by its name in the Inspector. Null = complete.</summary>
        public string MissingField =>
            _tuning == null ? "Tuning" :
            _model == null ? "Model" :
            _material == null ? "Material" :
            _voxels == null ? "Voxels" :
            _formingShape == null ? "Forming Shape" : null;
    }
}
