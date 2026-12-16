using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Panorama
{
    public sealed class PanoramaWebLookController : MonoBehaviour
    {
        [Header("Look Sensitivity")]
        [SerializeField] private float mouseDragSensitivity = 0.22f;
        [SerializeField] private float touchDragSensitivity = 0.25f;
        [SerializeField] private float keyboardYawSpeed = 65.0f;
        [SerializeField] private float maxPitchDegrees = 85.0f;

        [Header("Mobile Gyroscope")]
        [SerializeField] private bool enableGyroscopeOnMobile = true;

        private float currentYaw;
        private float currentPitch;
        private bool isMouseDragging;
        private bool isTouchDragging;
        private int activeTouchId = -1;
        private bool isGyroEnabled;
        private Quaternion gyroReferenceInverse = Quaternion.identity;
        private bool hasGyroReference;

        public bool IsGyroscopeEnabled => isGyroEnabled;

        private void OnEnable()
        {
            if (MobilePlatformContext.IsMobile && enableGyroscopeOnMobile)
            {
                SetGyroscopeEnabled(true);
            }
        }

        private void OnDisable()
        {
            isMouseDragging = false;
            isTouchDragging = false;
            activeTouchId = -1;
        }

        private void Update()
        {
            HandleKeyboardLook();
            HandleMouseDrag();
            HandleTouchDrag();
            ApplyOrientation();
        }

        public void ResetLook(float targetYaw)
        {
            currentYaw = targetYaw;
            currentPitch = 0f;
            hasGyroReference = false;
            ApplyOrientation();
        }

        public void SetGyroscopeEnabled(bool enabled)
        {
            AttitudeSensor sensor = AttitudeSensor.current;
            if (enabled && sensor != null)
            {
                InputSystem.EnableDevice(sensor);
                isGyroEnabled = true;
                hasGyroReference = false;
            }
            else
            {
                isGyroEnabled = false;
                hasGyroReference = false;
            }
        }

        public void ToggleGyroscope() => SetGyroscopeEnabled(!isGyroEnabled);

        private void HandleKeyboardLook()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            float yawInput = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            float pitchInput = (keyboard.wKey.isPressed ? -1f : 0f) - (keyboard.sKey.isPressed ? -1f : 0f);

            if (Mathf.Abs(yawInput) > 0.01f || Mathf.Abs(pitchInput) > 0.01f)
            {
                currentYaw += yawInput * keyboardYawSpeed * Time.unscaledDeltaTime;
                currentPitch = Mathf.Clamp(currentPitch + (pitchInput * keyboardYawSpeed * Time.unscaledDeltaTime), -maxPitchDegrees, maxPitchDegrees);
            }
        }

        private void HandleMouseDrag()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                isMouseDragging = !overUi;
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                isMouseDragging = false;
            }

            if (!isMouseDragging || !mouse.leftButton.isPressed) return;

            Vector2 delta = mouse.delta.ReadValue();
            currentYaw -= delta.x * mouseDragSensitivity;
            currentPitch = Mathf.Clamp(currentPitch + (delta.y * mouseDragSensitivity), -maxPitchDegrees, maxPitchDegrees);
        }

        private void HandleTouchDrag()
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null) return;

            TouchControl primaryTouch = touchscreen.primaryTouch;
            int touchId = primaryTouch.touchId.ReadValue();

            if (primaryTouch.press.wasPressedThisFrame)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touchId);
                if (!overUi)
                {
                    isTouchDragging = true;
                    activeTouchId = touchId;
                }
            }
            else if (primaryTouch.press.wasReleasedThisFrame)
            {
                isTouchDragging = false;
                activeTouchId = -1;
            }

            if (!isTouchDragging || !primaryTouch.press.isPressed || touchId != activeTouchId) return;

            Vector2 delta = primaryTouch.delta.ReadValue();
            currentYaw -= delta.x * touchDragSensitivity;
            currentPitch = Mathf.Clamp(currentPitch + (delta.y * touchDragSensitivity), -maxPitchDegrees, maxPitchDegrees);
        }

        private void ApplyOrientation()
        {
            Quaternion manualRotation = Quaternion.Euler(currentPitch, currentYaw, 0f);

            if (isGyroEnabled && AttitudeSensor.current != null && AttitudeSensor.current.enabled)
            {
                Quaternion rawAttitude = AttitudeSensor.current.attitude.ReadValue();
                if (rawAttitude != Quaternion.identity && (rawAttitude.x != 0f || rawAttitude.y != 0f || rawAttitude.z != 0f || rawAttitude.w != 0f))
                {
                    Quaternion unityAttitude = new Quaternion(rawAttitude.x, rawAttitude.y, -rawAttitude.z, -rawAttitude.w);
                    if (!hasGyroReference)
                    {
                        gyroReferenceInverse = Quaternion.Inverse(unityAttitude);
                        hasGyroReference = true;
                    }

                    Quaternion relativeGyro = gyroReferenceInverse * unityAttitude;
                    transform.localRotation = manualRotation * relativeGyro;
                    return;
                }
            }

            transform.localRotation = manualRotation;
        }
    }
}
