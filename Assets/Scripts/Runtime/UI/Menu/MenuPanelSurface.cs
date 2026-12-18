using CylinderShooter.Arena;
using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// One curved glass panel on the ring: a <see cref="CylinderBand"/> arc with the Menu Glass material. It is told
    /// which slot of the menu image to show through a MaterialPropertyBlock (per-object shader values), so every panel
    /// shares one material.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CylinderBand), typeof(MeshRenderer))]
    public sealed class MenuPanelSurface : MonoBehaviour
    {
        private static readonly int UiRectId = Shader.PropertyToID("_UiRect");
        private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
        private static readonly int BackVisibleId = Shader.PropertyToID("_BackVisible");

        private CylinderBand _band;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private float _brightness = -1f;
        private float _backVisible = -1f;

        /// <summary>How much of this slot's inside (seen through the front glass) is drawn: 0 hidden, 1 shown.</summary>
        public float BackVisible => _backVisible < 0f ? 1f : _backVisible;

        public CylinderBand Band => _band != null ? _band : _band = GetComponent<CylinderBand>();

        void Awake()
        {
            _band = GetComponent<CylinderBand>();
            _renderer = GetComponent<MeshRenderer>();
            _block = new MaterialPropertyBlock();
        }

        /// <summary>Shows image slot (start, width) on this panel. <paramref name="heightOverWidth"/> keeps frame lines even.</summary>
        public void ShowSlot(Vector2 slot, float heightOverWidth)
        {
            _renderer.GetPropertyBlock(_block);
            _block.SetVector(UiRectId, new Vector4(slot.x, slot.y, heightOverWidth, 0f));
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>1 = the panel in front, lower = dimmed (neighbours). Only touches the renderer when it changes.</summary>
        public void SetBrightness(float brightness)
        {
            if (Mathf.Abs(brightness - _brightness) < 0.002f) return;
            _brightness = brightness;
            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(BrightnessId, brightness);
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>
        /// 1 = draw this slot's inside faintly (slots at the sides), 0 = don't (slots behind the front panel, whose
        /// frames would show through it). Only touches the renderer when it changes.
        /// </summary>
        public void SetBackVisible(float visible)
        {
            if (Mathf.Abs(visible - _backVisible) < 0.002f) return;
            _backVisible = visible;
            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(BackVisibleId, visible);
            _renderer.SetPropertyBlock(_block);
        }

        public void SetVisible(bool visible)
        {
            if (_renderer.enabled != visible) _renderer.enabled = visible;
        }
    }
}
