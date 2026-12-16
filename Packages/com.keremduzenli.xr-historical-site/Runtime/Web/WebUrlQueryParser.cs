using System;
using System.Collections.Generic;
using KeremDuzenli.XrHistoricalSite.Runtime.Panorama;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Web
{
    public readonly struct WebSessionQuery
    {
        public bool? IsMobileOverride { get; }
        public bool? IsLayeredMode { get; }
        public PanoramaEngineFilter? EngineFilter { get; }

        public WebSessionQuery(bool? isMobileOverride, bool? isLayeredMode)
            : this(isMobileOverride, isLayeredMode, null)
        {
        }

        public WebSessionQuery(
            bool? isMobileOverride,
            bool? isLayeredMode,
            PanoramaEngineFilter? engineFilter)
        {
            IsMobileOverride = isMobileOverride;
            IsLayeredMode = isLayeredMode;
            EngineFilter = engineFilter;
        }
    }

    public static class WebUrlQueryParser
    {
        public static WebSessionQuery ParseFromUrl(string absoluteUrl)
        {
            if (string.IsNullOrEmpty(absoluteUrl) || !Uri.TryCreate(absoluteUrl, UriKind.Absolute, out Uri parsedUri))
            {
                return new WebSessionQuery(null, null, null);
            }

            return ParseRawQuery(parsedUri.Query);
        }

        public static WebSessionQuery ParseRawQuery(string rawQuery)
        {
            Dictionary<string, string> parameters = TokenizeQuery(rawQuery);

            bool? isMobile = null;
            if (TryGetParameter(parameters, out string deviceValue, "device", "platform"))
            {
                if (string.Equals(deviceValue, "mobile", StringComparison.OrdinalIgnoreCase))
                {
                    isMobile = true;
                }
                else if (string.Equals(deviceValue, "pc", StringComparison.OrdinalIgnoreCase))
                {
                    isMobile = false;
                }
            }

            bool? isLayered = null;
            if (parameters.TryGetValue("type", out string typeValue) && !string.IsNullOrEmpty(typeValue))
            {
                isLayered = !string.Equals(typeValue, "standard", StringComparison.OrdinalIgnoreCase);
            }

            PanoramaEngineFilter? engineFilter = null;
            if (parameters.TryGetValue("engine", out string engineValue) && !string.IsNullOrEmpty(engineValue))
            {
                engineFilter = ParseEngineFilter(engineValue);
            }

            return new WebSessionQuery(isMobile, isLayered, engineFilter);
        }

        private static PanoramaEngineFilter? ParseEngineFilter(string value)
        {
            if (string.Equals(value, "primary", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "a", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "preset_a", StringComparison.OrdinalIgnoreCase))
            {
                return PanoramaEngineFilter.PrimaryOnly;
            }

            if (string.Equals(value, "secondary", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "b", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "preset_b", StringComparison.OrdinalIgnoreCase))
            {
                return PanoramaEngineFilter.SecondaryOnly;
            }

            if (string.Equals(value, "both", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "all", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "primary_secondary", StringComparison.OrdinalIgnoreCase))
            {
                return PanoramaEngineFilter.Both;
            }

            return null;
        }

        private static Dictionary<string, string> TokenizeQuery(string rawQuery)
        {
            Dictionary<string, string> results = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(rawQuery)) return results;

            string trimmed = rawQuery.TrimStart('?');
            string[] pairs = trimmed.Split('&', StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < pairs.Length; i++)
            {
                string[] keyValue = pairs[i].Split('=', 2);
                string key = Uri.UnescapeDataString(keyValue[0]).Trim();
                string value = keyValue.Length > 1 ? Uri.UnescapeDataString(keyValue[1]).Trim() : string.Empty;

                if (!string.IsNullOrEmpty(key))
                {
                    results[key] = value;
                }
            }

            return results;
        }

        private static bool TryGetParameter(Dictionary<string, string> parameters, out string value, params string[] keys)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                if (parameters.TryGetValue(keys[i], out value) && !string.IsNullOrEmpty(value))
                {
                    return true;
                }
            }

            value = string.Empty;
            return false;
        }
    }
}
