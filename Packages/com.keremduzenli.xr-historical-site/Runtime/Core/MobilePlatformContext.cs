using UnityEngine;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Core
{
    public static class MobilePlatformContext
    {
        private static bool? overrideState;

        public static bool IsMobile => overrideState ?? Application.isMobilePlatform;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearOverride()
        {
            overrideState = null;
        }

        public static void SetOverride(bool isMobile)
        {
            overrideState = isMobile;
        }
    }
}
