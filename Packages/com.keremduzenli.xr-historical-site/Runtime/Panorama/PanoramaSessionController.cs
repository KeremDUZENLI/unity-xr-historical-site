using System.Collections;
using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;
using XRInputDevice = UnityEngine.XR.InputDevice;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Panorama
{
    public sealed class PanoramaSessionController : MonoBehaviour
    {
        [Header("Dataset and Rendering")]
        [SerializeField] private PanoramaDatasetConfig datasetConfig;
        [SerializeField] private Material skyboxMaterial;
        [SerializeField] private PanoramaHudController matrixHud;
        [SerializeField] private PanoramaWebLookController webLookController;

        [Header("Optional Web Navigation Buttons")]
        [SerializeField] private Transform previousButton;
        [SerializeField] private Transform nextButton;
        [SerializeField] private Transform timerToggleButton;
        [SerializeField] private Transform recenterButton;
        [SerializeField] private Transform gyroToggleButton;
        [SerializeField] private Transform exitButton;

        private const float MaxFrameDeltaSeconds = 0.1f;
        private const float ThumbstickThreshold = 0.6f;
        private const float ThumbstickDeadzone = 0.2f;

        private struct ButtonHoldState
        {
            public bool WasPressed;
            public float HoldDuration;
            public bool LongPressTriggered;
        }

        private static PanoramaEngineFilter persistentEngineFilter = PanoramaEngineFilter.Both;
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        private PanoramaSequenceState sequenceState;
        private ButtonHoldState primaryButtonState;
        private ButtonHoldState secondaryButtonState;

        private Transform cameraOffset;
        private Material runtimeSkybox;
        private bool wasStickMoved;
        private bool isAutoTimerActive;
        private float remainingSeconds;
        private string lastRenderedTimerText = string.Empty;

        private InputAction thumbstickAxisAction;
        private InputAction thumbstickClickAction;
        private InputAction selectPrimaryAction;
        private InputAction selectSecondaryAction;
        private InputAction startTimerAction;
        private InputAction stopTimerAction;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSessionFilterOnAppLaunch()
        {
            persistentEngineFilter = PanoramaEngineFilter.Both;
        }

        private void Awake()
        {
            cameraOffset = transform.Find("Camera Offset");
            int viewpointCount = datasetConfig != null ? datasetConfig.viewpoints.Count : 0;
            sequenceState = new PanoramaSequenceState(viewpointCount, persistentEngineFilter);

            if (matrixHud == null)
            {
                matrixHud = FindFirstObjectByType<PanoramaHudController>(FindObjectsInactive.Include);
            }

            if (webLookController == null)
            {
                webLookController = FindFirstObjectByType<PanoramaWebLookController>(FindObjectsInactive.Include);
            }

            if (skyboxMaterial != null)
            {
                runtimeSkybox = new Material(skyboxMaterial);
                RenderSettings.skybox = runtimeSkybox;
            }

            SetupInputs();
            BindOptionalWebButtons();
        }

        private IEnumerator Start()
        {
            if (matrixHud != null && datasetConfig != null)
            {
                matrixHud.SetRowLabels(datasetConfig.primaryEngineLabel, datasetConfig.secondaryEngineLabel);
                matrixHud.BindCellClicks(SelectViewpoint);
            }

            if (gyroToggleButton != null)
            {
                gyroToggleButton.gameObject.SetActive(MobilePlatformContext.IsMobile);
            }

            isAutoTimerActive = false;
            remainingSeconds = SlideDurationSeconds;
            ApplyCurrentSequence(resetViewDirection: true);

            yield return null;
            yield return new WaitForEndOfFrame();

            ResetCameraToStartDirection();
            StartAutoTimer();
        }

        private void Update()
        {
            HandleEngineButtonsAndLongPress();
            HandleThumbstickNavigation();
            UpdateAutoAdvanceTimer();
        }

        private void OnEnable()
        {
            thumbstickAxisAction?.Enable();
            thumbstickClickAction?.Enable();
            selectPrimaryAction?.Enable();
            selectSecondaryAction?.Enable();
            startTimerAction?.Enable();
            stopTimerAction?.Enable();
        }

        private void OnDisable()
        {
            thumbstickAxisAction?.Disable();
            thumbstickClickAction?.Disable();
            selectPrimaryAction?.Disable();
            selectSecondaryAction?.Disable();
            startTimerAction?.Disable();
            stopTimerAction?.Disable();
        }

        private void OnDestroy()
        {
            thumbstickAxisAction?.Dispose();
            thumbstickClickAction?.Dispose();
            selectPrimaryAction?.Dispose();
            selectSecondaryAction?.Dispose();
            startTimerAction?.Dispose();
            stopTimerAction?.Dispose();

            if (runtimeSkybox != null)
            {
                Destroy(runtimeSkybox);
            }
        }

        public void ApplyExternalEngineFilter(PanoramaEngineFilter targetFilter)
        {
            persistentEngineFilter = targetFilter;
            if (sequenceState == null) return;

            sequenceState.SetEngineFilter(targetFilter);
            ResetTimerIfActive();
            ApplyCurrentSequence(resetViewDirection: false);
        }

        public void StepNext() => StepSequence(1);

        public void StepPrevious() => StepSequence(-1);

        public void ToggleAutoTimer()
        {
            if (isAutoTimerActive) StopAutoTimer();
            else StartAutoTimer();
        }

        public void SelectViewpoint(int viewpointIndex, bool useSecondary)
        {
            if (sequenceState == null || sequenceState.TotalSteps == 0) return;
            if (!sequenceState.IsEngineAllowed(useSecondary)) return;

            bool viewpointChanged = sequenceState.SelectViewpoint(viewpointIndex, useSecondary);
            ResetTimerIfActive();
            ApplyCurrentSequence(resetViewDirection: viewpointChanged);
        }

        public void ResetCameraToStartDirection()
        {
            float targetYaw = 0f;
            if (datasetConfig != null && sequenceState.CurrentViewpointIndex < datasetConfig.viewpoints.Count)
            {
                targetYaw = datasetConfig.viewpoints[sequenceState.CurrentViewpointIndex].startYaw;
            }

            if (webLookController != null)
            {
                webLookController.ResetLook(targetYaw);
                return;
            }

            XRViewRecenterer.Recenter(cameraOffset, targetYaw, forceHeightReset: false);
        }

        public void StartAutoTimer()
        {
            if (sequenceState.TotalSteps == 0) return;

            isAutoTimerActive = true;
            remainingSeconds = SlideDurationSeconds;
            lastRenderedTimerText = string.Empty;
            RefreshHudState();
        }

        public void StopAutoTimer()
        {
            if (!isAutoTimerActive && lastRenderedTimerText == "Off") return;

            isAutoTimerActive = false;
            lastRenderedTimerText = string.Empty;
            RefreshHudState();
        }

        private float SlideDurationSeconds => datasetConfig != null && datasetConfig.slideDurationSeconds > 0f
            ? datasetConfig.slideDurationSeconds
            : 5.0f;

        private float LongPressDurationSeconds => datasetConfig != null && datasetConfig.longPressLockSeconds > 0f
            ? datasetConfig.longPressLockSeconds
            : 4.0f;

        private void BindOptionalWebButtons()
        {
            UIButtonBinder.Bind(previousButton, StepPrevious);
            UIButtonBinder.Bind(nextButton, StepNext);
            UIButtonBinder.Bind(timerToggleButton, ToggleAutoTimer);
            UIButtonBinder.Bind(recenterButton, ResetCameraToStartDirection);
            UIButtonBinder.Bind(gyroToggleButton, () => webLookController?.ToggleGyroscope());
            UIButtonBinder.Bind(exitButton, WebPortalNavigator.QuitToPortal);
        }

        private void HandleEngineButtonsAndLongPress()
        {
            float delta = Mathf.Min(Time.unscaledDeltaTime, MaxFrameDeltaSeconds);

            bool isPrimaryDown = IsRightControllerButtonPressed(selectPrimaryAction, CommonUsages.primaryButton);
            bool isSecondaryDown = IsRightControllerButtonPressed(selectSecondaryAction, CommonUsages.secondaryButton);

            ProcessEngineButton(isPrimaryDown, useSecondary: false, PanoramaEngineFilter.PrimaryOnly, delta, ref primaryButtonState);
            ProcessEngineButton(isSecondaryDown, useSecondary: true, PanoramaEngineFilter.SecondaryOnly, delta, ref secondaryButtonState);
        }

        private void ProcessEngineButton(
            bool isPressed,
            bool useSecondary,
            PanoramaEngineFilter lockMode,
            float delta,
            ref ButtonHoldState state)
        {
            if (isPressed)
            {
                if (!state.WasPressed)
                {
                    state.HoldDuration = 0f;
                    state.LongPressTriggered = false;
                    if (sequenceState.SelectEngine(useSecondary))
                    {
                        ResetTimerIfActive();
                        ApplyCurrentSequence(resetViewDirection: false);
                    }
                }

                state.HoldDuration += delta;
                if (!state.LongPressTriggered && state.HoldDuration >= LongPressDurationSeconds)
                {
                    state.LongPressTriggered = true;
                    persistentEngineFilter = sequenceState.ToggleEngineFilterLock(lockMode);
                    ResetTimerIfActive();
                    ApplyCurrentSequence(resetViewDirection: false);
                }
            }
            else
            {
                state.HoldDuration = 0f;
                state.LongPressTriggered = false;
            }

            state.WasPressed = isPressed;
        }

        private static bool IsRightControllerButtonPressed(InputAction action, InputFeatureUsage<bool> usage)
        {
            bool actionPressed = action != null && action.IsPressed();
            XRInputDevice device = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool xrPressed = device.isValid && device.TryGetFeatureValue(usage, out bool pressed) && pressed;
            return actionPressed || xrPressed;
        }

        private void HandleThumbstickNavigation()
        {
            if (thumbstickAxisAction == null) return;

            Vector2 stick = thumbstickAxisAction.ReadValue<Vector2>();

            if (Mathf.Abs(stick.x) > ThumbstickThreshold)
            {
                if (!wasStickMoved)
                {
                    StepSequence(stick.x > 0f ? 1 : -1);
                    wasStickMoved = true;
                }
            }
            else if (Mathf.Abs(stick.x) < ThumbstickDeadzone)
            {
                wasStickMoved = false;
            }
        }

        private void UpdateAutoAdvanceTimer()
        {
            if (!isAutoTimerActive || sequenceState.TotalSteps == 0) return;

            float clampedDelta = Mathf.Min(Time.unscaledDeltaTime, MaxFrameDeltaSeconds);
            remainingSeconds -= clampedDelta;

            if (remainingSeconds <= 0f)
            {
                StepSequence(1);
                return;
            }

            RefreshHudState();
        }

        private void StepSequence(int step)
        {
            if (sequenceState.TotalSteps == 0) return;

            bool viewpointChanged = sequenceState.Step(step);
            ResetTimerIfActive();
            ApplyCurrentSequence(resetViewDirection: viewpointChanged);
        }

        private void ResetTimerIfActive()
        {
            if (isAutoTimerActive)
            {
                remainingSeconds = SlideDurationSeconds;
            }

            lastRenderedTimerText = string.Empty;
        }

        private void ApplyCurrentSequence(bool resetViewDirection)
        {
            if (runtimeSkybox == null || datasetConfig == null || sequenceState.TotalSteps == 0) return;

            PanoramaViewpoint viewpoint = datasetConfig.viewpoints[sequenceState.CurrentViewpointIndex];
            Texture2D activeTexture = sequenceState.IsSecondaryActive
                ? viewpoint.secondaryTexture
                : viewpoint.primaryTexture;

            if (activeTexture != null)
            {
                runtimeSkybox.SetTexture(MainTexId, activeTexture);
            }

            if (resetViewDirection)
            {
                ResetCameraToStartDirection();
            }

            RefreshHudState();
        }

        private void RefreshHudState()
        {
            if (matrixHud == null || datasetConfig == null || sequenceState.TotalSteps == 0) return;

            string engineName = sequenceState.IsSecondaryActive
                ? datasetConfig.secondaryEngineLabel
                : datasetConfig.primaryEngineLabel;
            string sceneLabel = $"{engineName} {sequenceState.CurrentViewpointIndex + 1}";
            string timerText = isAutoTimerActive ? $"{Mathf.Max(0f, remainingSeconds):F1}s" : "Off";

            if (timerText == lastRenderedTimerText) return;

            lastRenderedTimerText = timerText;
            matrixHud.UpdateHud(
                sequenceState.ActiveHudCellIndex,
                sceneLabel,
                isAutoTimerActive,
                timerText,
                sequenceState.IsPrimaryEnabled,
                sequenceState.IsSecondaryEnabled);
        }

        private void SetupInputs()
        {
            thumbstickAxisAction = new InputAction("ThumbstickAxis", InputActionType.Value, expectedControlType: "Vector2");
            thumbstickAxisAction.AddBinding("<XRController>{RightHand}/{Primary2DAxis}");
            thumbstickAxisAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/i")
                .With("Down", "<Keyboard>/k")
                .With("Left", "<Keyboard>/j")
                .With("Right", "<Keyboard>/l");
            thumbstickAxisAction.AddCompositeBinding("2DVector")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            thumbstickClickAction = new InputAction("ThumbstickClick", InputActionType.Button);
            thumbstickClickAction.AddBinding("<XRController>{RightHand}/{Primary2DAxisClick}");
            thumbstickClickAction.AddBinding("<Keyboard>/m");
            thumbstickClickAction.performed += _ => ResetCameraToStartDirection();

            selectPrimaryAction = new InputAction("SelectPrimaryEngine", InputActionType.Button);
            selectPrimaryAction.AddBinding("<XRController>{RightHand}/{PrimaryButton}");
            selectPrimaryAction.AddBinding("<Keyboard>/8");

            selectSecondaryAction = new InputAction("SelectSecondaryEngine", InputActionType.Button);
            selectSecondaryAction.AddBinding("<XRController>{RightHand}/{SecondaryButton}");
            selectSecondaryAction.AddBinding("<Keyboard>/9");

            startTimerAction = new InputAction("StartTimer", InputActionType.Button);
            startTimerAction.AddBinding("<XRController>{RightHand}/{TriggerButton}");
            startTimerAction.AddBinding("<Keyboard>/0");
            startTimerAction.performed += _ => StartAutoTimer();

            stopTimerAction = new InputAction("StopTimer", InputActionType.Button);
            stopTimerAction.AddBinding("<XRController>{RightHand}/{GripButton}");
            stopTimerAction.AddBinding("<Keyboard>/minus");
            stopTimerAction.performed += _ => StopAutoTimer();
        }
    }
}
