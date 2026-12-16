using UnityEngine;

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
            if (cameraOffset == null) return;

            Camera mainCamera = Camera.main;
            Transform hmdTransform = mainCamera != null ? mainCamera.transform : null;

            float parentYaw = cameraOffset.parent != null ? cameraOffset.parent.eulerAngles.y : 0f;
            float hmdLocalYaw = hmdTransform != null ? hmdTransform.localEulerAngles.y : 0f;
            float localCorrectionYaw = targetYaw - parentYaw - hmdLocalYaw;

            Quaternion targetLocalRotation = Quaternion.Euler(0f, localCorrectionYaw, 0f);
            cameraOffset.localRotation = targetLocalRotation;

            if (forceHeightReset)
            {
                Vector3 hmdLocalPos = hmdTransform != null ? hmdTransform.localPosition : Vector3.zero;
                Vector3 rotatedHeadOffset = targetLocalRotation * hmdLocalPos;
                cameraOffset.localPosition = new Vector3(
                    -rotatedHeadOffset.x,
                    eyeHeightMeters - rotatedHeadOffset.y,
                    -rotatedHeadOffset.z);
            }
        }
    }
}
