using UnityEngine;
using UnityEngine.UIElements;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// The UI Toolkit document that draws the flat menu layouts into one RenderTexture, which the curved glass then
    /// shows. Where it draws is set on its PanelSettings asset (Target Texture), not here: UI Toolkit needs no camera
    /// for this. The image is split into equal slots side by side, one per panel.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuCapture : MonoBehaviour
    {
        [Tooltip("How many slot regions the image is split into, side by side: one per glass slot on the ring, so it " +
                 "must equal the Menu Ring Profile's Slot Count.")]
        [SerializeField, Min(1)] private int _slots = 4;

        private UIDocument _document;

        /// <summary>The image the glass shows: the PanelSettings' Target Texture.</summary>
        public RenderTexture Target => Document.panelSettings != null ? Document.panelSettings.targetTexture : null;
        public int Slots => _slots;

        /// <summary>The top of the menu's visual tree (rebuilt by UI Toolkit when the document is re-enabled).</summary>
        public VisualElement Root => Document.rootVisualElement;

        /// <summary>Width / height of one slot in pixels. The glass panel uses the same shape so nothing stretches.</summary>
        public float SlotAspect
        {
            get
            {
                var target = Target;
                return target == null ? 1f : target.width / (float)_slots / target.height;
            }
        }

        private UIDocument Document => _document != null ? _document : _document = GetComponent<UIDocument>();

        void Awake()
        {
            if (Document.panelSettings == null || Target == null)
            {
                Debug.LogError($"{nameof(MenuCapture)}: the UI Document needs Panel Settings = " +
                               "UI/Menu/Menu_Capture_Panel, whose Target Texture is the menu image.", this);
                enabled = false;
                return;
            }
            if (Document.visualTreeAsset == null)
                Debug.LogWarning($"{nameof(MenuCapture)}: the UI Document has no Source Asset; set it to " +
                                 "UI/Menu/MainMenu unless the screens are built in code.", this);
        }

        /// <summary>Width of one slot region in pixels (panels are moved there by left offset).</summary>
        public float SlotWidthPixels => Target == null ? 0f : Target.width / (float)_slots;

        /// <summary>Slot <paramref name="index"/> as (start, width) across the image, both 0..1.</summary>
        public Vector2 SlotRect(int index) => new Vector2(index / (float)_slots, 1f / _slots);
    }
}
