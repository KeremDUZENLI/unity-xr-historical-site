const PanoramaCacheRepository = (() => {
  const CACHE_BUCKET_NAME = "demo-panorama-v1";
  const resolvedBlobUrls = new Map();
  const inFlightTasks = new Map();

  let sceneCatalog = [];
  let priorityStartIndex = 0;
  let isQueueRunning = false;
  let onSourceResolved = null;

  function configure(scenes, resolvedCallback) {
    sceneCatalog = scenes;
    onSourceResolved = resolvedCallback;
  }

  async function pruneObsoleteCaches() {
    if (!isPersistentCacheSupported()) return;

    try {
      const keys = await window.caches.keys();
      await Promise.all(
        keys
          .filter(
            (key) =>
              key.startsWith("demo-panorama-") && key !== CACHE_BUCKET_NAME,
          )
          .map((key) => window.caches.delete(key)),
      );
    } catch (_) {}
  }

  async function getCachedUrlIfPresent(item) {
    if (resolvedBlobUrls.has(item.id)) {
      return resolvedBlobUrls.get(item.id);
    }

    if (!isPersistentCacheSupported()) return null;

    try {
      const networkUrl = `Images/${item.file}`;
      const cache = await window.caches.open(CACHE_BUCKET_NAME);
      const cachedResponse = await cache.match(networkUrl);
      if (!cachedResponse) return null;

      const blob = await cachedResponse.blob();
      const blobUrl = URL.createObjectURL(blob);
      resolvedBlobUrls.set(item.id, blobUrl);
      return blobUrl;
    } catch (_) {
      return null;
    }
  }

  function enqueueSequentialFrom(startIndex) {
    priorityStartIndex = startIndex;
    if (!isQueueRunning) {
      runSequentialQueue();
    }
  }

  function resolveSceneSource(item) {
    if (resolvedBlobUrls.has(item.id)) {
      return Promise.resolve(resolvedBlobUrls.get(item.id));
    }

    if (inFlightTasks.has(item.id)) {
      return inFlightTasks.get(item.id);
    }

    const networkUrl = `Images/${item.file}`;
    const task = isPersistentCacheSupported()
      ? downloadAndCacheBlob(item.id, networkUrl)
      : warmBrowserHttpCache(item.id, networkUrl);

    inFlightTasks.set(item.id, task);
    task.finally(() => inFlightTasks.delete(item.id));
    return task;
  }

  function revokeAll() {
    for (const url of resolvedBlobUrls.values()) {
      if (url.startsWith("blob:")) {
        URL.revokeObjectURL(url);
      }
    }
    resolvedBlobUrls.clear();
  }

  async function runSequentialQueue() {
    isQueueRunning = true;

    while (hasUnresolvedScenes()) {
      const nextItem = findNextUnresolvedScene();
      if (!nextItem) break;
      await resolveSceneSource(nextItem);
    }

    isQueueRunning = false;
  }

  function hasUnresolvedScenes() {
    return resolvedBlobUrls.size < sceneCatalog.length;
  }

  function findNextUnresolvedScene() {
    if (sceneCatalog.length === 0) return null;

    for (let step = 1; step <= sceneCatalog.length; step++) {
      const candidate =
        sceneCatalog[(priorityStartIndex + step) % sceneCatalog.length];
      if (!resolvedBlobUrls.has(candidate.id)) {
        return candidate;
      }
    }
    return null;
  }

  async function downloadAndCacheBlob(sceneId, networkUrl) {
    try {
      const cache = await window.caches.open(CACHE_BUCKET_NAME);
      let response = await cache.match(networkUrl);

      if (!response) {
        response = await fetch(networkUrl, { cache: "default" });
        if (!response.ok) return networkUrl;
        await cache.put(networkUrl, response.clone());
      }

      const blob = await response.blob();
      const blobUrl = URL.createObjectURL(blob);
      resolvedBlobUrls.set(sceneId, blobUrl);

      if (typeof onSourceResolved === "function") {
        onSourceResolved(sceneId, blobUrl);
      }

      return blobUrl;
    } catch (_) {
      return networkUrl;
    }
  }

  function warmBrowserHttpCache(sceneId, networkUrl) {
    return new Promise((resolve) => {
      const preloader = new Image();
      preloader.onload = () => {
        resolvedBlobUrls.set(sceneId, networkUrl);
        resolve(networkUrl);
      };
      preloader.onerror = () => resolve(networkUrl);
      preloader.src = networkUrl;
    });
  }

  function isPersistentCacheSupported() {
    return Boolean(window.isSecureContext && "caches" in window);
  }

  return {
    configure,
    pruneObsoleteCaches,
    getCachedUrlIfPresent,
    resolveSceneSource,
    enqueueSequentialFrom,
    revokeAll,
  };
})();

