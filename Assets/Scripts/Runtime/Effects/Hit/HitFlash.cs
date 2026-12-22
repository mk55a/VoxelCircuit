using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// Add next to any <see cref="IHitReporter"/>: flashes its model on every hit it survives, so the player knows the
    /// shots count. Sets one shader value through a MaterialPropertyBlock, and only while flashing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HitFlash : MonoBehaviour
    {
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        [Tooltip("The model's renderer. Its material must use the Gameplay Toon shader.")]
        [SerializeField] private Renderer _renderer;
        [SerializeField] private HitFlashProfile _profile;

        private IHitReporter _hits;
        private MaterialPropertyBlock _block;
        private float _timeLeft;

        private void Awake()
        {
            _hits = GetComponent<IHitReporter>();
            if (_hits == null || _renderer == null || _profile == null)
            {
                Debug.LogError("HitFlash needs an enemy that reports hits (e.g. Lancer) on the same object, 'Renderer' " +
                               "(the model's MeshRenderer) and 'Profile' (e.g. Assets/Tuning/Effects/HitFlash_Enemy).", this);
                enabled = false;
                return;
            }
            _block = new MaterialPropertyBlock();
            _hits.HitTaken += HandleHit;
        }

        private void OnDestroy()
        {
            if (_hits != null) _hits.HitTaken -= HandleHit;
        }

        private void OnDisable()
        {
            // A pooled enemy must not come back still flashing.
            if (_timeLeft <= 0f) return;
            _timeLeft = 0f;
            Apply(0f);
        }

        private void HandleHit()
        {
            _timeLeft = _profile.Duration;
            Apply(1f);
        }

        private void LateUpdate()
        {
            if (_timeLeft <= 0f) return;
            _timeLeft = Mathf.Max(0f, _timeLeft - Time.deltaTime);
            Apply(_timeLeft / _profile.Duration);
        }

        private void Apply(float strength)
        {
            var color = _profile.Color;
            color.a *= strength;
            _renderer.GetPropertyBlock(_block);
            _block.SetColor(FlashColorId, color);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
