# XR Historical Site (`com.keremduzenli.xr-historical-site`)

Modular Unity 6 (URP, OpenXR, WebGL) package and reference project for cross-device virtual heritage dissemination and interactive archaeological paradata across Meta Quest 2, desktop browsers, and mobile browsers.

## Architecture

Site-specific content is decoupled from runtime scripts via four `ScriptableObject` assets:

```text
Assets > Create > XR Historical Site
```

| Asset                      | Role                                                                                  | Consumer                      |
| :------------------------- | :------------------------------------------------------------------------------------ | :---------------------------- |
| `BuildCatalogConfig`       | Multi-platform build profiles (Android OpenXR, WebGL), scenes, URP assets, bundle IDs | `BuildProfileWindow`          |
| `ParadataLayerConfig`      | Stratigraphic reconstruction layers (Extant, Documented, Probable, Hypothetical)      | `ParadataLayerSwitcher`       |
| `InstructionContentConfig` | Platform-adaptive onboarding text (PC, Mobile, HMD)                                   | `InstructionScreenController` |
| `PanoramaDatasetConfig`    | Stereo 360° viewpoint pairs, renderer labels, slide timer, long-press lock duration   | `PanoramaSessionController`   |

### Repository Layout

```text
├── Assets/
│   ├── Configs/          # Reference ScriptableObject presets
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

## Requirements & Installation

- **Unity:** Unity 6.3 LTS (`6000.3.x`)
- **Modules:** Android Build Support (OpenXR), WebGL Build Support
- **UPM Git URL** (optional, for external projects):

```text
Window > Package Manager > + > Add package from git URL
> https://github.com/KeremDUZENLI/unity-xr-historical-site.git?path=/Packages/com.keremduzenli.xr-historical-site
```

## Demo Scenes & Editor Setup

| Scene                  | Target              | Purpose                                                                                                 |
| :--------------------- | :------------------ | :------------------------------------------------------------------------------------------------------ |
| `Demo-Interactive-HMD` | Android (Quest 2)   | 3D walkthrough with teleportation, 4-layer paradata HUD, waypoint tour, and headset handoff recentering |
| `Demo-Interactive-WEB` | WebGL (PC / Mobile) | Browser walkthrough with URL routing (`?device=pc\|mobile&type=standard\|layered`)                      |
| `Demo-Panorama-HMD`    | Android (Quest 2)   | Stereo 360° A/B comparison (Daylight vs. Sunset) with head-locked matrix HUD and single-engine lock     |
| `Demo-Panorama-WEB`    | Editor Staging      | Dual-sun camera rig for exporting stereo 360° datasets via `Export > Image`                             |

### XR Simulator Toggle

```text
Edit > Project Settings > XR Plug-in Management > XR Interaction Toolkit
> Use XR Interaction Simulator in scenes (checked)
> Instantiate In Editor Only (checked)
> Use Classic XR Device Simulator (unchecked)