const GyroscopeLookController = (() => {
  const MAX_PITCH_DEG = 85;
  const DEG_TO_RAD = Math.PI / 180;
  const RAD_TO_DEG = 180 / Math.PI;

  let viewerInstance = null;
  let toggleButton = null;
  let isEnabled = false;
  let isUserDragging = false;
  let isAnchored = false;
  let hasPermissionGranted = false;
  let isPermissionDenied = false;
  let yawOffset = 0;
  let pitchOffset = 0;

  function init(viewer, panoramaElement, buttonElement, isMobileDevice) {
    viewerInstance = viewer;
    toggleButton = buttonElement;
    isEnabled = false;

    if (!isMobileDevice) {
      if (toggleButton) {
        toggleButton.style.display = "none";
      }
      return;
    }

    syncButtonState();

    if (
      !window.isSecureContext ||
      typeof window.DeviceOrientationEvent === "undefined"
    ) {
      return;
    }

    bindTouchDragListeners(panoramaElement);

    if (toggleButton) {
      toggleButton.addEventListener("click", toggle);
    }
  }

  function resetAnchor() {
    isAnchored = false;
  }

  async function toggle() {
    if (isEnabled) {
      isEnabled = false;
      isAnchored = false;
      detachOrientationListener();
      syncButtonState();
      return;
    }

    if (isPermissionDenied) {
      const shouldReload = window.confirm(
        "Motion sensor access was denied. Reload the page (or reopen the tab in Safari) to request permission again?",
      );
      if (shouldReload) {
        window.location.reload();
      }
      return;
    }

    const granted = await requestSensorPermission();
    if (!granted) {
      isEnabled = false;
      isPermissionDenied = true;
      syncButtonState();
      return;
    }

    isPermissionDenied = false;
    isEnabled = true;
    isAnchored = false;
    attachOrientationListener();
    syncButtonState();
  }

  function bindTouchDragListeners(element) {
    element.addEventListener(
      "touchstart",
      () => {
        isUserDragging = true;
      },
      { passive: true },
    );

    const endDrag = () => {
      isUserDragging = false;
      isAnchored = false;
    };

    element.addEventListener("touchend", endDrag, { passive: true });
    element.addEventListener("touchcancel", endDrag, { passive: true });
  }

  async function requestSensorPermission() {
    if (hasPermissionGranted) {
      return true;
    }

    if (!requiresExplicitPermission()) {
      hasPermissionGranted = true;
      return true;
    }

    try {
      const result = await window.DeviceOrientationEvent.requestPermission();
      hasPermissionGranted = result === "granted";
      return hasPermissionGranted;
    } catch (_) {
      return false;
    }
  }

  function attachOrientationListener() {
    detachOrientationListener();
    window.addEventListener("deviceorientation", handleDeviceOrientation);
  }

  function detachOrientationListener() {
    window.removeEventListener("deviceorientation", handleDeviceOrientation);
  }

  function handleDeviceOrientation(event) {
    if (!isEnabled || isUserDragging || !viewerInstance) return;
    if (event.alpha === null || event.beta === null || event.gamma === null) {
      return;
    }

    const { rawYaw, rawPitch } = computeEulerLookAngles(
      event.alpha,
      event.beta,
      event.gamma,
    );

    if (!isAnchored) {
      yawOffset = normalizeDegrees(viewerInstance.getYaw() - rawYaw);
      pitchOffset = viewerInstance.getPitch() - rawPitch;
      isAnchored = true;
    }

    const targetYaw = normalizeDegrees(rawYaw + yawOffset);
    const targetPitch = clamp(
      rawPitch + pitchOffset,
      -MAX_PITCH_DEG,
      MAX_PITCH_DEG,
    );

    viewerInstance.setYaw(targetYaw, false);
    viewerInstance.setPitch(targetPitch, false);
  }

  function computeEulerLookAngles(alphaDeg, betaDeg, gammaDeg) {
    const alpha = alphaDeg * DEG_TO_RAD;
    const beta = betaDeg * DEG_TO_RAD;
    const gamma = gammaDeg * DEG_TO_RAD;

    const cA = Math.cos(alpha);
    const sA = Math.sin(alpha);
    const cB = Math.cos(beta);
    const sB = Math.sin(beta);
    const cG = Math.cos(gamma);
    const sG = Math.sin(gamma);

    const forwardX = -cA * sG - sA * sB * cG;
    const forwardY = -sA * sG + cA * sB * cG;
    const forwardZ = clamp(-cB * cG, -1, 1);

    const rawYaw = Math.atan2(forwardX, forwardY) * RAD_TO_DEG;
    const rawPitch = Math.asin(forwardZ) * RAD_TO_DEG;

    return { rawYaw, rawPitch };
  }

  function syncButtonState() {
    if (!toggleButton) return;
    toggleButton.classList.toggle("active", isEnabled);
    toggleButton.setAttribute("aria-pressed", String(isEnabled));
  }

  function requiresExplicitPermission() {
    return (
      typeof window.DeviceOrientationEvent !== "undefined" &&
      typeof window.DeviceOrientationEvent.requestPermission === "function"
    );
  }

  function normalizeDegrees(angle) {
    return ((((angle + 180) % 360) + 360) % 360) - 180;
  }

  function clamp(value, min, max) {
    return Math.min(max, Math.max(min, value));
  }

  return {
    init,
    resetAnchor,
  };
})();

