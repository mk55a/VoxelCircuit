using System;
using CylinderShooter.Core;
using CylinderShooter.Effects;
using UnityEngine;

namespace CylinderShooter.Ship
{
    /// <summary>
    /// What makes the boost a weapon. While the ship boosts it can't be hit and destroys what it flies into; the cubes of
    /// those enemies fly away, a few get caught on the shock cone that builds up at its nose, and when the boost ends those
    /// few fly on and fall. Its own object that follows the ship, so the ship itself doesn't change. GameInstaller connects it.
    /// </summary>
    [DefaultExecutionOrder(120)]    // after the ship has moved and PlayerContact has found what it touched
    public sealed class BoostRam : MonoBehaviour
    {
        private static readonly int CountId = Shader.PropertyToID("_Count");
        private static readonly int HeatId = Shader.PropertyToID("_Heat");
        private static readonly int AreaId = Shader.PropertyToID("_Area");
        private const float CubesPerSecond = 60f;
        private const float SideOnFrom = 0.6f;      // of ShipController.Facing, where 1 is exactly side-on
        // The square the shock cone is drawn in: width, height, and how far its middle is ahead of the ship (metres).
        private static readonly Vector4 ConeArea = new Vector4(1.9f, 1.5f, 0.75f, 1f);

        [Tooltip("Ramming and scrap (Tuning/Player/Player_Boost).")]
        [SerializeField] private BoostProfile _profile;
        [Tooltip("The child 'Scrap': the scrap mesh with the Scrap Plough material. Hidden while there is none.")]
        [SerializeField] private MeshRenderer _scrap;
        [Tooltip("Optional: the child 'Shock Cone': a quad with the Shock Cone material. Hidden while not boosting.")]
        [SerializeField] private MeshRenderer _cone;

        private PlayerLife _life;
        private ShipController _ship;
        private PlayerContact _contact;
        private ShipBanking _banking;       // optional: without it the cone stays at the height of an upright nose
        private float _cylinderRadius;
        private int _rammed;
        private VoxelShape[] _shapes;       // one per number of rammed enemies, made once so that dropping them makes no garbage
        private MaterialPropertyBlock _properties;
        private Action<bool> _onBoostChanged;
        private Action _onRammed;
        private float _shown;
        private float _graceLeft;

        /// <summary>Enemies rammed in this boost.</summary>
        public int RammedEnemies => _rammed;

        /// <summary>Called by GameInstaller, before this object's own Awake. False when something is missing.</summary>
        public bool Initialize(PlayerLife life, float cylinderRadius)
        {
            var contact = life != null ? life.GetComponent<PlayerContact>() : null;
            string missing =
                _profile == null ? "its 'Profile' (Tuning/Player/Player_Boost)" :
                _scrap == null ? "its 'Scrap' (the child with the scrap mesh)" :
                life == null ? "the player's life: set 'Player Life' on GameInstaller to the Ship" :
                contact == null ? $"a PlayerContact on '{life.name}', next to its PlayerLife" : null;
            if (missing != null)
            {
                Debug.LogError($"{nameof(BoostRam)} '{name}' will not work: it needs {missing}.", this);
                enabled = false;
                return false;
            }
            _life = life;
            _ship = life.Ship;
            _contact = contact;
            _banking = life.GetComponentInChildren<ShipBanking>();
            _cylinderRadius = cylinderRadius;
            _shapes = MakeShapes();
            _properties = new MaterialPropertyBlock();
            _scrap.enabled = false;
            if (_cone != null) _cone.enabled = false;
            _onBoostChanged = HandleBoostChanged;
            _onRammed = HandleRammed;
            _ship.OnBoostChanged += _onBoostChanged;
            _contact.Rammed += _onRammed;
            return true;
        }

        private void OnDestroy()
        {
            if (_ship != null) _ship.OnBoostChanged -= _onBoostChanged;
            if (_contact != null) _contact.Rammed -= _onRammed;
        }

        private void HandleBoostChanged(bool boosting)
        {
            // The ship is still fast when the boost ends, so it goes on ramming for as long as it is protected.
            _graceLeft = _profile.Grace;
            _contact.RamRadius = _profile.RamRadius;
            Protect();
            if (boosting)
            {
                _rammed = 0;
                _shown = 0f;
                return;
            }
            if (_life.CanControl) DropScrap();
            _rammed = 0;
        }

