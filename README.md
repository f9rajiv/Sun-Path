# Sun around the Globe

A Google Cardboard VR app for school classes. Pupils stand at five lookouts around the world and
see where the sun rises, how high it climbs and where it sets, on any day of the year.

Made at the University of Oulu (Frugal VR @ Oulu) by **Rajiv Ranjan Sah**, **Héctor Miranda García**
and **Kopperumdevi Pugazhendhi**.

---

## Contents

1. [What the app does](#what-the-app-does)
2. [What you need](#what-you-need)
3. [Get the project](#get-the-project)
4. [Open it in Unity](#open-it-in-unity)
5. [Play it in the Editor](#play-it-in-the-editor)
6. [Build the APK and install it on a phone](#build-the-apk-and-install-it-on-a-phone)
7. [Using the app in the headset](#using-the-app-in-the-headset)
8. [Run the tests](#run-the-tests)
9. [Change scenes, places or texts](#change-scenes-places-or-texts)
10. [Project layout](#project-layout)
11. [How it works](#how-it-works)
12. [Troubleshooting](#troubleshooting)
13. [Credits](#credits)

---

## What the app does

| Place | Latitude | Why it is there |
|---|---|---|
| **Oulu** (home) | 65.0° N | Near the Arctic Circle: very long June days, very short December days |
| **Helsinki** | 60.2° N | Finland's capital, to compare with Oulu |
| **Everest** (Kala Patthar) | 28.0° N | A high mountain lookout in Nepal |
| **Mexico City** | 19.4° N | Inside the tropics: the sun is straight overhead twice a year |
| **Chennai** | 13.0° N | Near the equator: days stay close to 12 hours all year |

- The real sun position for any place, date and time (NOAA solar equations).
- Jump to **sunrise, midday, sunset or night**, and step through the **seasons**.
- **Carry the sun**: look at it, hold the Cardboard button and move your head along its path. The clock follows.
- **Sun path** arc and **landmark labels** you can switch on and off.
- Works with **gaze + one button** only. No controller needed.
- **Screen calibration with rulers** (DPI) so the 3D looks right on any phone.

---

## What you need

| | Version / notes |
|---|---|
| Unity | **6000.0.85f1** (Unity 6), with **Android Build Support** (incl. Android SDK & NDK Tools and OpenJDK) |
| Render pipeline | URP 17.0.4 (already in the project) |
| Git + **Git LFS** | Models, images and APKs are stored with LFS |
| Unity CLI (optional) | `unity` command, beta. Lets you run builds and tests from the terminal while the Editor is open |
| Phone | Android **8.1 or newer** (API 27+), arm64, gyroscope |
| Viewer | Any Google Cardboard viewer with a button/lever |

Packages are fetched by Unity on first open. The important ones:

- `com.vrsystems.cardboard-calibration`: our fork of Google Cardboard with the ruler (DPI) scenes,
  from [epyyny/Cardboard-Calibration-Tool](https://github.com/epyyny/Cardboard-Calibration-Tool), pinned to commit `e2f0fb3`.
- `com.unity.pipeline` 1.0.1: lets the Unity CLI talk to the open Editor.
- `com.unity.inputsystem`, `com.unity.test-framework`, TextMesh Pro (in `com.unity.ugui`).

---

## Get the project

```bash
git lfs install                       # once per computer, before cloning
git clone https://github.com/f9rajiv/Sun-Path.git "Sun Path"
cd "Sun Path"
git checkout port/unity-cardboard     # the Unity Cardboard version lives on this branch
git lfs pull                          # make sure models and textures are real files, not pointers
```

> If `.fbx` or `.png` files are only a few hundred bytes, LFS did not run. Run `git lfs install`
> and `git lfs pull` again.

---

## Open it in Unity

1. Open **Unity Hub** → **Add** → **Add project from disk** → choose the `Sun Path` folder.
2. Make sure the Editor version is **6000.0.85f1**. Install it from the Hub if it is missing,
   with the **Android Build Support** module.
3. Open the project. The first open takes a few minutes (packages + import).
4. Check the platform is Android: **File → Build Profiles** → `SunPath_Android` should be active.
   If not, select it and press **Switch Platform**.

The scenes and materials are already in the repository. You do not need to generate anything to start.

---

## Play it in the Editor

1. Open **`Assets/SunPath/Scenes/Core.unity`**.
2. Press **Play**. Starting from `Core` skips the ruler scenes; the Editor shows one view, not two eyes.

| Action | Editor control |
|---|---|
| Look around | **Hold right mouse button** and drag, or the **arrow keys** |
| Cardboard button | **Left mouse button** or **Space** |
| Press a menu button | Look at it (the centre dot) and wait 1.2 s, or press the button |
| Carry the sun | Look at the sun, **hold** left mouse / Space, and look along its path |

In the Editor a small performance line (fps, draw calls, triangles) is shown low in the view.

---

## Build the APK and install it on a phone

### Option A: Unity Editor

1. **File → Build Profiles** → `SunPath_Android`.
2. Tick **Development Build** only if you want the performance line on screen.
3. **Build** → save as `Builds/Android/SunPath.apk`.

### Option B: Unity CLI (Editor open on the project)

```bash
# release build
unity command build run --profile-name SunPath_Android \
  --output-path Builds/Android/SunPath.apk --confirm

# development build (shows the performance line, connects the profiler)
unity command build run --profile-name SunPath_Android \
  --output-path Builds/Android/SunPath-dev.apk \
  --options '["Development","ConnectWithProfiler"]' --confirm

# wait until it is done, then read the result
until unity command build status --format json | grep -q '"status": *"completed"'; do sleep 20; done
unity command build status
```

### Install

1. On the phone: **Settings → About phone** → tap **Build number** 7 times → **Developer options**
   → turn on **USB debugging**.
   On Xiaomi / Redmi (MIUI) also turn on **Install via USB** and **USB debugging (Security settings)**.
2. Connect the phone with USB and allow the computer.
3. Install:

   ```bash
   adb install -r Builds/Android/SunPath.apk
   ```

   Or copy the APK to the phone and open it there.

Android package: `fi.oulu.sunpath` · Landscape · OpenGL ES 3 · min API 27, target API 35.

The `Builds/` folder is git-ignored. Share APKs through a GitHub Release or a drive, not in a commit.

---

## Using the app in the headset

### First start: calibrate the screen (rulers)

1. Keep the phone **out of the viewer**, in landscape.
2. **Ruler X**: hold a real ruler against the screen and press **+ / −** until the on-screen
   ruler matches it. Press **Done**.
3. **Ruler Y**: the same for the other direction. Press **Done**.
4. Put the phone in the viewer. Cardboard may ask you to **scan the QR code** on your viewer
   (or you can skip and use the default viewer).

The values are saved. Next time the app goes straight to VR.

### The menu

Look **down** (about 40° below the horizon) to see the menu.

| Row | Buttons |
|---|---|
| Time | **Sunrise · Midday · Sunset · Night · Season ›** |
| Places | **Oulu · Helsinki · Everest · Mexico City · Chennai** |
| View | **Labels: on/off · Sun path: on/off · Recenter · Settings ›** |

**Settings ›**

| Button | What it does |
|---|---|
| **Calibrate screen** | Press twice. Take the phone out and the rulers open again. You come back to the same place and time |
| **DPI: calibrated / original** | Compare your measured DPI with the phone's own value |
| **Scan viewer QR** | Pick another Cardboard viewer |
| **Reset calibration** | Press twice. Forget the saved DPI; the rulers show at the next start |
| **Performance tour** | Development builds only. Visits every place and time and shows fps per place at the end |
| **‹ Back** | Back to the main menu |

---

## Run the tests

Tests use the Unity Test Framework.

**Editor:** **Window → General → Test Runner** → **EditMode** → **Run All**, then **PlayMode** → **Run All**.

**Unity CLI** (Editor open):

```bash
unity command test run --mode editor                     # EditMode, waits for the result
unity command test run --mode editor --filter SunMathTests
unity command test run --mode playmode --async-tests     # PlayMode, then:
unity command test status --detail failures
```

| Test file | Checks |
|---|---|
| `ProjectSettingsTests` | Cardboard fork and packages, XR loader, build profile, player settings, input, Gaze layer, URP |
| `DataImportTests` | Every place has its files, data parses, models and textures import correctly |
| `SunMathTests` | Solar noon, sun height, sunrise/sunset, midnight sun, summer time, seasons against reference values |
| `ShaderAndSceneTests` | Shaders compile, materials complete, build order (rulers → Core → places), scenes wired |
| `LocalizationTests` | Every text exists in English and Finnish, Finnish number/date formats |
| `CorePlayTests` (PlayMode) | Places load and unload, presets move the sun, menu and settings work, calibration round trip |

---

## Change scenes, places or texts

**Scenes and materials are generated. Do not edit them by hand.**
Change the code in `Assets/SunPath/Scripts/Editor/ProjectBuilder.cs` (or the data in
`Assets/SunPath/Data/`), then rebuild:

- **Editor:** menu **Sun Path → Build materials and scenes**
- **Unity CLI:**
  ```bash
  unity command script eval 'return SunPath.EditorTools.ProjectBuilder.build_all();' --timeout 900
  ```
- **Editor closed (batch mode):**
  ```bash
  Unity -batchmode -quit -projectPath "$PWD" \
    -executeMethod SunPath.EditorTools.ProjectBuilder.build_all_from_command_line
  ```

Reference screenshots of a place and time (Editor open):

```bash
unity command script eval 'return SunPath.EditorTools.ProjectBuilder.prepare_view("oulu", "sunrise");'
unity command capture game_view --source camera --camera "Main Camera" \
  --output-path Builds/Captures/oulu_sunrise.png
```

**Texts:** all on-screen texts (English + Finnish) live in
`Assets/SunPath/Resources/sunpath_strings.json`. Edit both languages, then run `LocalizationTests`.

**Import rules** for textures and models are applied automatically by
`SunPathAssetPostprocessor.cs`.

---

## Project layout

```
Sun Path/
├── Assets/
│   └── SunPath/
│       ├── Data/Locations/<place>/   location.json, props.json, Strip/ (sky + horizon textures), NearGround/
│       ├── Models/                   props (.fbx) + models.json
│       ├── Materials/Generated/      made by ProjectBuilder
│       ├── Resources/                sunpath_strings.json (all texts, EN + FI)
│       ├── Scenes/
│       │   ├── Core.unity            camera rig, gaze, menu, sky logic
│       │   └── Places/Place_<key>    one scene per place (sky sphere, ground, props)
│       ├── Scripts/
│       │   ├── Runtime/Core/         sun maths, place catalog, app state, texts
│       │   ├── Runtime/Sky/          sky and sun drawing, landmark labels
│       │   ├── Runtime/Places/       loading places
│       │   ├── Runtime/Interaction/  gaze, Cardboard button, menu, time, carry the sun
│       │   ├── Runtime/Feedback/     toasts, fader, info card, performance line, tour
│       │   ├── Platform/             Cardboard session + ruler calibration flow
│       │   └── Editor/               ProjectBuilder, import rules
│       ├── Shaders/                  small unlit shaders, all stereo-ready
│       ├── Textures/
│       └── Tests/EditMode, Tests/PlayMode
├── Packages/manifest.json            package list (Cardboard fork pinned)
├── ProjectSettings/
└── Builds/                           APKs and captures (git-ignored)
```

`*.csproj`, `*.slnx`, `Library/`, `Temp/`, `Logs/`, `UserSettings/` and `Builds/` are generated
by Unity and are not in git.

---

## How it works

**Scenes and start-up order**

| Build index | Scene | |
|---|---|---|
| 0 | `Ruler_Scene_xdpi` | from the Cardboard fork, X DPI ruler |
| 1 | `Ruler_Scene_ydpi` | Y DPI ruler |
| 2 | `Core` | our VR scene; stays loaded |
| 3–7 | `Place_oulu`, `Place_helsinki`, `Place_everest`, `Place_mexico_city`, `Place_chennai` | loaded additively, one at a time |

- If DPI is already saved, the app skips the rulers and opens `Core` directly (`CalibrationFlow`).
- **Settings › Calibrate screen** remembers the place, date and time, opens the rulers, then
  returns to the same view.
- Interaction is **gaze + one button**: a ray from the head hits buttons on the `Gaze` layer (8);
  dwell time 1.2 s.

**Sun maths** (`SunPosition.cs`, `SunTimes.cs`): NOAA solar position equations, with each place's
time zone and EU summer time for Finland.

**Performance budget** (checked with the Performance tour): average ≥ 55 fps, worst ≥ 45 fps,
≤ 80 draw calls, ≤ 150k triangles.

---

## Troubleshooting

| Problem | Fix |
|---|---|
| Missing models or textures after clone | LFS files not downloaded: `git lfs install && git lfs pull` |
| `INSTALL_FAILED_USER_RESTRICTED` | MIUI: Developer options → **Install via USB** on |
| Black screen after the rulers | XR did not start. Check the log: `adb logcat -s Unity`. `Core` must be build index 2 |
| Image doubled or slow after the rulers | The ruler cameras were not switched off (`CalibrationFlow.silence_ruler_cameras`) |
| Only the left eye renders | A shader lacks the stereo macros |
| Image upside down / rotated | Orientation must be Landscape Right, Graphics API OpenGLES3 |
| 3D looks too big / small or eyes don't merge | Settings › **Calibrate screen**, and scan your viewer's QR |
| Can't find the sun | Press **Midday**, then look south (in Finland) and up. Turn **Sun path** on to see its arc |
| `unity` CLI can't connect | Open the project in the Editor first, then run `unity status` |

Useful phone log:

```bash
adb logcat -s Unity | grep -E "SUNPATH_|Exception"
```

---

## Credits

**Team:** Rajiv Ranjan Sah · Héctor Miranda García · Kopperumdevi Pugazhendhi
Frugal VR @ Oulu, University of Oulu

- Google Cardboard XR Plugin for Unity, with the DPI ruler calibration fork
  [epyyny/Cardboard-Calibration-Tool](https://github.com/epyyny/Cardboard-Calibration-Tool)
- Sun position: NOAA Global Monitoring Laboratory solar calculation equations