const PanoramaViewerController = (() => {
  const TARGET_VERTICAL_FOV_DEG = 65;
  const SLIDESHOW_DURATION_SEC = 5.0;
  const MIN_HFOV_DEG = 35;
  const MAX_HFOV_DEG = 110;

  const SCENE_LIST = [
    {
      id: "daylight_1",
      engine: "daylight",
      label: "Daylight 1",
      file: "Demo-Panorama-Daylight_1.jpg",
      yaw: 0,
    },
    {
      id: "sunset_1",
      engine: "sunset",
      label: "Sunset 1",
      file: "Demo-Panorama-Sunset_1.jpg",
      yaw: 0,
    },
    {
      id: "daylight_2",
      engine: "daylight",
      label: "Daylight 2",
      file: "Demo-Panorama-Daylight_2.jpg",
      yaw: 0,
    },
    {
      id: "sunset_2",
      engine: "sunset",
      label: "Sunset 2",
      file: "Demo-Panorama-Sunset_2.jpg",
      yaw: 0,
    },
    {
      id: "daylight_3",
      engine: "daylight",
      label: "Daylight 3",
      file: "Demo-Panorama-Daylight_3.jpg",
      yaw: 0,
    },
    {
      id: "sunset_3",
      engine: "sunset",
      label: "Sunset 3",
      file: "Demo-Panorama-Sunset_3.jpg",
      yaw: 0,
    },
    {
      id: "daylight_4",
      engine: "daylight",
      label: "Daylight 4",
      file: "Demo-Panorama-Daylight_4.jpg",
      yaw: 0,
    },
    {
      id: "sunset_4",
      engine: "sunset",
      label: "Sunset 4",
      file: "Demo-Panorama-Sunset_4.jpg",
      yaw: 0,
    },
    {
      id: "daylight_5",
      engine: "daylight",
      label: "Daylight 5",
      file: "Demo-Panorama-Daylight_5.jpg",
      yaw: 0,
    },
    {
      id: "sunset_5",
      engine: "sunset",
      label: "Sunset 5",
      file: "Demo-Panorama-Sunset_5.jpg",
      yaw: 0,
    },
  ];

  let viewer = null;
  let activeEngineFilter = "daylight_sunset";
  let allowedScenes = [];
  let currentIndex = 0;
  let remainingTime = SLIDESHOW_DURATION_SEC;
  let isAutoAdvanceEnabled = true;
  let isSceneLoaded = false;
  let tickInterval = null;
  let resizeTimeout = null;

  async function init() {
    const { resolvedEngine } = normalizePanoramaUrl();
    activeEngineFilter = resolvedEngine;
    allowedScenes = SCENE_LIST.filter(isSceneAllowed);
    currentIndex = Math.max(0, SCENE_LIST.findIndex(isSceneAllowed));

    applyEngineFilterToMatrixUi();
    syncActiveSceneIndicator(SCENE_LIST[currentIndex]);

    PanoramaCacheRepository.configure(allowedScenes, syncViewerSceneUrl);
    await PanoramaCacheRepository.pruneObsoleteCaches();

    const firstSceneItem = SCENE_LIST[currentIndex];
    const firstSceneCachedUrl =
      await PanoramaCacheRepository.getCachedUrlIfPresent(firstSceneItem);

    viewer = pannellum.viewer("panorama", {
      default: {
        firstScene: firstSceneItem.id,
        sceneFadeDuration: 500,
        autoLoad: true,
        minHfov: MIN_HFOV_DEG,
        maxHfov: MAX_HFOV_DEG,
        showControls: true,
      },
      scenes: buildInitialScenes(firstSceneItem.id, firstSceneCachedUrl),
    });

    viewer.on("load", handleSceneLoaded);

    GyroscopeLookController.init(
      viewer,
      document.getElementById("panorama"),
      document.getElementById("gyro-toggle-btn"),
      isMobileDeviceEnvironment(),
    );

    bindEvents();
    updateTimerButtonState();
    updateTimerDisplay("Loading...");
  }

  function normalizePanoramaUrl() {
    const currentParams = new URLSearchParams(window.location.search);
    const detectedDevice = isMobileDeviceEnvironment() ? "mobile" : "pc";
    const resolvedEngine = resolveEngineFilter(currentParams);

    const canonicalParams = new URLSearchParams();
    canonicalParams.set("device", detectedDevice);
    canonicalParams.set("engine", resolvedEngine);

    const nextUrl = `${window.location.origin}${window.location.pathname}?${canonicalParams.toString()}`;
    if (window.location.href !== nextUrl) {
      window.history.replaceState(null, "", nextUrl);
    }

    return { detectedDevice, resolvedEngine };
  }

  function resolveEngineFilter(queryParams) {
    const rawEngine = (queryParams.get("engine") || "").toLowerCase();
    if (rawEngine === "daylight" || rawEngine === "primary") {
      return "daylight";
    }
    if (rawEngine === "sunset" || rawEngine === "secondary") {
      return "sunset";
    }
    return "daylight_sunset";
  }

  function isSceneAllowed(sceneItem) {
    if (!sceneItem) return false;
    if (activeEngineFilter === "daylight") return sceneItem.engine === "daylight";
    if (activeEngineFilter === "sunset") return sceneItem.engine === "sunset";
    return true;
  }

  function applyEngineFilterToMatrixUi() {
    document.querySelectorAll(".matrix-row").forEach((row) => {
      const buttons = row.querySelectorAll(".grid-btn");
      if (buttons.length === 0) return;

      let rowHasAllowedButton = false;
      buttons.forEach((btn) => {
        const sceneItem = SCENE_LIST.find(
          (item) => item.id === btn.dataset.scene,
        );
        const allowed = isSceneAllowed(sceneItem);
        btn.disabled = !allowed;
        btn.classList.toggle("disabled", !allowed);
        if (allowed) {
          rowHasAllowedButton = true;
        }
      });

      const rowLabel = row.querySelector(".row-label");
      if (rowLabel) {
        rowLabel.classList.toggle("disabled", !rowHasAllowedButton);
      }
    });
  }

  function syncActiveSceneIndicator(targetScene) {
    if (!targetScene) return;

    document.querySelectorAll(".grid-btn").forEach((btn) => {
      btn.classList.toggle("active", btn.dataset.scene === targetScene.id);
    });

    const indicator = document.getElementById("scene-indicator");
    if (indicator) {
      indicator.textContent = targetScene.label;
    }
  }

  function isMobileDeviceEnvironment() {
    return (
      window.matchMedia("(pointer: coarse)").matches ||
      /Mobi|Android|iPhone|iPad|iPod/i.test(navigator.userAgent)
    );
  }

  function buildInitialScenes(firstSceneId, firstSceneUrl) {
    const initialHfov = computeHumanHorizontalFov();
    const scenes = {};

    for (let i = 0; i < SCENE_LIST.length; i++) {
      const item = SCENE_LIST[i];
      const panoramaPath =
        item.id === firstSceneId && firstSceneUrl
          ? firstSceneUrl
          : `Images/${item.file}`;

      scenes[item.id] = {
        type: "equirectangular",
        panorama: panoramaPath,
        pitch: 0,
        yaw: item.yaw || 0,
        hfov: initialHfov,
      };
    }

    return scenes;
  }

  function handleSceneLoaded() {
    isSceneLoaded = true;
    GyroscopeLookController.resetAnchor();
    scheduleViewportSync();
    enqueuePreloadFromCurrentScene();

    if (isAutoAdvanceEnabled) {
      startCountdown();
    } else {
      updateTimerDisplay("Off");
    }
  }

  function enqueuePreloadFromCurrentScene() {
    const activeScene = SCENE_LIST[currentIndex];
    const allowedIndex = allowedScenes.findIndex(
      (item) => item.id === activeScene.id,
    );
    PanoramaCacheRepository.enqueueSequentialFrom(Math.max(0, allowedIndex));
  }

  async function activateScene(index) {
    const target = SCENE_LIST[index];
    if (!isSceneAllowed(target)) return;

    clearCountdown();
    isSceneLoaded = false;
    currentIndex = index;
    remainingTime = SLIDESHOW_DURATION_SEC;

    const hfov = computeHumanHorizontalFov();
    syncActiveSceneIndicator(target);
    updateTimerDisplay("Loading...");

    enqueuePreloadFromCurrentScene();
    const sourceUrl = await PanoramaCacheRepository.resolveSceneSource(target);
    if (currentIndex !== index) return;

    syncViewerSceneUrl(target.id, sourceUrl);
    viewer.loadScene(target.id, 0, target.yaw || 0, hfov);
  }

  function findNextAllowedSceneIndex(fromIndex) {
    const total = SCENE_LIST.length;
    for (let step = 1; step <= total; step++) {
      const candidateIndex = (fromIndex + step) % total;
      if (isSceneAllowed(SCENE_LIST[candidateIndex])) {
        return candidateIndex;
      }
    }
    return fromIndex;
  }

  function syncViewerSceneUrl(sceneId, sourceUrl) {
    if (!viewer) return;
    const viewerConfig = viewer.getConfig();
    if (viewerConfig && viewerConfig.scenes && viewerConfig.scenes[sceneId]) {
      viewerConfig.scenes[sceneId].panorama = sourceUrl;
    }
  }

  function bindEvents() {
    const backLink = document.getElementById("back-link");
    if (backLink) {
      const backParams = new URLSearchParams();
      backParams.set("device", isMobileDeviceEnvironment() ? "mobile" : "pc");
      backLink.href = `../index.html?${backParams.toString()}`;
    }

    document.querySelectorAll(".grid-btn").forEach((btn) => {
      btn.addEventListener("click", () => {
        if (btn.disabled) return;
        const index = SCENE_LIST.findIndex(
          (item) => item.id === btn.dataset.scene,
        );
        if (index === -1 || !isSceneAllowed(SCENE_LIST[index])) return;

        if (index === currentIndex) {
          if (isAutoAdvanceEnabled && isSceneLoaded) {
            startCountdown();
          }
          return;
        }

        activateScene(index);
      });
    });

    document
      .getElementById("timer-toggle-btn")
      .addEventListener("click", () => {
        if (isAutoAdvanceEnabled) {
          disableAutoTimer();
        } else {
          enableAutoTimer();
        }
      });

    window.addEventListener("resize", scheduleViewportSync);
    window.addEventListener("orientationchange", scheduleViewportSync);
    window.addEventListener("beforeunload", PanoramaCacheRepository.revokeAll);
  }

  function startCountdown() {
    clearCountdown();
    if (!isAutoAdvanceEnabled || !isSceneLoaded) return;

    remainingTime = SLIDESHOW_DURATION_SEC;
    updateTimerDisplay(`${remainingTime.toFixed(1)}s`);

    tickInterval = setInterval(() => {
      remainingTime = Math.max(0, remainingTime - 0.1);
      updateTimerDisplay(`${remainingTime.toFixed(1)}s`);

      if (remainingTime <= 0) {
        clearCountdown();
        activateScene(findNextAllowedSceneIndex(currentIndex));
      }
    }, 100);
  }

  function disableAutoTimer() {
    isAutoAdvanceEnabled = false;
    clearCountdown();
    updateTimerButtonState();
    updateTimerDisplay(isSceneLoaded ? "Off" : "Loading...");
  }

  function enableAutoTimer() {
    isAutoAdvanceEnabled = true;
    updateTimerButtonState();
    if (isSceneLoaded) {
      startCountdown();
    } else {
      updateTimerDisplay("Loading...");
    }
  }

  function clearCountdown() {
    clearInterval(tickInterval);
    tickInterval = null;
  }

  function updateTimerButtonState() {
    const btn = document.getElementById("timer-toggle-btn");
    if (!btn) return;
    btn.classList.toggle("active", isAutoAdvanceEnabled);
    btn.setAttribute("aria-pressed", String(isAutoAdvanceEnabled));
  }

  function updateTimerDisplay(text) {
    const display = document.getElementById("timer-display");
    if (display) {
      display.textContent = text;
    }
  }

  function scheduleViewportSync() {
    window.requestAnimationFrame(applyViewportResize);
    clearTimeout(resizeTimeout);
    resizeTimeout = setTimeout(applyViewportResize, 150);
  }

  function applyViewportResize() {
    if (!viewer) return;
    viewer.resize();
    viewer.setHfov(computeHumanHorizontalFov(), false);
  }

  function computeHumanHorizontalFov() {
    const aspectRatio = window.innerWidth / Math.max(1, window.innerHeight);
    const vfovRad = (TARGET_VERTICAL_FOV_DEG * Math.PI) / 180;
    const hfovRad = 2 * Math.atan(Math.tan(vfovRad / 2) * aspectRatio);
    const hfovDeg = (hfovRad * 180) / Math.PI;
    return Math.min(MAX_HFOV_DEG, Math.max(MIN_HFOV_DEG, hfovDeg));
  }

  window.addEventListener("DOMContentLoaded", init);
})();
