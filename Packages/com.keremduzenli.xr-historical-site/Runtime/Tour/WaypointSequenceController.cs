using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Tour
{
    public sealed class WaypointSequenceController : MonoBehaviour
    {
        [Header("Guided Waypoints")]
        [SerializeField] private GameObject[] waypoints;

        [Header("Free Roam Unlocks")]
        [SerializeField] private Behaviour[] freeRoamBehaviours;

        [Header("Completion Screen")]
        [SerializeField] private GameObject completionScreen;
        [SerializeField] private Transform restartButton;
        [SerializeField] private Transform freeRoamButton;

        [Header("Player Reference")]
        [SerializeField] private GameObject playerObject;

        private int currentIndex;
        private bool isTourCompleted;
        private PlayerInput playerInput;
        private Behaviour locomotionReceiverBehaviour;
        private Transform xrLocomotion;

        private void Awake()
        {
            if (playerObject == null)
            {
                Debug.LogError("[WaypointSequenceController] Player Object is unassigned.", this);
                return;
            }

            playerInput = playerObject.GetComponent<PlayerInput>();
            locomotionReceiverBehaviour = playerObject.GetComponent<ILocomotionInputReceiver>() as Behaviour;
            xrLocomotion = playerObject.transform.Find("Locomotion");

            if (waypoints == null || waypoints.Length == 0) return;

            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] != null && waypoints[i].TryGetComponent(out WaypointTrigger trigger))
                {
                    trigger.AssignController(this);
                }
            }
        }

        private void Start()
        {
            SetFreeRoamBehavioursEnabled(false);

            if (completionScreen != null)
            {
                Transform resolvedRestart = restartButton != null ? restartButton : completionScreen.transform.Find("PageCompletion/ButtonRestart");
                Transform resolvedFreeRoam = freeRoamButton != null ? freeRoamButton : completionScreen.transform.Find("PageCompletion/ButtonFreeRoam");

                UIButtonBinder.Bind(resolvedRestart, OnRestartSelected);
                UIButtonBinder.Bind(resolvedFreeRoam, OnFreeRoamSelected);
                completionScreen.SetActive(false);
            }

            UpdateWaypointVisibility();
        }

        public void TryAdvanceFrom(GameObject triggeredWaypoint)
        {
            if (isTourCompleted || waypoints == null || currentIndex >= waypoints.Length || waypoints[currentIndex] != triggeredWaypoint)
            {
                return;
            }

            currentIndex++;

            if (currentIndex >= waypoints.Length)
            {
                CompleteTour();
            }
            else
            {
                UpdateWaypointVisibility();
            }
        }

        public void OnRestartSelected()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void OnFreeRoamSelected()
        {
            Time.timeScale = 1f;

            if (completionScreen != null)
            {
                completionScreen.SetActive(false);
            }

            SetFreeRoamBehavioursEnabled(true);
            SetPlayerMovementActive(true);
        }

        private void SetFreeRoamBehavioursEnabled(bool enabled)
        {
            if (freeRoamBehaviours == null) return;

            for (int i = 0; i < freeRoamBehaviours.Length; i++)
            {
                if (freeRoamBehaviours[i] != null)
                {
                    freeRoamBehaviours[i].enabled = enabled;
                }
            }
        }

        private void UpdateWaypointVisibility()
        {
            if (waypoints == null) return;

            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] != null)
                {
                    waypoints[i].SetActive(i == currentIndex);
                }
            }
        }

        private void CompleteTour()
        {
            isTourCompleted = true;

            if (waypoints.Length > 0 && waypoints[waypoints.Length - 1] != null)
            {
                waypoints[waypoints.Length - 1].SetActive(false);
            }

            SetPlayerMovementActive(false);

            if (completionScreen != null)
            {
                completionScreen.SetActive(true);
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
    }
}
