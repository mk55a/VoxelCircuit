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

        private CylinderBand _band;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;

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

        public void SetVisible(bool visible)
        {
            if (_renderer.enabled != visible) _renderer.enabled = visible;
        }
    }
}
