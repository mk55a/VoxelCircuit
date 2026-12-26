using UnityEngine;

namespace CylinderShooter.Core.UI
{
    /// <summary>
    /// How a menu screen comes and goes. Screens lie one behind the other in the tunnel: going in, the old one grows past
    /// the player and the new one comes up from the depth; going back is the same the other way round.
    /// </summary>
    public sealed class DialScreenMotion
    {
        private const float Settled = 0.01f;
        private readonly float _deepScale;
        private readonly float _nearScale;
        private bool _shown;
        private bool _deep = true;

        /// <param name="deepScale">Size of a screen that is still deeper in the tunnel (below 1).</param>
        /// <param name="nearScale">Size of a screen the player has flown past (above 1).</param>
        public DialScreenMotion(float deepScale, float nearScale)
        {
            _deepScale = deepScale;
            _nearScale = nearScale;
        }

        /// <summary>0 = gone, 1 = in place. Also how visible the screen is.</summary>
        public float Presence { get; private set; }

        public bool IsVisible => _shown || Presence > 0f;
        public bool IsMoving => _shown ? Presence < 1f : Presence > 0f;
        public float Scale => Mathf.Lerp(_deep ? _deepScale : _nearScale, 1f, Presence);

        /// <param name="fromDeep">True when the player goes in, false when coming back.</param>
        public void Show(bool fromDeep)
        {
            _shown = true;
            if (Presence <= 0f) _deep = fromDeep;
        }

        public void Hide(bool toDeep)
        {
            _shown = false;
            if (Presence >= 1f) _deep = toDeep;
        }

        /// <summary>In place at once, for the first screen.</summary>
        public void ShowNow()
        {
            _shown = true;
            Presence = 1f;
        }

        public void Tick(float deltaTime, float rate)
        {
            float target = _shown ? 1f : 0f;
            Presence += (target - Presence) * (1f - Mathf.Exp(-Mathf.Max(0f, rate) * Mathf.Max(0f, deltaTime)));
            if (Mathf.Abs(target - Presence) < Settled) Presence = target;
        }
    }
}
