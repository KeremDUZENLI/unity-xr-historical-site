const PortalRouter = (() => {
  function configureNavigationLinks() {
    const currentParams = new URLSearchParams(window.location.search);
    const detectedDevice = detectPhysicalMobile() ? "mobile" : "pc";
    const resolvedEngine = resolveEngine(currentParams);
    const resolvedType = resolveType(currentParams);

    syncCanonicalPortalUrl(detectedDevice);

    const panoramaLink = document.getElementById("panorama-link");
    const interactiveLink = document.getElementById("interactive-link");

    if (panoramaLink) {
      const panoramaParams = new URLSearchParams();
      panoramaParams.set("device", detectedDevice);
      panoramaParams.set("engine", resolvedEngine);
      panoramaLink.href = `Demo-Panorama-WEB/index.html?${panoramaParams.toString()}`;
    }

    if (interactiveLink) {
      const interactiveParams = new URLSearchParams();
      interactiveParams.set("device", detectedDevice);
      interactiveParams.set("type", resolvedType);
      interactiveLink.href = `Demo-Interactive-WEB/index.html?${interactiveParams.toString()}`;
    }
  }

  function syncCanonicalPortalUrl(detectedDevice) {
    const canonicalParams = new URLSearchParams();
    canonicalParams.set("device", detectedDevice);

    const nextUrl = `${window.location.origin}${window.location.pathname}?${canonicalParams.toString()}`;
    if (window.location.href !== nextUrl) {
      window.history.replaceState(null, "", nextUrl);
    }
  }

  function detectPhysicalMobile() {
    return (
      window.matchMedia("(pointer: coarse)").matches ||
      /Mobi|Android|iPhone|iPad|iPod/i.test(navigator.userAgent)
    );
  }

  function resolveEngine(queryParams) {
    const explicitEngine = (queryParams.get("engine") || "").toLowerCase();
    if (explicitEngine === "daylight" || explicitEngine === "primary") {
      return "daylight";
    }
    if (explicitEngine === "sunset" || explicitEngine === "secondary") {
      return "sunset";
    }
    return "daylight_sunset";
  }

  function resolveType(queryParams) {
    const explicitType = (queryParams.get("type") || "").toLowerCase();
    return explicitType === "standard" ? "standard" : "layered";
  }

  window.addEventListener("DOMContentLoaded", configureNavigationLinks);
})();
