# XR Historical Site (`com.keremduzenli.xr-historical-site`)

Modular Unity 6 (URP, OpenXR, WebGL) package and reference project for cross-device virtual heritage dissemination and interactive archaeological paradata across Meta Quest 2, desktop browsers, and mobile browsers.

## Live Demo & Downloads

- **Meta Quest 2:** [Latest Release (`v1.0.0`)](https://github.com/KeremDUZENLI/unity-xr-historical-site/releases/latest)
- **Web Version:** [keremduzenli.github.io/unity-xr-historical-site](https://keremduzenli.github.io/unity-xr-historical-site/)

| Mode            | Variant           | PC URL                                                                                                                           | Mobile URL                                                                                                                               |
| :-------------- | :---------------- | :------------------------------------------------------------------------------------------------------------------------------- | :--------------------------------------------------------------------------------------------------------------------------------------- |
| **Portal**      | Entry Page        | [PC Portal](https://keremduzenli.github.io/unity-xr-historical-site/?device=pc)                                                  | [Mobile Portal](https://keremduzenli.github.io/unity-xr-historical-site/?device=mobile)                                                  |
| **Panorama**    | Daylight Only     | [PC Daylight](https://keremduzenli.github.io/unity-xr-historical-site/Demo-Panorama-WEB/index.html?device=pc&engine=daylight)    | [Mobile Daylight](https://keremduzenli.github.io/unity-xr-historical-site/Demo-Panorama-WEB/index.html?device=mobile&engine=daylight)    |
| **Panorama**    | Sunset Only       | [PC Sunset](https://keremduzenli.github.io/unity-xr-historical-site/Demo-Panorama-WEB/index.html?device=pc&engine=sunset)        | [Mobile Sunset](https://keremduzenli.github.io/unity-xr-historical-site/Demo-Panorama-WEB/index.html?device=mobile&engine=sunset)        |
| **Panorama**    | Daylight + Sunset | [PC Both](https://keremduzenli.github.io/unity-xr-historical-site/Demo-Panorama-WEB/index.html?device=pc&engine=daylight_sunset) | [Mobile Both](https://keremduzenli.github.io/unity-xr-historical-site/Demo-Panorama-WEB/index.html?device=mobile&engine=daylight_sunset) |
| **Interactive** | Standard Mode     | [PC Standard](https://keremduzenli.github.io/unity-xr-historical-site/Demo-Interactive-WEB/index.html?device=pc&type=standard)   | [Mobile Standard](https://keremduzenli.github.io/unity-xr-historical-site/Demo-Interactive-WEB/index.html?device=mobile&type=standard)   |
| **Interactive** | Layered Paradata  | [PC Layered](https://keremduzenli.github.io/unity-xr-historical-site/Demo-Interactive-WEB/index.html?device=pc&type=layered)     | [Mobile Layered](https://keremduzenli.github.io/unity-xr-historical-site/Demo-Interactive-WEB/index.html?device=mobile&type=layered)     |

### Query Parameters

| Parameter | Values                                      | Applies To                                          |
| :-------- | :------------------------------------------ | :-------------------------------------------------- |
| `device`  | `pc` \| `mobile`                            | Portal, `Demo-Panorama-WEB`, `Demo-Interactive-WEB` |
| `engine`  | `daylight_sunset` \| `daylight` \| `sunset` | `Demo-Panorama-WEB`                                 |
| `type`    | `standard` \| `layered`                     | `Demo-Interactive-WEB`                              |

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

## Editor Tools

All package utilities are grouped under `Tools > XR Historical Site`:

| Menu Path                        | Purpose                                                                                                                |
| :------------------------------- | :--------------------------------------------------------------------------------------------------------------------- |
| `Build Switcher`                 | Loads `BuildCatalogConfig` and switches build target, scene list, URP asset, OpenXR flag, and WebGL template           |
| `Setup > Install WebGL Template` | Installs the responsive `FullWindow` template into `Assets/WebGLTemplates/FullWindow/`                                 |
| `Tests > Open Test Runner`       | Opens Unity Test Runner for running the 21 NUnit EditMode unit tests                                                   |
| `Export > Image`                 | Captures top-bottom stereo 360° panoramas (`4096×4096` / `8192×8192`, IPD) or 2D stills (`1080p` / `4K`, focal length) |
| `Export > Property`              | Exports the selected Hierarchy object tree and serialized fields to Desktop                                            |

## Scenes & Editor Setup

| Scene                  | Target              | Purpose                                                                                                 |
| :--------------------- | :------------------ | :------------------------------------------------------------------------------------------------------ |
| `Demo-Interactive-HMD` | Android (Quest 2)   | 3D walkthrough with teleportation, 4-layer paradata HUD, waypoint tour, and headset handoff recentering |
| `Demo-Interactive-WEB` | WebGL (PC / Mobile) | Browser walkthrough with URL routing (`?device=pc\|mobile&type=standard\|layered`)                      |
| `Demo-Panorama-HMD`    | Android (Quest 2)   | Stereo 360° A/B comparison (Daylight vs. Sunset) with head-locked matrix HUD and single-engine lock     |
| `Demo-Panorama-WEB`    | Editor Staging      | Dual-sun camera rig for exporting stereo 360° datasets via `Export > Image`                             |

### XR Simulator

```text
Edit > Project Settings > XR Plug-in Management > XR Interaction Toolkit
> Use XR Interaction Simulator in scenes (checked for HMD / unchecked for WEB)
> Instantiate In Editor Only (checked)
> Use Classic XR Device Simulator (unchecked)
```

### OpenXR (Meta Quest 2)

```text
Edit > Project Settings > XR Plug-in Management > Android
> Initialize XR on Startup (checked)
> OpenXR (checked)

Edit > Project Settings > XR Plug-in Management > OpenXR > Android
> Render Mode: Multi-view
> Enabled Interaction Profiles > + > Oculus Touch Controller Profile
> OpenXR Feature Groups > Meta Quest (checked)
> Meta Quest Support (checked) > Gear icon:
  > Target Devices > Quest 2 (checked)
  > Symmetric Projection (checked)
  > Optimize Buffer Discards (Vulkan) (checked)
  > Multiview Render Regions: All Passes

Edit > Project Settings > XR Plug-in Management > Project Validation > Android
> Fix All

Edit > Project Settings > Player > Android
> Color Space: Linear
> Other Settings > Graphics API: Vulkan only
> Minimum API Level: Android 10.0 (API level 29)
> Scripting Backend: IL2CPP
> Target Architectures: ARM64 only

File > Build Profiles > Android
> Texture Compression: ASTC
```

### URP & Quality (Quest 2 / WebGL Parity)

```text
Assets/Settings/Mobile_RPAsset.asset
> Quality > HDR (unchecked)
> Quality > Anti Aliasing (MSAA): 4x
> Quality > Render Scale: 1.0
> Lighting > Main Light > Shadow Resolution: 1024
> Lighting > Additional Lights: Disabled
> Shadows > Max Distance: 25
> Shadows > Cascade Count: 1
> Shadows > Soft Shadows (unchecked)

Edit > Project Settings > Quality > Android & WebGL
> Render Pipeline Asset: Mobile_RPAsset
> Global Mipmap Limit: Full Resolution
> Anisotropic Textures: Per Texture
```

## Controls

| Action                  | PC (WebGL)                           | Mobile (WebGL)                | Quest 2 HMD (Editor Simulator)                                                     |
| :---------------------- | :----------------------------------- | :---------------------------- | :--------------------------------------------------------------------------------- |
| **Instruction Pages**   | Click **Previous / Next**            | Tap **Previous / Next**       | `X` (`6`) Previous, `A` (`8`) Next, or Trigger on **Previous / Next**              |
| **Move / Turn**         | `WASD` + Mouse                       | Left Joystick + Touch Drag    | Left / Right Thumbstick + Teleport                                                 |
| **Sprint / Jump**       | `Left Shift` / `Space`               | `SPRINT` / `JUMP` Buttons     | —                                                                                  |
| **Paradata Layers**     | Keys `1`–`4`, `Q` / `E`, or UI pills | Tap top bar pills             | Left / Right Grip or Trigger on World Space pills                                  |
| **Pause Menu**          | `Esc`                                | Top-right Pause (`II`)        | `B` / `Y` (`5` / `9`)                                                              |
| **Panorama Navigation** | Matrix buttons / Timer toggle        | Matrix buttons / Gyro & Timer | Right Stick (`J`/`L`), `A`/`B` (`8`/`9`, hold 4 s to lock), Trigger/Grip (`0`/`-`) |
| **Recenter View**       | —                                    | —                             | Automatic on headset handoff, Right Stick Click (`R3`), or `M`                     |

## Headset Handoff Recentering

- **Automatic Handoff:** Removing the headset for `>= 1.5 s` and passing it to the next user automatically recenters yaw (and `1.70 m` eye height in `Demo-Interactive-HMD`) after `0.35 s`.
- **Manual Fallback:** Press **Right Stick Click (`R3`)**, `M` (`KEYCODE_M`), or hold the **Meta button**.
- **Lab Monitoring Note:** Running `prox_close` for `scrcpy` overrides the proximity sensor; leave it off for standalone automatic handoffs.

## Automated Verification

```text
Tools > XR Historical Site > Tests > Open Test Runner
> EditMode > Run All
```

- Executes 21 NUnit EditMode tests covering `ParadataLayerState`, `PanoramaSequenceState`, `WebUrlQueryParser`, `BuildCatalogConfig`, and optical FOV utilities.

## Build & Publishing

### Unity Export

```text
Tools > XR Historical Site > Build Switcher
> Select Demo-Panorama-HMD | Demo-Interactive-HMD | Demo-Interactive-WEB
> Click Build in Build Profiles
```

- Export `Demo-Interactive-WEB` to `Builds/WebGL/Demo-Interactive-WEB/`.
- Export Quest 2 APKs to `Builds/Android/`.

### Local Preview

```bash
# Slice stereo 360° panoramas to 2:1 mono for Pannellum
python Builds/WebGL/Demo-Panorama-WEB/images.py

# Serve portal locally on LAN
python -m http.server 8000 --bind 0.0.0.0 --directory Builds/WebGL
```

### GitHub Pages (`WebGL` Branch)

```bash
cd Builds/WebGL
rm -rf .git && touch .nojekyll
git init && git checkout -B WebGL
git config core.packedGitLimit 512m
git config core.packedGitWindowSize 512m
git add . && git commit -m "build: Demo-Portal | Demo-Panorama-WEB | Demo-Interactive-WEB"
git remote add origin git@github.com:KeremDUZENLI/unity-xr-historical-site.git
git push -u origin WebGL --force
rm -rf .git
```

## Quest 2 Deployment & Monitoring

- **Prerequisites:** [Meta Quest ADB Drivers](https://developer.oculus.com/downloads/package/oculus-adb-drivers/), [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools), [scrcpy](https://github.com/Genymobile/scrcpy)
- Full driver setup, USB/Wi-Fi recovery, and multi-headset scripts are documented in the [Wiki](https://github.com/KeremDUZENLI/wiki/wiki/MetaQuest-2).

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

### Screen Mirroring

```bash
H1="<QUEST_1_IP>:5555"

# Connect & prepare headset
adb connect "$H1"
adb -s "$H1" shell setprop debug.oculus.guardian_pause 1
adb -s "$H1" shell am broadcast -a com.oculus.vrpowermanager.prox_close > /dev/null 2>&1
adb -s "$H1" shell wm density reset

# Mirror left-eye 16:9 crop
scrcpy -s "$H1" --window-title "Quest2 ($H1)" --crop 1600:900:2017:510 --max-size 1600 --video-bit-rate 25M --max-fps 60 --no-audio

# Recenter
adb -s "$H1" shell input keyevent KEYCODE_M
```

## License & Citation

Released under the **MIT License** (see `LICENSE`). If you use this software in academic work, please cite the accompanying _SoftwareX_ article:

```bibtex
@article{2027modularunitypackage,
  title   = {A Modular Unity Package for Cross-Platform Extended Reality},
  author  = {D{\"u}zenli, Kerem and Gil{\'a}nyi, Attila},
  journal = {SoftwareX},
  year    = {2027},
  note    = {Submitted for publication}
}
```

## Support

<div align="center">
<a href="https://revolut.me/krmdznl" target="_blank">
<img src="https://img.shields.io/badge/Support%20My%20Projects-Donate%20via%20Revolut-orange?style=for-the-badge" alt="Support my education via Revolut" />
</a>
</div>
