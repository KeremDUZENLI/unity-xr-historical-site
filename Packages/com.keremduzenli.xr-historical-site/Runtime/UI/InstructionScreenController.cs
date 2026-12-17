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

        private static readonly Color DefaultActiveButtonColor = new Color(0.00f, 0.45f, 0.85f, 1.00f);
        private static readonly Color InactiveButtonColor = new Color(0.28f, 0.30f, 0.34f, 0.90f);

        private GameObject[] allPages;
        private int currentPageIndex;
        private PlayerInput playerInput;
        private Behaviour locomotionReceiverBehaviour;
        private Transform xrLocomotion;
        private Transform cameraOffset;
        private InputAction nextPageAction;
        private InputAction previousPageAction;
        private Button previousButtonComponent;
        private Image previousButtonImage;
        private CanvasGroup previousButtonCanvasGroup;
        private Color activeButtonColor = DefaultActiveButtonColor;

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

            if (xrLocomotion != null)
            {
                nextPageAction = new InputAction("InstructionNext", InputActionType.Button);
                nextPageAction.AddBinding("<XRController>{RightHand}/{PrimaryButton}");

                previousPageAction = new InputAction("InstructionPrevious", InputActionType.Button);
                previousPageAction.AddBinding("<XRController>{LeftHand}/{PrimaryButton}");
            }

            UIButtonBinder.Bind(previousButton, PreviousPage);
            UIButtonBinder.Bind(nextButton, AdvancePage);
        }

        private void OnEnable()
        {
            nextPageAction?.Enable();
            previousPageAction?.Enable();
        }

        private void OnDisable()
        {
            nextPageAction?.Disable();
            previousPageAction?.Disable();
        }

        private void OnDestroy()
        {
            nextPageAction?.Dispose();
            previousPageAction?.Dispose();
        }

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
            if (xrLocomotion == null) return;

            Keyboard keyboard = Keyboard.current;

            bool nextReleased = (nextPageAction != null && nextPageAction.WasReleasedThisFrame()) ||
                                (keyboard != null && keyboard.digit8Key.wasReleasedThisFrame);
            if (nextReleased)
            {
                AdvancePage();
                return;
            }

            bool previousReleased = (previousPageAction != null && previousPageAction.WasReleasedThisFrame()) ||
                                    (keyboard != null && keyboard.digit6Key.wasReleasedThisFrame);
            if (previousReleased)
            {
                PreviousPage();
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

            if (nextButton != null)
            {
                Image nextImage = nextButton.GetComponent<Image>();
                if (nextImage != null)
                {
                    activeButtonColor = nextImage.color;
                }

                if (nextButtonLabel == null)
                {
                    nextButtonLabel = nextButton.GetComponentInChildren<TMP_Text>(true);
                }
            }

            if (previousButton != null)
            {
                previousButtonComponent = previousButton.GetComponent<Button>();
                previousButtonImage = previousButton.GetComponent<Image>();
                previousButtonCanvasGroup = previousButton.GetComponent<CanvasGroup>()
                    ?? previousButton.gameObject.AddComponent<CanvasGroup>();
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

            if (previousButtonImage != null)
            {
                previousButtonImage.color = canGoBack ? activeButtonColor : InactiveButtonColor;
            }

            if (previousButtonCanvasGroup != null)
            {
                previousButtonCanvasGroup.alpha = canGoBack ? 1.0f : 0.55f;
                previousButtonCanvasGroup.blocksRaycasts = canGoBack;
            }

            if (nextButtonLabel != null)
            {
                nextButtonLabel.text = buttonWord;
            }

            if (pageIndicatorText != null && pages.Length > 0)
            {
                string actionPrompt;
                if (xrLocomotion != null)
                {
                    actionPrompt = canGoBack
                        ? $"X: Previous  |  A: {buttonWord}"
                        : $"Press A or Select {buttonWord}";
                }
                else if (MobilePlatformContext.IsMobile)
                {
                    actionPrompt = $"Tap {buttonWord}";
                }
                else
                {
                    actionPrompt = $"Click {buttonWord}";
                }

                pageIndicatorText.text = $"{actionPrompt}\n<size=18><color=#AAAAAA>{currentPageIndex + 1} / {pages.Length}</color></size>";
            }
        }
    }
}
