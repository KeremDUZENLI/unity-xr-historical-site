using UnityEngine;

namespace KeremDuzenli.XrHistoricalSite.Runtime.UI
{
    public sealed class HeadLockedCanvas : MonoBehaviour
    {
        [Header("Distance and Offset")]
        [SerializeField] private float targetDistance = 1.7f;
        [SerializeField] private float verticalOffset = -0.05f;

        private Transform mainCameraTransform;

        private void OnEnable()
        {
            Application.onBeforeRender += UpdateCanvasPose;
            UpdateCanvasPose();
        }

        private void OnDisable()
        {
            Application.onBeforeRender -= UpdateCanvasPose;
        }

        [BeforeRenderOrder(100)]
        private void UpdateCanvasPose()
        {
            if (mainCameraTransform == null)
            {
                if (Camera.main == null) return;
                mainCameraTransform = Camera.main.transform;
            }

            Vector3 forward = Vector3.ProjectOnPlane(mainCameraTransform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = mainCameraTransform.forward;
            }

            Vector3 targetPosition = mainCameraTransform.position + (forward * targetDistance) + (Vector3.up * verticalOffset);
            Quaternion targetRotation = Quaternion.LookRotation(forward, Vector3.up);

            transform.SetPositionAndRotation(targetPosition, targetRotation);
        }
    }
}
