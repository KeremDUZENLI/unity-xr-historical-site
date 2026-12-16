using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace KeremDuzenli.XrHistoricalSite.Runtime.UI
{
    public sealed class PauseMenuController : MonoBehaviour
    {
        [Header("UI and Modals")]
        [SerializeField] private GameObject pauseMenu;
        [SerializeField] private Transform resumeButton;
        [SerializeField] private Transform restartButton;
        [SerializeField] private Transform quitButton;
        [SerializeField] private GameObject instructionScreen;
        [SerializeField] private GameObject completionScreen;

        [Header("Mobile Controls")]
        [SerializeField] private GameObject mobileControlsRoot;
        [SerializeField] private Transform mobilePauseButton;

        [Header("Player Reference")]
        [SerializeField] private GameObject playerObject;

        private bool isPaused;
        private PlayerInput playerInput;
        private Behaviour locomotionReceiverBehaviour;
        private Transform xrLocomotion;
        private InputAction xrPauseAction;

        private void Awake()
        {
            if (playerObject == null)
            {
                Debug.LogError("[PauseMenuController] Player Object is unassigned.", this);
                return;
            }

            playerInput = playerObject.GetComponent<PlayerInput>();
            locomotionReceiverBehaviour = playerObject.GetComponent<ILocomotionInputReceiver>() as Behaviour;
            xrLocomotion = playerObject.transform.Find("Locomotion");

            xrPauseAction = new InputAction("XRPause", InputActionType.Button);
            xrPauseAction.AddBinding("<XRController>{LeftHand}/{MenuButton}");
            xrPauseAction.AddBinding("<XRController>{LeftHand}/{SecondaryButton}");
            xrPauseAction.AddBinding("<XRController>{RightHand}/{SecondaryButton}");
        }

        private void OnEnable() => xrPauseAction?.Enable();

        private void OnDisable() => xrPauseAction?.Disable();

        private void Start()
        {
            if (pauseMenu != null)
            {
                Transform resolvedResume = resumeButton != null ? resumeButton : pauseMenu.transform.Find("ButtonResume");
                Transform resolvedRestart = restartButton != null ? restartButton : pauseMenu.transform.Find("ButtonRestart");
                Transform resolvedQuit = quitButton != null ? quitButton : pauseMenu.transform.Find("ButtonQuit");

                UIButtonBinder.Bind(resolvedResume, ResumeGame);
                UIButtonBinder.Bind(resolvedRestart, RestartGame);
                UIButtonBinder.Bind(resolvedQuit, QuitGame);
                pauseMenu.SetActive(false);
            }

            if (mobilePauseButton != null)
            {
                UIButtonBinder.Bind(mobilePauseButton, TogglePause);
            }

            SyncMobileControlsVisibility();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            xrPauseAction?.Dispose();
        }

        private void Update()
        {
            SyncMobileControlsVisibility();

            bool otherModalOpen = (instructionScreen != null && instructionScreen.activeInHierarchy) ||
                                  (completionScreen != null && completionScreen.activeInHierarchy);

            if (!otherModalOpen && WasPausePressedThisFrame())
            {
                TogglePause();
                return;
            }

            if (xrLocomotion == null && !MobilePlatformContext.IsMobile)
            {
                if (otherModalOpen || isPaused)
                {
                    if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
                    {
                        PlayerLocomotionController.SetCursorLocked(false);
                    }
                }
                else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    PlayerLocomotionController.SetCursorLocked(true);
                }
            }
        }

        public void TogglePause() => SetPauseState(!isPaused);

        public void ResumeGame() => SetPauseState(false);

        public bool IsAnyModalActive()
        {
            return (instructionScreen != null && instructionScreen.activeInHierarchy) ||
                   (completionScreen != null && completionScreen.activeInHierarchy) ||
                   (pauseMenu != null && pauseMenu.activeInHierarchy);
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
            WebPortalNavigator.QuitToPortal();
        }

        private bool WasPausePressedThisFrame()
        {
            if (xrPauseAction != null && xrPauseAction.WasPressedThisFrame()) return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return false;

            return xrLocomotion != null
                ? (keyboard.digit5Key.wasPressedThisFrame || keyboard.digit9Key.wasPressedThisFrame)
                : keyboard.escapeKey.wasPressedThisFrame;
        }

        private void SyncMobileControlsVisibility()
        {
            if (mobileControlsRoot == null) return;

            bool shouldShow = xrLocomotion == null && MobilePlatformContext.IsMobile && !IsAnyModalActive();
            if (mobileControlsRoot.activeSelf != shouldShow)
            {
                mobileControlsRoot.SetActive(shouldShow);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus || IsAnyModalActive())
            {
                PlayerLocomotionController.SetCursorLocked(false);
            }
        }

        private void SetPauseState(bool paused)
        {
            isPaused = paused;

            PlayerLocomotionController.SetActive(playerInput, xrLocomotion, !isPaused, !isPaused);
            if (locomotionReceiverBehaviour != null)
            {
                locomotionReceiverBehaviour.enabled = !isPaused;
            }

            if (pauseMenu != null)
            {
                pauseMenu.SetActive(isPaused);

                if (isPaused && EventSystem.current != null)
                {
                    Transform targetResume = resumeButton != null ? resumeButton : pauseMenu.transform.Find("ButtonResume");
                    if (targetResume != null)
                    {
                        EventSystem.current.SetSelectedGameObject(targetResume.gameObject);
                    }
                }
            }

            if (xrLocomotion == null)
            {
                Time.timeScale = isPaused ? 0f : 1f;
            }
        }
    }
}