! Check when testing Demo-Interactive-HMD or Demo-Panorama-HMD without a physical headset
! Uncheck when testing Demo-Interactive-WEB
```

## Controls

| Action                  | PC (WebGL)                           | Mobile (WebGL)                | Quest 2 HMD (Editor Simulator)                                                     |
| :---------------------- | :----------------------------------- | :---------------------------- | :--------------------------------------------------------------------------------- |
| **Instruction Pages**   | Click **Previous / Next**            | Tap **Previous / Next**       | `X` (`6`) Previous, `A` (`8`) Next, or Trigger on **Previous / Next**              |
| **Move / Turn**         | `WASD` + Mouse                       | On-screen Joystick + Drag     | Left / Right Thumbstick + Teleport                                                 |
| **Paradata Layers**     | Keys `1`–`4`, `Q` / `E`, or UI pills | Tap top bar pills             | Left / Right Grip or Trigger on World Space pills                                  |
| **Pause Menu**          | `Esc`                                | Top-right Pause button        | `B` / `Y` (`5` / `9`)                                                              |
| **Panorama Navigation** | Matrix buttons / Timer toggle        | Matrix buttons / Gyro & Timer | Right Stick (`J`/`L`), `A`/`B` (`8`/`9`, hold 4 s to lock), Trigger/Grip (`0`/`-`) |
| **Recenter View**       | —                                    | —                             | Automatic on headset handoff, Right Stick Click, or `M`                            |

## Automated Verification

```text
Tools > XR Historical Site > Tests > Open Test Runner
> EditMode > Run All
```

- Runs 21 NUnit EditMode tests covering `ParadataLayerState`, `PanoramaSequenceState`, `WebUrlQueryParser`, `BuildCatalogConfig`, and optical FOV utilities.

## Multi-Platform Build & WebGL Publishing

### Unity Export

```text
Tools > XR Historical Site > Build Switcher
> Select Demo-Panorama-HMD | Demo-Interactive-HMD | Demo-Interactive-WEB
> Click Build in Build Profiles
```

- Export `Demo-Interactive-WEB` to `Builds/WebGL/Demo-Interactive-WEB/`.

### Local Preview

```bash
# Slice stereo 360° panoramas to 2:1 mono for Pannellum
python Builds/WebGL/Demo-Panorama-WEB/images.py

# Serve portal locally
python -m http.server 8000 --directory Builds/WebGL
```

### GitHub Pages (`WebGL` Branch)

```bash
cd Builds/WebGL
rm -rf .git && touch .nojekyll
git init && git checkout -B WebGL
git add . && git commit -m "build: Demo-Portal | Demo-Panorama-WEB | Demo-Interactive-WEB"
git remote add origin git@github.com:KeremDUZENLI/unity-xr-historical-site.git
git push -u origin WebGL --force
rm -rf .git
```

## Quest 2 Deployment & Monitoring

- **Prerequisites:** [Meta Quest ADB Drivers](https://developer.oculus.com/downloads/package/oculus-adb-drivers/), [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools), [scrcpy](https://github.com/Genymobile/scrcpy)
- Full driver installation, USB/Wi-Fi troubleshooting, and multi-headset lab scripts are documented in the [Wiki](../../wiki).

### Wireless ADB & Batch APK Deploy

```bash
# Switch USB-connected Quest 2 to Wi-Fi ADB
ID="$(adb devices | grep "device$" | grep -v ":" | head -n 1 | cut -f1)"
adb -s "$ID" tcpip 5555
IP="$(adb -s "$ID" shell ip route | awk '{print $9}')"
adb connect "${IP}:5555"

# Deploy all APKs in current folder to connected Wi-Fi headsets
for APK in *.apk; do
  for DEV in $(adb devices | grep ":5555" | cut -f1); do
    adb -s "$DEV" install -r -d "$APK" &
  done
  wait
done
```

### Lab Session & Screen Mirroring

```bash
H1="<QUEST_1_IP>:5555"

# Connect & prepare headset
adb connect "$H1"
adb -s "$H1" shell setprop debug.oculus.guardian_pause 1
adb -s "$H1" shell am broadcast -a com.oculus.vrpowermanager.prox_close > /dev/null 2>&1
adb -s "$H1" shell wm density reset

# Mirror left-eye 16:9 crop
scrcpy -s "$H1" --window-title "Quest2 ($H1)" --crop 1600:900:2017:510 --max-size 1600 --video-bit-rate 25M --max-fps 60 --no-audio
```

## License & Citation

Released under the **MIT License** (see `LICENSE`). If you use this software in academic work, please cite the accompanying _SoftwareX_ article:

```bibtex
@article{2027modularunitypackage,
  title   = {A Modular Unity Package for Cross-Platform Virtual Heritage},
  author  = {D{\"u}zenli, Kerem and Gil{\'a}nyi, Attila},
  journal = {SoftwareX},
  year    = {2027},
  note    = {Submitted for publication}
}
```
