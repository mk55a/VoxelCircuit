using CylinderShooter.Core.UI;
using UnityEngine;

namespace CylinderShooter.GameOver
{
    /// <summary>
    /// Swings the game's camera round to a view along the ring behind the game over screen. It runs after every other
    /// camera script and simply overrides them, so none of them has to know about it. Loading a scene ends it.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1000)]
    public sealed class GameOverCamera : MonoBehaviour
    {
        [Tooltip("Optional: the camera to move. Empty = the one tagged MainCamera.")]
        [SerializeField] private Camera _camera;

        private OrbitView _from;
        private OrbitView _to;
        private float _progress;
        private bool _moving;

        /// <summary>Takes over from where the camera is now.</summary>
        /// <param name="lookDistance">How far in front of the camera the game was looking, in metres.</param>
        public void Begin(OrbitView to, float lookDistance)
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null)
            {
                Debug.LogError($"{nameof(GameOverCamera)}: no camera is tagged MainCamera. Tag it, or drag it into 'Camera'.", this);
                return;
            }
            var place = _camera.transform;
            _from = OrbitView.From(place.position, place.position + place.forward * lookDistance, _camera.fieldOfView);
            _to = to;
            _progress = 0f;
            _moving = true;
        }

        /// <summary>0 = the game's view, 1 = the last view.</summary>
        public void SetProgress(float progress) => _progress = progress;

        private void LateUpdate()
        {
            if (!_moving) return;
            var view = OrbitView.Blend(_from, _to, _progress);
            _camera.transform.SetPositionAndRotation(view.Position, view.Rotation);
            _camera.fieldOfView = view.FieldOfView;
        }
    }
}
