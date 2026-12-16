using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;
using XRInputDevice = UnityEngine.XR.InputDevice;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Core
{
    public sealed class XRHeadsetHandoffRecenterer : MonoBehaviour
    {
        [Header("Rig References")]
        [SerializeField] private Transform cameraOffset;

        [Header("Recenter Behavior")]
        [SerializeField] private bool resetHeightAndPosition = true;
        [SerializeField] private float eyeHeightMeters = XRViewRecenterer.DefaultEyeHeightMeters;
        [SerializeField] private bool preservePreviousUserYaw = true;

        [Header("Handoff Timing")]
        [SerializeField] private float removeThresholdSeconds = 1.5f;
        [SerializeField] private float donSettleDelaySeconds = 0.35f;

        [Header("Manual Recenter (Right Stick Click / M / ADB KEYCODE_M)")]
        [SerializeField] private bool enableManualRecenterInput = true;

        private const float YawSampleIntervalSeconds = 0.25f;
        private const int YawBufferSize = 3;

        private readonly List<XRInputDevice> headDevices = new List<XRInputDevice>();
        private readonly float[] yawHistory = new float[YawBufferSize];
        private int yawHistoryIndex;
        private int yawHistoryCount;
        private float yawSampleTimer;

        private bool hasObservedPresence;
        private bool wasUserPresent;
        private float awayElapsedSeconds;
        private bool pendingHandoffRecenter;
        private float settleElapsedSeconds;
        private float savedTargetYaw;

        private InputAction manualRecenterAction;

        private void Awake()
        {
            if (cameraOffset == null)
            {
                cameraOffset = transform.Find("Camera Offset");
            }

            savedTargetYaw = transform.eulerAngles.y;

            if (enableManualRecenterInput)
            {
                manualRecenterAction = new InputAction("ManualXrRecenter", InputActionType.Button);
                manualRecenterAction.AddBinding("<XRController>{RightHand}/{Primary2DAxisClick}");
                manualRecenterAction.AddBinding("<Keyboard>/m");
                manualRecenterAction.performed += _ => RecenterToRigForward();
            }
        }

        private void OnEnable() => manualRecenterAction?.Enable();

        private void OnDisable() => manualRecenterAction?.Disable();

        private void OnDestroy() => manualRecenterAction?.Dispose();

        private void Update()
        {
            float delta = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            if (TryReadUserPresence(out bool isPresent))
            {
                ProcessPresenceState(isPresent, delta);
            }
            else if (pendingHandoffRecenter)
            {
                ProcessSettleTimer(delta);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                FreezeSavedYaw();
                pendingHandoffRecenter = true;
                settleElapsedSeconds = 0f;
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                FreezeSavedYaw();
            }
            else if (pendingHandoffRecenter)
            {
                settleElapsedSeconds = 0f;
            }
        }

        public void RecenterToRigForward()
        {
            pendingHandoffRecenter = false;
            XRViewRecenterer.Recenter(
                cameraOffset,
                transform.eulerAngles.y,
                resetHeightAndPosition,
                eyeHeightMeters);
        }

        public void RecenterToSavedView()
        {
            pendingHandoffRecenter = false;
            float targetYaw = preservePreviousUserYaw ? savedTargetYaw : transform.eulerAngles.y;
            XRViewRecenterer.Recenter(
                cameraOffset,
                targetYaw,
                resetHeightAndPosition,
                eyeHeightMeters);
        }

        private void ProcessPresenceState(bool isPresent, float delta)
        {
            if (!hasObservedPresence)
            {
                hasObservedPresence = true;
                wasUserPresent = isPresent;
                if (isPresent)
                {
                    RecordYawSample();
                }
                return;
            }

            if (isPresent)
            {
                if (!wasUserPresent)
                {
                    if (awayElapsedSeconds >= removeThresholdSeconds)
                    {
                        pendingHandoffRecenter = true;
                        settleElapsedSeconds = 0f;
                    }
                    awayElapsedSeconds = 0f;
                }

                if (pendingHandoffRecenter)
                {
                    ProcessSettleTimer(delta);
                }
                else
                {
                    yawSampleTimer += delta;
                    if (yawSampleTimer >= YawSampleIntervalSeconds)
                    {
                        yawSampleTimer = 0f;
                        RecordYawSample();
                    }
                }
            }
            else
            {
                if (wasUserPresent)
                {
                    FreezeSavedYaw();
                    awayElapsedSeconds = 0f;
                    settleElapsedSeconds = 0f;
                }

                awayElapsedSeconds += delta;
            }

            wasUserPresent = isPresent;
        }

        private void ProcessSettleTimer(float delta)
        {
            settleElapsedSeconds += delta;
            if (settleElapsedSeconds >= donSettleDelaySeconds)
            {
                RecenterToSavedView();
                yawHistoryCount = 0;
                RecordYawSample();
            }
        }

        private void RecordYawSample()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null) return;

            yawHistory[yawHistoryIndex] = mainCamera.transform.eulerAngles.y;
            yawHistoryIndex = (yawHistoryIndex + 1) % YawBufferSize;
            if (yawHistoryCount < YawBufferSize)
            {
                yawHistoryCount++;
            }
        }

        private void FreezeSavedYaw()
        {
            if (yawHistoryCount == 0)
            {
                Camera mainCamera = Camera.main;
                savedTargetYaw = mainCamera != null ? mainCamera.transform.eulerAngles.y : transform.eulerAngles.y;
                return;
            }

            int oldestIndex = yawHistoryCount < YawBufferSize ? 0 : yawHistoryIndex;
            savedTargetYaw = yawHistory[oldestIndex];
        }

        private bool TryReadUserPresence(out bool isPresent)
        {
            headDevices.Clear();
            InputDevices.GetDevicesAtXRNode(XRNode.Head, headDevices);

            for (int i = 0; i < headDevices.Count; i++)
            {
                if (headDevices[i].isValid && headDevices[i].TryGetFeatureValue(CommonUsages.userPresence, out isPresent))
                {
                    return true;
                }
            }

            isPresent = false;
            return false;
        }
    }
}
