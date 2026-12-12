using UnityEngine;
using UnityEngine.InputSystem;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Core
{
    public static class PlayerLocomotionController
    {
        private static readonly string[] LocomotionProviderNames = { "Move", "Teleportation", "Turn" };

        public static void SetActive(PlayerInput playerInput, Transform xrLocomotion, bool active, bool lockCursor = true)
        {
            if (playerInput != null)
            {
                playerInput.enabled = active;
            }

            if (xrLocomotion != null)
            {
                ToggleXrLocomotion(xrLocomotion, active);
            }
            else if (!active || lockCursor)
            {
                SetCursorLocked(active);
            }
        }

        public static void SetCursorLocked(bool locked)
        {
            if (MobilePlatformContext.IsMobile)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private static void ToggleXrLocomotion(Transform xrLocomotion, bool active)
        {
            xrLocomotion.gameObject.SetActive(true);

            for (int i = 0; i < LocomotionProviderNames.Length; i++)
            {
                Transform provider = xrLocomotion.Find(LocomotionProviderNames[i]);
                if (provider != null)
                {
                    provider.gameObject.SetActive(active);
                }
            }

            if (xrLocomotion.parent == null) return;

            foreach (Behaviour behaviour in xrLocomotion.parent.GetComponentsInChildren<Behaviour>(true))
            {
                if (behaviour == null) continue;
                string typeName = behaviour.GetType().Name;

                if (typeName == "XRRayInteractor")
                {
                    behaviour.enabled = active;
                    if (!active)
                    {
                        behaviour.gameObject.SetActive(false);
                    }
                }
                else if (typeName == "ControllerInputActionManager")
                {
                    behaviour.enabled = active;
                }
            }
        }
    }
}
