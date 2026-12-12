using UnityEngine;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Tour
{
    public sealed class WaypointTrigger : MonoBehaviour
    {
        [SerializeField] private string playerTag = "Player";

        private WaypointSequenceController controller;

        public void AssignController(WaypointSequenceController sequenceController)
        {
            controller = sequenceController;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(playerTag) && controller != null)
            {
                controller.TryAdvanceFrom(gameObject);
            }
        }
    }
}
