using System.Collections;
using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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

        [Header("Navigation Buttons")]
        [SerializeField] private Transform previousButton;
        [SerializeField] private Transform nextButton;
        [SerializeField] private TMP_Text nextButtonLabel;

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
        private Button previousButtonComponent;
        private CanvasGroup previousButtonCanvasGroup;

        private void Awake()
        {
            if (playerObject == null)
            {
                Debug.LogError("[InstructionScreenController] Player Object is unassigned.", this);
                return;
            }

            CacheOriginalPages();
            ResolveNavigationButtons();

            playerInput = playerObject.GetComponent<PlayerInput>();
            locomotionReceiverBehaviour = playerObject.GetComponent<ILocomotionInputReceiver>() as Behaviour;
            xrLocomotion = playerObject.transform.Find("Locomotion");
            cameraOffset = playerObject.transform.Find("Camera Offset");

            advanceAction = new InputAction("AdvanceInstruction", InputActionType.Button);
            advanceAction.AddBinding("<XRController>{RightHand}/{PrimaryButton}");
            advanceAction.AddBinding("<XRController>{LeftHand}/{PrimaryButton}");

            UIButtonBinder.Bind(previousButton, PreviousPage);
            UIButtonBinder.Bind(nextButton, AdvancePage);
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

        public void NextPage() => AdvancePage();

        public void PreviousPage()
        {
            if (pages == null || currentPageIndex <= 0) return;

            currentPageIndex--;
            RefreshPageVisibility();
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

        private void ResolveNavigationButtons()
        {
            if (previousButton == null)
            {
                previousButton = transform.Find("FooterNavigation/ButtonPrevious")
                    ?? transform.Find("ButtonPrevious");
            }

            if (nextButton == null)
            {
                nextButton = transform.Find("FooterNavigation/ButtonNext")
                    ?? transform.Find("ButtonNext");
            }

            if (previousButton != null)
            {
                previousButtonComponent = previousButton.GetComponent<Button>();
                previousButtonCanvasGroup = previousButton.GetComponent<CanvasGroup>()
                    ?? previousButton.gameObject.AddComponent<CanvasGroup>();
            }

            if (nextButtonLabel == null && nextButton != null)
            {
                nextButtonLabel = nextButton.GetComponentInChildren<TMP_Text>(true);
            }
        }

        private void SetPlayerMovementActive(bool active)
        {
            PlayerLocomotionController.SetActive(playerInput, xrLocomotion, active);
            if (locomotionReceiverBehaviour != null)
            {
                locomotionReceiverBehaviour.enabled = active;
            }
        }

        private bool WasKeyboardAdvanceReleased()
        {
            if (MobilePlatformContext.IsMobile) return false;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return false;

            return xrLocomotion != null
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

            bool canGoBack = currentPageIndex > 0;
            bool isLastPage = pages.Length > 0 && currentPageIndex == pages.Length - 1;
            string buttonWord = isLastPage ? "Start" : "Next";

            if (previousButtonComponent != null)
            {
                previousButtonComponent.interactable = canGoBack;
            }

            if (previousButtonCanvasGroup != null)
            {
                previousButtonCanvasGroup.alpha = canGoBack ? 1.0f : 0.35f;
                previousButtonCanvasGroup.blocksRaycasts = canGoBack;
            }

            if (nextButtonLabel != null)
            {
                nextButtonLabel.text = buttonWord;
            }

            if (pageIndicatorText != null && pages.Length > 0)
            {
                string actionPrompt = xrLocomotion != null
                    ? $"Press A / X or select {buttonWord}"
                    : (MobilePlatformContext.IsMobile
                        ? $"Tap {buttonWord} to Continue"
                        : $"Press SPACE or click {buttonWord}");

                if (MobilePlatformContext.IsMobile && isLastPage)
                {
                    actionPrompt = "Tap Start to Begin";
                }

                pageIndicatorText.text = $"{actionPrompt}\n<size=18><color=#AAAAAA>{currentPageIndex + 1} / {pages.Length}</color></size>";
            }
        }
    }
}
