using System;
using System.Collections.Generic;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Web
{
    public readonly struct WebSessionQuery
    {
        public bool? IsMobileOverride { get; }
        public bool? IsLayeredMode { get; }

        public WebSessionQuery(bool? isMobileOverride, bool? isLayeredMode)
        {
            IsMobileOverride = isMobileOverride;
            IsLayeredMode = isLayeredMode;
        }
    }

    public static class WebUrlQueryParser
    {
        public static WebSessionQuery ParseFromUrl(string absoluteUrl)
        {
            if (string.IsNullOrEmpty(absoluteUrl) || !Uri.TryCreate(absoluteUrl, UriKind.Absolute, out Uri parsedUri))
            {
                return new WebSessionQuery(null, null);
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

            return new WebSessionQuery(isMobile, isLayered);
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
