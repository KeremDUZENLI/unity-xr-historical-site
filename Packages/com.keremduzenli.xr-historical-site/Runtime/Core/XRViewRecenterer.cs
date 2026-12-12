using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Core
{
    public static class XRViewRecenterer
    {
        public const float DefaultEyeHeightMeters = 1.70f;

        public static void Recenter(
            Transform cameraOffset,
            float targetYaw,
            bool forceHeightReset = true,
            float eyeHeightMeters = DefaultEyeHeightMeters)
        {
            Camera mainCamera = Camera.main;
            float hmdLocalYaw = mainCamera != null ? mainCamera.transform.localEulerAngles.y : 0f;
            float correctionYaw = targetYaw - hmdLocalYaw;

            if (cameraOffset != null)
            {
                if (forceHeightReset)
                {
                    cameraOffset.localPosition = new Vector3(0f, eyeHeightMeters, 0f);
                }

                cameraOffset.rotation = Quaternion.Euler(0f, correctionYaw, 0f);
            }

            List<XRInputSubsystem> inputSubsystems = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(inputSubsystems);

            for (int i = 0; i < inputSubsystems.Count; i++)
            {
                if (inputSubsystems[i].running)
                {
                    inputSubsystems[i].TryRecenter();
                }
            }
        }
    }
}