        private void HandleRammed()
        {
            if (!_ship.IsBoosting) return;      // coasting after the boost: a kill, but nothing sticks any more
            _rammed++;
            _ship.RefundRam();
        }

        /// <summary>Kept short and renewed, because nobody knows how long the boost will be held.</summary>
        private void Protect() => _life.GrantInvulnerability(_profile.Grace + Time.deltaTime);

        /// <summary>No blast: the cubes keep the ship's momentum, fly on and fall.</summary>
        private void DropScrap()
        {
            if (_rammed == 0 || _profile.ScrapDebris == null || !ServiceLocator.TryGet<IDebrisEmitter>(out var debris)) return;
            PlaceAtShip(_scrap.transform, 0f);
            debris.Emit(_shapes[Mathf.Min(_rammed, _shapes.Length) - 1], _scrap.transform, _scrap.transform.right,
                _profile.ScrapDebris);
        }

        private void Update()
        {
            if (_ship == null) return;
            if (_ship.IsBoosting)
            {
                Protect();
                return;
            }
            if (_graceLeft <= 0f) return;
            _graceLeft -= Time.deltaTime;
            if (_graceLeft <= 0f) _contact.RamRadius = 0f;
        }

        private void LateUpdate()
        {
            if (_ship == null) return;
            ShowCone();
            int cubes = ScrapLayout.CubesFor(_rammed);
            if (_scrap.enabled != cubes > 0) _scrap.enabled = cubes > 0;
            if (cubes == 0) return;
            PlaceAtShip(_scrap.transform, 0f);
            _shown = Mathf.Min(cubes, _shown + CubesPerSecond * Time.deltaTime);
            _properties.Clear();
            _properties.SetFloat(CountId, _shown);
            _scrap.SetPropertyBlock(_properties);
        }

        private void ShowCone()
        {
            if (_cone == null) return;
            // The cone is flat and follows the nose, so it fades out while the ship turns round and the nose isn't there.
            float sideOn = Mathf.InverseLerp(SideOnFrom, 1f, Mathf.Abs(_ship.Facing));
            float heat = _life.CanControl ? _ship.BoostHeat * sideOn : 0f;
            if (_cone.enabled != heat > 0f) _cone.enabled = heat > 0f;
            if (heat <= 0f) return;
            PlaceAtShip(_cone.transform, ConeArea.z);
            _cone.transform.localScale = new Vector3(ConeArea.x, ConeArea.y, 1f);
            _properties.Clear();
            _properties.SetFloat(HeatId, heat);
            var area = ConeArea;
            area.w = _banking != null ? _banking.Upright : 1f;      // the nose is below the middle, so a roll swings it up
            _properties.SetVector(AreaId, area);
            _cone.SetPropertyBlock(_properties);
        }

        /// <summary>Both parts point along +x: screen-right with their back to the city, screen-left turned round.</summary>
        private void PlaceAtShip(Transform part, float ahead)
        {
            var ship = _ship.Position;
            var rotation = Quaternion.LookRotation(-CylinderSpace.Outward(ship.Angle) * _ship.FacingSign, Vector3.up);
            part.SetPositionAndRotation(ship.ToWorld(_cylinderRadius) + rotation * new Vector3(ahead, 0f, 0f), rotation);
        }

        private static VoxelShape[] MakeShapes()
        {
            var shapes = new VoxelShape[ScrapLayout.CubeCount / ScrapLayout.CubesPerEnemy];
            for (int s = 0; s < shapes.Length; s++)
            {
                int count = ScrapLayout.CubesFor(s + 1);
                var positions = new Vector3[count];
                var colors = new Color32[count];
                for (int i = 0; i < count; i++)
                {
                    positions[i] = ScrapLayout.PositionOf(i);
                    colors[i] = ScrapLayout.ColorOf(i);
                }
                shapes[s] = VoxelShape.FromCubes("Scrap", ScrapLayout.CubeSize, positions, colors);
            }
            return shapes;
        }
    }
}
