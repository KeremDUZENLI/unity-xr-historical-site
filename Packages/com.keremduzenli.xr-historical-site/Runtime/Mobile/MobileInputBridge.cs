using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using UnityEngine;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Mobile
{
    public static class MobileInputBridge
    {
        private static ILocomotionInputReceiver cachedReceiver;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearCache()
        {
            cachedReceiver = null;
        }

        public static ILocomotionInputReceiver ResolveReceiver()
        {
            if (cachedReceiver is Object unityObj && unityObj != null)
            {
                return cachedReceiver;
            }

            MonoBehaviour[] behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is ILocomotionInputReceiver receiver)
                {
                    cachedReceiver = receiver;
                    return receiver;
                }
            }

            cachedReceiver = null;
            return null;
        }
    }
}
