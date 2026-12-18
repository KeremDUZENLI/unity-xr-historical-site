using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using KeremDuzenli.XrHistoricalSite.Runtime.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;
using XRInputDevice = UnityEngine.XR.InputDevice;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Paradata
{
    public sealed class ParadataLayerSwitcher : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private ParadataLayerConfig layerConfig;

        [Header("Model Root and Layer Groups")]
        [SerializeField] private Transform layeredModelRoot;
        [SerializeField] private GameObject[] layerGroups;

        [Header("Top Bar Container and Buttons")]
        [SerializeField] private GameObject layerBarContainer;
        [SerializeField] private Button[] layerButtons;
        [SerializeField] private Image[] layerBackgrounds;
        [SerializeField] private TMP_Text[] layerTexts;

        [Header("Eye Icons")]
        [SerializeField] private Image[] eyeIcons;
        [SerializeField] private Sprite eyeOpenSprite;
        [SerializeField] private Sprite eyeClosedSprite;

        [Header("Modal Blockers")]
        [SerializeField] private GameObject instructionScreen;
        [SerializeField] private GameObject completionScreen;
        [SerializeField] private GameObject pauseMenu;

        private static readonly Color DefaultActiveColor = new Color(0.16f, 0.58f, 0.38f, 0.92f);
        private static readonly Color DefaultInactiveColor = new Color(0.18f, 0.18f, 0.18f, 0.80f);
        private static readonly Color ActiveIconColor = Color.white;
        private static readonly Color InactiveIconColor = new Color(0.60f, 0.60f, 0.60f, 0.85f);
        private static readonly Color InactiveLabelColor = new Color(0.75f, 0.75f, 0.75f, 0.85f);

        private static readonly Key[] LayerNumberKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };

        private static bool persistentLayerFeatureEnabled = true;

        private ParadataLayerState layerState;
        private InputAction xrStepBackwardAction;
        private InputAction xrStepForwardAction;
        private InputAction xrLeftStickClickAction;
        private InputAction xrRightStickClickAction;

        private InstructionScreenController cachedInstructionScreen;
        private bool isXrScene;
        private bool wasThumbstickChordActive;
        private bool wasLeftGripPressed;
        private bool wasRightGripPressed;
        private int lastStepFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSessionStateOnAppLaunch()
        {
            persistentLayerFeatureEnabled = true;
        }

        private void Awake()
        {
            isXrScene = ResolveIsXrScene();
            InitializeLayerState();
            ResolveHierarchyReferences();

            if (isXrScene)
            {
                SetupXrInputs();
            }
        }

        private void Start()
        {
            if (layerButtons != null)
            {
                for (int i = 0; i < layerButtons.Length; i++)
                {
                    if (layerButtons[i] != null)
                    {
                        int capturedIndex = i;
                        UIButtonBinder.Bind(layerButtons[i].transform, () => OnLayerPillClicked(capturedIndex));
                    }
                }
            }

            SetLayerFeatureEnabled(persistentLayerFeatureEnabled);
        }

        private void OnEnable()
        {
            xrStepBackwardAction?.Enable();
            xrStepForwardAction?.Enable();
            xrLeftStickClickAction?.Enable();
            xrRightStickClickAction?.Enable();
        }

        private void OnDisable()
        {
            xrStepBackwardAction?.Disable();
            xrStepForwardAction?.Disable();
            xrLeftStickClickAction?.Disable();
            xrRightStickClickAction?.Disable();
        }

        private void OnDestroy()
        {
            xrStepBackwardAction?.Dispose();
            xrStepForwardAction?.Dispose();
            xrLeftStickClickAction?.Dispose();
            xrRightStickClickAction?.Dispose();
        }

        private void Update()
        {
            if (isXrScene)
            {
                HandleMasterLayerToggleChord();
            }

            SyncBarVisibilityWithModals();

            if (!persistentLayerFeatureEnabled) return;

            bool xrLeftGrip = isXrScene && WasXrGripPressedThisFrame(XRNode.LeftHand, ref wasLeftGripPressed);
            bool xrRightGrip = isXrScene && WasXrGripPressedThisFrame(XRNode.RightHand, ref wasRightGripPressed);

            if (IsModalOpen()) return;

            if (isXrScene)
            {
                if (WasPressed(xrStepBackwardAction) || xrLeftGrip)
                {
                    StepLayerBackward();
                    return;
                }

                if (WasPressed(xrStepForwardAction) || xrRightGrip)
                {
                    StepLayerForward();
                    return;
                }
            }

            HandleKeyboardShortcuts();
        }

        public void SetLayerFeatureEnabled(bool enabled)
        {
            if (layerState == null)
            {
                InitializeLayerState();
            }

            ResolveHierarchyReferences();
            persistentLayerFeatureEnabled = enabled;

            if (enabled && layerConfig != null)
            {
                for (int i = 0; i < layerState.LayerCount; i++)
                {
                    bool defaultVisible = i < layerConfig.layers.Count && layerConfig.layers[i].defaultVisible;
                    layerState.SetVisible(i, defaultVisible);
                }
            }
            else
            {
                layerState.SetAllVisible(true);
            }

            ApplyLayerVisibility();
            SyncBarVisibilityWithModals();

            if (cachedInstructionScreen != null)
            {
                cachedInstructionScreen.SetLayerInstructionEnabled(persistentLayerFeatureEnabled);
            }
        }

        public void OnLayerPillClicked(int index)
        {
            if (!persistentLayerFeatureEnabled || IsModalOpen() || layerState == null) return;
            layerState.ToggleOrSelect(index);
            ApplyLayerVisibility();
        }

        public void StepLayerBackward()
        {
            if (!persistentLayerFeatureEnabled || IsModalOpen() || layerState == null || Time.frameCount == lastStepFrame) return;
            lastStepFrame = Time.frameCount;

            layerState.StepBackward();
            ApplyLayerVisibility();
        }

        public void StepLayerForward()
        {
            if (!persistentLayerFeatureEnabled || IsModalOpen() || layerState == null || Time.frameCount == lastStepFrame) return;
            lastStepFrame = Time.frameCount;

            layerState.StepForward();
            ApplyLayerVisibility();
        }

        private bool ResolveIsXrScene()
        {
            if (GetComponentInParent<HeadLockedCanvas>() != null)
            {
                return true;
            }

            if (FindFirstObjectByType<XRHeadsetHandoffRecenterer>(FindObjectsInactive.Include) != null)
            {
                return true;
            }

            GameObject player = GameObject.FindWithTag("Player");
            return player != null && player.transform.Find("Locomotion") != null;
        }

        private void InitializeLayerState()
        {
            int count = ResolveLayerCount();
            bool allowIndividual = layerConfig == null || layerConfig.allowIndividualToggle;
            layerState = new ParadataLayerState(count, allowIndividual, defaultVisible: true);
        }

        private int ResolveLayerCount()
        {
            if (layerConfig != null && layerConfig.layers.Count > 0) return layerConfig.layers.Count;
            if (layerGroups != null && layerGroups.Length > 0) return layerGroups.Length;
            return layerButtons != null ? layerButtons.Length : 0;
        }

        private void HandleKeyboardShortcuts()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || layerState == null) return;

            if (isXrScene)
            {
                if (keyboard.digit3Key.wasPressedThisFrame) StepLayerBackward();
                else if (keyboard.minusKey.wasPressedThisFrame) StepLayerForward();
                return;
            }

            if (MobilePlatformContext.IsMobile) return;

            int shortcutLimit = Mathf.Min(layerState.LayerCount, LayerNumberKeys.Length);
            for (int i = 0; i < shortcutLimit; i++)
            {
                if (keyboard[LayerNumberKeys[i]].wasPressedThisFrame)
                {
                    OnLayerPillClicked(i);
                    return;
                }
            }

            if (keyboard.qKey.wasPressedThisFrame) StepLayerBackward();
            else if (keyboard.eKey.wasPressedThisFrame) StepLayerForward();
        }

        private void HandleMasterLayerToggleChord()
        {
            bool isLeftDown = IsThumbstickClickPressed(xrLeftStickClickAction, XRNode.LeftHand);
            bool isRightDown = IsThumbstickClickPressed(xrRightStickClickAction, XRNode.RightHand);
            Keyboard keyboard = Keyboard.current;
            bool isSimChordDown = keyboard != null && keyboard.bKey.isPressed && keyboard.mKey.isPressed;
            bool isChordActive = (isLeftDown && isRightDown) || isSimChordDown;

            if (isChordActive && !wasThumbstickChordActive)
            {
                SetLayerFeatureEnabled(!persistentLayerFeatureEnabled);
            }

            wasThumbstickChordActive = isChordActive;
        }

        private static bool WasPressed(InputAction action) => action != null && action.WasPressedThisFrame();

        private static bool IsThumbstickClickPressed(InputAction action, XRNode handNode)
        {
            bool actionPressed = action != null && action.IsPressed();
            XRInputDevice device = InputDevices.GetDeviceAtXRNode(handNode);
            bool xrPressed = device.isValid && device.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool pressed) && pressed;
            return actionPressed || xrPressed;
        }

        private static bool WasXrGripPressedThisFrame(XRNode handNode, ref bool wasPressedLastFrame)
        {
            bool isPressedNow = IsXrGripPressed(handNode);
            bool pressedThisFrame = isPressedNow && !wasPressedLastFrame;
            wasPressedLastFrame = isPressedNow;
            return pressedThisFrame;
        }

        private static bool IsXrGripPressed(XRNode handNode)
        {
            XRInputDevice device = InputDevices.GetDeviceAtXRNode(handNode);
            if (!device.isValid) return false;

            bool gripButton = device.TryGetFeatureValue(CommonUsages.gripButton, out bool pressed) && pressed;
            bool gripAxis = device.TryGetFeatureValue(CommonUsages.grip, out float value) && value > 0.75f;
            return gripButton || gripAxis;
        }

        private void SyncBarVisibilityWithModals()
        {
            if (layerBarContainer == null) return;

            bool shouldShowBar = persistentLayerFeatureEnabled && !IsModalOpen();
            if (layerBarContainer.activeSelf != shouldShowBar)
            {
                layerBarContainer.SetActive(shouldShowBar);
            }
        }

        private void ApplyLayerVisibility()
        {
            if (layerState == null) return;

            for (int i = 0; i < layerState.LayerCount; i++)
            {
                bool isVisible = layerState.IsVisible(i);

                if (layerGroups != null && i < layerGroups.Length && layerGroups[i] != null)
                {
                    layerGroups[i].SetActive(isVisible);
                }

                UpdateLayerButtonVisual(i, isVisible);
            }
        }

        private void UpdateLayerButtonVisual(int index, bool isVisible)
        {
            ParadataLayerDefinition definition = GetDefinition(index);
            Color activeFill = definition != null ? definition.activeColor : DefaultActiveColor;
            Color inactiveFill = definition != null ? definition.inactiveColor : DefaultInactiveColor;

            if (layerBackgrounds != null && index < layerBackgrounds.Length && layerBackgrounds[index] != null)
            {
                layerBackgrounds[index].color = isVisible ? activeFill : inactiveFill;
            }

            if (eyeIcons != null && index < eyeIcons.Length && eyeIcons[index] != null)
            {
                if (eyeOpenSprite != null && eyeClosedSprite != null)
                {
                    eyeIcons[index].sprite = isVisible ? eyeOpenSprite : eyeClosedSprite;
                }

                eyeIcons[index].color = isVisible ? ActiveIconColor : InactiveIconColor;
            }

            if (layerTexts != null && index < layerTexts.Length && layerTexts[index] != null)
            {
                string label = definition != null && !string.IsNullOrEmpty(definition.displayLabel)
                    ? definition.displayLabel
                    : $"Layer {index + 1}";
                string statePrefix = eyeOpenSprite == null ? (isVisible ? "[ON] " : "[OFF] ") : string.Empty;
                layerTexts[index].text = $"{statePrefix}{label}";
                layerTexts[index].color = isVisible ? Color.white : InactiveLabelColor;
            }
        }

        private ParadataLayerDefinition GetDefinition(int index)
        {
            return layerConfig != null && index >= 0 && index < layerConfig.layers.Count
                ? layerConfig.layers[index]
                : null;
        }

        private void ResolveHierarchyReferences()
        {
            if (instructionScreen != null && cachedInstructionScreen == null)
            {
                cachedInstructionScreen = instructionScreen.GetComponent<InstructionScreenController>();
            }

            if (layeredModelRoot == null || layerConfig == null || layerConfig.layers.Count == 0) return;

            if (layerGroups == null || layerGroups.Length < layerConfig.layers.Count)
            {
                layerGroups = new GameObject[layerConfig.layers.Count];
            }

            for (int i = 0; i < layerConfig.layers.Count; i++)
            {
                if (layerGroups[i] != null) continue;

                string nodeName = layerConfig.layers[i].hierarchyNodeName;
                if (string.IsNullOrEmpty(nodeName)) continue;

                Transform child = layeredModelRoot.Find(nodeName);
                if (child != null)
                {
                    layerGroups[i] = child.gameObject;
                }
            }
        }

        private bool IsModalOpen()
        {
            return (instructionScreen != null && instructionScreen.activeInHierarchy) ||
                   (completionScreen != null && completionScreen.activeInHierarchy) ||
                   (pauseMenu != null && pauseMenu.activeInHierarchy);
        }

        private void SetupXrInputs()
        {
            xrStepBackwardAction = new InputAction("XRStepBackward", InputActionType.Button);
            xrStepBackwardAction.AddBinding("<XRController>{LeftHand}/{GripButton}");
            xrStepBackwardAction.AddBinding("<XRController>{LeftHand}/gripPressed");

            xrStepForwardAction = new InputAction("XRStepForward", InputActionType.Button);
            xrStepForwardAction.AddBinding("<XRController>{RightHand}/{GripButton}");
            xrStepForwardAction.AddBinding("<XRController>{RightHand}/gripPressed");

            xrLeftStickClickAction = new InputAction("XRLeftStickClick", InputActionType.Button);
            xrLeftStickClickAction.AddBinding("<XRController>{LeftHand}/{Primary2DAxisClick}");

            xrRightStickClickAction = new InputAction("XRRightStickClick", InputActionType.Button);
            xrRightStickClickAction.AddBinding("<XRController>{RightHand}/{Primary2DAxisClick}");
        }
    }
}