# XR Historical Site (`com.keremduzenli.xr-historical-site`)

A modular, monument-agnostic Unity 6 (URP / OpenXR / WebGL) package and reproducible reference project for cross-device virtual heritage dissemination and interactive archaeological paradata visualization across standalone VR headsets (Meta Quest 2), desktop browsers, and mobile browsers.

## Architecture & Core Modules

All site-specific data is decoupled from C# code via four `ScriptableObject` assets (`Assets > Create > XR Historical Site`):

| Configuration Asset        | Role                                                                                    | Runtime / Editor Consumer                     |
| :------------------------- | :-------------------------------------------------------------------------------------- | :-------------------------------------------- |
| `BuildCatalogConfig`       | Multi-platform profiles (Android OpenXR & WebGL), scenes, URP assets, bundle IDs        | `Tools > XR Historical Site > Build Switcher` |
| `ParadataLayerConfig`      | Stratigraphic reconstruction layers (e.g., Extant, Documented, Probable, Hypothetical)  | `ParadataLayerSwitcher`                       |
| `InstructionContentConfig` | Platform-adaptive onboarding text for desktop, mobile, and HMD                          | `InstructionScreenController`                 |
| `PanoramaDatasetConfig`    | Stereo 360° viewpoint pairs, renderer labels, slide timer, and long-press lock duration | `PanoramaSessionController`                   |

### Repository Layout

```text
├── Assets/
│   ├── Configs/          # ScriptableObject presets for the reference site
│   ├── Images/           # Stereo 360° Daylight/Sunset dataset & UI icons
│   ├── Models/           # MIT-licensed generic historical site FBX
│   ├── Scenes/           # Demo-Interactive-HMD, Demo-Interactive-WEB, Demo-Panorama-HMD, Demo-Panorama-WEB
│   └── WebGLTemplates/   # FullWindow responsive WebGL template
├── Packages/
│   └── com.keremduzenli.xr-historical-site/
│       ├── Runtime/      # Core, Locomotion, Mobile, Panorama, Paradata, Tour, UI, Web
│       ├── Editor/       # Build Switcher, WebGL Template Installer, Stereo 360°/2D Exporter, Hierarchy Inspector
│       └── Tests/        # 21 NUnit EditMode unit tests
└── Sources/CAD/          # Editable source model

```

## Requirements & Quick Start

- **Unity:** Unity 6.3 LTS (`6000.3.x`) with **Android Build Support** (OpenXR) and **WebGL Build Support** modules.
- **Optional UPM Installation:** Add the package to another Unity project via Package Manager (`+ > Add package from git URL`):

```text
[https://github.com/KeremDUZENLI/unity-xr-historical-site.git?path=/Packages/com.keremduzenli.xr-historical-site](https://github.com/KeremDUZENLI/unity-xr-historical-site.git?path=/Packages/com.keremduzenli.xr-historical-site)

```

### Demo Scenes & Editor Testing

| Scene                  | Target              | Purpose                                                                                                           |
| ---------------------- | ------------------- | ----------------------------------------------------------------------------------------------------------------- |
| `Demo-Interactive-HMD` | Android (Quest 2)   | Real-time 3D walkthrough with teleportation, 4-layer paradata HUD, waypoint tour, and headset handoff recentering |
| `Demo-Interactive-WEB` | WebGL (PC & Mobile) | Browser walkthrough with URL query routing (`?device=pc\|mobile&type=standard\|layered`)                          |
| `Demo-Panorama-HMD`    | Android (Quest 2)   | Stereo 360° A/B comparison (Daylight vs. Sunset) with head-locked matrix HUD and single-engine lock               |
| `Demo-Panorama-WEB`    | Editor Staging      | Camera rig and dual-sun staging scene for capturing stereo 360° equirectangular datasets via `Export > Image`     |

```bash
# XR Simulator Toggle

Edit > Project Settings > XR Plug-in Management > XR Interaction Toolkit
> Use XR Interaction Simulator in scenes (checked)
> Instantiate In Editor Only (checked)
> Use Classic XR Device Simulator (unchecked)

! Check when testing `Demo-Interactive-HMD` or `Demo-Panorama-HMD` without a physical headset
! Uncheck when testing `Demo-Interactive-WEB`
```

## Controls Summary

| Action                     | PC (WebGL)                           | Mobile (WebGL)                | Quest 2 HMD (Editor Simulator)                                                     |
| -------------------------- | ------------------------------------ | ----------------------------- | ---------------------------------------------------------------------------------- |
| **Instruction Pages**      | `Space` or **Next / Previous**       | **Next / Previous** buttons   | `A`/`X` (`6`/`8`) or Trigger on **Next / Previous**                                |
| **Move / Turn**            | `WASD` + Mouse                       | On-screen Joystick + Drag     | Left / Right Thumbstick + Teleport                                                 |
| **Paradata Layers**        | Keys `1`–`4`, `Q` / `E`, or UI pills | Tap top bar pills             | Aim + Trigger on World Space pills                                                 |
| **Pause Menu**             | `Esc`                                | Top-right Pause button        | `B` / `Y` (`5` / `9`)                                                              |
| **Panorama Step / Engine** | Matrix buttons / Timer toggle        | Matrix buttons / Gyro & Timer | Right Stick (`J`/`L`), `A`/`B` (`8`/`9`, hold 4 s to lock), Trigger/Grip (`0`/`-`) |
| **Recenter View**          | —                                    | —                             | Automatic on headset handoff, Right Stick Click, or `M`                            |

