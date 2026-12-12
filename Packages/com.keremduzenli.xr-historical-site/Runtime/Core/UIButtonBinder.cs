using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Core
{
    public static class UIButtonBinder
    {
        public static void Bind(Transform buttonTransform, UnityAction callback)
        {
            if (buttonTransform == null || callback == null || !buttonTransform.TryGetComponent(out Button button))
            {
                return;
            }

            int persistentCount = button.onClick.GetPersistentEventCount();
            for (int i = 0; i < persistentCount; i++)
            {
                button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
            }

            button.onClick.RemoveAllListeners();

            EventTrigger trigger = button.GetComponent<EventTrigger>() ?? button.gameObject.AddComponent<EventTrigger>();
            trigger.triggers.Clear();

            EventTrigger.Entry pointerDownEntry = new EventTrigger.Entry
            {
                eventID = EventTriggerType.PointerDown
            };
            pointerDownEntry.callback.AddListener(_ =>
            {
                if (button.interactable)
                {
                    callback.Invoke();
                }
            });
            trigger.triggers.Add(pointerDownEntry);
        }
    }
}
