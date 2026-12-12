using UnityEngine;
using UnityEngine.InputSystem;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Core
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonLocomotionController : MonoBehaviour, ILocomotionInputReceiver
    {
        [Header("Camera")]
        [SerializeField] private Transform cameraPitchTarget;
        [SerializeField] private float lookSensitivity = 0.15f;
        [SerializeField] private float maxPitchDegrees = 85f;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4.0f;
        [SerializeField] private float sprintSpeed = 6.5f;
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -15.0f;

        private CharacterController characterController;
        private Vector2 externalMoveInput;
        private Vector2 externalLookDelta;
        private bool externalJumpPressed;
        private bool externalSprintActive;
        private float verticalVelocity;
        private float pitchDegrees;

        public bool UseCursorForLook { get; set; } = true;
        public bool LockCursor { get; set; } = true;
        public bool UseAnalogMovement { get; set; }
        public bool IsKeyboardMouseScheme => !MobilePlatformContext.IsMobile;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            if (cameraPitchTarget == null && Camera.main != null)
            {
                cameraPitchTarget = Camera.main.transform;
            }
        }

        private void Update()
        {
            UpdateLook();
            UpdateMovement();
        }

        public void SetMoveInput(Vector2 moveDirection) => externalMoveInput = moveDirection;

        public void SetLookInput(Vector2 lookDelta) => externalLookDelta = lookDelta;

        public void SetJumpInput(bool isPressed) => externalJumpPressed = isPressed;

        public void SetSprintInput(bool isActive) => externalSprintActive = isActive;

        private void UpdateLook()
        {
            Vector2 delta = externalLookDelta;
            externalLookDelta = Vector2.zero;

            if (UseCursorForLook && !MobilePlatformContext.IsMobile && Cursor.lockState == CursorLockMode.Locked)
            {
                Mouse mouse = Mouse.current;
                if (mouse != null)
                {
                    Vector2 mouseDelta = mouse.delta.ReadValue();
                    delta += new Vector2(mouseDelta.x, -mouseDelta.y) * lookSensitivity;
                }
            }

            if (delta.sqrMagnitude <= 0.00001f) return;

            transform.Rotate(Vector3.up * delta.x);
            pitchDegrees = Mathf.Clamp(pitchDegrees + delta.y, -maxPitchDegrees, maxPitchDegrees);

            if (cameraPitchTarget != null)
            {
                cameraPitchTarget.localRotation = Quaternion.Euler(pitchDegrees, 0f, 0f);
            }
        }

        private void UpdateMovement()
        {
            Vector2 move = externalMoveInput;
            bool isSprinting = externalSprintActive;
            bool jumpTriggered = externalJumpPressed;

            Keyboard keyboard = Keyboard.current;
            if (!MobilePlatformContext.IsMobile && keyboard != null)
            {
                float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                float y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
                Vector2 keyboardMove = new Vector2(x, y);
                if (keyboardMove.sqrMagnitude > 0.01f)
                {
                    move = Vector2.ClampMagnitude(keyboardMove, 1f);
                }

                isSprinting |= keyboard.leftShiftKey.isPressed;
                jumpTriggered |= keyboard.spaceKey.wasPressedThisFrame;
            }

            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (characterController.isGrounded && jumpTriggered)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                externalJumpPressed = false;
            }

            verticalVelocity += gravity * Time.deltaTime;

            float speed = isSprinting ? sprintSpeed : walkSpeed;
            Vector3 horizontalMove = (transform.right * move.x + transform.forward * move.y) * speed;
            Vector3 motion = (horizontalMove + Vector3.up * verticalVelocity) * Time.deltaTime;
            characterController.Move(motion);
        }
    }
}
