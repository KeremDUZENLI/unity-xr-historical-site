using System;
using System.Collections.Generic;
using UnityEngine;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Panorama
{
    [Serializable]
    public sealed class PanoramaViewpoint
    {
        public string viewpointLabel = "Viewpoint 1";
        public Texture2D primaryTexture;
        public Texture2D secondaryTexture;
        public float startYaw;
    }

    [CreateAssetMenu(
        fileName = "PanoramaDatasetConfig",
        menuName = "XR Historical Site/Panorama Dataset Config",
        order = 4)]
    public sealed class PanoramaDatasetConfig : ScriptableObject
    {
        public string primaryEngineLabel = "Engine A";
        public string secondaryEngineLabel = "Engine B";
        public float slideDurationSeconds = 5.0f;
        public float longPressLockSeconds = 4.0f;
        public List<PanoramaViewpoint> viewpoints = new List<PanoramaViewpoint>();
    }
}
