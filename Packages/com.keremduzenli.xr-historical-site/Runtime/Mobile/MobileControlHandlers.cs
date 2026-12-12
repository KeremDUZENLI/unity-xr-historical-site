using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Mobile
{
    public interface IMobileControlHandler
    {
        void OnEnable();
        void OnDisable();
        void Update();
        void OnPointerDown(PointerEventData eventData);
        void OnDrag(PointerEventData eventData);
        void OnPointerUp(PointerEventData eventData);
    }

    public sealed class MobileLookZone : IMobileControlHandler
    {
        private readonly float lookSensitivity;

        private int activePointerId = -1;
        private bool isDragging;
        private Vector2 accumulatedDelta;

        public MobileLookZone(float sensitivity)
        {
            lookSensitivity = sensitivity;
        }

        public void OnEnable()
        {
            ResetTracking();
            ILocomotionInputReceiver receiver = MobileInputBridge.ResolveReceiver();
            if (receiver != null)
            {
                receiver.UseCursorForLook = false;
                receiver.LockCursor = false;
                receiver.SetLookInput(Vector2.zero);
            }
        }

        public void OnDisable()
        {
            ResetTracking();
            ILocomotionInputReceiver receiver = MobileInputBridge.ResolveReceiver();
            if (receiver != null)
            {
                receiver.SetLookInput(Vector2.zero);
                if (!MobilePlatformContext.IsMobile)
                {
                    receiver.UseCursorForLook = true;
                }
            }
        }

        public void Update()
        {
            ILocomotionInputReceiver receiver = MobileInputBridge.ResolveReceiver();
            if (receiver == null) return;

            if (receiver.UseCursorForLook)
            {
                receiver.UseCursorForLook = false;
            }

            receiver.SetLookInput(accumulatedDelta);
            accumulatedDelta = Vector2.zero;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (isDragging) return;
            activePointerId = eventData.pointerId;
            isDragging = true;
            accumulatedDelta = Vector2.zero;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isDragging || eventData.pointerId != activePointerId) return;
            accumulatedDelta += new Vector2(eventData.delta.x, -eventData.delta.y) * lookSensitivity;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            ResetTracking();

            ILocomotionInputReceiver receiver = MobileInputBridge.ResolveReceiver();
            receiver?.SetLookInput(Vector2.zero);
        }

        private void ResetTracking()
        {
            isDragging = false;
            activePointerId = -1;
            accumulatedDelta = Vector2.zero;
        }
    }

    public sealed class MobileJoystick : IMobileControlHandler
    {
        private readonly RectTransform baseRect;
        private readonly RectTransform handleRect;
        private readonly float movementRange;

        private int activePointerId = -1;
        private bool isDragging;

        public MobileJoystick(RectTransform targetBase, RectTransform targetHandle, float range)
        {
            baseRect = targetBase;
            handleRect = targetHandle;
            movementRange = range > 1f ? range : 60f;
        }

        public void OnEnable() => ResetStick();

        public void OnDisable() => ResetStick();

        public void Update() { }

        public void OnPointerDown(PointerEventData eventData)
        {
            activePointerId = eventData.pointerId;
            isDragging = true;
            UpdateStick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isDragging || eventData.pointerId != activePointerId) return;
            UpdateStick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            ResetStick();
        }

        private void UpdateStick(PointerEventData eventData)
        {
            if (baseRect == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    baseRect,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPoint))
            {
                return;
            }

            Vector2 clamped = Vector2.ClampMagnitude(localPoint, movementRange);
            Vector2 normalizedInput = clamped / movementRange;

            if (handleRect != null)
            {
                handleRect.anchoredPosition = clamped;
            }

            ILocomotionInputReceiver receiver = MobileInputBridge.ResolveReceiver();
            if (receiver != null)
            {
                receiver.UseAnalogMovement = true;
                receiver.SetMoveInput(normalizedInput);
            }
        }

        private void ResetStick()
        {
            isDragging = false;
            activePointerId = -1;

            if (handleRect != null)
            {
                handleRect.anchoredPosition = Vector2.zero;
            }

            ILocomotionInputReceiver receiver = MobileInputBridge.ResolveReceiver();
            receiver?.SetMoveInput(Vector2.zero);
        }
    }

    public sealed class MobileActionButton : IMobileControlHandler
    {
        public static readonly Color ActiveColor = new Color(0.16f, 0.58f, 0.38f, 0.92f);
        public static readonly Color InactiveColor = new Color(0.18f, 0.18f, 0.18f, 0.78f);

        private readonly bool isSprintToggle;
        private readonly Image backgroundImage;
        private bool isSprintActive;

        public MobileActionButton(bool sprintToggle, Image targetImage)
        {
            isSprintToggle = sprintToggle;
            backgroundImage = targetImage;
        }

        public void OnEnable()
        {
            isSprintActive = false;
            RefreshVisual(false);
        }

        public void OnDisable()
        {
            ILocomotionInputReceiver receiver = MobileInputBridge.ResolveReceiver();
            if (receiver != null)
            {
                if (isSprintToggle) receiver.SetSprintInput(false);
                else receiver.SetJumpInput(false);
            }

            isSprintActive = false;
            RefreshVisual(false);
        }

        public void Update() { }

        public void OnPointerDown(PointerEventData eventData)
        {
            ILocomotionInputReceiver receiver = MobileInputBridge.ResolveReceiver();
            if (receiver == null) return;

            if (isSprintToggle)
            {
                isSprintActive = !isSprintActive;
                receiver.SetSprintInput(isSprintActive);
                RefreshVisual(isSprintActive);
            }
            else
            {
                receiver.SetJumpInput(true);
                RefreshVisual(true);
            }
        }

        public void OnDrag(PointerEventData eventData) { }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (isSprintToggle) return;

            ILocomotionInputReceiver receiver = MobileInputBridge.ResolveReceiver();
            receiver?.SetJumpInput(false);
            RefreshVisual(false);
        }

        private void RefreshVisual(bool active)
        {
            if (backgroundImage != null)
            {
                backgroundImage.color = active ? ActiveColor : InactiveColor;
            }
        }
    }
}
