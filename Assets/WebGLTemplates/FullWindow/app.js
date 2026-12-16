const UnityWebGLBootstrap = (() => {
  const container = document.querySelector("#unity-container");
  const canvas = document.querySelector("#unity-canvas");
  const loadingBar = document.querySelector("#unity-loading-bar");
  const progressBarFull = document.querySelector("#unity-progress-bar-full");
  const warningBanner = document.querySelector("#unity-warning");
  const rotateOverlay = document.querySelector("#rotate-overlay");

  let resizeRafId = null;

  function isPanoramaBuild(currentParams) {
    const productName = (container.dataset.productName || "").toLowerCase();
    return productName.includes("panorama") || currentParams.has("engine");
  }

  function normalizeExperimentUrl() {
    const currentParams = new URLSearchParams(window.location.search);
    const detectedDevice = isMobileEnvironment() ? "mobile" : "pc";
    const canonicalParams = new URLSearchParams();
    canonicalParams.set("device", detectedDevice);

    if (isPanoramaBuild(currentParams)) {
      canonicalParams.set("engine", resolvePanoramaEngine(currentParams));
    } else {
      canonicalParams.set("type", resolveExperimentType(currentParams));
    }

    const nextUrl = `${window.location.origin}${window.location.pathname}?${canonicalParams.toString()}`;
    if (window.location.href !== nextUrl) {
      window.history.replaceState(null, "", nextUrl);
    }
  }

  function isMobileEnvironment() {
    return (
      window.matchMedia("(pointer: coarse)").matches ||
      /Mobi|Android|iPhone|iPad|iPod/i.test(navigator.userAgent)
    );
  }

  function resolveExperimentType(queryParams) {
    const explicitType = (queryParams.get("type") || "").toLowerCase();
    return explicitType === "standard" ? "standard" : "layered";
  }

  function resolvePanoramaEngine(queryParams) {
    const explicitEngine = (queryParams.get("engine") || "").toLowerCase();
    if (explicitEngine === "primary" || explicitEngine === "a") return "primary";
    if (explicitEngine === "secondary" || explicitEngine === "b") return "secondary";
    return "both";
  }

  function updateOrientationOverlay() {
    const width = window.visualViewport
      ? window.visualViewport.width
      : window.innerWidth;
    const height = window.visualViewport
      ? window.visualViewport.height
      : window.innerHeight;
    rotateOverlay.style.display =
      isMobileEnvironment() && height > width ? "flex" : "none";
  }

  function showBanner(message, type) {
    warningBanner.textContent = message;
    warningBanner.style.display = type === "error" ? "block" : "none";
  }

  function buildUnityConfig() {
    const dataset = container.dataset;
    const versionSuffix = `?v=${encodeURIComponent(dataset.productVersion)}`;

    return {
      loaderUrl: `${dataset.loaderUrl}${versionSuffix}`,
      options: {
        arguments: [],
        dataUrl: `${dataset.dataUrl}${versionSuffix}`,
        frameworkUrl: `${dataset.frameworkUrl}${versionSuffix}`,
        codeUrl: `${dataset.codeUrl}${versionSuffix}`,
        streamingAssetsUrl: "StreamingAssets",
        companyName: dataset.companyName,
        productName: dataset.productName,
        productVersion: dataset.productVersion,
        devicePixelRatio: Math.min(
          window.devicePixelRatio || 1,
          isMobileEnvironment() ? 1.5 : 2,
        ),
        autoSyncPersistentDataPath: true,
        showBanner,
      },
    };
  }

  function registerPointerLockErrorGuard() {
    window.addEventListener("unhandledrejection", (event) => {
      const reason = event.reason;
      if (
        reason &&
        reason.name === "SecurityError" &&
        typeof reason.message === "string" &&
        reason.message.toLowerCase().includes("pointer lock")
      ) {
        event.preventDefault();
        event.stopImmediatePropagation();
      }
    });
  }

  function mountUnityInstance() {
    const { loaderUrl, options } = buildUnityConfig();
    const script = document.createElement("script");
    script.src = loaderUrl;

    script.onload = () => {
      createUnityInstance(canvas, options, (progress) => {
        progressBarFull.style.width = `${100 * progress}%`;
      })
        .then(() => {
          loadingBar.style.display = "none";
          canvas.focus();
        })
        .catch((message) => {
          alert(message);
        });
    };

    document.body.appendChild(script);
  }

  function applyViewportBoundsNow() {
    resizeRafId = null;
    const visibleHeight = window.visualViewport
      ? window.visualViewport.height
      : window.innerHeight;
    container.style.height = `${Math.ceil(visibleHeight)}px`;
    window.scrollTo(0, 0);
    updateOrientationOverlay();
  }

  function scheduleViewportSync() {
    if (resizeRafId !== null) return;
    resizeRafId = window.requestAnimationFrame(applyViewportBoundsNow);
  }

  function init() {
    normalizeExperimentUrl();
    registerPointerLockErrorGuard();

    window.addEventListener("resize", scheduleViewportSync);
    window.addEventListener("orientationchange", scheduleViewportSync);
    if (window.visualViewport) {
      window.visualViewport.addEventListener("resize", scheduleViewportSync);
    }
    window.addEventListener("focus", () => canvas.focus());

    applyViewportBoundsNow();
    mountUnityInstance();
  }

  window.addEventListener("DOMContentLoaded", init);
})();
