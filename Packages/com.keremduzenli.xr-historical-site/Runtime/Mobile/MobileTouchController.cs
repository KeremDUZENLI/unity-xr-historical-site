using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Mobile
{
    public sealed class MobileTouchController : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public enum ControlRole
        {
            LookZone = 0,
            VirtualJoystick = 1,
            JumpPress = 2,
            SprintToggle = 3
        }

        [SerializeField] private ControlRole controlRole = ControlRole.LookZone;
        [SerializeField] private float lookSensitivity = 0.12f;
        [SerializeField] private RectTransform baseRect;
        [SerializeField] private RectTransform handleRect;
        [SerializeField] private float movementRange = 60f;
        [SerializeField] private Image backgroundImage;

        private IMobileControlHandler activeHandler;

        private void Awake()
        {
            ResolveRoleAndReferences();
            EnsureHandlerInitialized();
        }

        private void OnEnable()
        {
            EnsureHandlerInitialized();
            activeHandler.OnEnable();
        }

        private void OnDisable() => activeHandler?.OnDisable();

        private void Update() => activeHandler?.Update();

        public void OnPointerDown(PointerEventData eventData) => activeHandler?.OnPointerDown(eventData);

        public void OnDrag(PointerEventData eventData) => activeHandler?.OnDrag(eventData);

        public void OnPointerUp(PointerEventData eventData) => activeHandler?.OnPointerUp(eventData);

        private void EnsureHandlerInitialized()
        {
            if (activeHandler != null) return;

            activeHandler = controlRole switch
            {
                ControlRole.VirtualJoystick => new MobileJoystick(baseRect, handleRect, movementRange),
                ControlRole.JumpPress => new MobileActionButton(sprintToggle: false, backgroundImage),
                ControlRole.SprintToggle => new MobileActionButton(sprintToggle: true, backgroundImage),
                _ => new MobileLookZone(lookSensitivity)
            };
        }

        private void ResolveRoleAndReferences()
        {
            string objectName = gameObject.name;

            if (objectName.IndexOf("Joystick", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                controlRole = ControlRole.VirtualJoystick;
            }
            else if (objectName.IndexOf("Sprint", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                controlRole = ControlRole.SprintToggle;
            }
            else if (objectName.IndexOf("Jump", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                controlRole = ControlRole.JumpPress;
            }
            else if (objectName.IndexOf("Look", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                controlRole = ControlRole.LookZone;
            }

            if (TryGetComponent(out Image selfImage))
            {
                selfImage.raycastTarget = true;
                if (backgroundImage == null)
                {
                    backgroundImage = selfImage;
                }
            }

            if (controlRole == ControlRole.VirtualJoystick)
            {
                if (baseRect == null) baseRect = GetComponent<RectTransform>();
                if (handleRect == null)
                {
                    Transform foundHandle = transform.Find("JoystickHandle");
                    if (foundHandle != null) handleRect = foundHandle.GetComponent<RectTransform>();
                }

                if (handleRect != null && handleRect.TryGetComponent(out Graphic handleGraphic))
                {
                    handleGraphic.raycastTarget = false;
                }

                if (movementRange <= 1f) movementRange = 60f;
            }
            else if (controlRole == ControlRole.JumpPress || controlRole == ControlRole.SprintToggle)
            {
                foreach (Graphic childGraphic in GetComponentsInChildren<Graphic>(true))
                {
                    if (childGraphic.gameObject != gameObject)
                    {
                        childGraphic.raycastTarget = false;
                    }
                }
            }
        }
    }
}
