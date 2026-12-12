using System;
using UnityEngine;
using UnityEngine.InputSystem;
using InputSystemDevice = UnityEngine.InputSystem.InputDevice;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Core
{
    public static class XRSimulatorContext
    {
        private static bool isInitialized;
        private static bool isSimulatorActive;

        public static bool IsActive
        {
            get
            {
                if (!isInitialized)
                {
                    Initialize();
                }

                return isSimulatorActive;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            if (isInitialized)
            {
                InputSystem.onDeviceChange -= HandleDeviceChanged;
            }

            isInitialized = false;
            isSimulatorActive = false;
        }

        private static void Initialize()
        {
            isInitialized = true;
            InputSystem.onDeviceChange += HandleDeviceChanged;
            RefreshState();
        }

        private static void HandleDeviceChanged(InputSystemDevice device, InputDeviceChange change)
        {
            RefreshState();
        }

        private static void RefreshState()
        {
            isSimulatorActive = false;
            var devices = InputSystem.devices;

            for (int i = 0; i < devices.Count; i++)
            {
                InputSystemDevice device = devices[i];
                if (device == null || !device.enabled) continue;

                if (IsSimulatedXrDevice(device.layout) || IsSimulatedXrDevice(device.name))
                {
                    isSimulatorActive = true;
                    return;
                }
            }
        }

        public static bool IsSimulatedXrDevice(string identifier)
        {
            return !string.IsNullOrEmpty(identifier) &&
                   identifier.IndexOf("XRSimulated", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
