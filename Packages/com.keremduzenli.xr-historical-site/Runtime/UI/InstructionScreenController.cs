using System.Collections;
using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KeremDuzenli.XrHistoricalSite.Runtime.UI
{
    public sealed class InstructionScreenController : MonoBehaviour
    {
        [Header("Content Configuration")]
        [SerializeField] private InstructionContentConfig contentConfig;

        [Header("Page Containers")]
        [SerializeField] private GameObject[] pages;
        [SerializeField] private GameObject layerInstructionPage;

        [Header("Footer Indicator")]
        [SerializeField] private TMP_Text pageIndicatorText;

        [Header("Platform Adaptive Elements")]
        [SerializeField] private TMP_Text controlsInstructionText;
        [SerializeField] private GameObject desktopKeyboardIcon;
        [SerializeField] private GameObject desktopMouseIcon;
        [SerializeField] private TMP_Text layersInstructionText;

        [Header("Player Reference")]
        [SerializeField] private GameObject playerObject;

        private GameObject[] allPages;
        private int currentPageIndex;
        private PlayerInput playerInput;
        private Behaviour locomotionReceiverBehaviour;
        private Transform xrLocomotion;
        private Transform cameraOffset;
        private InputAction advanceAction;

        private void Awake()
        {
            if (playerObject == null)
            {
                Debug.LogError("[InstructionScreenController] Player Object is unassigned.", this);
                return;
            }

            CacheOriginalPages();

            playerInput = playerObject.GetComponent<PlayerInput>();
            locomotionReceiverBehaviour = playerObject.GetComponent<ILocomotionInputReceiver>() as Behaviour;
            xrLocomotion = playerObject.transform.Find("Locomotion");
            cameraOffset = playerObject.transform.Find("Camera Offset");

            advanceAction = new InputAction("AdvanceInstruction", InputActionType.Button);
            advanceAction.AddBinding("<XRController>{RightHand}/{PrimaryButton}");
            advanceAction.AddBinding("<XRController>{LeftHand}/{PrimaryButton}");
            advanceAction.AddBinding("<Touchscreen>/primaryTouch/press");
        }

        private void OnEnable() => advanceAction?.Enable();

        private void OnDisable() => advanceAction?.Disable();

        private void OnDestroy() => advanceAction?.Dispose();

        private IEnumerator Start()
        {
            SetPlayerMovementActive(false);
            ApplyPlatformInstructionLayout();
            RefreshPageVisibility();

            yield return null;
            RecenterView();
        }

        private void Update()
        {
            bool actionReleased = advanceAction != null && advanceAction.WasReleasedThisFrame();
            if (actionReleased || WasKeyboardAdvanceReleased())
            {
                AdvancePage();
            }
        }

        public void RecenterView()
        {
            float targetYaw = playerObject != null ? playerObject.transform.eulerAngles.y : 0f;
            XRViewRecenterer.Recenter(cameraOffset, targetYaw, forceHeightReset: true);
        }

        public void SetLayerInstructionEnabled(bool enabled)
        {
            CacheOriginalPages();
            if (allPages == null || allPages.Length == 0) return;

            if (enabled)
            {
                pages = (GameObject[])allPages.Clone();
            }
            else
            {
                int keepCount = 0;
                for (int i = 0; i < allPages.Length; i++)
                {
                    if (IsLayerInstructionPage(allPages[i]))
                    {
                        allPages[i].SetActive(false);
                    }
                    else
                    {
                        keepCount++;
                    }
                }

                GameObject[] filteredPages = new GameObject[keepCount];
                int writeIndex = 0;
                for (int i = 0; i < allPages.Length; i++)
                {
                    if (!IsLayerInstructionPage(allPages[i]))
                    {
                        filteredPages[writeIndex++] = allPages[i];
                    }
                }

                pages = filteredPages;
            }

            currentPageIndex = Mathf.Clamp(currentPageIndex, 0, Mathf.Max(0, pages.Length - 1));
            RefreshPageVisibility();
        }

        private void SetPlayerMovementActive(bool active)
        {
            PlayerLocomotionController.SetActive(playerInput, xrLocomotion, active);
            if (locomotionReceiverBehaviour != null)
            {
                locomotionReceiverBehaviour.enabled = active;
            }
        }

        private static bool WasKeyboardAdvanceReleased()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return false;

            return XRSimulatorContext.IsActive
                ? (keyboard.digit6Key.wasReleasedThisFrame || keyboard.digit8Key.wasReleasedThisFrame)
                : keyboard.spaceKey.wasReleasedThisFrame;
        }

        private void CacheOriginalPages()
        {
            if (allPages != null && allPages.Length > 0) return;
            if (pages == null || pages.Length == 0) return;
            allPages = (GameObject[])pages.Clone();
        }

        private bool IsLayerInstructionPage(GameObject page)
        {
            if (page == null) return false;
            if (layerInstructionPage != null) return page == layerInstructionPage;
            return page.name == "Page3Layers" || page.name == "Page3_Layers";
        }

        private void ApplyPlatformInstructionLayout()
        {
            if (xrLocomotion != null) return;

            bool isMobile = MobilePlatformContext.IsMobile;

            if (desktopKeyboardIcon != null)
            {
                desktopKeyboardIcon.SetActive(!isMobile);
            }

            if (desktopMouseIcon != null)
            {
                desktopMouseIcon.SetActive(!isMobile);
            }

            if (!isMobile || contentConfig == null) return;

            if (controlsInstructionText != null)
            {
                controlsInstructionText.text = contentConfig.BuildMobileControlsText();
            }

            if (layersInstructionText != null)
            {
                layersInstructionText.text = contentConfig.mobileLayersBody;
            }
        }

        private void AdvancePage()
        {
            currentPageIndex++;

            if (pages == null || currentPageIndex >= pages.Length)
            {
                SetPlayerMovementActive(true);
                gameObject.SetActive(false);
            }
            else
            {
                RefreshPageVisibility();
            }
        }

        private void RefreshPageVisibility()
        {
            if (pages == null) return;

            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] != null)
                {
                    pages[i].SetActive(i == currentPageIndex);
                }
            }

            if (pageIndicatorText != null && pages.Length > 0)
            {
                string prompt = currentPageIndex == pages.Length - 1 ? "Start" : "Continue";
                string actionPrompt = xrLocomotion != null
                    ? $"Press A / X to {prompt}"
                    : (MobilePlatformContext.IsMobile ? $"Tap Screen to {prompt}" : $"Press SPACE to {prompt}");
                pageIndicatorText.text = $"{actionPrompt}\n<size=18><color=#AAAAAA>{currentPageIndex + 1} / {pages.Length}</color></size>";
            }
        }
    }
}
