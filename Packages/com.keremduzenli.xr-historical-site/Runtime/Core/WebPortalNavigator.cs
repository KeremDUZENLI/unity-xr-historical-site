#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;
using UnityEngine.EventSystems;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Core
{
    public static class WebPortalNavigator
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void NavigateToPortal();
#endif

        public static void QuitToPortal()
        {
            PlayerLocomotionController.SetCursorLocked(false);

#if UNITY_WEBGL && !UNITY_EDITOR
            NavigateToPortal();
#elif UNITY_EDITOR
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
