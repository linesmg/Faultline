using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Faultline.Core
{
    public class InputReader : MonoBehaviour
    {
        public static InputReader Instance { get; private set; }

        [SerializeField] private float mouseSensitivity = 0.05f;
        [SerializeField] private float touchSensitivity = 0.15f;

        private Vector2 touchMoveInput;
        private Vector2 touchLookDelta;
        private bool touchFireHeld;
        private bool touchSprintHeld;

        public Vector2 MoveInput { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsFiring { get; private set; }
        public bool FirePressedThisFrame { get; private set; }

        public float MouseSensitivity
        {
            get => mouseSensitivity;
            set => mouseSensitivity = Mathf.Max(0.01f, value);
        }

        public float TouchSensitivity
        {
            get => touchSensitivity;
            set => touchSensitivity = Mathf.Max(0.01f, value);
        }

        public event Action OnJumpPressed;
        public event Action OnReloadPressed;
        public event Action OnInteractPressed;
        public event Action<int> OnWeaponSlotPressed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            ReadMovement();
            ReadLook();
            ReadActions();
        }

        private void ReadMovement()
        {
            Vector2 kbMove = Vector2.zero;
            bool kbSprint = false;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed) kbMove.x -= 1f;
                if (Keyboard.current.dKey.isPressed) kbMove.x += 1f;
                if (Keyboard.current.sKey.isPressed) kbMove.y -= 1f;
                if (Keyboard.current.wKey.isPressed) kbMove.y += 1f;
                kbSprint = Keyboard.current.leftShiftKey.isPressed;
            }

            MoveInput = touchMoveInput.sqrMagnitude > 0.001f ? touchMoveInput : kbMove.normalized;
            IsSprinting = touchSprintHeld || kbSprint;
        }

        private void ReadLook()
        {
            Vector2 look = Vector2.zero;

            if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
            {
                look += Mouse.current.delta.ReadValue() * mouseSensitivity;
            }

            if (touchLookDelta.sqrMagnitude > 0.0001f)
            {
                look += touchLookDelta * touchSensitivity;
                touchLookDelta = Vector2.zero;
            }

            LookDelta = look;
        }

        private void ReadActions()
        {
            bool mouseFireHeld = Mouse.current != null && Mouse.current.leftButton.isPressed;
            bool mouseFireDown = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

            FirePressedThisFrame = mouseFireDown || (!IsFiring && touchFireHeld);
            IsFiring = mouseFireHeld || touchFireHeld;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame) OnJumpPressed?.Invoke();
                if (Keyboard.current.rKey.wasPressedThisFrame) OnReloadPressed?.Invoke();
                if (Keyboard.current.fKey.wasPressedThisFrame) OnInteractPressed?.Invoke();

                if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
                    OnWeaponSlotPressed?.Invoke(0);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame)
                    OnWeaponSlotPressed?.Invoke(1);
                else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame)
                    OnWeaponSlotPressed?.Invoke(2);
                else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame)
                    OnWeaponSlotPressed?.Invoke(3);
            }
        }

        public void SetTouchMove(Vector2 move) => touchMoveInput = Vector2.ClampMagnitude(move, 1f);
        public void AddTouchLook(Vector2 delta) => touchLookDelta += delta;
        public void SetTouchFire(bool held) => touchFireHeld = held;
        public void SetTouchSprint(bool held) => touchSprintHeld = held;
        public bool IsTouchCrouching { get; private set; }
        public void SetTouchCrouch(bool active) { IsTouchCrouching = active; }
        public void TriggerJump() => OnJumpPressed?.Invoke();
        public void TriggerReload() => OnReloadPressed?.Invoke();
        public void TriggerInteract() => OnInteractPressed?.Invoke();
        public void TriggerWeaponSlot(int slotIndex) => OnWeaponSlotPressed?.Invoke(slotIndex);
    }
}
