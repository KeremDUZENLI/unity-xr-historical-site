using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using KeremDuzenli.XrHistoricalSite.Runtime.Panorama;
using KeremDuzenli.XrHistoricalSite.Runtime.Paradata;
using KeremDuzenli.XrHistoricalSite.Runtime.UI;
using UnityEngine;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Web
{
    public sealed class WebSessionController : MonoBehaviour
    {
        [SerializeField] private ParadataLayerSwitcher layerSwitcher;
        [SerializeField] private InstructionScreenController instructionScreen;
        [SerializeField] private PanoramaSessionController panoramaController;

        private void Awake()
        {
            if (layerSwitcher == null)
            {
                layerSwitcher = FindFirstObjectByType<ParadataLayerSwitcher>();
            }

            if (instructionScreen == null)
            {
                instructionScreen = FindFirstObjectByType<InstructionScreenController>();
            }

            if (panoramaController == null)
            {
                panoramaController = FindFirstObjectByType<PanoramaSessionController>();
            }

            ApplyUrlQueryParameters();
        }

        private void ApplyUrlQueryParameters()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebSessionQuery query = WebUrlQueryParser.ParseFromUrl(Application.absoluteURL);

            if (query.IsMobileOverride.HasValue)
            {
                MobilePlatformContext.SetOverride(query.IsMobileOverride.Value);
            }

            if (query.IsLayeredMode.HasValue)
            {
                ApplyReconstructionType(query.IsLayeredMode.Value);
            }

            if (query.EngineFilter.HasValue && panoramaController != null)
            {
                panoramaController.ApplyExternalEngineFilter(query.EngineFilter.Value);
            }
#endif
        }

        private void ApplyReconstructionType(bool isLayered)
        {
            if (layerSwitcher != null)
            {
                layerSwitcher.SetLayerFeatureEnabled(isLayered);
                layerSwitcher.enabled = isLayered;
            }
            else if (instructionScreen != null)
            {
                instructionScreen.SetLayerInstructionEnabled(isLayered);
            }
        }
    }
}