## Automated Verification

Open **Tools > XR Historical Site > Tests > Open Test Runner**, select the **EditMode** tab, and click **Run All** to execute the 21 NUnit tests covering `ParadataLayerState`, `PanoramaSequenceState`, `WebUrlQueryParser`, `BuildCatalogConfig`, and optical FOV utilities.

## Multi-Platform Build & WebGL Publishing

1. Open **Tools > XR Historical Site > Build Switcher** and select a profile (`Demo-Panorama-HMD`, `Demo-Interactive-HMD`, or `Demo-Interactive-WEB`). The switcher updates the active build target, scene list, URP asset, OpenXR flag, and WebGL template automatically.
2. Export `Demo-Interactive-WEB` into `Builds/WebGL/Demo-Interactive-WEB/`.
3. Slice stereo 360° panoramas to 2:1 mono for the static Pannellum viewer and preview locally:

```bash
python Builds/WebGL/Demo-Panorama-WEB/images.py
python -m http.server 8000 --directory Builds/WebGL
```

4. Publish `Builds/WebGL/` to an orphan `WebGL` branch for GitHub Pages (keeps `main` free of compiled binaries):

```bash
cd Builds/WebGL
rm -rf .git && touch .nojekyll
git init && git checkout -B WebGL
git add . && git commit -m "build: Demo-Portal | Demo-Panorama-WEB | Demo-Interactive-WEB"
git remote add origin git@github.com:KeremDUZENLI/unity-xr-historical-site.git
git push -u origin WebGL --force
rm -rf .git
```

## Quest 2 Deployment & Lab Monitoring (ADB / scrcpy)

**Prerequisites:** [Meta Quest ADB Drivers](https://developer.oculus.com/downloads/package/oculus-adb-drivers/), [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools) (on `PATH`), and [scrcpy](https://github.com/Genymobile/scrcpy) for live monitoring.

### Wireless ADB Setup & Batch APK Install

```bash
# 1. Switch a USB-connected Quest 2 to Wi-Fi ADB
ID="$(adb devices | grep "device$" | grep -v ":" | head -n 1 | cut -f1)"
adb -s "$ID" tcpip 5555
IP="$(adb -s "$ID" shell ip route | awk '{print $9}')"
adb connect "${IP}:5555"

# 2. Deploy all APKs in the current folder to all Wi-Fi-connected headsets in parallel
for APK in *.apk; do
  for DEV in $(adb devices | grep ":5555" | cut -f1); do
    adb -s "$DEV" install -r -d "$APK" &
  done
  wait
done
```

### Lab Session Preparation & Screen Mirroring

```bash
H1="<QUEST_1_IP>:5555"
adb connect "$H1"

# Pause Guardian boundary for seated/supervised lab sessions (resets on reboot; use 0 to re-enable)
adb -s "$H1" shell setprop debug.oculus.guardian_pause 1

# Keep display awake during scrcpy mirroring (note: disables automatic proximity-sensor handoff)
adb -s "$H1" shell am broadcast -a com.oculus.vrpowermanager.prox_close > /dev/null 2>&1

# Reset DPI and mirror left-eye 16:9 crop
adb -s "$H1" shell wm density reset
scrcpy -s "$H1" --window-title "Quest2 ($H1)" --crop 1600:900:2017:510 --max-size 1600 --video-bit-rate 25M --max-fps 60 --no-audio

# Remote recenter between participants when prox_close is active
adb -s "$H1" shell input keyevent KEYCODE_M
```

## License & Citation

Released under the **MIT License** (see `LICENSE`). If you use this software in academic work, please cite the accompanying _SoftwareX_ article (citation details to be updated upon publication):

```bibtex
@article{2027modularunitypackage,
	title        = {A Modular Unity Package for Cross-Platform},
	author       = {D{\"u}zenli, Kerem and Gil{\'a}nyi, Attila},
	year         = {2027},
	note         = {Submitted for publication}
}
```

---

### 4. Verify & Push

1. Focus Unity to verify zero compile errors after the two-file shortcut patch, and run **Tools > XR Historical Site > Tests > Open Test Runner > Run All** (confirm `21/21` still pass).
2. Commit and push:

```bash
git add Packages/com.keremduzenli.xr-historical-site/Runtime/UI/InstructionScreenController.cs \
        Packages/com.keremduzenli.xr-historical-site/Runtime/UI/PauseMenuController.cs \
        README.md
git commit -m "fix(ui): make keyboard shortcuts scene-aware and add SoftwareX README"
git push origin main

```
