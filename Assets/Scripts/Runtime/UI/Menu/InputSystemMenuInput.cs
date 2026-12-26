using CylinderShooter.Core.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// Keyboard menu input: Left / Up and Right / Down arrow choose, Enter activates, Backspace goes back. Bindings are
    /// made in code, like the ship's. Gamepad bindings come later.
    /// </summary>
    public sealed class InputSystemMenuInput : MonoBehaviour, IMenuInput
    {
        InputAction _previous;
        InputAction _next;
        InputAction _confirm;
        InputAction _back;
        bool _previousQueued;
        bool _nextQueued;
        bool _confirmQueued;
        bool _backQueued;

        public bool ConsumePrevious() => Consume(ref _previousQueued);
        public bool ConsumeNext() => Consume(ref _nextQueued);
        public bool ConsumeConfirm() => Consume(ref _confirmQueued);
        public bool ConsumeBack() => Consume(ref _backQueued);

        void Awake()
        {
            _previous = new InputAction("Menu Previous", InputActionType.Button, "<Keyboard>/leftArrow");
            _previous.AddBinding("<Keyboard>/upArrow");
            _next = new InputAction("Menu Next", InputActionType.Button, "<Keyboard>/rightArrow");
            _next.AddBinding("<Keyboard>/downArrow");
            _confirm = new InputAction("Menu Confirm", InputActionType.Button, "<Keyboard>/enter");
            _confirm.AddBinding("<Keyboard>/numpadEnter");
            _back = new InputAction("Menu Back", InputActionType.Button, "<Keyboard>/backspace");

            _previous.performed += _ => _previousQueued = true;
            _next.performed += _ => _nextQueued = true;
            _confirm.performed += _ => _confirmQueued = true;
            _back.performed += _ => _backQueued = true;
        }

        void OnEnable()
        {
            _previous.Enable();
            _next.Enable();
            _confirm.Enable();
            _back.Enable();
        }

        void OnDisable()
        {
            _previous.Disable();
            _next.Disable();
            _confirm.Disable();
            _back.Disable();
        }

        void OnDestroy()
        {
            _previous.Dispose();
            _next.Dispose();
            _confirm.Dispose();
            _back.Dispose();
        }

        static bool Consume(ref bool queued)
        {
            bool pressed = queued;
            queued = false;
            return pressed;
        }
    }
}
