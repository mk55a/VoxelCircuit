using CylinderShooter.Core.UI;
using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// The tunnel behind the menu. Its cubes never move in the mesh: the shader places them from the few numbers passed
    /// on here. It also fits the camera to the dial's circle, on every screen shape.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class MenuTunnel : MonoBehaviour
    {
        private static readonly int TravelId = Shader.PropertyToID("_Travel");
        private static readonly int TurnId = Shader.PropertyToID("_Turn");
        private static readonly int StreakId = Shader.PropertyToID("_Streak");
        private static readonly int RadiusId = Shader.PropertyToID("_Radius");
        private static readonly int DistanceId = Shader.PropertyToID("_Distance");

        [SerializeField] private DialMenu _menu;
        [Tooltip("The words' view. The camera follows its circle.")]
        [SerializeField] private DialMenuView _view;
        [Tooltip("The menu's camera. It stays where it is; only its view is shifted sideways.")]
        [SerializeField] private Camera _camera;

        private MeshRenderer _renderer;
        private MaterialPropertyBlock _properties;
        private Rect _fittedDial;
        private Vector2 _fittedPanel;

        private void Awake()
        {
            string problem = _menu == null ? "'Menu' is empty: drag in the Dial Menu" :
                _view == null ? "'View' is empty: drag in 'Menu UI'" :
                _camera == null ? "'Camera' is empty: drag in the Main Camera" : null;
            if (problem != null)
            {
                Debug.LogError($"{nameof(MenuTunnel)}: {problem}.", this);
                enabled = false;
                return;
            }
            _renderer = GetComponent<MeshRenderer>();
            _properties = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (!_menu.enabled) return;
            if (_view.enabled && _view.IsReady) FitCamera();
            var motion = _menu.Tunnel;
            _properties.SetFloat(TravelId, motion.Travel);
            _properties.SetFloat(TurnId, motion.Turn * Mathf.Deg2Rad);
            _properties.SetFloat(StreakId, motion.Launch);
            _properties.SetFloat(RadiusId, _menu.Profile.RingRadius);
            _properties.SetFloat(DistanceId, _menu.Profile.RingDistance);
            _renderer.SetPropertyBlock(_properties);
        }

        private void FitCamera()
        {
            Rect dial = _view.DialRect;
            Vector2 panel = _view.PanelSize;
#if !UNITY_EDITOR       // in the editor the profile can be tuned while playing, so it is fitted every frame
            if (dial == _fittedDial && panel == _fittedPanel) return;
#endif
            _fittedDial = dial;
            _fittedPanel = panel;
            _camera.projectionMatrix = DialProjection.Fit(panel, dial.center, dial.width * 0.5f,
                _menu.Profile.RingRadius, _menu.Profile.RingDistance, _camera.nearClipPlane, _camera.farClipPlane);
        }
    }
}
