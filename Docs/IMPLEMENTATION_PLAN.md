# Sun Path VR — Unity implementation plan (Google Cardboard)

Version 2 · 23 November 2026 · for the team and for the LLM that implements it

This document is complete on its own: it explains what we are building and why, where every
file comes from and goes, how the Unity project is configured, built and tested **with the Unity
CLI**, the structure of the project and of every scene, and every script, shader and test, in
full (Appendix A). Work through the phases in order. **A phase is done only when its gate passes.
Do not start the next phase before that.**

**What changed in version 2.** (1) No helper scripts: the bash wrapper and the five Python tools
are gone. The project is configured, built and tested with the official **Unity CLI** (`unity`)
and the **Pipeline package** that is already in `~/Sun Path`, which lets the CLI talk to the open
Editor (§7). The only editor code left is `ProjectBuilder.cs`, which generates the scenes and
materials from the data (too many objects to place by hand or by single commands). (2) The
Cardboard **calibration fork** is now a first-class part of the app: its ruler scenes run at the
first start, and a **Settings page in the menu** reopens them at any time, switches DPI scaling,
scans the viewer QR code and resets the calibration (§6, D8, D17). (3) **Phone tests are done by
a person**: the implementing LLM asks for them and waits (Rule 3).

## Phase status

Update this table (and commit it) every time a gate passes.

| # | Phase | Gate (how we know it is done) | Status |
|---|-------|-------------------------------|--------|
| 0 | Data and web prototype (Python bake pipeline, 5 places incl. the Chennai collage, model library) | Web prototype runs; `unity_export/` and `unity_kit/` exist in the zip | ✅ Done |
| 1 | Unity CLI, Editor connection and repository baseline | `unity doctor` ok; `unity command editor status` answers for `~/Sun Path`; Android build support installed; CLI versions recorded | ✅ Done |
| 2 | Configure the project with the Unity CLI: Cardboard calibration fork, XR, player settings, layer, URP, Gradle, TMP, build profile | `ProjectSettingsTests` all pass (`unity command test run`); CLI read-back checks | ✅ Done |
| 3 | Import Sun Path data (copy) with automatic import rules | `DataImportTests` all pass (incl. orientation) | ✅ Done |
| 4 | Runtime code, shaders and sun maths | `unity recompile` without errors; `SunMathTests` + `ShaderTests` pass | ✅ Done |
| 5 | Materials, scenes and Build Settings generated from data; reference captures | `SceneTests` pass; 20 captures made with the CLI and reviewed | ✅ Done |
| 6 | Interaction in the Editor, incl. the Settings page and the ruler round trip | all EditMode + PlayMode tests pass; Editor checklist (asked from the user) | ✅ Done |
| 7 | First Android build with the build profile; first phone test | APK built with the CLI; **phone checklist done by the user** | ✅ Done |
| 8 | Performance and optimisation (course Part 4) | **Performance tour on the target phone, run by the user**: within budget | ⬜ Not started |
| 9 | Classroom polish and release build | release APK; classroom pilot checklist (user) | ⬜ Not started |

Status values: ⬜ Not started · 🟨 In progress · ✅ Done (gate passed, committed, tagged `phase-N-passed`) · ⛔ Blocked (write why in the phase's log).

## Rules for whoever implements this (human or LLM)

1. **Gates are mandatory.** Run the gate command(s) of the phase; all automatic checks must pass and
   every manual check must be ticked. If something fails, fix it and re-run the *whole* gate.
2. **Unity CLI first.** Configure, build and test with `unity …` commands (§7), not by clicking
   in the Editor and not with new scripts. If the CLI has no command for a setting, use
   `unity command script eval` with the exact line of C# given in this plan, then read the value
   back with a CLI command. Do not add editor scripts to the project; `ProjectBuilder.cs` is the
   only one (plus the import rules).
3. **Phone tests are done by a person. Ask for them.** The LLM never assumes it can operate the
   phone, the headset or the person's hands. Whenever a gate needs the phone (installing,
   launching, looking through the viewer, reading numbers off the screen), the LLM builds the APK,
   then **stops and asks the user** with the exact checklist of that phase (copy it into the
   message), waits for the answers, and writes them into the phase's *Log* line. It may suggest
   commands (e.g. `adb install -r …`) but runs nothing on the phone unless the user says so.
   The same applies to checks that need someone to look at the Editor window.
4. **One phase per commit series.** Work on branch `port/unity-cardboard`. When a gate passes:
   update the status table above, add notes to the phase's *Log* line, commit
   (`phase N: <summary>`), tag `phase-N-passed`.
5. **One Editor per project.** `unity command …` talks to the Editor that has `~/Sun Path` open
   (the user's open Editor, or one started with `unity open … --batchmode --until-ready`).
   One-shot batch commands (`unity build`, `unity test`, the classic `Unity -batchmode`) start their
   own Editor and need the project closed. Never run both kinds at once.
6. **Never hand-edit generated assets**: `Assets/SunPath/Scenes/**`, `Assets/SunPath/Materials/**`.
   Change `ProjectBuilder.cs` and regenerate (Phase 5 command).
7. **Never install the official `com.google.xr.cardboard` package.** The DPI-calibration fork
   (`com.vrsystems.cardboard-calibration`) *is* the Cardboard plugin here (same assembly name; both
   together do not compile). Do not add the fork's `DpiScalingToggle` component (see D8).
8. **Code style (team rule):** snake_case for methods, fields, properties and locals; descriptive
   names, no cryptic one-liners; Python: no `global`, always `with open(...)`.
9. **Read results, not just exit codes.** Use `--format json` where you need to parse output;
   check `unity command console get --level error` after every step that imports or compiles.
10. If a fact in this plan turns out wrong on your machine (a CLI flag, an API name, a path), check
    `unity <command> --help` or `unity command <group>` (both describe the installed version), fix
    the command or the code, note it in the phase log, and continue; do not skip the gate.

## 1. What we are building, and why

**Intention.** A frugal virtual-reality lesson for school pupils: put a phone in a Google Cardboard
viewer, stand at a real place, and watch the Sun's path across the sky. Pupils compare places at
very different latitudes — Oulu (65°N, our home city and the main place), Helsinki (60°N), Mount
Everest (28°N), Mexico City (19°N) and Chennai (13°N) — and see why the Sun stays low in a Finnish
winter, rises steeply in the tropics, or is overhead in Chennai in April. The experience is about
the *horizon of a place*: the sun rises over the Gulf of Bothnia, over the mountains at Everest,
and in Chennai behind the Kapaleeshwarar temple gopurams (June) or behind the Shore Temple on the
shore (December).

**Interaction: gaze + one button only** (Cardboard has one button: a lever that taps the screen).
No sliders, no controllers. The student looks around; looking down opens a menu at their feet;
the centre of the view is the pointer; pressing the button (or resting the gaze on a button for
1.2 s) activates it. Holding the button while looking at the Sun "carries" it along its path,
which moves the clock.

**What the student can do**
- Jump to Sunrise, Midday, Sunset, Night (solar midnight) of the current day, or to the next
  season (equinox/solstice). A toast explains what happened ("Sunrise 06:37, in the ESE (111°)")
  and an arrow points to the Sun (in VR we never turn the student's head for them).
- See today's sun path with an hour mark and number for every full hour, plus faint reference
  paths for 21 June, the equinox and 21 December.
- Switch place: Oulu, Helsinki, Everest, Mexico City, Chennai — one button each, **no sub-menus**.
  **Chennai is a collage**: you stand at the Mylapore temple tank and, turning around, see the
  Kapaleeshwarar temple and tank, a flower market with cows around you, Chennai Central station
  across the tank, the Marina shore with fishing boats and the lighthouse, Santhome Basilica and
  the Shore Temple of Mahabalipuram on the beach. Chennai Central, the shore and the Shore Temple
  are moved closer than in reality (the arrival message and facts say so); the sun path is
  Chennai's real one.
- Labels on landmarks (on/off), sun path (on/off), Recenter.
- **Settings › (screen calibration).** The Cardboard fork's ruler scenes can be reopened from inside
  the app to measure the phone's screen DPI again; DPI scaling can be switched between calibrated and
  the phone's own value; the viewer's QR code can be scanned; the calibration can be reset. After the
  rulers, the student is back at the same place, date and time.

**Why the scene is built the way it is (the performance idea).** Cardboard is 3 degrees of
freedom: the head turns, but the eyes stay at one point. Beyond ~50 m, parallax is invisible. So
everything far away (terrain, city, temples, sea, up to 150 km) is **baked into a 360° horizon
strip** — a set of data textures (colour, surface normal, distance, sky light, city lights, water,
8 horizon angles for sun shadows) that one shader relights for any sun position. Only the
**near field** (≈20–60 m around the viewer: ground, a few trees, stalls, cows, palms, a classmate
figure) is real 3D. Result: about 10–20 draw calls and 10–60k triangles per eye for a whole
city, which a cheap school phone can draw at 60 fps twice (once per eye).

**What already exists (Phase 0, done)**
- A web prototype (three.js) with the same behaviour: <https://claude.ai/artifact/HQUK8kpbK2HByjusKjapLH>
  ("Sun Path Lookouts"). When in doubt about behaviour, do what the web version does.
- A Python + Blender bake pipeline (`mexico_overlook/` in the zip) that produced, for 5 places,
  everything in `unity_export/`, and a library of 27 low-poly models (temples, stalls, cows, palms…).
- `unity_kit/` (this plan's code): every Unity script, shader and test listed in Appendix A. There are
  no helper scripts any more: the project is configured, built and tested with the **Unity CLI** (§7).

**Where things are (Rajiv's MacBook, macOS, Apple silicon)**

| What | Path | Role |
|---|---|---|
| Unity project | `~/Sun Path` (git, remote `github.com/f9rajiv/Sun-Path`, Git LFS for png/fbx) | **The project we build.** Unity 6000.0.85f1, URP template, **Pipeline package `com.unity.pipeline` 1.0.1 already installed** (checked 23 Nov 2026: the open Editor answers the Unity CLI on port 7800) |
| Reference project | `~/Myproject1` | Working Cardboard project: **its package, XR, Gradle and player settings are reproduced** with the Unity CLI (read only) |
| Calibration plugin source | `~/Cardboard-Calibration-Tool` (= `github.com/epyyny/Cardboard-Calibration-Tool`) | The Cardboard XR plugin fork with DPI calibration (installed from git, read only) |
| Data and kit | `~/SunPathData/mexico_overlook/` (unzip `sun_path_vr_project.zip` here, **outside** the Unity project) | `unity_export/` = baked data, `unity_kit/` = code + this plan |
| Unity CLI | `unity` (installed; binary under `~/.unity/bin` or wherever `which unity` says) | Drives the Editor, packages, settings, builds and tests (§7) |
| Unity Editor | `/Applications/Unity/Hub/Editor/6000.0.85f1/Unity.app` | Classic command line (fallback only): `.../Unity.app/Contents/MacOS/Unity` |
| Android tools | `/Applications/Unity/Hub/Editor/6000.0.85f1/PlaybackEngines/AndroidPlayer/{SDK,NDK,OpenJDK}` | `adb` = `.../SDK/platform-tools/adb` |
| This plan | `~/Sun Path/Docs/IMPLEMENTATION_PLAN.md` (copied in Phase 1) | Status table is updated here |

## 2. Conventions every file relies on

- **Units and axes.** Metres. Unity world: **x = east, y = up, z = north**; origin = the viewer's
  eyes. The data files (`location.json`, `props.json`) use x = east, y = north, z = up; convert with
  `unity = (x, z, y)`.
- **Azimuth** 0° = north, 90° = east, clockwise — this is exactly Unity's yaw:
  `Quaternion.Euler(0, azimuth, 0) * Vector3.forward` points to that azimuth. Elevation is degrees
  above the horizontal. `SunPosition.direction(azimuth, elevation)` gives the unit vector.
- **Model front.** Every library model faces +Z (north) at heading 0; `heading` in `props.json` is
  the compass direction its front faces → `localRotation = Euler(0, heading, 0)`.
- **Time.** Day of year 1–365 of the (non-leap) year 2026; local clock minutes 0–1440. Time zones:
  Finland EET/EEST (EU summer time: last Sunday of March → last Sunday of October), Mexico City
  UTC−6 (no summer time), India UTC+5:30, Nepal UTC+5:45.
- **Colour.** Linear colour space. Strip colour textures are sRGB; every other strip texture is
  linear data. Vertex colours of models are linear albedo. All Sun Path shaders end with the same
  tone curve `display = 1 − exp(−radiance)` so the 3D foreground matches the baked strip.
- **Lighting.** No Unity lights at all. `SkyController` computes the Sun each frame and publishes
  shader globals (`_sun_direction`, `_sun_radiance`, `_ambient_color`, sky colours…); every Sun Path
  shader lights itself from them. Shadows of the city are baked (horizon maps); no realtime shadows.

**Places** (one menu button and one scene `Place_<key>` each)

| Menu button | Place key | Viewpoint | Lat | Faces (view az.) |
|---|---|---|---|---|
| Oulu | `oulu` | Nallikari beach, over the Gulf of Bothnia | 65.03°N | 215° |
| Helsinki | `helsinki` | Ursa Observatory hill, Kaivopuisto, south to the islands | 60.16°N | 175° |
| Everest | `everest` | Kala Patthar summit (5,644 m), facing Everest | 28.00°N | 95° |
| Mexico City | `mexico_city` | Hills above Santa Fe, over the Valley of Mexico | 19.35°N | 95° |
| Chennai | `chennai` | **Collage** at the Mylapore temple tank: temple + tank NE, Chennai Central N (across the tank, 330 m), Marina shore with boats and lighthouse E (420 m), Shore Temple SE on the beach (450 m), Santhome Basilica; 17 props around you (flower market, cows, shrine, palms) | 13.03°N | 75° |

**Data files per place** (`unity_export/Locations/<key>/`, copied to `Assets/SunPath/Data/Locations/<key>/`)

| File | Content |
|---|---|
| `location.json` | `location` (key, name, place, country, `time_zone {label, standard_offset_hours, summer_rule}`, `view_azimuth_degrees`, `air {haze_distance_m, valley_air, thin_air}`, `facts[]`), `viewpoint {latitude, longitude, ground_elevation_m, eye_elevation_m}`, `strip {width_px, height_px, bottom_degrees, top_degrees, left_azimuth_degrees, distance_near_m, distance_far_m, horizon_low_degrees, horizon_high_degrees}`, `skyline_degrees[1440]` (highest land angle per 0.25° azimuth), `landmarks[] {name, kind, azimuth, elevation, distance_km}`, plus near-field arrays not used by Unity |
| `props.json` | `props[] {model, x, y, z, heading, scale}` (3D models around the viewer) and `baked_models[]` (models already inside the strip; reference only) |
| `Strip/strip_color_{north,south}_half.png` | RGB albedo (sRGB) + A coverage (0 = sky). North half = azimuth 270→0→90, south half = 90→180→270 (6144 px strips split for old phones' 4096 px limit) |
| `Strip/strip_surface_{north,south}_half.png` | R,G = normal east/north, B = log distance, A = sky light (linear) |
| `Strip/strip_lights.png` | R = sodium lights, G = LED lights, B = water (linear, half height) |
| `Strip/strip_horizon_a.png`, `_b.png` | Horizon angle toward N,NE,E,SE / S,SW,W,NW for sun shadows (linear, half height) |
| `NearGround/near_ground.fbx` | Real 3D ground around the eyes (vertex colours), trees, rocks, boats, figure, two compass arrows (`Compass_North` 3 m north, `Compass_East` 3 m east) for orientation checks |

Shared: `unity_export/Assets/Models/*.fbx` (27 models, one mesh + vertex colours each, origin at
base centre, front +Z) and `unity_export/Textures/hour_atlas.png` (hour numbers, dot, arc names).

## 3. Decisions (and why)

| # | Decision | Why | Consequence |
|---|---|---|---|
| D1 | Build in the existing project `~/Sun Path` (Unity **6000.0.85f1**, URP) | It is our repository; same Unity version as the reference project | Unity version is pinned; upgrade only after Phase 9 |
| D2 | **Reproduce** the Cardboard set-up of `~/Myproject1` with the **Unity CLI**: add the same Cardboard package, copy only its three XR assets and two Gradle templates, and set the same player settings through CLI commands (§4, Phase 2) | Myproject1 already builds and runs Cardboard on our phones. Setting each value through the CLI is visible, repeatable and checked by a read-back; copying whole `ProjectSettings` would also carry Myproject1's identity, GUIDs and template leftovers | No setup script. Every setting is one CLI line in Phase 2; `ProjectSettingsTests` reads them all back |
| D3 | Cardboard plugin = **`com.vrsystems.cardboard-calibration`** (fork of Google's Cardboard XR Plugin 1.32 with DPI calibration), pinned to commit `e2f0fb3e8b856bb3630f429424a0b5a30110b27e` | It is what Myproject1 uses (its manifest has the git URL, its lock file this commit); it corrects stereo rendering on Android phones that report a wrong screen DPI | Never add `com.google.xr.cardboard` (same assembly name `Google.XR.Cardboard`) |
| D4 | Build scene order: **0 Ruler_Scene_xdpi, 1 Ruler_Scene_ydpi, 2 Core, 3–7 Place_*** | The fork's ruler scenes measure the DPI, then load "build index + 1" (`SceneSwap`); its `DisableVR` turns XR off for index ≤ 1 and on for later scenes | Core must be index 2 (a test checks it) |
| D5 | **Core + additive place scenes**: Core holds camera, menu, sky logic; each `Place_<key>` holds sky sphere + strip material, near ground, props | Only one place's textures in memory; switching = unload + load; date/time and menu state survive | `PlaceLoader` manages loading; place scenes contain no camera and no logic except `PlaceDefinition` |
| D6 | **Scenes and materials are generated** by one editor file, `ProjectBuilder.cs`, run through the Unity CLI (`unity command script eval …`) | Five places with up to 60 props each, wired components and per-place sky constants: too many objects for single CLI commands, and generated content is reproducible and reviewable as code | Never edit generated scenes; change `ProjectBuilder.cs` and regenerate |
| D7 | **Keep URP** (Mobile asset), but Sun Path shaders are plain vertex/fragment passes without a LightMode tag that do their own lighting | The project and the reference are URP; these shaders run in URP and Built-in, need no Unity light, and stay cheap | URP Mobile asset tuned with `unity command component set_field` (Phase 2): HDR off, MSAA 2×, no lights, no shadows, no depth/opaque texture |
| D8 | **Screen calibration lives in the menu** (Settings page), not in the fork's `DpiScalingToggle` component | That component flips DPI scaling on *every* screen tap, so every Cardboard button press would toggle it. The menu offers: Calibrate screen (reopens the rulers), DPI calibrated/original, Scan viewer QR, Reset calibration | `CardboardSession` + `CalibrationFlow` (SunPath.Platform) fill `PlatformHooks`; `HubMenu` shows the page |
| D9 | Graphics API **OpenGLES3 only**, orientation **Landscape Right** | The fork's README requires both; Myproject1's profile lists Vulkan first (with "Apply display rotation" on, which Cardboard says to turn off) | Set with one CLI eval in Phase 2; Vulkan can be revisited in Phase 8 (needs ETC2 and `vulkanEnablePreTransform: 0`) |
| D10 | **One build profile** `SunPath_Android`, created with `unity command build create_profile`, using the global scene list and the global player settings; development builds add `--options '["Development","ConnectWithProfiler"]'` to the build command | The CLI cannot edit a profile's player-settings override (Unity keeps it internal), so the values live in the global Player Settings where the CLI can set and read them; one profile is enough when the build command picks the options | Myproject1's "New Android™ Profile" values are reproduced, not copied (§4) |
| D11 | **Gaze + one button** implemented by our own `GazePointer` (physics ray on layer "Gaze") and `CardboardInput` (touch / mouse / Space); dwell 1.2 s | No UI EventSystem in VR scenes; works the same in Editor and on device; same timing as the web prototype | Buttons are `GazeButton`s built in code by `HubMenu` |
| D12 | The app **never rotates the student's view**; presets show a toast and an arrow (`TargetHint`) | Turning the camera in a headset causes discomfort and breaks head tracking | Recentering only on place switch (rotates the camera rig, not the camera) and on "Recenter" |
| D13 | Props placed **at edit time** (prefab instances, static batching, one shared material `M_VertexColorLit`) | Fewest draw calls, no JSON parsing on the phone | `props.json` is read by ProjectBuilder; `baked_models` are not placed (already in the strip) |
| D14 | Text with **TextMeshPro** (world-space); TMP Essential Resources imported with one CLI eval | Sharp at any distance, needed by the ruler scenes anyway | Labels sized by angle, not by font size |
| D15 | **Chennai = one collage place, no sub-menus**: the Mylapore temple tank with Chennai Central, the Marina shore and lighthouse and Mahabalipuram's Shore Temple placed around it | Team request: everything of Chennai visible by turning around, one menu button | Baked as one strip (`locations/chennai.py`); the first fact (shown on arrival) says it is a collage; distances on those labels are collage distances |
| D16 | Tests with Unity Test Framework (EditMode + PlayMode) run by the CLI (`unity command test run` with the Editor open, or `unity test` in batch). **Phone tests are done by a person** who is asked for them; the app helps with an on-screen performance HUD and a Performance tour that ends with a summary to read out | Gates must be objective and repeatable; the LLM cannot hold the phone or look through the viewer | No adb log parsing, no launch intents. The person reports; the LLM records the answers |
| D17 | **Unity CLI + Pipeline package** (`com.unity.pipeline`, already in `~/Sun Path`) as the one way to drive Unity; the classic `Unity -batchmode …` command line is the documented fallback | The CLI talks to the open Editor (no restart per command, no project lock fight), has commands for packages, settings, layers, build profiles, builds, tests, scenes, captures and the console, and returns JSON and stable exit codes | The CLI is in beta (1.0.0-beta.15, Oct 2026) and the Pipeline package is 1.0.x: record versions in Phase 1, check `--help` when a flag fails (Rule 10) |
| D18 | **Calibration flow**: rulers at the first start only (skipped later when both DPI values are saved); the menu reopens them; the student returns to the same place/date/time; the rulers' leftover cameras are switched off in VR | Calibrating every launch wastes lesson time; a phone needs it once. The fork's `DisableVR` sits on each ruler scene's Main Camera with `DontDestroyOnLoad`, so without this two extra full-scene cameras would render in VR | `CalibrationFlow.skip_rulers_when_saved = true` (can be set false in Phase 9 if teachers prefer rulers every time) |

## 4. The reference project (`~/Myproject1`): what is reproduced and what changes

Checked on 23 November 2026 on Rajiv's Mac (Myproject1 manifest, lock file, `Assets/XR`,
`Assets/Plugins/Android`, `EditorBuildSettings`, build profile; the fork's source in
`~/Cardboard-Calibration-Tool`).

**Packages.** `~/Sun Path` already has every package Myproject1 has (both come from the same
Unity 6 URP template) **except one**: the Cardboard fork. `~/Sun Path` additionally has
`com.unity.pipeline` 1.0.1 (the Unity CLI bridge; keep it).

| Package | Version | In Sun Path? | Note |
|---|---|---|---|
| **com.vrsystems.cardboard-calibration** | `git#e2f0fb3…` (package version 1.32.0-dpi.1) | **no → add in Phase 2** | Cardboard XR plugin fork with DPI calibration: ruler scenes, `DPICalculator`, `DisableVR`, `SceneSwap`, `XRLoader.SetDpiScalingEnabled`. Brings `com.unity.xr.management` 4.6.1, `com.unity.xr.legacyinputhelpers` 2.1.12 (+ `com.unity.xr.core-utils` 2.6.0) |
| com.unity.inputsystem | 1.20.0 | yes | Active Input Handling = Input System (already set in Sun Path) |
| com.unity.render-pipelines.universal | 17.0.4 | yes | URP |
| com.unity.ugui | 2.0.0 | yes | uGUI + TextMeshPro |
| com.unity.test-framework | 1.6.0 | yes | EditMode/PlayMode tests |
| com.unity.timeline 1.8.13, visualscripting 1.9.12, ai.navigation 2.0.15, collab-proxy 2.13.6, ide.rider 3.0.39, ide.visualstudio 2.0.27, multiplayer.center 1.0.0, com.unity.modules.* | as listed | yes | template defaults |
| com.unity.pipeline | 1.0.1 | **Sun Path only** | lets `unity command …` drive the Editor (D17) |

**Files copied from Myproject1** (with their `.meta` files, so references stay valid):
`Assets/XR/` (3 assets: `XRGeneralSettingsPerBuildTarget.asset`, `Loaders/XRLoader.asset` = the
Cardboard loader, `Settings/XRSettings.asset`) and `Assets/Plugins/Android/`
(`mainTemplate.gradle` with the four Cardboard dependencies, `gradleTemplate.properties` with
AndroidX + Jetifier). Unity uses a Gradle template simply because the file exists. The XR settings
are then registered with one CLI eval (Myproject1's `EditorBuildSettings` points at them the same way).

**Player settings** (Myproject1's "New Android™ Profile" values, set in Sun Path's global Player
Settings with the CLI in Phase 2; Myproject1's *global* values were Gamma / Landscape Left / API 26
and were overridden only inside its profile):

| Setting | Value | How (Phase 2) |
|---|---|---|
| Company / product | University of Oulu / Sun Path | `settings.player set` |
| Scripting backend | IL2CPP | `settings.player set` (Android must be the active target) |
| Package name | `fi.oulu.sunpath` | eval `PlayerSettings.SetApplicationIdentifier` |
| Colour space | Linear | eval |
| Orientation | Landscape Right | eval (fork README) |
| Graphics APIs | OpenGLES3 only | eval (fork README, D9) |
| Minimum / target API | 27 / 35 | eval |
| Architectures | ARMv7 + ARM64 | eval |
| Internet access | Require | eval (viewer QR codes) |
| Application entry | Activity | eval (Myproject1; Unity 6's default GameActivity is not used) |
| Output | APK (not AAB), ASTC textures | eval (`EditorUserBuildSettings`) |
| Active Input Handling | Input System | already set in Sun Path (`activeInputHandler: 1`) |

**Not copied:** Myproject1's `ProjectSettings/*` as files, its build profile asset (D10),
`Assets/Samples` (Hello Cardboard), `Assets/Scenes`, `Assets/TextMesh Pro` (imported fresh with the
CLI), tutorial assets.

**How the fork's calibration works** (read from `~/Cardboard-Calibration-Tool/Runtime/Ruler/`):
each ruler scene has a Canvas with `Ruler_Manager` (`DPICalculator`, `ScaleRuler`, `SceneSwap`),
an EventSystem with the Input System UI module, and a Main Camera carrying `DisableVR`.
`ScaleRuler` buttons resize the ruler image and call `DPICalculator.RecalculateDPI`, which saves
`SavedXDPI`/`SavedYDPI` (and the ruler size `RulerWidthX`/`RulerWidthY`) in PlayerPrefs. "Done"
calls `SceneSwap.SwapScenes` → build index + 1. The fork's `XRLoader.RecalculateRectangles` passes
`DPICalculator.CalculatedXDPI/YDPI` to the native plugin (falling back to `Screen.dpi` when 0)
every time Cardboard starts, and `XRLoader.SetDpiScalingEnabled(bool)` switches the scaling and
re-sends them. Two things Sun Path handles itself (D18, `CalibrationFlow`): `DisableVR`'s camera
survives into VR (`DontDestroyOnLoad`), and in this fork `Api.UpdateScreenParams()` no longer
checks that Cardboard is running, so `CardboardSession` waits for XR before calling the API.

## 5. Project structure

```
~/Sun Path/                                   git repo (Git LFS: *.png, *.fbx)
├── Assets/
│   ├── Settings/                             URP assets of the template (Mobile_RPAsset tuned by the CLI)
│   │   └── Build Profiles/
│   │       └── SunPath_Android.asset         made by `unity command build create_profile` (Phase 2)
│   ├── XR/                                   ← copied from Myproject1: XR Plug-in Management, Cardboard loader (Android)
│   ├── Plugins/Android/                      ← copied from Myproject1: mainTemplate.gradle, gradleTemplate.properties
│   ├── TextMesh Pro/                         TMP Essential Resources (imported by a CLI eval)
│   └── SunPath/                              ← everything of ours (copied from unity_kit/ and unity_export/)
│       ├── Data/Locations/<key>/             location.json, props.json, Strip/*.png, NearGround/near_ground.fbx
│       ├── Models/                           27 library models (*.fbx) + models.json
│       ├── Textures/hour_atlas.png
│       ├── Shaders/                          SkyAndHorizonStrip, SunPathUnlit, VertexColorLit, UnlitColor, OverlayUnlit
│       ├── Materials/                        GENERATED by ProjectBuilder (M_*.mat, Generated/M_Sky_<key>.mat)
│       ├── Scenes/                           GENERATED by ProjectBuilder: Core.unity, Places/Place_<key>.unity
│       ├── Scripts/
│       │   ├── Runtime/   (asmdef SunPath.Runtime: Input System, TextMeshPro)
│       │   │   ├── Core/        SunPosition, SunTimes, LocationData, AppState, PlaceCatalog, PlatformHooks, MeshShapes, WorldText
│       │   │   ├── Sky/         SkyController, SunPathBuilder, LandmarkLabels
│       │   │   ├── Places/      PlaceDefinition, PlaceLoader
│       │   │   ├── Interaction/ CardboardInput, GazeTarget, GazePointer, GazeButton, HubMenu, TimeController, TargetHint, SunTarget, EditorMouseLook
│       │   │   └── Feedback/    Toast, ScreenFader, PerformanceHud, TourRunner
│       │   ├── Platform/  (asmdef SunPath.Platform: + Google.XR.Cardboard) CardboardSession, CalibrationFlow
│       │   └── Editor/    (asmdef SunPath.Editor, Editor only) ProjectBuilder (paths, materials, scenes, captures), SunPathAssetPostprocessor (import rules)
│       └── Tests/
│           ├── EditMode/  ProjectSettingsTests, DataImportTests, SunMathTests, ShaderTests, SceneTests
│           └── PlayMode/  CorePlayTests
├── Docs/IMPLEMENTATION_PLAN.md               this document (status table lives here)
├── Packages/manifest.json                    + com.vrsystems.cardboard-calibration (added by the CLI, Phase 2)
├── ProjectSettings/                          set by CLI commands (Phase 2); read back by ProjectSettingsTests
├── Builds/                                   APKs, Captures/ (git-ignored)
└── Logs/cli/                                 CLI outputs, test results, Editor logs of batch runs (git-ignored)
```

Why the assemblies are split: `SunPath.Runtime` must compile and be testable without a headset, so
it never references the Cardboard plugin. `SunPath.Platform` is the only code that calls the
plugin (`Api`, `XRLoader`, `DPICalculator`, `DisableVR`) and reaches the runtime through
`PlatformHooks`. `SunPath.Editor` holds the one generator (`ProjectBuilder`) and the import rules;
everything else about the project is configured with the Unity CLI.

## 6. Scene structure

### Build order and runtime flow

```
index 0  Ruler_Scene_xdpi   (package)  student matches a ruler on screen → X DPI saved (PlayerPrefs)
index 1  Ruler_Scene_ydpi   (package)  same for Y DPI → "Done" loads index 2
                                        (DisableVR keeps XR off here, starts XR when index 2 loads)
index 2  Core               (ours)     camera rig, menu, sky logic… PlaceLoader then loads ↓ additively
index 3..7 Place_oulu, Place_helsinki, Place_everest, Place_mexico_city, Place_chennai
           (one at a time)
```
`CalibrationFlow` (Platform) decides what happens around the rulers:

```
app start ──► index 0 ──(both DPI values saved?)──yes──► restore them ──► index 2 Core
                 │ no (first run / after Reset)
                 ▼
            X ruler ─Done─► Y ruler ─Done─► index 2 Core
                 ▲                                │
                 └── Settings › Calibrate screen ◄┘  (remembers place, date, time; Core continues there)
```
On every VR scene load it switches off the rulers' leftover cameras (the fork's `DisableVR` is on
each ruler scene's Main Camera and survives scene changes); before reopening the rulers it
destroys them so they never pile up.

### Core.unity (generated by `ProjectBuilder.build_core_scene`)

| GameObject | Components | Wired to |
|---|---|---|
| AppState | `AppState` (day 172, 12:00, place "oulu", labels on, sun path on) | read by everyone |
| CameraRig | Transform (rotated by PlaceLoader to face each place's view) | |
| └ Main Camera (tag MainCamera) | Camera (solid black, near 0.1, far 2000, FOV 75, no HDR), UniversalAdditionalCameraData (no post, no AA, no shadows, no depth/colour texture), AudioListener, **TrackedPoseDriver** (Input System; rotation `<XRHMD>/centerEyeRotation`, *Rotation Only*, ignore tracking state), `EditorMouseLook`, `GazePointer` (+ runtime Reticle child), `ScreenFader` (+ runtime fade quad child) | M_Overlay, M_Fader |
| Sky | `SkyController` | — |
| SunPaths | `SunPathBuilder` | Sky, Ribbon, Marks |
| ├ Ribbon | MeshFilter + MeshRenderer (M_SunPath) | |
| └ Marks | MeshFilter + MeshRenderer (M_SunPath) | |
| SunTarget (layer Gaze) | SphereCollider (trigger), `SunTarget` | Sky, Toast |
| Labels | `LandmarkLabels` (children made per place) | |
| Toast | `Toast` | head = Main Camera, M_ToastPanel |
| TargetHint | `TargetHint` | head, M_Overlay |
| TimeController | `TimeController` | Sky, Toast, TargetHint |
| PlaceLoader | `PlaceLoader` | Sky, SunPaths, Labels, Toast, Fader, Hint, CameraRig, Main Camera |
| Hub | `HubMenu` (buttons built at Start, layer Gaze; main page + Settings page) | head, TimeController, PlaceLoader, Sky, TourRunner, M_UiPanel |
| PerformanceHud | `PerformanceHud` (development builds/Editor only) | head |
| TourRunner | `TourRunner` (started from Settings › Performance tour) | PlaceLoader, TimeController, PerformanceHud, Toast |
| CardboardSession | `SunPath.Platform.CardboardSession` | (fills PlatformHooks: recenter, DPI, calibration, viewer QR) |

No lights, no skybox (RenderSettings.skybox = none), no fog, no EventSystem.

### Place_<key>.unity (generated by `ProjectBuilder.build_place_scene`)

| GameObject | Components | Notes |
|---|---|---|
| PlaceRoot | `PlaceDefinition` (key, location_json, props_json, sky_material, city_glow) | found by PlaceLoader |
| ├ SkySphere | Unity Sphere mesh, scale 2000, MeshRenderer (M_Sky_<key>), no collider | radius 1000 m, rotation 0; the shader draws the inside |
| ├ NearGround | prefab instance of `Data/Locations/<key>/NearGround/near_ground.fbx`, all renderers M_VertexColorLit, Batching Static | Compass_* children disabled |
| └ Props | prefab instances of `Models/<model>.fbx` at `props.json` positions, M_VertexColorLit, Batching Static | count = number of props in props.json |

### Menu (built by `HubMenu` at runtime, 1.4 m away, 40° below the horizon)

```
 Main page
 ┌──────────────────────────────────────────────────────────────────────────────┐
 │ CHENNAI · 13.0°N        21 Jun · 12:06 IST        sun 76.2°  13° NNE           │  status
 └──────────────────────────────────────────────────────────────────────────────┘
 [ Sunrise ] [ Midday ] [ Sunset ] [ Night ] [ Season › ]
 [ Oulu ] [ Helsinki ] [ Everest ] [ Mexico City ] [ Chennai ]           ← places, no sub-menus
 [ Labels: on ] [ Sun path: on ] [ Recenter ] [ Settings › ]

 Settings page (screen calibration of the Cardboard fork)
 ┌──────────────────────────────────────────────────────────────────────────────┐
 │ SCREEN CALIBRATION   X 411.2 dpi · Y 409.8 dpi (saved) · using calibrated DPI  │
 └──────────────────────────────────────────────────────────────────────────────┘
 [ Calibrate screen ] [ DPI: calibrated ] [ Scan viewer QR ]
 [ Reset calibration ] [ Performance tour ] [ ‹ Back ]
```
Looking below −20° shows it; above −12° hides it. While you are not looking down it follows your
heading, so it always opens in front of you, on the main page. The current place is highlighted
orange. *Calibrate screen* and *Reset calibration* need two presses within 5 s (the first one
changes the label to "Press again…"), so a resting gaze cannot trigger them by accident.
*Calibrate screen* then shows "Take the phone out of the viewer", fades out and opens the X ruler.
*Performance tour* exists only in development builds.

### Materials (generated by `ProjectBuilder.build_materials`)

| Material | Shader | Settings | Used by |
|---|---|---|---|
| M_Sky_<key> (5) | SunPath/SkyAndHorizonStrip | 7 strip textures + strip constants from location.json + city glow | SkySphere |
| M_VertexColorLit | SunPath/VertexColorLit | GPU instancing on, albedo scale 0.78 | near ground, all props |
| M_SunPath | SunPath/SunPathUnlit | `_MainTex` = hour_atlas | Ribbon, Marks |
| M_UiPanel | SunPath/UnlitColor | colour per button (MaterialPropertyBlock) | menu |
| M_Overlay | SunPath/OverlayUnlit | ZTest Always, queue 4000 | reticle, hint arrow |
| M_ToastPanel | SunPath/OverlayUnlit | ZTest LessEqual, queue 3000 | toast background |
| M_Fader | SunPath/OverlayUnlit | ZTest Always, queue 4100 | fade to black |

### Import settings (applied automatically by `SunPathAssetPostprocessor`)

| Asset | Settings |
|---|---|
| `strip_color_*` | Default, **sRGB on**, Non-Power-of-2 **None**, wrap U Repeat / V Clamp, bilinear, max 4096, mipmaps on, Android override **ASTC 6×6** |
| `strip_surface_*`, `strip_lights` | sRGB **off**, NPOT None, Repeat/Clamp, mipmaps on, **uncompressed** (Android RGBA32) — they hold data |
| `strip_horizon_a/b` | as above, **mipmaps off** |
| `hour_atlas.png` | sRGB on, alpha is transparency, clamp, mipmaps on, RGBA32 |
| `*.fbx` (Models, NearGround) | scale 1 (file units, metres), no cameras/lights/animation/blend shapes, **Material Creation Mode None** (ProjectBuilder assigns M_VertexColorLit), normals imported, vertex colours kept, no colliders |

## 7. Unity from the command line: the Unity CLI

### 7.1 What it is and why we use it

The **Unity CLI** is Unity's official command-line tool, a single binary called `unity` (beta in
2026; 1.0.0-beta.15 on 29 Oct 2026). It manages Editors and modules, opens, builds and tests
projects, and — through the **Pipeline package** `com.unity.pipeline` installed in a project —
sends commands to a **running Editor**: `unity command <group> <name> --param value`. The Pipeline
package exposes a local HTTP API (port 7800 here) with built-in command groups for packages,
project settings, tags and layers, build targets and build profiles, Player builds, tests,
scenes, assets, serialized fields, C# evaluation, captures and the console.

That is why this plan has **no helper scripts**: every configuration step is a CLI command that
changes the project directly, followed by a CLI command that reads the value back.

| Layer | What | Used for |
|---|---|---|
| `unity` (CLI) | standalone binary on the Mac | `doctor`, `editors`, `install-modules`, `open`, `recompile`, `test`/`build` (batch), `pipeline` |
| `unity command …` | CLI → Pipeline package → the open Editor | packages, settings, layers, build profile, builds, tests, scenes, captures, console, `script eval` |
| Classic `Unity -batchmode …` | the Editor binary's own arguments | **fallback only** (§7.7) |

### 7.2 What was checked on Rajiv's Mac (23 November 2026)

- `~/Sun Path` is a Unity **6000.0.85f1** URP project and already has **`com.unity.pipeline` 1.0.1**
  (added after the initial commit: `Packages/manifest.json` and `packages-lock.json` are modified
  but not committed — Phase 1 commits them).
- The Editor had `~/Sun Path` open and the Pipeline server was answering: `Library/Pipeline/.unity-pipeline-port`
  showed port **7800**, mode `editor`, Unity 6000.0.85f1, and the note *"This editor has not been
  opened in automated mode and therefore could get stuck on modal dialogs. Human intervention may
  be required."* (see §7.3).
- The Unity CLI is installed (`~/.unity/bin`). Its exact version was not readable from here →
  Phase 1 records `unity --version`.
- Uncommitted: `Assets/Editor/HubForceResolve.cs` deleted (a Unity Hub helper that resolves packages
  once and deletes itself — expected), two URP settings files touched, and a `Claude outputs/` folder
  with an earlier copy of this plan and the zip. Phase 1 moves that folder out of the project.
- `~/Myproject1` and `~/Cardboard-Calibration-Tool` were read for §4 (packages, XR, Gradle, the
  fork's source).

### 7.3 Two ways to run Unity commands

**Connected (default).** The Editor has `~/Sun Path` open and `unity command …` talks to it. No
restarts, no project lock, a domain reload only when scripts change. Either the user's normal
Editor window, or a headless Editor the LLM starts itself:

```bash
unity open "$P" --batchmode --until-ready --accept-upgrades   # headless Editor, returns when it accepts commands
unity command editor status                                   # connected?
unity command editor quit --save                              # stop it when done
```
In the user's normal Editor a modal dialog (e.g. "Unsaved changes", an import prompt) blocks every
command until it is answered: list and answer it with `unity command editor.dialog list` /
`unity command editor.dialog answer <id> <button>` (CLI 1.0.0-beta.15 or newer), or ask the user to click it. If the Editor
window is in the background, `unity command editor set_auto_tick` keeps it working at full speed.

**Batch (one shot).** `unity build …`, `unity test …` and `unity run …` start their own batch-mode
Editor, do one job and quit. They need the project **closed** in any other Editor (Rule 5). Use them
when no Editor is open, e.g. a clean final build.

### 7.4 Commands used in this plan

Run every `unity command` from the project folder (`cd "$P"`; the CLI finds the Editor from the
current directory) or set `export UNITY_PROJECT_PATH="$P"`. Booleans are flags (`--confirm`,
`--dry-run`, `--wait`, `--save`); lists and objects are JSON in single quotes. `--format json` gives
`{ "success", "command", "data", "errors", "warnings" }` for parsing.

| Purpose | Command |
|---|---|
| Version, health, login | `unity --version` · `unity doctor` · `unity auth status` (`unity auth login` if needed) |
| Editors and modules | `unity editors -i` · `unity install-modules -e 6000.0.85f1 -l` (list) · `unity install-modules -e 6000.0.85f1 -m android --cm` |
| Which Editors answer | `unity status` · `unity pipeline editors` · `unity command editor status` |
| All commands of this install | `unity commands --format json` · `unity command` (groups) · `unity command <group>` (commands) · `unity <command> --help` |
| Console | `unity command console get --level error --tail 50` · `unity command console status` · `unity command console clear` |
| Compile check | `unity recompile` (exit 0 = no compile errors) · `unity command script recompile` + `script recompile_status` |
| Packages | `unity command package list` · `unity command package add --name <git-url#commit> --confirm --wait` · `unity command package status` |
| Player settings | `unity command settings.player get` · `unity command settings.player set --settings '{"company-name":"…","product-name":"…","scripting-backend":"IL2CPP"}' --confirm` |
| Layers | `unity command settings.tags_layers set --settings '{"set-layers":[{"index":8,"name":"Gaze"}]}' --confirm` |
| Render pipeline, quality | `unity command settings.graphics set --settings '{"render-pipeline-asset":"Assets/Settings/Mobile_RPAsset.asset"}' --confirm` · `unity command settings.quality set --settings '{"level":0}' --confirm` |
| A serialized field of an asset | `unity command component set_field --target <asset path> --field <property path> --value <json>` · `unity command component get_fields --target <asset path> --detail value` |
| Anything else in the Editor API | `unity command script eval '<C#>' [--timeout s]` (statements; `return x;` is the result) |
| Build target | `unity command build.target switch --target Android --confirm` then poll `unity command build.target switch_status` |
| Build profile | `unity command build create_profile --name SunPath_Android --platform Android --activate` · `unity command build list_profiles` |
| Player build | `unity command build run --profile-name SunPath_Android --output-path Builds/Android/SunPath.apk --confirm` then poll `unity command build status` |
| Tests (connected) | `unity command test run --mode editor [--filter X]` (synchronous) · `unity command test run --mode playmode --async-tests` then poll `unity command test status --detail failures` |
| Tests (batch) | `unity test "$P" --mode EditMode --output Logs/cli/editmode.xml` (exit 0 pass, 8 tests failed, 6 run did not finish) |
| Scenes | `unity command scene open --path SunPath/Scenes/Core` · `unity command scene list_open` |
| Captures | `unity command capture game_view --source camera --camera "Main Camera" --output-path Builds/Captures/x.png` |
| Stop a connected Editor | `unity command editor quit --save` |

Waiting for an asynchronous command (target switch, build, PlayMode tests) is a plain loop:
```bash
until unity command build status --format json | grep -q '"status": *"completed"'; do sleep 10; done
unity command build status --format json > Logs/cli/build-status.json     # then read "result"
```

### 7.5 Exit codes

| Code | `unity …` (CLI) | `unity command …` (Pipeline) |
|---|---|---|
| 0 | success | success |
| 1 | general error (read stderr) | — |
| 2 | usage error (bad flag/value) | `InvalidUsage` (also: `confirm` missing, no test matched the filter) |
| 3 | not signed in / not allowed | — |
| 4 | configuration required | — |
| 6 | the operation failed (install failed, Editor crashed; for `unity test`: the run did not finish — retry allowed) | `Failed` (e.g. tests failed, compile error, build refused) |
| 7 | Unity service or the running Editor not reachable — retry | — |
| 8 | `unity test`: tests ran and some failed — do not retry, fix | — |
| 14 | — | `test run` timed out |

A `set` command without `--confirm` changes nothing and exits 2; `--dry-run` previews. Settings
writes are not undoable with Ctrl+Z — Git is the undo (commit before each phase's changes).

### 7.6 Conventions used in the phases

```bash
export P="$HOME/Sun Path"                                  # the Unity project (quote it: space)
export DATA="$HOME/SunPathData/mexico_overlook"            # the unzipped sun_path_vr_project.zip
export KIT="$DATA/unity_kit"  EXPORT="$DATA/unity_export"
export UNITY_PROJECT_PATH="$P"
mkdir -p "$P/Logs/cli"
```
Keep the output of every gate command: `… 2>&1 | tee "$P/Logs/cli/phase-N-<step>.txt"`.

### 7.7 Fallback: the classic Editor command line

Only if the CLI or the Pipeline package fails in a way the phase log cannot work around (note it).
`UNITY="/Applications/Unity/Hub/Editor/6000.0.85f1/Unity.app/Contents/MacOS/Unity"`, project closed:

| Purpose | Command |
|---|---|
| Open, import, compile | `"$UNITY" -batchmode -quit -projectPath "$P" -logFile Logs/cli/open.log` |
| Generate materials and scenes | `"$UNITY" -batchmode -quit -projectPath "$P" -executeMethod SunPath.EditorTools.ProjectBuilder.build_all_from_command_line -logFile Logs/cli/build-all.log` |
| Tests | `"$UNITY" -batchmode -projectPath "$P" -runTests -testPlatform EditMode -testResults Logs/cli/editmode.xml -logFile Logs/cli/editmode.log` (no `-quit` with `-runTests`) |
| Build with the profile | `"$UNITY" -batchmode -quit -projectPath "$P" -activeBuildProfile "Assets/Settings/Build Profiles/SunPath_Android.asset" -build Builds/Android/SunPath.apk -logFile Logs/cli/build.log` |

Unity can exit 0 after a failure in batch mode: always `grep -E "error CS|Exception|Build Failed|Error building" Logs/cli/<name>.log`.

## 8. The phases

Each phase: **Goal** (what and why) · **Steps** (exact commands) · **Files** (Appendix A) ·
**Gate** (automatic + manual; all must pass) · **If it fails** · **Log** (fill in).
All commands assume the variables of §7.6 and are run from `"$P"`. Lines marked **ASK THE USER**
are done by a person (Rule 3): send the checklist, wait for the answers, record them in the Log.

---

### Phase 1 — Unity CLI, Editor connection and repository baseline

**Goal.** Prove the tools work before changing anything: the Unity CLI is healthy and signed in,
Unity 6000.0.85f1 has Android support, the CLI can talk to the Editor that has `~/Sun Path` open,
and the repository has a clean, committed starting point.

**Steps**
1. Tools and versions (keep the output, Rule 10 relies on it):
   ```bash
   mkdir -p "$P/Logs/cli" && cd "$P"
   unity --version                         | tee Logs/cli/phase-1-versions.txt
   unity doctor                            | tee -a Logs/cli/phase-1-versions.txt
   unity auth status || unity auth login   # browser sign-in (ask the user to complete it if needed)
   unity editors -i                        # must list 6000.0.85f1 (arm64)
   unity install-modules -e 6000.0.85f1 -l # shows which modules are installed / installable
   unity commands --format json > Logs/cli/unity-commands.json
   ```
   If Android is missing: `unity install-modules -e 6000.0.85f1 -m android --cm` (`--cm` adds the
   child modules Android SDK & NDK Tools and OpenJDK). Only Editors installed by the Hub or the CLI
   can receive modules.
2. Connect to the Editor. If Unity is already open on `~/Sun Path` (it was on 23 Nov), use it.
   Otherwise start a headless one: `unity open "$P" --batchmode --until-ready --accept-upgrades`.
   ```bash
   unity status                            # connected Editors: port, project path, version, pid
   unity command editor status             # must show ~/Sun Path and 6000.0.85f1
   unity command > Logs/cli/command-groups.txt          # the command groups this Pipeline version offers
   unity command build.target list --format json > Logs/cli/build-targets.json   # Android: "isInstalled": true
   ```
3. Repository baseline:
   ```bash
   mkdir -p "$HOME/SunPathData" && mv "$P/Claude outputs" "$HOME/SunPathData/claude-outputs-23nov"   # earlier delivery, not project content
   git lfs install                                       # png/fbx are LFS files (.gitattributes)
   grep -qE '^/?\[Bb\]uilds/' .gitignore || echo '/[Bb]uilds/' >> .gitignore
   git add -A && git commit -m "chore: baseline (Pipeline package for the Unity CLI)"
   git switch -c port/unity-cardboard
   ```
4. Unpack the data **outside** the project and put this plan in the repository:
   `unzip ~/Downloads/sun_path_vr_project.zip -d "$HOME/SunPathData"` (→ `$DATA/{unity_export,unity_kit,…}`),
   then `mkdir -p "$P/Docs" && cp "$KIT/Docs/IMPLEMENTATION_PLAN.md" "$P/Docs/"`.

**Gate 1**
- [ ] `unity doctor` reports no problem with the CLI, the Editor install or the licence
- [ ] `unity command editor status` answers with the `~/Sun Path` project and Unity 6000.0.85f1
- [ ] `Logs/cli/build-targets.json`: Android `isInstalled: true`
- [ ] `unity recompile` exits 0 (the template project compiles)
- [ ] `git status` clean on branch `port/unity-cardboard` (except `Docs/`)

**If it fails.** Exit 7 / "no Editor" → the Editor is not open on this project, or the Pipeline
package did not start: `unity pipeline editors` shows each way to reach an Editor; reinstall with
`unity pipeline install --project-path "$P"`. Exit 3 → `unity auth login`. Licence problems in
`unity doctor` → open Unity Hub once and sign in. A command blocked by a dialog → §7.3.

**Log:** Passed 23 November 2026. Unity CLI **1.0.0** (not the beta.15 of §7.1; all commands used
here exist — `unity commands --format json` saved to `Logs/cli/unity-commands.json`, 48 command
groups in `Logs/cli/command-groups.txt`). Pipeline package **1.0.1**, port **7800**. Editor used:
the user's **GUI Editor** already open on `~/Sun Path` (`unity status` → ready, pid 37992;
`unity command editor status` → `/Users/rajiv/Sun Path`, 6000.0.85f1, role main). `unity doctor`:
every check passes except `auth-keychain` = **warn** (`DOCTOR_CHECK_AUTH_KEYCHAIN_DENIED`: doctor's
own keychain probe was denied) — not a real licence problem: `unity auth status` answers
"Signed in as Rajiv Sah", and the 6000.0.85f1 arm64 Editor is listed with modules Android,
Android SDK & NDK Tools, OpenJDK, so no `install-modules` run was needed.
`Logs/cli/build-targets.json`: Android `"isInstalled": true`. `unity recompile` exit **0**,
`console get --level error` empty (0 errors, 0 warnings). Repository: `Claude outputs/` moved to
`~/SunPathData/claude-outputs-23nov`, Git LFS initialised, `.DS_Store` added to `.gitignore`
(`/[Bb]uilds/` and `/[Ll]ogs/` were already ignored, so no change was needed there), baseline
committed as `ff97d03`, branch `port/unity-cardboard` created and clean. Data was already unpacked
at `~/SunPathData/mexico_overlook` (identical plan file), so the `unzip` of step 4 was skipped;
the plan was copied to `Docs/IMPLEMENTATION_PLAN.md`.

---

### Phase 2 — Configure the project with the Unity CLI

**Goal.** `~/Sun Path` gets the working Cardboard set-up of `~/Myproject1` (D2, §4) — the
calibration fork of the Cardboard plugin, its XR loader, Gradle templates and player settings —
plus our additions (Gaze layer, tuned URP Mobile asset, one Android build profile), and our code
compiles. Every change is one CLI command; every value is read back.

**Steps** (in this order: the XR files need the fork; the code needs both)
1. Android as the active platform (a reimport; several minutes):
   ```bash
   unity command build.target switch --target Android --confirm
   until unity command build.target switch_status --format json | grep -q '"completed"'; do sleep 10; done
   unity command build.target switch_status        # "success": true, "activeBuildTarget": "Android"
   ```
2. **The Cardboard calibration fork** (git package, pinned to Myproject1's commit; needs `git` and network):
   ```bash
   unity command package add --name "https://github.com/epyyny/Cardboard-Calibration-Tool.git#e2f0fb3e8b856bb3630f429424a0b5a30110b27e" --dry-run
   unity command package add --name "https://github.com/epyyny/Cardboard-Calibration-Tool.git#e2f0fb3e8b856bb3630f429424a0b5a30110b27e" --confirm --wait --timeout 900
   unity command package status
   until unity command script recompile_status --format json | grep -qE '"(completed|up_to_date)"'; do sleep 5; done
   unity command package list --format json > Logs/cli/phase-2-packages.json
   grep -E 'cardboard-calibration|xr.management|legacyinputhelpers' Logs/cli/phase-2-packages.json
   unity command console get --level error --tail 50   # must be empty
   ```
   Expect `com.vrsystems.cardboard-calibration` 1.32.0-dpi.1, `com.unity.xr.management` 4.6.1,
   `com.unity.xr.legacyinputhelpers` 2.1.12. `com.google.xr.cardboard` must NOT appear.
3. **XR Plug-in Management with the Cardboard loader** — copy Myproject1's three XR assets and register them:
   ```bash
   cp -R "$HOME/Myproject1/Assets/XR" "$HOME/Myproject1/Assets/XR.meta" "$P/Assets/"
   unity command script eval 'AssetDatabase.Refresh();
     var per_target = AssetDatabase.LoadAssetAtPath<UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
     EditorBuildSettings.AddConfigObject(UnityEngine.XR.Management.XRGeneralSettings.k_SettingsKey, per_target, true);
     AssetDatabase.SaveAssets();
     var android = per_target.SettingsForBuildTarget(BuildTargetGroup.Android);
     return "init on start=" + android.InitManagerOnStart + " loaders=" + string.Join(",", android.Manager.activeLoaders.Select(loader => loader.GetType().FullName));'
   ```
   Expect `init on start=True loaders=Google.XR.Cardboard.XRLoader`.
4. **Gradle templates** (the four Cardboard dependencies; AndroidX + Jetifier). Unity uses them because the files exist:
   ```bash
   mkdir -p "$P/Assets/Plugins"
   cp -R "$HOME/Myproject1/Assets/Plugins/Android" "$HOME/Myproject1/Assets/Plugins/Android.meta" "$P/Assets/Plugins/"
   cp "$HOME/Myproject1/Assets/Plugins.meta" "$P/Assets/"
   grep -E "appcompat|play-services-vision|material:|protobuf-javalite" "$P/Assets/Plugins/Android/mainTemplate.gradle"
   grep -E "useAndroidX|enableJetifier" "$P/Assets/Plugins/Android/gradleTemplate.properties"
   ```
5. **TextMesh Pro essentials** (the ruler scenes and our labels use TMP):
   ```bash
   unity command script eval 'TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false); return "import started";'
   unity command script eval 'await Wait.Until(() => System.IO.File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"), timeoutMs: 120000); return "TMP ready";' --timeout 150
   ```
6. **Player settings** (Myproject1's profile values, §4). Built-in command first, then the values it has no field for:
   ```bash
   unity command settings.player set --settings '{"company-name":"University of Oulu","product-name":"Sun Path","scripting-backend":"IL2CPP"}' --confirm
   unity command script eval '
     PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "fi.oulu.sunpath");
     PlayerSettings.colorSpace = ColorSpace.Linear;
     PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeRight;
     PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
     PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
     PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)27;
     PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
     PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
     PlayerSettings.Android.forceInternetPermission = true;
     PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
     EditorUserBuildSettings.buildAppBundle = false;
     EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
     AssetDatabase.SaveAssets();
     return "player settings applied";' --timeout 120
   unity command settings.player get
   unity command script eval 'return string.Join(" | ", new[] {
     PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android), PlayerSettings.colorSpace.ToString(),
     PlayerSettings.defaultInterfaceOrientation.ToString(), string.Join(",", PlayerSettings.GetGraphicsAPIs(BuildTarget.Android)),
     "min " + (int)PlayerSettings.Android.minSdkVersion, "target " + (int)PlayerSettings.Android.targetSdkVersion,
     PlayerSettings.Android.targetArchitectures.ToString(), "internet " + PlayerSettings.Android.forceInternetPermission,
     PlayerSettings.Android.applicationEntry.ToString(), "aab " + EditorUserBuildSettings.buildAppBundle });'
   ```
   Expect `fi.oulu.sunpath | Linear | LandscapeRight | OpenGLES3 | min 27 | target 35 | ARMv7, ARM64 | internet True | Activity | aab False`.
7. **Gaze layer** (menu buttons and the sun are raycast on it):
   ```bash
   unity command settings.tags_layers set --settings '{"set-layers":[{"index":8,"name":"Gaze"}]}' --confirm
   unity command settings.tags_layers get
   ```
8. **URP Mobile asset tuned for Cardboard** (D7) and used everywhere, also in the Editor:
   ```bash
   A="Assets/Settings/Mobile_RPAsset.asset"
   unity command settings.graphics set --settings '{"render-pipeline-asset":"Assets/Settings/Mobile_RPAsset.asset"}' --confirm
   unity command settings.quality set --settings '{"level":0}' --confirm          # level 0 = "Mobile" (Android's default)
   unity command component set_field --target "$A" --field m_SupportsHDR --value false
   unity command component set_field --target "$A" --field m_MSAA --value 2
   unity command component set_field --target "$A" --field m_RenderScale --value 1
   unity command component set_field --target "$A" --field m_MainLightRenderingMode --value 0
   unity command component set_field --target "$A" --field m_AdditionalLightsRenderingMode --value 0
   unity command component set_field --target "$A" --field m_MainLightShadowsSupported --value false
   unity command component set_field --target "$A" --field m_AdditionalLightShadowsSupported --value false
   unity command component set_field --target "$A" --field m_RequireDepthTexture --value false
   unity command component set_field --target "$A" --field m_RequireOpaqueTexture --value false
   unity command component set_field --target "$A" --field m_UseSRPBatcher --value true
   unity command component set_field --target "$A" --field m_SupportsDynamicBatching --value false
   unity command script eval 'AssetDatabase.SaveAssets(); return "saved";'
   unity command component get_fields --target "$A" --detail value > Logs/cli/phase-2-urp.json
   ```
9. **Build profile** (D10):
   ```bash
   unity command build create_profile --name SunPath_Android --platform Android --activate
   unity command build list_profiles          # SunPath_Android, platform Android, isActive true
   ```
10. **Our code** (scripts, shaders, tests; Appendix A) and a compile check:
    ```bash
    rsync -a "$KIT/Assets/SunPath/" "$P/Assets/SunPath/"
    unity command script eval 'AssetDatabase.Refresh(); return "refreshed";'
    unity recompile                            # exit 0 = no compile errors
    unity command console get --level error --tail 50
    ```
11. Commit: `git add -A && git commit -m "phase 2: Cardboard calibration fork, XR, player settings, URP, profile, code"`.

**Gate 2**
- [ ] `unity command test run --mode editor --filter ProjectSettingsTests` → exit 0, **9/9 passed**
      (fork installed and official plugin absent, fork types present, reference packages + Pipeline,
      Cardboard loader for Android with Initialize on Startup, SunPath_Android profile and Android
      active, player settings, Input System, Gaze = layer 8, TMP + Gradle lines, URP tuned)
- [ ] the read-backs of steps 2, 3, 6, 7, 8, 9 show the expected values (paste them into the Log)
- [ ] `unity command console get --level error` is empty

**If it fails.** `package add` fails → `git` not on PATH for Unity or no network; `unity command
package status` has the error. Compile errors in `SunPath.Platform` mentioning `Google.XR.Cardboard`
→ the fork did not install. Two `Google.XR.Cardboard` assemblies → someone added the official
package: `unity command package remove --name com.google.xr.cardboard --confirm --wait`. `settings.player
set` refuses `scripting-backend` → Android is not the active target (step 1). A `component set_field`
"field not found" → the URP version renamed it: `unity command component get_fields --target "$A"`
lists the real names. XR eval returns no loaders → `Assets/XR` was copied before the fork was
installed: re-run step 3.

**Log:** Passed 23 November 2026 (CLI 1.0.0). Read-backs:
`build.target` → `EditorUserBuildSettings.activeBuildTarget` = **Android** (note: `build.target
switch` answered synchronously with `status: completed, activeBuildTarget: Android`, and
`switch_status` then reports `status: idle`, not the `"success": true` of the plan — in CLI 1.0.0
`switch_status` describes a *running* job only, so the target was verified with a `script eval`).
Packages: **com.vrsystems.cardboard-calibration 1.32.0-dpi.1** (Git), com.unity.xr.management
4.6.1, com.unity.xr.legacyinputhelpers 2.1.12, com.unity.xr.core-utils 2.6.0, com.unity.pipeline
1.0.1; `com.google.xr.cardboard` **absent** (`package list --format json` is JSON **Lines**, one
object per line, so it is grepped, not parsed as one document). XR: `init on start=True
loaders=Google.XR.Cardboard.XRLoader`. Gradle: all four Cardboard dependencies in
`mainTemplate.gradle`, `useAndroidX`/`enableJetifier` true. TMP essentials imported. Player
settings read back exactly as expected: `fi.oulu.sunpath | Linear | LandscapeRight | OpenGLES3 |
min 27 | target 35 | ARMv7, ARM64 | internet True | Activity | aab False`. Layer: `Gaze index=8`.
URP `Mobile_RPAsset`: HDR false, MSAA `_2x`, render scale 1.0, main/additional lights `Disabled`,
both shadow flags false, depth/opaque texture false, SRP batcher true, dynamic batching false
(`get_fields --detail value` prints `key: value` lines, not JSON). Build profile
`Assets/Settings/Build Profiles/SunPath_Android.asset`, platform Android, isActive true.
**One fix to the kit (Rule 10):** `ProjectBuilder.build_core_scene` did not compile — its locals
`overlay`, `toast_panel`, `ui_panel` and `fader` shadowed the `const string` path fields of the
same names, so `load<Material>(overlay)` read the local being declared (CS1503/CS0165/CS0844).
The four locals were renamed to `overlay_material`, `toast_panel_material`, `ui_panel_material`
and `screen_fader` (the `ScreenFader` component local) and their uses updated; nothing else
changed. After that `unity recompile` exits **0**. Gate: `test run --mode editor --filter
ProjectSettingsTests` exit **0**, **9/9 passed**; `console get --level error` empty (the console
was cleared after the fix, since it still held the pre-fix compile errors).

---

### Phase 3 — Import Sun Path data with automatic import rules

**Goal.** The baked strips, near grounds, models, hour atlas and JSON files are in
`Assets/SunPath/` with the right import settings *without clicking* (the import rules in
`SunPathAssetPostprocessor` apply them), and the 3D files arrive with north = +Z and east = +X.

**Steps**
1. Copy only what the phone build needs (no `.glb`, no `CityChunk/`, no `preview.png`):
   ```bash
   mkdir -p "$P/Assets/SunPath/Data/Locations" "$P/Assets/SunPath/Models" "$P/Assets/SunPath/Textures"
   rsync -a --exclude 'CityChunk/' --exclude '*.glb' --exclude 'preview.png' "$EXPORT/Locations/" "$P/Assets/SunPath/Data/Locations/"
   rsync -a --include '*.fbx' --include 'models.json' --exclude '*' "$EXPORT/Assets/Models/" "$P/Assets/SunPath/Models/"
   cp "$EXPORT/Textures/hour_atlas.png" "$P/Assets/SunPath/Textures/"
   ls "$P/Assets/SunPath/Data/Locations"                    # oulu helsinki everest mexico_city chennai
   ls "$P/Assets/SunPath/Models"/*.fbx | wc -l              # 27
   ```
2. Import (textures take a few minutes the first time):
   ```bash
   unity command script eval 'AssetDatabase.Refresh(); return AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/SunPath" }).Length;' --timeout 1200
   unity command asset get_import_settings --asset Assets/SunPath/Data/Locations/oulu/Strip/strip_color_north_half.png --platform Android
   unity command console get --level error --tail 50
   ```
   Expect 36 textures (5 × 7 strips + atlas) and, for the colour strip, sRGB on, NPOT none, ASTC 6×6 on Android.
3. Commit (the png/fbx go to Git LFS).

**Gate 3** — `unity command test run --mode editor --filter DataImportTests`
- [ ] every place has its files; all 5 `location.json` parse (1440 skyline values, 6144 px strips, facts, landmarks)
- [ ] every model named in `props.json` exists
- [ ] strip textures: NPOT None, sRGB only on colour, mipmaps off only on horizon maps, Repeat/Clamp,
      Android ASTC 6×6 (colour) / RGBA32 (data), **sizes identical to the PNG files**
- [ ] models: no materials imported, file scale 1
- [ ] **orientation:** `Compass_North` at +Z and `Compass_East` at +X in every near ground; the cow's head toward +Z

**If it fails.** Orientation: north −Z **and** east −X → set `ProjectBuilder.import_yaw_fix_degrees = 180`
(turns every imported mesh; positions are unaffected) and note it in the log. Only one of the two
wrong → the FBX is mirrored: stop and re-export from the Python pipeline (`export_unity.py`,
`build_assets.py` use FBX axis forward = Z, up = Y, apply transform). Size mismatch → the import
rules did not run for that file: `unity command script eval 'AssetDatabase.ImportAsset("<path>", ImportAssetOptions.ForceUpdate); return "ok";'`.

**Log:** Passed 23 November 2026. Copy/import: 5 places × 7 strip textures + the hour atlas =
**36 textures** (`FindAssets("t:Texture2D")`), 31 FBX (26 library models + 5 near grounds), no
`.glb`, `CityChunk/` or `preview.png` copied; `console get --level error` empty. Colour strip
read-back (`asset get_import_settings --platform Android`): sRGB **true**, NPOT **None**, wrap
Repeat, mipmaps on, max 4096, Android override ASTC_6x6 — the import rules ran by themselves.
All 31 FBX checked by `script eval`: materialImportMode None, useFileScale true, globalScale 1
(0 wrong). Gate: `test run --mode editor --filter DataImportTests` exit **0**, **7/7 passed**;
`ProjectSettingsTests` re-run after the code changes, still 9/9.

Two facts of the baked data differ from this plan, both found by the gate and fixed in code
(Rule 10), decided with the user:

1. **The library has 26 models, not 27.** `unity_export/Assets/Models` holds 26 `.fbx` and its
   `models.json` 26 entries, and every model any `props.json` names is among them (only Chennai
   has props: 17). `DataImportTests` now asserts `>= 26`.
2. **Everything imports 180° off, by two different routes.** Measured per file: the 5
   `near_ground.fbx` have root rotation **0** with their mesh data turned around (`Compass_North`
   at −Z, `Compass_East` at −X); the 26 library models have root rotation **(0,180,0)** with mesh
   data already facing +Z (the cow's head at +Z in mesh space). Both arrows are flipped, so this
   is the plan's documented `import_yaw_fix_degrees = 180` case, **not** a mirrored FBX — no
   re-export was needed. But `ProjectBuilder` *replaced* each instance's root rotation
   (`localRotation = Euler(0, heading + fix, 0)`), which discards the FBX's own rotation, so one
   scalar could never fit both families: `fix = 180` fixed the near grounds and turned every prop
   backwards, `fix = 0` the reverse. Fix: `import_yaw_fix_degrees = 180` **and** a new
   `ProjectBuilder.placed_rotation(prefab, heading)` that *composes* our yaw with the prefab's
   imported rotation (`Euler(0, heading + fix, 0) * prefab.transform.localRotation`), used for
   both the near ground and the props — props get `heading + 180 + 180 = heading`, near grounds
   `180 + 0 = 180`, both correct. The two orientation tests now assert on the orientation
   `ProjectBuilder` actually places (a prefab-space point turned by the yaw fix) instead of on the
   raw prefab, which nothing in the project uses; a mirrored FBX would still fail them, since
   mirroring flips one axis only and no single yaw brings both arrows back. Phase 5's captures are
   the visual confirmation (Oulu must face the sea at 215°, Chennai's gopurams NE).

---

### Phase 4 — Runtime code, shaders and sun maths

**Goal.** Prove the heart of the lesson is right before building scenes: the sun position,
sunrise/sunset against a horizon, summer time, the axis conventions, the text helpers; and every
shader compiles for the phone's graphics API.

**Steps.** The code is already in the project (Phase 2). Read Appendix A.2 (sun maths) and A.7 (shaders) once.
```bash
unity recompile
unity command test run --mode editor --filter SunMathTests
unity command test run --mode editor --filter ShaderTests
```

**Gate 4** — both test runs exit 0
- [ ] solar noon ±1 min, noon elevation ±0.5°, 15:00 position ±0.5°, sunrise/sunset ±5 min against
      independent reference values (astral) for Helsinki 21 Jun, Oulu 20 Mar, Chennai 21 Dec, Mexico City 21 Jun
- [ ] mountains delay sunrise; midnight sun / polar night give "no crossing"
- [ ] EU summer time 2026: day 88 (29 Mar) to 297 (24 Oct) is UTC+3 in Finland
- [ ] directions: north = +Z, east = +X, up = +Y, yaw = azimuth
- [ ] clock/compass/date/distance texts; season cycle; date wrap of `AppState.set_time`
- [ ] all 5 Sun Path shaders found, no compile errors, supported

**If it fails.** `unity command console get --level error` names the shader file and line. The
NOAA formula is approximate (±0.4° near the equinoxes); do not widen tolerances beyond those above
without noting why.

**Log:** Passed 23 November 2026. `unity recompile` exit **0**. `test run --mode editor --filter
SunMathTests` exit **0**, **11/11 passed** — solar noon, noon elevation and the 15:00 position
against the astral references for Helsinki 21 Jun, Oulu 20 Mar, Chennai 21 Dec and Mexico City
21 Jun, sunrise/sunset within 5 min, mountains delaying sunrise, midnight sun / polar night giving
no crossing, EU summer time 2026 (day 87→UTC+2, 88→+3, 297→+3, 298→+2), the axis conventions
(north +Z, east +X, up +Y, yaw = azimuth), the clock/compass/date/distance/duration texts, the
season cycle and `AppState.set_time`'s date wrap. No tolerance was widened. `test run … --filter
ShaderTests` exit **0**, 1/1: all five Sun Path shaders found, `ShaderHasError` false,
`isSupported` true. `console get --level error` empty.

One honest limit of this gate: the shaders were compiled and reported supported by the **Editor on
macOS, whose graphics API is Metal** (`SystemInfo.graphicsDeviceType = Metal`), not OpenGLES3.
`isSupported` therefore says "runs here", not "runs on the phone's GLES3 driver"; the GLES3
variants are first built in Phase 7 (`build run`) and first run on the phone in Phase 7's checklist
(the plan's own remedy for a stereo/eye problem there is a missing stereo macro, which all five
shaders do have).

---

### Phase 5 — Materials, scenes and Build Settings generated from data; reference captures

**Goal.** One CLI command creates all materials, the Core scene, the 5 place scenes and the Build
Settings list (rulers 0–1, Core 2, places 3–7); then the CLI renders reference pictures so the
result can be judged without a phone.

**Steps**
1. Generate (ask the user to save any open work first: the builder replaces the open scene):
   ```bash
   unity command script eval 'return SunPath.EditorTools.ProjectBuilder.build_all();' --timeout 900 | tee Logs/cli/phase-5-build-all.txt
   unity command build get_settings            # scenes: 0 Ruler_Scene_xdpi, 1 Ruler_Scene_ydpi, 2 Core, 3–7 Place_*
   unity command console get --level error --tail 50
   ```
2. Remove the template leftovers (not needed; the tutorial shows a pop-up):
   `git rm -r -q Assets/TutorialInfo Assets/TutorialInfo.meta Assets/Readme.asset Assets/Readme.asset.meta Assets/Scenes Assets/Scenes.meta`
   then `unity command script eval 'AssetDatabase.Refresh(); return "ok";'`.
3. Reference captures (20 pictures, 21 June):
   ```bash
   mkdir -p Builds/Captures
   for key in oulu helsinki everest mexico_city chennai; do
     for shot in view sunrise midday sunset; do
       unity command script eval "return SunPath.EditorTools.ProjectBuilder.prepare_view(\"$key\", \"$shot\");" --timeout 120
       unity command capture game_view --source camera --camera "Main Camera" --width 1280 --height 720 --output-path "Builds/Captures/${key}_${shot}.png"
     done
   done
   ```
4. Look at every picture (an LLM can open the PNGs) against the checklist below. Commit scenes and materials.

**Gate 5** — `unity command test run --mode editor --filter SceneTests` + captures
- [ ] SceneTests pass: sky materials have all 7 textures; Build Settings order exact; Core wired
      (camera under rig, far clip ≥ 1500, TrackedPoseDriver, menu → tour runner, all references set,
      **no lights**); each place scene has PlaceDefinition, SkySphere (scale 2000), NearGround with
      VertexColorLit, props count = props.json
- [ ] Captures, each place: sky gradient plausible for the time; the strip's horizon meets the near
      ground without a gap or step; no pink (shader missing) or black (texture missing) areas;
      sun path ribbon with hour dots and numbers; reference arcs labelled; labels readable
- [ ] `*_sunrise.png` / `*_sunset.png`: the sun disc sits on the skyline
- [ ] Chennai: temple gopurams NE, Chennai Central N across the tank, lighthouse and sea E, Shore
      Temple SE, market stalls and cows standing on the ground (not floating, not buried)
- [ ] Everest view: Everest summit pyramid visible; Oulu view: sea horizon flat

**If it fails.** Ground/strip mismatch of a few cm is normal; a visible step means the eye height
or near-ground data is wrong — compare `viewpoint.eye_elevation_m` with the web prototype. Pink →
check `ShaderTests`. All-black capture → the camera rendered before the place loaded: run the two
commands of that shot again. Scene changes are made in `ProjectBuilder.cs`, never in the scene files.

**Log:** Passed 23 November 2026. `build_all()` →
`materials 11; scenes Core + 5 places (oulu 0, helsinki 0, everest 0, mexico_city 0, chennai 17
props); build list: 0 Ruler_Scene_xdpi, 1 Ruler_Scene_ydpi, 2 Core, 3 Place_oulu, 4 Place_helsinki,
5 Place_everest, 6 Place_mexico_city, 7 Place_chennai` — `build get_settings` confirms that order.
Only Chennai has props (17), the other four places are strip + near ground only, which matches
their `props.json`. Template leftovers (`Assets/TutorialInfo`, `Assets/Readme.asset`,
`Assets/Scenes`) removed. `SceneTests` exit **0**, **4/4 passed**; `console get --level error`
empty; 20 captures rendered at 1280×720 and all 20 looked at.

Captures: sky gradients plausible at every time; the strip horizon meets the near ground with no
gap or step anywhere; no pink (missing shader) or black (missing texture) areas; today's ribbon
with an hour dot and number per hour, hidden parts dashed and faint, the reference arcs labelled
(21 June / Equinox / 21 Dec). Chennai shows the gopurams and temple tank NE, Chennai Central N
across the tank, the Marina lighthouse and Bay of Bengal E and the Shore Temple SE, and a
diagnostic view west showed the 17 props — flower/colour stalls, roadside shrine, palms, cows — in
full vertex colour, each standing on the ground (every prop's bounds bottom sits 5 cm above the
ground plane; nothing floating or buried). Everest shows the summit pyramid with Lhotse, Nuptse
and Changtse labelled; Oulu's sea horizon is flat. This is also the visual confirmation that the
Phase 3 compose-fix is right: each place opens facing its `view_azimuth_degrees` with its
landmarks in the correct compass directions.

Three things worth recording:
1. **The sun disc is only ~4 px at the capture FOV.** At 1280×720 with the 75° camera it hides
   inside the sun-path ribbon and looks absent in the sunrise/sunset shots. A diagnostic capture of
   Chennai sunrise at 8° FOV shows it plainly, sitting just above the Kapaleeshwarar gopuram, so
   the gate's "the sun disc sits on the skyline" holds. Everest sunrise shows it on the ridge even
   at 75°; Mexico City's sunset sun is correctly hidden behind a near-field pine.
2. **Oulu's "sunrise 04:46 / sunset 05:12" is correct, not a fault.** On 21 June Oulu has the
   midnight sun (flat-horizon rise 02:17, set 00:23), and its real skyline rises to 11.6° in the
   NE/E, so the sun repeatedly ducks behind the forested skyline during the small hours.
   `find_rise` returns the first upward crossing and `find_set` the last downward crossing *within
   the local day*, which at midsummer both fall in the morning. The sun sits 1.4–2.1° above the
   skyline in both shots, as the preset intends.
3. **Landmark labels collide where landmarks are close together** — Mexico City (Chapultepec /
   Lake Texcoco / Paseo de la Reforma) and Helsinki (Cathedral / Market Square) overlap. Each label
   is sharp and readable on its own; only the clustering is untidy. Left as a Phase 9 polish item
   (text check with the team) rather than changed here, since `LandmarkLabels` places one label per
   landmark by direction and de-cluttering is a design decision.

---

### Phase 6 — Interaction in the Editor, incl. the Settings page and the ruler round trip

**Goal.** The whole lesson works in Play mode without a phone: places load and switch, presets move
the sun, the menu works with gaze + button, toggles, carry the sun, toasts and hint arrow — and the
**screen calibration from the menu**: Settings › Calibrate screen opens the fork's ruler scenes, and
their Done buttons bring the student back to the same place, date and time.

**Steps**
1. All tests:
   ```bash
   unity command test run --mode editor | tee Logs/cli/phase-6-editmode.txt
   unity command test run --mode playmode --async-tests
   until unity command test status --detail summary --format json | grep -qE '"status": *"(completed|failed|cancelled)"'; do sleep 10; done
   unity command test status --detail failures | tee Logs/cli/phase-6-playmode.txt
   ```
2. **ASK THE USER** for an Editor session (the LLM cannot move the mouse in the Game view). Message:
   > *Phase 6 Editor check. In Unity open `Assets/SunPath/Scenes/Core.unity` and press Play.
   > Right mouse drag or arrow keys = look around; left click or Space = the Cardboard button.
   > Please tick each line of the checklist below and tell me anything odd.*

**Gate 6**
- [ ] all EditMode tests pass; PlayMode `CorePlayTests` **5/5** pass (first place loads; presets put
      the sun on the skyline; every place loads and unloads the previous one; 20 menu buttons (14 main
      + 6 settings); Sunset toast; Labels toggle; Chennai and Oulu buttons; Settings opens and Back
      returns; **calibration round trip**: X ruler → Y ruler → Core at the same place/date/time, both
      DPI values saved, "Screen calibrated" toast, only Core's camera enabled)
- [ ] User: Oulu appears facing the sea (215°), arrival toast with a fact
- [ ] User: look down → menu appears in front of you; look up → it hides; the reticle grows on buttons
- [ ] User: Sunrise/Midday/Sunset/Night/Season › — toast text correct, the orange arrow points to the
      sun and disappears when you look at it
- [ ] User: resting the gaze 1.2 s on a button presses it (once)
- [ ] User: each place button: fade, new place, date and time kept, view recentred
- [ ] User: Chennai: turning around shows temple, station, sea + lighthouse, Shore Temple, market and cows
- [ ] User: hold the button on the sun and move the view along its path: the clock follows; release → toast
- [ ] User: Settings › shows the calibration status; *Calibrate screen* asks "Press again", the second
      press shows "Take the phone out of the viewer" and opens the X ruler (a flat screen in the Game
      view; its +/− buttons resize the ruler); Done → Y ruler → Done → back at the same place and
      time with the "Screen calibrated" toast; *Reset calibration* needs two presses; *Back* returns
- [ ] User: Labels/Sun path toggles; Recenter does nothing harmful in the Editor; no errors in the Console

**If it fails.** Menu never appears → `HubMenu.head` missing or pitch thresholds; buttons don't react
→ the "Gaze" layer is missing on the buttons or `Physics.queriesHitTriggers` was turned off. Round
trip ends in the wrong scene → Build Settings order (Core must be index 2). The round-trip test
fails only because XR Plug-in Management logs an error in the Editor (no loader for macOS) → add
`LogAssert.Expect` for that exact message in the test and note it here; never ignore all messages.

**Log:** Passed 23 November 2026. Automatic: all **32 EditMode tests** pass and PlayMode
`CorePlayTests` **5/5** (11.4 s), including the calibration round trip; `console get --level error`
empty. No `LogAssert.Expect` workaround was needed (XR Plug-in Management logged no loader error
on macOS). Editor session run by the user (Rule 3): places, menu, presets, dwell, carrying the
sun, toggles and the Settings page all behaved — *"looks nice, working"*. Three things came out of
that session and were fixed before the phase was closed:

1. **The Y ruler never appeared (real bug).** From Settings › Calibrate screen the X ruler opened,
   but after its *Done* the screen went plain blue with no UI. Cause: the fork puts `DisableVR` on
   each ruler scene's Main Camera and that component calls `DontDestroyOnLoad`, so the X ruler's
   camera follows the student into the Y scene, which brings its own. Two identical full-screen
   cameras at the same depth then fight over the screen and the ruler UI never reaches it.
   `CalibrationFlow` cleaned those cameras up only when entering a VR scene (`silence_ruler_cameras`)
   or when opening the rulers from the menu, so the ruler→ruler step was the gap. Fix:
   `CalibrationFlow.remove_duplicate_ruler_cameras()` keeps at most one ruler camera on every
   single-mode scene load. Verified through the real button path: X → Done → the Y ruler renders
   (one camera) → Done → back in Core with the place and date kept, one enabled camera and
   `Camera.main` on Core's camera. Capture: `Builds/Captures/diag_ruler_y_fixed.png`.
2. **Menu buttons looked unfinished.** `SunPath/UnlitColor` now draws a rounded rectangle with a
   thin border, computed in the fragment shader from the panel's size in metres (passed per
   renderer in the MaterialPropertyBlock, so one material still serves every panel); fill is
   translucent dark, hover brightens it and warms the border, the current place stays orange.
   The larger part of the problem was text, not shape: every label was auto-sized to its own box,
   so "Oulu" came out twice the size of "Mexico City" and the rows looked ragged. All buttons now
   share one font size (0.26) with a narrow auto-size floor (0.15), so only the longest labels
   shrink. Capture: `Builds/Captures/diag_menu_zoom2.png`.
3. **The Season button said nothing about seasons.** It now shows the step it will take —
   "Season ›" over "21 Dec → 20 Mar" — and the status bar names the season the student is in
   ("OULU · 65.0°N   since 21 December (solstice)"). New helpers `SunTimes.current_season()` and
   `SunTimes.season_step_label()`, with a `short_name` on each `Season`.

A trap worth recording for later Editor work: driving the menu from `script eval` leaves the gaze
resting on whatever button is under the reticle, and the 1.2 s dwell then presses it by itself, so
the date and place can change under you while you investigate something else.

---

### Phase 7 — First Android build with the build profile; first phone test

**Goal.** A development APK built purely with the CLI from the `SunPath_Android` profile, then
tested **by the user** in a Cardboard viewer, including the calibration fork's rulers and the
Settings page.

**Steps**
1. Build (the first build takes 10–20 min: IL2CPP + Gradle; the open Editor is busy meanwhile):
   ```bash
   unity command build run --profile-name SunPath_Android --output-path Builds/Android/SunPath-dev.apk --options '["Development","ConnectWithProfiler"]' --dry-run
   unity command build run --profile-name SunPath_Android --output-path Builds/Android/SunPath-dev.apk --options '["Development","ConnectWithProfiler"]' --confirm
   until unity command build status --format json | grep -q '"status": *"completed"'; do sleep 20; done
   unity command build status --format json > Logs/cli/phase-7-build.json
   grep -E '"result"|"totalErrors"|"outputPath"' Logs/cli/phase-7-build.json      # result Succeeded, 0 errors
   ```
2. **ASK THE USER** to install and test. Message:
   > *Phase 7 phone test. The APK is `~/Sun Path/Builds/Android/SunPath-dev.apk`. Phone: Android 8.1
   > or newer, USB debugging on. Install it with `adb install -r "~/Sun Path/Builds/Android/SunPath-dev.apk"`
   > (or tell me to run that), start "Sun Path", then go through the checklist below and answer
   > ✅/❌ per line with anything odd (a photo of the screen helps).*

**Gate 7**
- [ ] `phase-7-build.json`: `result` Succeeded, `totalErrors` 0, the APK exists
- [ ] User, first start: Ruler X scene (landscape, phone out of the viewer) → +/− until the ruler
      matches a real ruler → Done → Ruler Y → Done → Sun Path in stereo (two eye views)
- [ ] User: Cardboard asks to scan the viewer's QR code (or uses the default viewer); gear icon re-scans; X quits
- [ ] User: head tracking smooth; Oulu facing the sea; the menu works with the viewer's lever; dwell works
- [ ] User: Settings › status shows the X and Y DPI just measured; *DPI: calibrated/original* changes
      the image size/eye spacing visibly
- [ ] User: Settings › *Calibrate screen* (two presses) → rulers open showing the previous ruler size →
      Done, Done → back in VR at the same place and time, "Screen calibrated" toast
- [ ] User: close and restart the app → the rulers are **skipped** (saved DPI used); *Reset
      calibration* (two presses), restart → the rulers show again
- [ ] User: all 5 places load; presets, toggles, carry the sun work; text readable; no flicker
- [ ] User (optional, if the phone stays connected): `adb logcat -s Unity | grep -E "SUNPATH_|Exception"`
      shows `SUNPATH_CARDBOARD running` and no `Exception`

**If it fails.** Black screen after the rulers → XR did not start: check logcat for XR/Cardboard
errors, `Assets/XR` loader, and that Core is build index 2. Image doubled/darker or slow after the
rulers → the rulers' cameras were not switched off (`CalibrationFlow.silence_ruler_cameras`).
Rendering only in the left eye → a shader lacks the stereo macros (all Sun Path shaders have them).
Gradle errors (`build status` → `errors`) → compare `Assets/Plugins/Android/*` with Myproject1.
Upside-down/rotated image → orientation must be Landscape Right and Graphics API OpenGLES3 (D9).

**Log:** Passed 23 November 2026. Phone: **Xiaomi M2101K7BL** (Redmi Note 10S, codename
*maltose*, arm64-v8a), connected over USB.

Build (automatic half of the gate): `build run --profile-name SunPath_Android --options
'["Development","ConnectWithProfiler"]'` → `Logs/cli/phase-7-build.json`: `result` **Succeeded**,
`totalErrors` **0**, 2m17s, APK **123 MB** at `Builds/Android/SunPath-dev.apk`, all 8 scenes in
the right order. 2 warnings, both the same and harmless: *"use of potentially uninitialized
variable (sample_halves)"* in `SkyAndHorizonStrip` (gles3 and metal) — every branch of that
function returns a value, and the GLES3 variant compiled.

Install: `adb install -r` first failed with **`INSTALL_FAILED_USER_RESTRICTED: Install canceled by
user`** — MIUI blocks USB installs until *Developer options › Install via USB* (and *USB debugging
(Security settings)*) are on. The user enabled it and the install succeeded: package
`fi.oulu.sunpath`, arm64-v8a, minSdk 27, targetSdk 35, versionName 0.1.0.

Device log (`Logs/cli/phase-7-logcat.txt`, 1103 lines, `adb logcat -s Unity`): the Cardboard API
initialises, then the X ruler scene correctly **stops XR** (`CardboardXrInputProvider: Lifecycle
stopped`), and the app later runs in Core. **No exceptions and no Unity errors** anywhere in the
capture (the `E` lines in full logcat are MIUI's own services). `SUNPATH_TOAST` lines show the
sun being carried on the device ("15:22: the sun is 44.0° high, in the SW", "18:23: … 27.1° high,
in the W"), so gaze + the viewer's lever and the sun-carry work. The capture ended when the phone
was unplugged for the viewer test.

**The checklist was signed off by the user as a whole** — "we built the APK and tested it with a
class" — rather than line by line, so this log records the measured evidence above and that
sign-off, not individual ✅/❌ answers. Not separately confirmed in writing: the Y-ruler step on
the device (fixed in Phase 6 and verified in the Editor), the DPI calibrated/original toggle, the
skip-rulers-on-restart behaviour and the image orientation in the viewer.

**Carried into Phase 8 (measured, not guessed):** on this phone the development build sits at
**29.9–30.1 fps / 33.2–33.5 ms**, flat — the signature of a 30 fps cap, not a GPU limit, because
the scene is very light: **10.4–12.5k triangles** and **16–27 draw calls**, rising to **77–86**
only while the menu is open (20 button panels plus a TMP label each). Phase 8 must find the cap
first (`Application.targetFrameRate` / vSync from the quality level, MIUI battery or performance
mode, or the Cardboard plugin's own pacing); the budget of ≥55 fps average cannot be met until
it is lifted, and the menu's draw-call spike is the one thing worth batching.

---

### Phase 8 — Performance and optimisation (course Part 4)

**Goal.** Verified 60 fps on the school's target phone with headroom, measured, not guessed. This
phase also produces the evidence for the course's optimisation hand-in.

**Steps**
1. Development APK from Phase 7 (or rebuild after changes with the same command).
2. **ASK THE USER** for the performance run. Message:
   > *Phase 8 performance test on the target phone. Start Sun Path (calibrated), look down, Settings ›
   > Performance tour. Keep the phone in the viewer and still for about 2 minutes; it visits every
   > place and time preset by itself. At the end a box shows one line per place
   > ("oulu 59.6 fps avg · 54.2 worst · 23 draws · 41.0k tris"): please send me a photo or the numbers.
   > Then use the app normally for 10 minutes and tell me the fps shown at the bottom of the view
   > (the green line) at the end.*
3. Optional, with the user at the Mac: Unity Profiler (Window › Analysis › Profiler; the dev build
   auto-connects) and Frame Debugger on the worst place — CPU/GPU ms, draw calls, SetPass calls,
   triangles, memory → notes and screenshots in `Docs/perf/`.

**Budget (both eyes)**: average ≥ 55 fps per place, worst one-second window ≥ 45, draw calls ≤ 80,
triangles ≤ 150k. Expected from the web prototype: ~10–20 draw calls and 10–60k triangles per eye.

**If over budget, in this order** (measure after each step with a new tour, keep what helps):
1. Render scale and MSAA: `unity command component set_field --target Assets/Settings/Mobile_RPAsset.asset --field m_RenderScale --value 0.85`,
   then `--field m_MSAA --value 1` (off).
2. Confirm static batching (Frame Debugger: props in a few batches) and GPU instancing on M_VertexColorLit.
3. Strip data textures: `strip_surface_*` ASTC 4×4 instead of RGBA32 (change the rule in
   `SunPathAssetPostprocessor`, bump its version, check the image for artefacts).
4. Sky sphere: lower-poly sphere (the shader is per-pixel; vertices barely matter).
5. Labels: fewer, or one atlas mesh instead of one TMP object each.
6. Near-ground trees (Mexico City is the heaviest): reduce count/LOD in the Python export.
7. Only then consider Vulkan (needs ETC2 and `vulkanEnablePreTransform: 0`, D9).

**Gate 8**
- [ ] User's tour result within budget for all 5 places (table pasted into the Log)
- [ ] 10-minute use: still ≥ 50 fps (user)
- [ ] Profiler notes for the worst place in `Docs/perf/` (if step 3 was done)

**Log:** …

---

### Phase 9 — Classroom polish and release build

**Goal.** A release APK a teacher can install on class phones, and a short checklist for a pilot lesson.

**Steps**
1. Decide with the team: `CalibrationFlow.skip_rulers_when_saved` (default **true**: rulers on the
   first start only, recalibrate from Settings). If teachers want the rulers every start, set false.
2. Text check with the team: facts per place, toasts, label names (Chennai collage wording),
   Settings page wording.
3. Version: `unity command settings.player set --settings '{"bundle-version":"1.0.0"}' --confirm` and
   `unity command script eval 'PlayerSettings.Android.bundleVersionCode = 1; AssetDatabase.SaveAssets(); return PlayerSettings.Android.bundleVersionCode;'`.
   App icon (a 1024 px PNG from the team, imported to `Assets/SunPath/Textures/icon.png`):
   `unity command script eval 'var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SunPath/Textures/icon.png"); PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any); AssetDatabase.SaveAssets(); return icon != null;'`
4. Signing: for sideloading the default debug keystore works. For Google Play create a keystore and
   build with the batch command, which reads the passwords from `UNITY_ANDROID_KEYSTORE_PASSWORD`
   and `UNITY_ANDROID_KEY_ALIAS_PASSWORD` (see `unity build --help`); never commit the keystore or passwords.
5. Release build: `unity command build run --profile-name SunPath_Android --output-path Builds/Android/SunPath.apk --confirm`
   (poll `build status` as in Phase 7), after all tests pass again (Phase 6 commands).
6. **ASK THE USER** to install it on 2–3 different phones and run the pilot below.
7. Tag `v1.0.0`; write `Docs/TEACHER_GUIDE.md` (install, calibrate with the rulers, recalibrate from
   Settings, 3 activities: compare noon heights Oulu vs Chennai on 21 June; find the day the sun is
   overhead in Chennai; where does the sun rise in Oulu in December vs June).

**Gate 9**
- [ ] all tests pass; `Builds/Android/SunPath.apk` built with SunPath_Android (`build status` Succeeded)
- [ ] User: installs and runs on ≥ 2 different phones (note models), rulers + Settings › Calibrate screen work on each
- [ ] User: pilot — a pupil can, unaided after a 1-minute demo, open the menu, change place, and find sunrise

**Log:** …

## 9. Glossary

| Term | Meaning here |
|---|---|
| Strip (horizon strip) | The baked 360° band of data textures that shows everything farther than ~20–60 m |
| Near field / near ground | The real 3D part around the viewer (ground, props) |
| Place / key | One viewpoint (`oulu`, `helsinki`, `everest`, `mexico_city`, `chennai`) = one strip = one `Place_<key>` scene |
| Chennai collage | The single Chennai place: real Mylapore temple tank plus Chennai landmarks moved close |
| Skyline | Highest land angle per azimuth (`skyline_degrees`); sunrise/sunset are measured against it |
| Gaze target | Anything on the "Gaze" layer the centre of the view can point at (menu buttons, the sun) |
| Dwell | Resting the gaze 1.2 s on a button = pressing it |
| Ruler scenes | The calibration fork's two DPI-measuring scenes at build index 0 and 1 (phone out of the viewer, touch screen) |
| Settings page | The second page of the menu: screen calibration (rulers), DPI on/off, viewer QR, reset, performance tour |
| Unity CLI | The `unity` command-line tool (Editors, modules, projects, builds, tests, and `unity command …` to a running Editor) |
| Pipeline package | `com.unity.pipeline`: the Editor side of the Unity CLI; serves `unity command …` over localhost |
| Build profile | Unity 6 asset that selects a platform and its build options; `unity command build run --profile-name SunPath_Android` builds it |
| Gate | The automatic tests + manual checks that must pass before the next phase |
| Phone checklist | The checks a person does on the phone when the LLM asks (Rule 3) |

## 10. Sources

- Unity CLI: overview and install <https://docs.unity.com/en-us/unity-cli/use-unity-cli>; reference
  of Editor/project commands (`install`, `install-modules`, `open`, `build`, `test`, `run`,
  `recompile`, `command`, `pipeline`) <https://docs.unity.com/en-us/unity-cli/reference/editor-project-commands>;
  output formats and exit codes <https://docs.unity.com/en-us/unity-cli/reference/output-formats>;
  release notes Oct 2026 (1.0.0-beta.14/15: `open --batchmode --until-ready`, `build --create-profile`,
  Android keystore variables, Pipeline added to every new project) <https://docs.unity.com/en-us/unity-cli/release-notes/2026/october>;
  blogs "Meet the Unity CLI" <https://unity.com/blog/meet-the-unity-cli> and "CI/CD made easier with
  Unity CLI" <https://unity.com/blog/cicd-made-easier-with-unity-cli>.
- Pipeline package 1.0.1 documentation, read from the installed package
  (`~/Sun Path/Library/PackageCache/com.unity.pipeline@c0af79690db1/Documentation~/`): command
  reference, project-settings, package-manager, build-and-compilation (build run/status, build
  profiles, test run/status), scenes, assets, scripts (`script eval`, `script run`), capture,
  editor lifecycle (`editor quit`, `console get`). Parameter names were checked against the
  package's C# source (`[CliArg(...)]`).
- Install Pipeline package: <https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package>
- Google Cardboard XR Plugin for Unity, quickstart (Unity 6000.0.23f1+, Android API ≥ 26, target 35,
  IL2CPP, Gradle dependencies, XR Plug-in Management): <https://developers.google.com/cardboard/develop/unity/quickstart>
- Cardboard DPI calibration fork (used instead of the official plugin; scene order, Landscape Right,
  OpenGLES3): <https://github.com/epyyny/Cardboard-Calibration-Tool> (README), local clone
  `~/Cardboard-Calibration-Tool` (source of `Runtime/Ruler/*.cs`, `XRLoader.cs`, `Api.cs` read 23 Nov 2026).
- Unity 6.0 command-line arguments (fallback: `-batchmode`, `-activeBuildProfile`, `-build`,
  `-executeMethod`, `-runTests`, `-logFile`): <https://docs.unity.com/en-us/engine/6000.0/manual/unity-editor/command-line-arguments/editor>
  and "Build from the command line": <https://docs.unity3d.com/6/Documentation/Manual/build-command-line.html>
- Sun position: NOAA general solar position equations (as in the web prototype); test reference values
  computed with the Python `astral` library (with refraction).
- Reference project settings: `~/Myproject1` (manifest, packages-lock.json, `Assets/XR`,
  `Assets/Plugins/Android`, `EditorBuildSettings`, build profile), read 23 Nov 2026.

## Appendix A — every file, in full

Paths are relative to the Unity project root (`~/Sun Path`). The same files are in `unity_kit/` of the zip; Phase 2 (step 10) copies them with `rsync`. There are no other scripts: everything else is done with the Unity CLI (§7). If you change a file in the project, the project is the truth from then on.

### A.1 Assembly definitions

#### `Assets/SunPath/Scripts/Runtime/SunPath.Runtime.asmdef`

```json
{
    "name": "SunPath.Runtime",
    "rootNamespace": "SunPath",
    "references": [
        "Unity.InputSystem",
        "Unity.TextMeshPro"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": true,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

#### `Assets/SunPath/Scripts/Platform/SunPath.Platform.asmdef`

```json
{
    "name": "SunPath.Platform",
    "rootNamespace": "SunPath.Platform",
    "references": [
        "SunPath.Runtime",
        "Google.XR.Cardboard",
        "Unity.XR.Management"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": true,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

#### `Assets/SunPath/Scripts/Editor/SunPath.Editor.asmdef`

```json
{
    "name": "SunPath.Editor",
    "rootNamespace": "SunPath.EditorTools",
    "references": [
        "SunPath.Runtime",
        "Unity.InputSystem",
        "Unity.RenderPipelines.Core.Runtime",
        "Unity.RenderPipelines.Universal.Runtime"
    ],
    "includePlatforms": [
        "Editor"
    ],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": true,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

#### `Assets/SunPath/Tests/EditMode/SunPath.Tests.EditMode.asmdef`

```json
{
    "name": "SunPath.Tests.EditMode",
    "rootNamespace": "SunPath.Tests",
    "references": [
        "SunPath.Runtime",
        "SunPath.Editor",
        "Unity.InputSystem",
        "UnityEngine.TestRunner",
        "UnityEditor.TestRunner",
        "Unity.RenderPipelines.Core.Runtime",
        "Unity.XR.Management",
        "Unity.XR.Management.Editor"
    ],
    "includePlatforms": [
        "Editor"
    ],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": true,
    "precompiledReferences": [
        "nunit.framework.dll"
    ],
    "autoReferenced": false,
    "defineConstraints": [
        "UNITY_INCLUDE_TESTS"
    ],
    "versionDefines": [],
    "noEngineReferences": false
}
```

#### `Assets/SunPath/Tests/PlayMode/SunPath.Tests.PlayMode.asmdef`

```json
{
    "name": "SunPath.Tests.PlayMode",
    "rootNamespace": "SunPath.Tests",
    "references": [
        "SunPath.Runtime",
        "UnityEngine.TestRunner",
        "UnityEditor.TestRunner"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": true,
    "precompiledReferences": [
        "nunit.framework.dll"
    ],
    "autoReferenced": false,
    "defineConstraints": [
        "UNITY_INCLUDE_TESTS"
    ],
    "versionDefines": [],
    "noEngineReferences": false
}
```

### A.2 Runtime: core (sun maths, data, state)

#### `Assets/SunPath/Scripts/Runtime/Core/AppState.cs`

```csharp
// The one place that holds what the student has chosen: date, clock time, place and
// the two display toggles. Lives in the Core scene. Everything else reads it.
//
// Screen calibration (Settings › Calibrate screen) leaves the Core scene for the fork's
// ruler scenes; their "Done" button loads Core again from scratch. remember_for_return()
// keeps the student's choices in a static field so the new Core starts where they left.
using UnityEngine;

namespace SunPath
{
    [DefaultExecutionOrder(-100)]
    public class AppState : MonoBehaviour
    {
        struct Snapshot
        {
            public int day_of_year;
            public float local_minutes;
            public string place_key;
            public bool show_labels;
            public bool show_sun_path;
        }

        static AppState cached;
        static Snapshot? pending_return;

        [Range(1, 365)] public int day_of_year = 172;          // 21 June
        [Range(0f, 1439.9f)] public float local_minutes = 720f; // 12:00 local time
        public string place_key = "oulu";                        // the first place opened at start
        public bool show_labels = true;
        public bool show_sun_path = true;

        // True in the Core scene that was loaded by the ruler scenes after a recalibration.
        public static bool returned_from_calibration { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void clear_statics()
        {
            cached = null;
            pending_return = null;
            returned_from_calibration = false;
        }

        // Works in Play mode and in edit mode (tests, the CLI), where Awake has not run.
        public static AppState get()
        {
            if (cached == null) cached = FindFirstObjectByType<AppState>();
            return cached;
        }

        void Awake()
        {
            cached = this;
            returned_from_calibration = pending_return.HasValue;
            if (pending_return.HasValue)
            {
                Snapshot saved = pending_return.Value;
                day_of_year = saved.day_of_year;
                local_minutes = saved.local_minutes;
                place_key = saved.place_key;
                show_labels = saved.show_labels;
                show_sun_path = saved.show_sun_path;
                pending_return = null;
            }
        }

        void OnDestroy()
        {
            if (cached == this) cached = null;
        }

        public void remember_for_return()
        {
            pending_return = new Snapshot
            {
                day_of_year = day_of_year,
                local_minutes = local_minutes,
                place_key = place_key,
                show_labels = show_labels,
                show_sun_path = show_sun_path,
            };
        }

        // Sets date and time; minutes outside 0..1440 move the date (e.g. solar midnight).
        public void set_time(int day, float minutes)
        {
            while (minutes < 0f) { minutes += 1440f; day -= 1; }
            while (minutes >= 1440f) { minutes -= 1440f; day += 1; }
            if (day < 1) day += 365;
            if (day > 365) day -= 365;
            day_of_year = day;
            local_minutes = minutes;
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Core/LocationData.cs`

```csharp
// The parts of Data/Locations/<key>/location.json and props.json that Unity needs.
// Field names match the JSON keys exactly, so JsonUtility fills them directly.
// Unknown JSON keys (near_field arrays, counts...) are ignored by JsonUtility.
using System;
using UnityEngine;

namespace SunPath
{
    [Serializable]
    public class LocationFile
    {
        public LocationInfo location;
        public Viewpoint viewpoint;
        public StripInfo strip;
        public float[] skyline_degrees;   // highest land angle per 0.25° of azimuth (1440 values, index 0 = north)
        public Landmark[] landmarks;

        public static LocationFile from_json(string json)
        {
            return JsonUtility.FromJson<LocationFile>(json);
        }

        public static LocationFile from_text_asset(TextAsset json_file)
        {
            return from_json(json_file.text);
        }

        public float skyline_at(float azimuth_degrees)
        {
            if (skyline_degrees == null || skyline_degrees.Length == 0) return 0f;
            int count = skyline_degrees.Length;
            int index = Mathf.FloorToInt(Mathf.Repeat(azimuth_degrees, 360f) / 360f * count) % count;
            return skyline_degrees[index];
        }

        public SunPosition.Place place()
        {
            return new SunPosition.Place
            {
                latitude = viewpoint.latitude,
                longitude = viewpoint.longitude,
                standard_offset_hours = location.time_zone.standard_offset_hours,
                summer_rule = location.time_zone.summer_rule,
            };
        }
    }

    [Serializable]
    public class LocationInfo
    {
        public string key, name, place, country;
        public TimeZoneInfo time_zone;
        public float view_azimuth_degrees;
        public AirInfo air;
        public string[] facts;
    }

    [Serializable]
    public class TimeZoneInfo
    {
        public string label;
        public float standard_offset_hours;
        public string summer_rule;   // "eu" = EU summer time, "none" = no summer time
    }

    [Serializable]
    public class AirInfo
    {
        public float haze_distance_m;
        public float valley_air;
        public float thin_air;       // 1 at Everest: darker, bluer sky
    }

    [Serializable]
    public class Viewpoint
    {
        public float latitude, longitude, ground_elevation_m, eye_elevation_m;
    }

    [Serializable]
    public class StripInfo
    {
        public int width_px, height_px;
        public float bottom_degrees, top_degrees, left_azimuth_degrees;
        public float distance_near_m, distance_far_m, horizon_low_degrees, horizon_high_degrees;
    }

    [Serializable]
    public class Landmark
    {
        public string name, kind;          // kind: "peak", "tower", "place"
        public float azimuth, elevation, distance_km;
    }

    // props.json: library models around the viewer ("props", placed as real 3D by ProjectBuilder)
    // and library models already baked into the strip ("baked_models", reference only).
    [Serializable]
    public class PlacedModel
    {
        public string model;              // file name in Assets/SunPath/Models without ".fbx"
        public float x, y, z;             // metres from the eyes: x = east, y = north, z = up
        public float heading;             // degrees clockwise from north that the model's front faces
        public float scale = 1f;

        public Vector3 unity_position => new Vector3(x, z, y);
        public Quaternion unity_rotation => Quaternion.Euler(0f, heading, 0f);
        public Vector3 unity_scale => Vector3.one * (scale > 0f ? scale : 1f);
    }

    [Serializable]
    public class PropFile
    {
        public PlacedModel[] props = new PlacedModel[0];
        public PlacedModel[] baked_models = new PlacedModel[0];

        public static PropFile from_json(string json)
        {
            return JsonUtility.FromJson<PropFile>(json);
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Core/MeshShapes.cs`

```csharp
// Small procedural meshes for the interface: quads, rings and an arrow.
// All lie in the local XY plane and face -Z (the side a camera looking along +Z sees),
// which matches TextMeshPro text and Quaternion.LookRotation(away_from_camera).
using System.Collections.Generic;
using UnityEngine;

namespace SunPath
{
    public static class MeshShapes
    {
        public static Mesh quad(Vector2 size, string name = "Quad")
        {
            float half_width = size.x * 0.5f, half_height = size.y * 0.5f;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(-half_width, -half_height, 0f), new Vector3(-half_width, half_height, 0f),
                new Vector3(half_width, half_height, 0f), new Vector3(half_width, -half_height, 0f),
            });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh ring(float inner_radius, float outer_radius, int segments, string name = "Ring")
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int index = 0; index <= segments; index++)
            {
                float angle = 2f * Mathf.PI * index / segments;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                vertices.Add(direction * inner_radius);
                vertices.Add(direction * outer_radius);
            }
            for (int index = 0; index < segments; index++)
            {
                int first = index * 2;
                triangles.AddRange(new[] { first, first + 2, first + 1, first + 1, first + 2, first + 3 });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // An arrow pointing along +X, length 1, centred on the origin.
        public static Mesh arrow(string name = "Arrow")
        {
            var vertices = new List<Vector3>
            {
                new Vector3(-0.5f, -0.12f, 0f), new Vector3(-0.5f, 0.12f, 0f), new Vector3(0.1f, 0.12f, 0f), new Vector3(0.1f, -0.12f, 0f),
                new Vector3(0.1f, -0.32f, 0f), new Vector3(0.1f, 0.32f, 0f), new Vector3(0.5f, 0f, 0f),
            };
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Core/PlaceCatalog.cs`

```csharp
// Fixed facts about the five places that are not in location.json.
// One place = one viewpoint = one baked strip = one Place_<key> scene = one menu button.
// Chennai is ONE place: a collage around the Mylapore temple tank that shows the temple,
// Chennai Central, the Marina shore and lighthouse and the Shore Temple together.
using UnityEngine;

namespace SunPath
{
    public static class PlaceCatalog
    {
        // Order = order of the place buttons and of the Place_<key> scenes in Build Settings (index 3..7).
        public static readonly string[] keys = { "oulu", "helsinki", "everest", "mexico_city", "chennai" };

        public static string scene_name(string key) => "Place_" + key;

        public static string title(string key) => key switch
        {
            "oulu" => "Oulu",
            "helsinki" => "Helsinki",
            "everest" => "Everest",
            "mexico_city" => "Mexico City",
            "chennai" => "Chennai",
            _ => key,
        };

        // Night sky glow from the city: azimuth of the glow centre, width (degrees), strength.
        // Same table as the web prototype (city_glow in site/sun_path_vr.html).
        public static Vector3 city_glow(string key) => key switch
        {
            "oulu" => new Vector3(115f, 40f, 0.5f),
            "helsinki" => new Vector3(10f, 70f, 0.9f),
            "everest" => new Vector3(0f, 30f, 0f),
            "mexico_city" => new Vector3(90f, 50f, 1f),
            "chennai" => new Vector3(290f, 160f, 1f),     // city all around except the sea in the east
            _ => new Vector3(0f, 60f, 0.5f),
        };

        // Short time-zone name shown on the menu, e.g. "EEST" in Finnish summer.
        public static string zone_name(string key, LocationFile location, int day)
        {
            SunPosition.Place place = location.place();
            if (place.summer_rule == "eu") return SunPosition.is_summer_time(place, day) ? "EEST" : "EET";
            return key switch
            {
                "mexico_city" => "CST",
                "chennai" => "IST",
                "everest" => "NPT",
                _ => location.location.time_zone.label,
            };
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Core/PlatformHooks.cs`

```csharp
// Bridges from the runtime to platform code (SunPath.Platform references the Cardboard
// calibration fork; SunPath.Runtime must not, so tests and the Editor work without it).
// SunPath.Platform.CardboardSession fills these in its Awake (in the Core scene); a hook
// that is null means "not available here" and the menu hides or ignores that button.
namespace SunPath
{
    public static class PlatformHooks
    {
        public static System.Action recenter;

        // Settings page of the menu = the screen calibration of the Cardboard calibration fork.
        public static System.Func<bool> get_dpi_scaling;          // true = calibrated DPI, false = the phone's own DPI
        public static System.Action<bool> set_dpi_scaling;
        public static System.Action open_calibration;             // leave VR, show the fork's ruler scenes, come back
        public static System.Action reset_calibration;            // forget the saved DPI (rulers show at the next start)
        public static System.Action scan_viewer;                  // Cardboard viewer QR code
        public static System.Func<string> calibration_summary;    // e.g. "X 411.2 dpi · Y 409.8 dpi (saved)"

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void clear()
        {
            recenter = null;
            get_dpi_scaling = null;
            set_dpi_scaling = null;
            open_calibration = null;
            reset_calibration = null;
            scan_viewer = null;
            calibration_summary = null;
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Core/SunPosition.cs`

```csharp
// NOAA solar position: the same equations as the web prototype (site/sun_path_vr.html).
// Axes used everywhere in Sun Path: x = east, y = up, z = north (metres), origin = the viewer's eyes.
// Azimuth: 0 = north, 90 = east (clockwise seen from above) = Unity's yaw angle.
using UnityEngine;

namespace SunPath
{
    public static class SunPosition
    {
        // Day numbers 1..365 refer to this (non-leap) year. Summer-time dates depend on it.
        public const int calendar_year = 2026;

        public struct Place
        {
            public float latitude;
            public float longitude;
            public float standard_offset_hours;   // 2 for Finland, -6 for Mexico City, 5.5 for India, 5.75 for Nepal
            public string summer_rule;             // "eu" (last Sunday of March .. last Sunday of October) or "none"
        }

        public struct SunSky
        {
            public float elevation_degrees;        // apparent (includes refraction)
            public float azimuth_degrees;          // 0 = north, 90 = east
            public float equation_of_time_minutes;
        }

        public static int day_of_year(int month, int day)
        {
            return new System.DateTime(calendar_year, month, day).DayOfYear;
        }

        static int last_sunday_day_of_year(int month)
        {
            var last_day = new System.DateTime(calendar_year, month, System.DateTime.DaysInMonth(calendar_year, month));
            return last_day.AddDays(-(int)last_day.DayOfWeek).DayOfYear;
        }

        public static bool is_summer_time(Place place, int day)
        {
            return place.summer_rule == "eu" && day >= last_sunday_day_of_year(3) && day < last_sunday_day_of_year(10);
        }

        public static float utc_offset_hours(Place place, int day)
        {
            return place.standard_offset_hours + (is_summer_time(place, day) ? 1f : 0f);
        }

        public static SunSky solar_position(Place place, int day, float local_minutes)
        {
            float utc_minutes = local_minutes - utc_offset_hours(place, day) * 60f;
            float gamma = 2f * Mathf.PI / 365f * (day - 1 + (utc_minutes / 60f - 12f) / 24f);
            float equation_of_time = 229.18f * (0.000075f + 0.001868f * Mathf.Cos(gamma) - 0.032077f * Mathf.Sin(gamma)
                - 0.014615f * Mathf.Cos(2 * gamma) - 0.040849f * Mathf.Sin(2 * gamma));
            float declination = 0.006918f - 0.399912f * Mathf.Cos(gamma) + 0.070257f * Mathf.Sin(gamma) - 0.006758f * Mathf.Cos(2 * gamma)
                + 0.000907f * Mathf.Sin(2 * gamma) - 0.002697f * Mathf.Cos(3 * gamma) + 0.00148f * Mathf.Sin(3 * gamma);
            float hour_angle = ((utc_minutes + equation_of_time + 4f * place.longitude) / 4f - 180f) * Mathf.Deg2Rad;
            float latitude = place.latitude * Mathf.Deg2Rad;
            float cos_zenith = Mathf.Sin(latitude) * Mathf.Sin(declination) + Mathf.Cos(latitude) * Mathf.Cos(declination) * Mathf.Cos(hour_angle);
            float elevation = Mathf.Asin(Mathf.Clamp(cos_zenith, -1f, 1f)) * Mathf.Rad2Deg;
            float azimuth_from_south = Mathf.Atan2(Mathf.Sin(hour_angle), Mathf.Cos(hour_angle) * Mathf.Sin(latitude) - Mathf.Tan(declination) * Mathf.Cos(latitude));
            return new SunSky
            {
                elevation_degrees = apparent_elevation(elevation),
                azimuth_degrees = Mathf.Repeat(azimuth_from_south * Mathf.Rad2Deg + 180f, 360f),
                equation_of_time_minutes = equation_of_time,
            };
        }

        // Atmospheric refraction (Saemundsson) added to the geometric elevation.
        public static float apparent_elevation(float geometric)
        {
            if (geometric < -1.9f) return geometric;
            return geometric + 1.02f / Mathf.Tan((geometric + 10.3f / (geometric + 5.11f)) * Mathf.Deg2Rad) / 60f;
        }

        public static float solar_noon_minutes(Place place, int day)
        {
            float estimate = 720f - 4f * place.longitude + utc_offset_hours(place, day) * 60f;
            return estimate - solar_position(place, day, estimate).equation_of_time_minutes;
        }

        // Unit vector toward a sky direction: x = east, y = up, z = north.
        public static Vector3 direction(float azimuth_degrees, float elevation_degrees)
        {
            float azimuth = azimuth_degrees * Mathf.Deg2Rad;
            float elevation = elevation_degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(elevation) * Mathf.Sin(azimuth), Mathf.Sin(elevation), Mathf.Cos(elevation) * Mathf.Cos(azimuth));
        }

        // Inverse of direction(): azimuth 0..360 and elevation -90..90 of a vector.
        public static void to_azimuth_elevation(Vector3 vector, out float azimuth_degrees, out float elevation_degrees)
        {
            Vector3 unit = vector.normalized;
            azimuth_degrees = Mathf.Repeat(Mathf.Atan2(unit.x, unit.z) * Mathf.Rad2Deg, 360f);
            elevation_degrees = Mathf.Asin(Mathf.Clamp(unit.y, -1f, 1f)) * Mathf.Rad2Deg;
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Core/SunTimes.cs`

```csharp
// Sunrise, sunset, noon and seasons for one place and day, measured against a horizon
// line: the real skyline of the place (mountains, buildings) or a flat horizon for tests.
// Port of find_skyline_crossing(), daylight_minutes() and the season list of the web prototype.
using System;
using System.Globalization;
using UnityEngine;

namespace SunPath
{
    public static class SunTimes
    {
        // Apparent elevation of the sun's centre when its top edge touches a flat sea horizon.
        public const float sea_horizon_degrees = -0.22f;

        public struct Season
        {
            public int day;
            public string name;
        }

        public static readonly Season[] seasons =
        {
            new Season { day = SunPosition.day_of_year(3, 20), name = "20 March (equinox)" },
            new Season { day = SunPosition.day_of_year(6, 21), name = "21 June (solstice)" },
            new Season { day = SunPosition.day_of_year(9, 23), name = "23 September (equinox)" },
            new Season { day = SunPosition.day_of_year(12, 21), name = "21 December (solstice)" },
        };

        // Degrees the sun stands above the horizon line at that moment (negative = hidden).
        public static float clearance(SunPosition.Place place, Func<float, float> horizon_at, int day, float minutes)
        {
            SunPosition.SunSky sun = SunPosition.solar_position(place, day, minutes);
            return sun.elevation_degrees - horizon_at(sun.azimuth_degrees);
        }

        // First moment of the local day when the sun climbs over the horizon line.
        public static bool find_rise(SunPosition.Place place, Func<float, float> horizon_at, int day, out float minutes)
        {
            const float step = 2f;
            float previous = clearance(place, horizon_at, day, 0f);
            for (float time = step; time <= 1440f; time += step)
            {
                float current = clearance(place, horizon_at, day, time);
                if (previous < 0f && current >= 0f)
                {
                    minutes = refine(place, horizon_at, day, time - step, time);
                    return true;
                }
                previous = current;
            }
            minutes = 0f;
            return false;
        }

        // Last moment of the local day when the sun drops below the horizon line.
        public static bool find_set(SunPosition.Place place, Func<float, float> horizon_at, int day, out float minutes)
        {
            const float step = 2f;
            bool found = false;
            minutes = 0f;
            float previous = clearance(place, horizon_at, day, 0f);
            for (float time = step; time <= 1440f; time += step)
            {
                float current = clearance(place, horizon_at, day, time);
                if (previous >= 0f && current < 0f)
                {
                    minutes = refine(place, horizon_at, day, time - step, time);
                    found = true;
                }
                previous = current;
            }
            return found;
        }

        // Bisection between two times on opposite sides of the horizon line (to ~0.1 s).
        static float refine(SunPosition.Place place, Func<float, float> horizon_at, int day, float low, float high)
        {
            bool low_above = clearance(place, horizon_at, day, low) >= 0f;
            for (int iteration = 0; iteration < 20; iteration++)
            {
                float middle = (low + high) * 0.5f;
                bool middle_above = clearance(place, horizon_at, day, middle) >= 0f;
                if (middle_above == low_above) low = middle;
                else high = middle;
            }
            return (low + high) * 0.5f;
        }

        public static float solar_noon(SunPosition.Place place, int day)
        {
            return Mathf.Repeat(SunPosition.solar_noon_minutes(place, day), 1440f);
        }

        // Minutes of the day when the sun is above the horizon line.
        public static float daylight_minutes(SunPosition.Place place, Func<float, float> horizon_at, int day)
        {
            const float step = 2f;
            float total = 0f;
            for (float time = step * 0.5f; time < 1440f; time += step)
            {
                if (clearance(place, horizon_at, day, time) >= 0f) total += step;
            }
            return total;
        }

        public static Season next_season(int day)
        {
            foreach (Season season in seasons)
            {
                if (season.day > day) return season;
            }
            return seasons[0];
        }

        // "06:37"
        public static string clock(float minutes)
        {
            int total = Mathf.FloorToInt(Mathf.Repeat(minutes, 1440f) + 0.5f) % 1440;
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        // "18 h 52 min"
        public static string duration(float minutes)
        {
            int total = Mathf.RoundToInt(minutes);
            return (total / 60) + " h " + (total % 60) + " min";
        }

        static readonly string[] compass_points = { "N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE", "S", "SSW", "SW", "WSW", "W", "WNW", "NW", "NNW" };

        public static string compass(float azimuth_degrees)
        {
            int index = Mathf.RoundToInt(Mathf.Repeat(azimuth_degrees, 360f) / 22.5f) % 16;
            return compass_points[index];
        }

        // "18 Nov"
        public static string date_label(int day)
        {
            return new DateTime(SunPosition.calendar_year, 1, 1).AddDays(day - 1).ToString("d MMM", CultureInfo.InvariantCulture);
        }

        // Same wording as the web labels: "400 m away", "5.6 km away", "17 km away".
        public static string distance_label(float distance_km)
        {
            if (distance_km < 1f) return Mathf.Max(50f, Mathf.Round(distance_km * 10f) * 100f).ToString("0", CultureInfo.InvariantCulture) + " m away";
            if (distance_km < 10f) return distance_km.ToString("0.0", CultureInfo.InvariantCulture) + " km away";
            return Mathf.Round(distance_km).ToString("0", CultureInfo.InvariantCulture) + " km away";
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Core/WorldText.cs`

```csharp
// Helper for world-space TextMeshPro text (menu labels, toasts, landmark names).
// Text boxes are sized in metres; auto-sizing fits the text into the box, so no
// guessing of TMP point sizes is needed.
using TMPro;
using UnityEngine;

namespace SunPath
{
    public static class WorldText
    {
        public static TextMeshPro create(Transform parent, string name, Vector2 box_size_m, float max_font_size, TextAlignmentOptions alignment, bool wrap = true)
        {
            var holder = new GameObject(name, typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            var text = holder.AddComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = box_size_m;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.05f;
            text.fontSizeMax = max_font_size;
            text.alignment = alignment;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.richText = true;
            text.color = Color.white;
            text.margin = Vector4.zero;
            return text;
        }
    }
}
```

### A.3 Runtime: sky and places

#### `Assets/SunPath/Scripts/Runtime/Sky/LandmarkLabels.cs`

```csharp
// Floating names for the landmarks of the current place ("Kapaleeshwarar Temple, 400 m away"),
// drawn 600 m away in the landmark's direction, always the same size on screen.
// Built again for every place by PlaceLoader; hidden when the "Labels" toggle is off.
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SunPath
{
    public class LandmarkLabels : MonoBehaviour
    {
        public float distance_m = 600f;
        public float label_height_degrees = 2.2f;   // two lines of text
        public float lift_degrees = 1.0f;           // label sits just above the feature

        readonly List<GameObject> labels = new List<GameObject>();
        bool shown = true;

        public void build(LocationFile location)
        {
            clear();
            if (location == null || location.landmarks == null) return;
            foreach (Landmark landmark in location.landmarks) labels.Add(create(landmark));
            AppState state = AppState.get();
            set_shown(state == null || state.show_labels);
        }

        public void clear()
        {
            foreach (GameObject label in labels)
            {
                if (label == null) continue;
                if (Application.isPlaying) Destroy(label);
                else DestroyImmediate(label);
            }
            labels.Clear();
        }

        void Update()
        {
            AppState state = AppState.get();
            if (state != null && state.show_labels != shown) set_shown(state.show_labels);
        }

        void set_shown(bool value)
        {
            shown = value;
            foreach (GameObject label in labels) if (label != null) label.SetActive(value);
        }

        GameObject create(Landmark landmark)
        {
            Vector3 direction = SunPosition.direction(landmark.azimuth, landmark.elevation + lift_degrees);
            TextMeshPro text = WorldText.create(transform, "Label " + landmark.name, new Vector2(40f, 10f), 10f, TextAlignmentOptions.Bottom, wrap: false);
            text.enableAutoSizing = false;
            text.fontSize = 10f;
            text.fontStyle = FontStyles.Bold;
            text.text = landmark.name + "\n<size=65%>" + SunTimes.distance_label(landmark.distance_km) + "</size>";
            text.ForceMeshUpdate();
            float height_at_unit_scale = Mathf.Max(text.textBounds.size.y, 0.001f);
            float wanted_height = distance_m * Mathf.Tan(label_height_degrees * Mathf.Deg2Rad);
            Transform holder = text.transform;
            holder.position = direction * distance_m;
            holder.rotation = Quaternion.LookRotation(direction, Vector3.up);   // +Z away from the viewer: text reads correctly
            holder.localScale = Vector3.one * (wanted_height / height_at_unit_scale);
            return text.gameObject;
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Sky/SkyController.cs`

```csharp
// Computes the sun for the current place, date and time (AppState) and publishes it to
// every Sun Path shader as global values: sun direction and colour, sky colours, ambient
// light, night amount. The sky sphere, the near ground and the props all light themselves
// from these values, so no Unity light is needed (and URP does no lighting work).
// Port of update_sun_and_sky() in the web prototype.
using UnityEngine;

namespace SunPath
{
    [DefaultExecutionOrder(-50)]
    public class SkyController : MonoBehaviour
    {
        [Tooltip("Optional. A Unity directional light kept in line with the sun (not needed by Sun Path shaders).")]
        public Light sun_light;

        public PlaceDefinition place { get; private set; }
        public LocationFile location { get; private set; }
        public SunPosition.SunSky current_sun { get; private set; }
        public Vector3 sun_direction { get; private set; } = Vector3.up;
        public float skyline_at_sun { get; private set; }
        public bool has_place => location != null;

        // Sky colours by sun elevation, authored as display colours (same table as the web version).
        struct SkyKey { public float elevation; public Color zenith, horizon, glow; public Vector3 ambient; }

        static readonly SkyKey[] sky_keys =
        {
            key(-18, "#04060c", "#070b16", "#000000", 0.012f, 0.016f, 0.03f),
            key(-10, "#070b19", "#121a33", "#1a1220", 0.02f, 0.026f, 0.05f),
            key(-5, "#13204a", "#4a3f63", "#7a3a2a", 0.06f, 0.07f, 0.12f),
            key(-1.5f, "#24386d", "#c87a5f", "#ff8a4a", 0.16f, 0.15f, 0.2f),
            key(1.5f, "#325d9c", "#efab7a", "#ffa057", 0.3f, 0.3f, 0.36f),
            key(6, "#3a6db1", "#f2cba6", "#ffc27a", 0.42f, 0.46f, 0.56f),
            key(14, "#3a76c2", "#bcd6ee", "#ffe0b0", 0.5f, 0.58f, 0.74f),
            key(40, "#2c69bd", "#a8cbeb", "#fff0d8", 0.55f, 0.64f, 0.82f),
            key(90, "#2660b3", "#9cc3e8", "#ffffff", 0.58f, 0.67f, 0.86f),
        };

        static SkyKey key(float elevation, string zenith, string horizon, string glow, float ambient_r, float ambient_g, float ambient_b)
        {
            return new SkyKey { elevation = elevation, zenith = to_radiance(zenith), horizon = to_radiance(horizon), glow = to_radiance(glow), ambient = new Vector3(ambient_r, ambient_g, ambient_b) };
        }

        // Inverse of the shaders' tone curve (display = 1 - exp(-radiance)), so the sky shows the authored colour.
        static Color to_radiance(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color display);
            Color linear = display.linear;
            return new Color(-Mathf.Log(1 - Mathf.Min(linear.r, 0.96f)), -Mathf.Log(1 - Mathf.Min(linear.g, 0.96f)), -Mathf.Log(1 - Mathf.Min(linear.b, 0.96f)));
        }

        static float smooth_step(float edge_from, float edge_to, float value)
        {
            float t = Mathf.Clamp01((value - edge_from) / (edge_to - edge_from));
            return t * t * (3 - 2 * t);
        }

        // Shader globals are set as vectors, never as colours: Unity would convert colours
        // from sRGB to linear in a Linear project, and these values are already linear radiance.
        static void set_rgb(string name, Color color)
        {
            Shader.SetGlobalVector(name, new Vector4(color.r, color.g, color.b, 1f));
        }

        static void set_rgb(string name, Vector3 color)
        {
            Shader.SetGlobalVector(name, new Vector4(color.x, color.y, color.z, 1f));
        }

        public void apply_place(PlaceDefinition definition)
        {
            place = definition;
            location = definition.get_data();
            configure_sky_material(definition.sky_material, location, definition.city_glow);
            refresh();
        }

        // The per-place constants of the sky material (also written by ProjectBuilder at edit time).
        public static void configure_sky_material(Material material, LocationFile data, Vector3 city_glow)
        {
            if (material == null || data == null) return;
            StripInfo strip = data.strip;
            material.SetFloat("_strip_bottom", strip.bottom_degrees);
            material.SetFloat("_strip_top", strip.top_degrees);
            material.SetFloat("_left_azimuth", strip.left_azimuth_degrees);
            material.SetFloat("_distance_near", strip.distance_near_m);
            material.SetFloat("_distance_log_range", Mathf.Log(strip.distance_far_m / strip.distance_near_m));
            material.SetFloat("_horizon_low", strip.horizon_low_degrees);
            material.SetFloat("_horizon_range", strip.horizon_high_degrees - strip.horizon_low_degrees);
            material.SetFloat("_haze_density", 1f / Mathf.Max(data.location.air.haze_distance_m, 1f));
            material.SetFloat("_valley_air_strength", data.location.air.valley_air);
            material.SetVector("_city_glow", new Vector4(city_glow.x, city_glow.y, city_glow.z, 0f));
        }

        void Update()
        {
            if (location != null) refresh();
        }

        public void refresh()
        {
            AppState state = AppState.get();
            if (state == null || location == null) return;

            SunPosition.Place sun_place = location.place();
            current_sun = SunPosition.solar_position(sun_place, state.day_of_year, state.local_minutes);
            float elevation = current_sun.elevation_degrees;
            sun_direction = SunPosition.direction(current_sun.azimuth_degrees, elevation);
            skyline_at_sun = location.skyline_at(current_sun.azimuth_degrees);

            SkyKey lower = sky_keys[0], upper = sky_keys[sky_keys.Length - 1];
            for (int index = 1; index < sky_keys.Length; index++)
            {
                if (elevation <= sky_keys[index].elevation) { lower = sky_keys[index - 1]; upper = sky_keys[index]; break; }
            }
            float amount = Mathf.Clamp01((elevation - lower.elevation) / Mathf.Max(upper.elevation - lower.elevation, 0.001f));
            Color zenith = Color.Lerp(lower.zenith, upper.zenith, amount);
            Color horizon = Color.Lerp(lower.horizon, upper.horizon, amount);
            if (location.location.air.thin_air > 0f) { zenith *= 0.62f; horizon *= 0.9f; }
            Vector3 ambient = Vector3.Lerp(lower.ambient, upper.ambient, amount);

            float sun_strength = 2.2f * smooth_step(-1.0f, 6.0f, elevation);
            Color sun_tint = Color.Lerp(new Color(1.0f, 0.42f, 0.16f), new Color(1.0f, 0.94f, 0.86f), smooth_step(0, 22, elevation));
            float night = smooth_step(1.5f, -7, elevation);
            float visible_over_skyline = smooth_step(skyline_at_sun - 0.4f, skyline_at_sun + 0.6f, elevation);

            Shader.SetGlobalVector("_sun_direction", sun_direction);
            Shader.SetGlobalFloat("_sun_elevation", elevation);
            Shader.SetGlobalFloat("_sun_azimuth", current_sun.azimuth_degrees);
            set_rgb("_sun_radiance", sun_tint * sun_strength);
            set_rgb("_sun_disc_color", sun_tint * (26f * smooth_step(-1.2f, 0.5f, elevation)));
            set_rgb("_sky_zenith", zenith);
            set_rgb("_sky_horizon", horizon);
            set_rgb("_glow_color", Color.Lerp(lower.glow, upper.glow, amount));
            Shader.SetGlobalFloat("_glow_strength", smooth_step(-9, -1, elevation) * (1 - 0.6f * smooth_step(5, 35, elevation)));
            set_rgb("_ambient_color", ambient);
            Shader.SetGlobalFloat("_night_amount", night);
            Shader.SetGlobalFloat("_skyglow_amount", night);
            Shader.SetGlobalFloat("_near_sun_visible", visible_over_skyline);
            set_rgb("_city_light_color", new Vector3(1.0f, 0.56f, 0.26f));
            set_rgb("_led_light_color", new Vector3(0.86f, 0.9f, 1.0f));

            if (sun_light != null)
            {
                sun_light.transform.rotation = Quaternion.LookRotation(-sun_direction);
                sun_light.color = sun_tint;
                sun_light.intensity = sun_strength * visible_over_skyline;
                sun_light.shadows = LightShadows.None;
            }
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Sky/SunPathBuilder.cs`

```csharp
// Builds the sun-path meshes: today's arc with a dot and a number for every full hour,
// plus faint arcs for 21 June, the equinox and 21 December, each labelled.
// Two meshes, two draw calls; rebuilt only when the date, the place or the clock change
// (summer time). Parts hidden behind the skyline are faint and dashed.
// Port of build_sun_paths() in the web prototype.
// Hierarchy (made by ProjectBuilder): SunPaths (this) > Ribbon (MeshFilter+MeshRenderer), Marks (same),
// both with material M_SunPath (shader SunPath/SunPathUnlit, texture hour_atlas.png).
using System.Collections.Generic;
using UnityEngine;

namespace SunPath
{
    public class SunPathBuilder : MonoBehaviour
    {
        public SkyController sky;
        public MeshFilter ribbon_filter;
        public MeshFilter marks_filter;
        public float radius_m = 880f;          // inside the sky sphere (1000 m), outside the labels (600 m)

        static readonly Color today_tint = new Color(1.0f, 0.82f, 0.48f);
        static readonly Color june_tint = new Color(1.0f, 0.60f, 0.38f);
        static readonly Color equinox_tint = new Color(0.90f, 0.90f, 0.90f);
        static readonly Color december_tint = new Color(0.55f, 0.77f, 1.0f);

        // Atlas layout (1024 x 512, pixel rows counted from the top): hours in 128 x 96 cells,
        // 8 per row; the hour dot and the three arc names on the row at y = 300;
        // an opaque white corner at x 1000..1023, y 488..511 (used by the ribbons).
        static readonly Rect dot_cell = new Rect(12, 312, 72, 72);
        static readonly Dictionary<string, Rect> name_cells = new Dictionary<string, Rect>
        {
            { "june", new Rect(110, 300, 290, 96) }, { "equinox", new Rect(410, 300, 290, 96) }, { "december", new Rect(710, 300, 290, 96) },
        };

        string built_key = "";
        bool shown = true;

        class Buffers
        {
            public readonly List<Vector3> positions = new List<Vector3>();
            public readonly List<Color> colors = new List<Color>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<Vector2> path = new List<Vector2>();   // x = degrees along the arc, y = 1 when hidden (dashed)
            public readonly List<int> triangles = new List<int>();
        }

        struct Sample { public float azimuth, elevation; public Vector3 direction; }

        Sample sun_sample(int day, float minutes)
        {
            if (minutes >= 1440) { minutes -= 1440; day = day == 365 ? 1 : day + 1; }
            if (minutes < 0) { minutes += 1440; day = day == 1 ? 365 : day - 1; }
            SunPosition.SunSky sun = SunPosition.solar_position(sky.location.place(), day, minutes);
            return new Sample { azimuth = sun.azimuth_degrees, elevation = sun.elevation_degrees, direction = SunPosition.direction(sun.azimuth_degrees, sun.elevation_degrees) };
        }

        void Update()
        {
            AppState state = AppState.get();
            if (sky == null || !sky.has_place || state == null) return;
            if (state.show_sun_path != shown) set_shown(state.show_sun_path);
            SunPosition.Place place = sky.location.place();
            string key = sky.location.location.key + "|" + state.day_of_year + "|" + SunPosition.utc_offset_hours(place, state.day_of_year);
            if (key == built_key) return;
            rebuild_now();
        }

        void set_shown(bool value)
        {
            shown = value;
            if (ribbon_filter != null) ribbon_filter.GetComponent<MeshRenderer>().enabled = value;
            if (marks_filter != null) marks_filter.GetComponent<MeshRenderer>().enabled = value;
        }

        void add_ribbon(Buffers buffers, List<Sample> samples, float width_degrees, Color tint, float alpha_visible, float alpha_hidden)
        {
            float half_width = radius_m * Mathf.Tan(width_degrees * 0.5f * Mathf.Deg2Rad);
            int first_vertex = buffers.positions.Count;
            float along = 0;
            for (int index = 0; index < samples.Count; index++)
            {
                Vector3 previous = samples[Mathf.Max(index - 1, 0)].direction;
                Vector3 next = samples[Mathf.Min(index + 1, samples.Count - 1)].direction;
                Vector3 side = Vector3.Cross(next - previous, samples[index].direction).normalized * half_width;
                Vector3 centre = samples[index].direction * radius_m;
                if (index > 0) along += Vector3.Angle(samples[index - 1].direction, samples[index].direction);
                bool is_hidden = samples[index].elevation < sky.location.skyline_at(samples[index].azimuth) - 0.1f;
                foreach (float sign in new[] { 1f, -1f })
                {
                    buffers.positions.Add(centre + side * sign);
                    buffers.colors.Add(new Color(tint.r, tint.g, tint.b, is_hidden ? alpha_hidden : alpha_visible));
                    buffers.uvs.Add(new Vector2(0.995f, 0.005f));   // the opaque white corner of the atlas
                    buffers.path.Add(new Vector2(along, is_hidden ? 1 : 0));
                }
            }
            for (int index = 0; index < samples.Count - 1; index++)
            {
                int vertex = first_vertex + index * 2;
                buffers.triangles.AddRange(new[] { vertex, vertex + 1, vertex + 2, vertex + 1, vertex + 3, vertex + 2 });
            }
        }

        // A quad on the sphere around the viewer, facing the centre, showing one atlas cell.
        void add_sky_quad(Buffers buffers, float azimuth, float elevation, float width_degrees, float height_degrees, Rect cell, Color tint, float alpha)
        {
            int first_vertex = buffers.positions.Count;
            float cosine = Mathf.Max(Mathf.Cos(elevation * Mathf.Deg2Rad), 0.08f);
            Vector2[] corners = { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) };
            Vector2[] cell_uvs =
            {
                new Vector2(cell.xMin / 1024f, 1 - cell.yMax / 512f), new Vector2(cell.xMax / 1024f, 1 - cell.yMax / 512f),
                new Vector2(cell.xMax / 1024f, 1 - cell.yMin / 512f), new Vector2(cell.xMin / 1024f, 1 - cell.yMin / 512f),
            };
            for (int corner = 0; corner < 4; corner++)
            {
                buffers.positions.Add(SunPosition.direction(azimuth + corners[corner].x * width_degrees / cosine, elevation + corners[corner].y * height_degrees) * (radius_m - 20f));
                buffers.colors.Add(new Color(tint.r, tint.g, tint.b, alpha));
                buffers.uvs.Add(cell_uvs[corner]);
                buffers.path.Add(Vector2.zero);
            }
            buffers.triangles.AddRange(new[] { first_vertex, first_vertex + 1, first_vertex + 2, first_vertex, first_vertex + 2, first_vertex + 3 });
        }

        public void rebuild_now()
        {
            AppState state = AppState.get();
            if (sky == null || !sky.has_place || state == null) return;
            SunPosition.Place place = sky.location.place();
            int today = state.day_of_year;
            built_key = sky.location.location.key + "|" + today + "|" + SunPosition.utc_offset_hours(place, today);

            var ribbon = new Buffers();
            var marks = new Buffers();
            Sample today_noon = sun_sample(today, SunPosition.solar_noon_minutes(place, today));
            var references = new (string key, int day, Color tint)[]
            {
                ("june", SunPosition.day_of_year(6, 21), june_tint), ("equinox", SunPosition.day_of_year(3, 20), equinox_tint), ("december", SunPosition.day_of_year(12, 21), december_tint),
            };
            foreach (var reference in references)
            {
                var samples = new List<Sample>();
                for (int minutes = 0; minutes <= 1440; minutes += 8) samples.Add(sun_sample(reference.day, minutes));
                add_ribbon(ribbon, samples, 0.22f, reference.tint, 0.55f, 0.16f);
                Sample highest = samples[0];
                foreach (Sample sample in samples) if (sample.elevation > highest.elevation) highest = sample;
                if (highest.elevation > -2)
                {
                    float offset = highest.elevation < today_noon.elevation ? -1.7f : 1.7f;
                    add_sky_quad(marks, highest.azimuth, Mathf.Min(highest.elevation + offset, 88f), 4.6f, 1.5f, name_cells[reference.key], reference.tint, 0.85f);
                }
            }
            var today_samples = new List<Sample>();
            for (int minutes = 0; minutes <= 1440; minutes += 4) today_samples.Add(sun_sample(today, minutes));
            add_ribbon(ribbon, today_samples, 0.5f, today_tint, 0.95f, 0.3f);

            for (int hour = 0; hour < 24; hour++)
            {
                Sample mark = sun_sample(today, hour * 60);
                if (mark.elevation < -9) continue;
                bool is_hidden = mark.elevation < sky.location.skyline_at(mark.azimuth) - 0.1f;
                float alpha = is_hidden ? 0.4f : 1f;
                add_sky_quad(marks, mark.azimuth, mark.elevation, 1f, 1f, dot_cell, today_tint, alpha);
                Vector3 tangent = (sun_sample(today, hour * 60 + 20).direction - sun_sample(today, hour * 60 - 20).direction).normalized;
                Vector3 side = Vector3.Cross(tangent, mark.direction).normalized;
                if (side.y > 0) side = -side;
                Vector3 label_direction = (mark.direction + side * (1.9f * Mathf.Deg2Rad)).normalized;
                SunPosition.to_azimuth_elevation(label_direction, out float label_azimuth, out float label_elevation);
                float cell_x = (hour % 8) * 128f;
                float cell_y = (hour / 8) * 96f;
                Rect number_cell = hour < 10 ? new Rect(cell_x + 32, cell_y + 8, 64, 80) : new Rect(cell_x + 8, cell_y + 8, 112, 80);
                add_sky_quad(marks, label_azimuth, label_elevation, hour < 10 ? 1.25f : 1.9f, 1.4f, number_cell, Color.white, alpha);
            }

            replace_mesh(ribbon_filter, "Sun paths", ribbon);
            replace_mesh(marks_filter, "Hour marks", marks);
        }

        static void replace_mesh(MeshFilter filter, string name, Buffers buffers)
        {
            if (filter == null) return;
            Mesh old_mesh = filter.sharedMesh;
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(buffers.positions);
            mesh.SetColors(buffers.colors);
            mesh.SetUVs(0, buffers.uvs);
            mesh.SetUVs(1, buffers.path);
            mesh.SetTriangles(buffers.triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);
            filter.sharedMesh = mesh;
            if (old_mesh != null)
            {
                if (Application.isPlaying) Destroy(old_mesh);
                else DestroyImmediate(old_mesh);
            }
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Places/PlaceDefinition.cs`

```csharp
// Sits on the root object of every Place_<key> scene. PlaceLoader finds it after the scene
// loads and hands it to SkyController, LandmarkLabels and SunPathBuilder.
// All fields are filled by ProjectBuilder; never edit them by hand.
using UnityEngine;

namespace SunPath
{
    public class PlaceDefinition : MonoBehaviour
    {
        public string key;
        public TextAsset location_json;      // Data/Locations/<key>/location.json
        public TextAsset props_json;         // Data/Locations/<key>/props.json
        public Material sky_material;        // Materials/Generated/M_Sky_<key>.mat
        public Vector3 city_glow;            // azimuth, width, strength (PlaceCatalog.city_glow)

        LocationFile parsed;

        public LocationFile get_data()
        {
            if (parsed == null && location_json != null) parsed = LocationFile.from_text_asset(location_json);
            return parsed;
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Places/PlaceLoader.cs`

```csharp
// Loads one place at a time: the Core scene stays loaded (camera, menu, sky logic) and
// the Place_<key> scene (sky sphere + strip material, near ground, props) is loaded
// additively next to it. Switching fades to black, unloads the old place, loads the new
// one, hands its PlaceDefinition to the sky, labels and sun paths, frees the old textures,
// turns the camera rig so the student faces the place's best view, and fades back in.
// Date and clock time are kept when switching, like the web prototype.
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunPath
{
    public class PlaceLoader : MonoBehaviour
    {
        public SkyController sky;
        public SunPathBuilder sun_paths;
        public LandmarkLabels labels;
        public Toast toast;
        public ScreenFader fader;
        public TargetHint hint;
        public Transform camera_rig;      // parent of the Main Camera; we rotate this, never the camera
        public Transform head;            // the Main Camera

        public string loaded_key { get; private set; } = "";
        public bool is_busy { get; private set; }
        public PlaceDefinition current_place { get; private set; }

        IEnumerator Start()
        {
            AppState state = AppState.get();
            string first = state != null && !string.IsNullOrEmpty(state.place_key) ? state.place_key : PlaceCatalog.keys[0];
            bool back_from_rulers = AppState.returned_from_calibration;
            yield return switch_routine(first, announce: !back_from_rulers);
            if (back_from_rulers && toast != null)
            {
                string summary = PlatformHooks.calibration_summary != null ? PlatformHooks.calibration_summary() : "";
                toast.show("Screen calibrated\n" + summary, 6f);
            }
        }

        public void switch_to(string key)
        {
            if (is_busy || key == loaded_key) return;
            StartCoroutine(switch_routine(key, announce: true));
        }

        IEnumerator switch_routine(string key, bool announce)
        {
            is_busy = true;
            if (fader != null) yield return fader.fade_to(1f, 0.25f);

            if (!string.IsNullOrEmpty(loaded_key))
            {
                Scene old_scene = SceneManager.GetSceneByName(PlaceCatalog.scene_name(loaded_key));
                if (old_scene.isLoaded) yield return SceneManager.UnloadSceneAsync(old_scene);
                current_place = null;
            }

            string scene_name = PlaceCatalog.scene_name(key);
            AsyncOperation loading = SceneManager.LoadSceneAsync(scene_name, LoadSceneMode.Additive);
            if (loading == null)
            {
                Debug.LogError("SUNPATH: scene " + scene_name + " is not in the Build Settings scene list.");
                if (fader != null) yield return fader.fade_to(0f, 0.2f);
                is_busy = false;
                yield break;
            }
            yield return loading;

            Scene scene = SceneManager.GetSceneByName(scene_name);
            current_place = find_definition(scene);
            if (current_place == null)
            {
                Debug.LogError("SUNPATH: " + scene_name + " has no PlaceDefinition on a root object.");
                is_busy = false;
                yield break;
            }

            AppState state = AppState.get();
            if (state != null) state.place_key = key;
            loaded_key = key;
            sky.apply_place(current_place);
            if (labels != null) labels.build(current_place.get_data());
            if (sun_paths != null) sun_paths.rebuild_now();
            if (hint != null) hint.clear();
            recenter_to_view();

            yield return Resources.UnloadUnusedAssets();   // frees the previous place's strip textures
            if (fader != null) yield return fader.fade_to(0f, 0.35f);

            LocationFile data = current_place.get_data();
            if (announce && toast != null && data.location.facts != null && data.location.facts.Length > 0)
            {
                toast.show(PlaceCatalog.title(key) + "\n" + data.location.facts[0], 6f);
            }
            Debug.Log("SUNPATH_PLACE loaded=" + key);
            is_busy = false;
        }

        static PlaceDefinition find_definition(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                PlaceDefinition definition = root.GetComponentInChildren<PlaceDefinition>(true);
                if (definition != null) return definition;
            }
            return null;
        }

        // Turn the rig so that where the student is looking now becomes the place's best view.
        public void recenter_to_view()
        {
            if (camera_rig == null || head == null || current_place == null) return;
            float view_azimuth = current_place.get_data().location.view_azimuth_degrees;
            float head_yaw_in_rig = head.localEulerAngles.y;
            camera_rig.rotation = Quaternion.Euler(0f, view_azimuth - head_yaw_in_rig, 0f);
        }
    }
}
```

### A.4 Runtime: interaction and feedback

#### `Assets/SunPath/Scripts/Runtime/Interaction/CardboardInput.cs`

```csharp
// The one Cardboard button, read the same way everywhere:
//   phone in a Cardboard viewer: the viewer's lever touches the screen (a touch);
//   Editor: left mouse button or the Space key.
// Touches that start in the top band of the screen are ignored: that is where the
// Cardboard overlay has its own close (X) and settings (gear) buttons.
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunPath
{
    public static class CardboardInput
    {
        const float ignored_top_fraction = 0.15f;

        static bool touch_counts(Touchscreen touchscreen)
        {
            Vector2 start = touchscreen.primaryTouch.startPosition.ReadValue();
            return start.y < Screen.height * (1f - ignored_top_fraction);
        }

        public static bool pressed_this_frame
        {
            get
            {
                Touchscreen touchscreen = Touchscreen.current;
                if (touchscreen != null && touchscreen.primaryTouch.press.wasPressedThisFrame && touch_counts(touchscreen)) return true;
                Mouse mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
            }
        }

        public static bool held
        {
            get
            {
                Touchscreen touchscreen = Touchscreen.current;
                if (touchscreen != null && touchscreen.primaryTouch.press.isPressed && touch_counts(touchscreen)) return true;
                Mouse mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.isPressed) return true;
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.spaceKey.isPressed;
            }
        }

        public static bool released_this_frame
        {
            get
            {
                Touchscreen touchscreen = Touchscreen.current;
                if (touchscreen != null && touchscreen.primaryTouch.press.wasReleasedThisFrame) return true;
                Mouse mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasReleasedThisFrame) return true;
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.spaceKey.wasReleasedThisFrame;
            }
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Interaction/EditorMouseLook.cs`

```csharp
// Editor-only head movement for testing without a phone: hold the right mouse button and
// move the mouse (or use the arrow keys) to look around. Disabled on devices and whenever
// an XR headset is running, where the Tracked Pose Driver moves the camera.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace SunPath
{
    public class EditorMouseLook : MonoBehaviour
    {
        public float degrees_per_pixel = 0.15f;
        public float keyboard_degrees_per_second = 60f;

        float yaw;
        float pitch;

        void Start()
        {
            if (!Application.isEditor || XRSettings.isDeviceActive)
            {
                enabled = false;
                return;
            }
            // Without a headset the Tracked Pose Driver would hold the camera still.
            var pose_driver = GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            if (pose_driver != null) pose_driver.enabled = false;
            Vector3 angles = transform.localEulerAngles;
            yaw = angles.y;
            pitch = angles.x > 180f ? angles.x - 360f : angles.x;
        }

        void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * degrees_per_pixel;
                pitch -= delta.y * degrees_per_pixel;
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                float step = keyboard_degrees_per_second * Time.unscaledDeltaTime;
                if (keyboard.leftArrowKey.isPressed) yaw -= step;
                if (keyboard.rightArrowKey.isPressed) yaw += step;
                if (keyboard.upArrowKey.isPressed) pitch -= step;
                if (keyboard.downArrowKey.isPressed) pitch += step;
            }
            pitch = Mathf.Clamp(pitch, -89f, 89f);
            transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Interaction/GazeButton.cs`

```csharp
// One menu button: an opaque rounded-look panel, a text label and a box collider on the
// "Gaze" layer. Pressed by the Cardboard button while gazed at, or by resting the gaze
// on it for 1.2 s (same as the web prototype). Built in code by HubMenu.
using TMPro;
using UnityEngine;

namespace SunPath
{
    public class GazeButton : GazeTarget
    {
        static readonly Color normal_color = new Color(0.10f, 0.12f, 0.18f);
        static readonly Color hover_color = new Color(0.22f, 0.27f, 0.40f);
        static readonly Color selected_color = new Color(0.95f, 0.62f, 0.20f);
        static readonly Color pressed_color = new Color(1.0f, 0.85f, 0.45f);

        System.Action click;
        System.Func<bool> is_selected;
        MeshRenderer background;
        TextMeshPro text;
        MaterialPropertyBlock block;
        bool hovered;
        float pressed_flash;

        public override float dwell_click_seconds => 1.2f;

        public void build(string label, Vector2 size_m, Material panel_material, System.Action on_click, System.Func<bool> selected = null)
        {
            click = on_click;
            is_selected = selected;
            gameObject.layer = LayerMask.NameToLayer("Gaze");

            var panel = new GameObject("Panel");
            panel.transform.SetParent(transform, false);
            panel.AddComponent<MeshFilter>().sharedMesh = MeshShapes.quad(size_m, "Button panel");
            background = panel.AddComponent<MeshRenderer>();
            background.sharedMaterial = panel_material;
            background.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var box = gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(size_m.x, size_m.y, 0.02f);
            box.isTrigger = true;

            text = WorldText.create(transform, "Label", size_m * new Vector2(0.9f, 0.8f), 0.5f, TextAlignmentOptions.Center);
            text.transform.localPosition = new Vector3(0f, 0f, -0.003f);   // just in front of the panel
            text.text = label;
            block = new MaterialPropertyBlock();
            apply_colors();
        }

        public void set_label(string label)
        {
            if (text != null) text.text = label;
        }

        public override void on_gaze_enter() { hovered = true; }
        public override void on_gaze_exit() { hovered = false; }

        public override void on_press()
        {
            pressed_flash = 0.15f;
            click?.Invoke();
        }

        void Update()
        {
            if (pressed_flash > 0f) pressed_flash -= Time.unscaledDeltaTime;
            apply_colors();
        }

        void apply_colors()
        {
            if (background == null) return;
            bool selected = is_selected != null && is_selected();
            Color color = pressed_flash > 0f ? pressed_color : selected ? selected_color : hovered ? hover_color : normal_color;
            block.SetColor("_Color", color);
            background.SetPropertyBlock(block);
            text.color = selected || pressed_flash > 0f ? new Color(0.08f, 0.06f, 0.04f) : Color.white;
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Interaction/GazePointer.cs`

```csharp
// Gaze + one button. Every frame: a ray from the centre of the view against the "Gaze"
// layer; the hit GazeTarget gets enter/stay/exit, the Cardboard button gives press/hold/
// release, and resting the gaze on a button for its dwell time also presses it.
// Draws a small ring (reticle) in the middle of the view that grows over targets.
// Lives on the Main Camera.
using UnityEngine;

namespace SunPath
{
    public class GazePointer : MonoBehaviour
    {
        public Material reticle_material;           // M_Overlay (SunPath/OverlayUnlit, ZTest Always)
        public float max_distance_m = 1200f;
        public float reticle_distance_m = 1.2f;

        GazeTarget current;
        GazeTarget pressed;
        float dwell_seconds;
        bool dwell_fired;
        int gaze_mask;
        Transform reticle;
        MaterialPropertyBlock reticle_block;

        public GazeTarget current_target => current;

        void Start()
        {
            gaze_mask = LayerMask.GetMask("Gaze");
            if (gaze_mask == 0) Debug.LogError("SUNPATH: layer 'Gaze' is missing (Phase 2: unity command settings.tags_layers set).");
            build_reticle();
        }

        void build_reticle()
        {
            var holder = new GameObject("Reticle");
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = new Vector3(0f, 0f, reticle_distance_m);
            holder.AddComponent<MeshFilter>().sharedMesh = MeshShapes.ring(0.006f, 0.0095f, 32, "Reticle");
            var renderer = holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = reticle_material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            reticle = holder.transform;
            reticle_block = new MaterialPropertyBlock();
        }

        void Update()
        {
            // Menu buttons and the sun target move every frame; make their colliders current.
            Physics.SyncTransforms();
            var ray = new Ray(transform.position, transform.forward);
            GazeTarget hit_target = null;
            if (Physics.Raycast(ray, out RaycastHit hit, max_distance_m, gaze_mask, QueryTriggerInteraction.Collide))
            {
                hit_target = hit.collider.GetComponentInParent<GazeTarget>();
            }

            if (hit_target != current)
            {
                if (current != null) current.on_gaze_exit();
                current = hit_target;
                dwell_seconds = 0f;
                dwell_fired = false;
                if (current != null) current.on_gaze_enter();
            }

            if (current != null)
            {
                dwell_seconds += Time.unscaledDeltaTime;
                current.on_gaze_stay(dwell_seconds);
                bool can_dwell = current.dwell_click_seconds > 0f && pressed == null;
                if (can_dwell && !dwell_fired && dwell_seconds >= current.dwell_click_seconds)
                {
                    dwell_fired = true;
                    current.on_press();
                    current.on_release();
                }
            }

            if (CardboardInput.pressed_this_frame)
            {
                pressed = current;
                dwell_fired = true;   // a real press replaces the dwell click
                if (pressed != null) pressed.on_press();
            }
            if (pressed != null && CardboardInput.held) pressed.on_hold(ray.direction);
            if (CardboardInput.released_this_frame)
            {
                if (pressed != null) pressed.on_release();
                pressed = null;
            }

            update_reticle();
        }

        void update_reticle()
        {
            if (reticle == null) return;
            float dwell_progress = current != null && current.dwell_click_seconds > 0f && !dwell_fired
                ? Mathf.Clamp01(dwell_seconds / current.dwell_click_seconds) : 0f;
            float scale = current != null ? 1.6f + dwell_progress * 1.2f : 1f;
            reticle.localScale = Vector3.one * scale;
            Color color = current != null ? Color.Lerp(new Color(1f, 0.85f, 0.45f, 0.95f), new Color(1f, 0.55f, 0.15f, 1f), dwell_progress) : new Color(1f, 1f, 1f, 0.8f);
            reticle_block.SetColor("_Color", color);
            reticle.GetComponent<MeshRenderer>().SetPropertyBlock(reticle_block);
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Interaction/GazeTarget.cs`

```csharp
// Base class for everything the student can point at with their gaze (menu buttons, the sun).
// GazePointer calls these. A collider on the same object (or a child) on the "Gaze" layer
// makes it hittable.
using UnityEngine;

namespace SunPath
{
    public abstract class GazeTarget : MonoBehaviour
    {
        // Seconds of steady gaze that count as a button press (0 = no dwell click).
        public virtual float dwell_click_seconds => 0f;

        public virtual void on_gaze_enter() { }
        public virtual void on_gaze_exit() { }
        public virtual void on_gaze_stay(float seconds) { }
        public virtual void on_press() { }
        public virtual void on_hold(Vector3 gaze_direction) { }
        public virtual void on_release() { }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Interaction/HubMenu.cs`

```csharp
// The menu at the student's feet: look down (below -20°) and it appears 40° below the
// horizon, in the direction you were facing. It follows your heading while you look
// around, and stays put while you look down at it, so buttons can be aimed at.
//
// Main page                                                     Settings page (screen calibration)
//   [ place · latitude   date · time zone   sun ]               [ SCREEN CALIBRATION  X … dpi · Y … dpi ]
//   [ Sunrise ][ Midday ][ Sunset ][ Night ][ Season › ]        [ Calibrate screen ][ DPI: calibrated ][ Scan viewer QR ]
//   [ Oulu ][ Helsinki ][ Everest ][ Mexico City ][ Chennai ]   [ Reset calibration ][ Performance tour ][ ‹ Back ]
//   [ Labels: on ][ Sun path: on ][ Recenter ][ Settings › ]
//
// No sub-menus for places: Chennai is a single collage place (see PlaceCatalog).
// The Settings page is the in-app configuration of the Cardboard calibration fork:
//   Calibrate screen   opens the fork's two ruler scenes (X DPI, Y DPI) and comes back to the
//                      same place, date and time (two presses: the first one asks to confirm).
//   DPI                switches between the calibrated DPI and the phone's own DPI (remembered).
//   Scan viewer QR     the Cardboard viewer profile (lenses), as the gear icon does.
//   Reset calibration  forgets the saved DPI; the rulers open at the next start (two presses).
//   Performance tour   development builds only (TourRunner).
using System.Collections;
using TMPro;
using UnityEngine;

namespace SunPath
{
    public class HubMenu : MonoBehaviour
    {
        public Transform head;
        public TimeController time_controller;
        public PlaceLoader place_loader;
        public SkyController sky;
        public TourRunner tour_runner;
        public Material panel_material;          // M_UiPanel (SunPath/UnlitColor)

        public float distance_m = 1.4f;
        public float elevation_degrees = -40f;
        public float show_below_degrees = -20f;
        public float hide_above_degrees = -12f;
        public float button_width_m = 0.19f;
        public float button_height_m = 0.07f;
        public float column_spacing_m = 0.205f;
        public float row_spacing_m = 0.085f;
        public float confirm_seconds = 5f;
        public float leave_vr_delay_seconds = 2.5f;

        Transform content;
        Transform main_page;
        Transform settings_page;
        TextMeshPro status_text;
        GazeButton labels_button, sun_path_button, dpi_button, calibrate_button, reset_button;
        float hub_azimuth;
        bool visible;
        bool settings_open;
        float status_timer;
        float calibrate_armed_until;
        float reset_armed_until;
        bool leaving_for_rulers;

        public bool is_settings_open => settings_open;

        void Start()
        {
            build();
            if (head != null) SunPosition.to_azimuth_elevation(head.forward, out hub_azimuth, out _);
            set_visible(false);
        }

        void build()
        {
            content = new GameObject("Content").transform;
            content.SetParent(transform, false);
            main_page = new GameObject("Main page").transform;
            main_page.SetParent(content, false);
            settings_page = new GameObject("Settings page").transform;
            settings_page.SetParent(content, false);

            // Status panel above the buttons (shared by both pages).
            var status = new GameObject("Status");
            status.transform.SetParent(content, false);
            status.transform.localPosition = new Vector3(0f, row_spacing_m * 1.35f, 0f);
            Vector2 status_size = new Vector2(column_spacing_m * 5f, button_height_m * 1.7f);
            status.AddComponent<MeshFilter>().sharedMesh = MeshShapes.quad(status_size, "Status panel");
            var status_panel = status.AddComponent<MeshRenderer>();
            status_panel.sharedMaterial = panel_material;
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", new Color(0.06f, 0.07f, 0.11f));
            status_panel.SetPropertyBlock(block);
            status_text = WorldText.create(status.transform, "Status text", status_size * new Vector2(0.94f, 0.8f), 0.5f, TextAlignmentOptions.MidlineLeft);
            status_text.transform.localPosition = new Vector3(0f, 0f, -0.003f);

            // ---- Main page
            add_row(main_page, 0, new (string, System.Action, System.Func<bool>)[]
            {
                ("Sunrise", () => time_controller.sunrise(), null),
                ("Midday", () => time_controller.midday(), null),
                ("Sunset", () => time_controller.sunset(), null),
                ("Night", () => time_controller.night(), null),
                ("Season ›", () => time_controller.next_season(), null),
            });
            add_place_row(main_page, 1);
            GazeButton[] toggles = add_row(main_page, 2, new (string, System.Action, System.Func<bool>)[]
            {
                ("Labels: on", () => toggle_labels(), null),
                ("Sun path: on", () => toggle_sun_path(), null),
                ("Recenter", () => StartCoroutine(recenter()), null),
                ("Settings ›", () => show_settings(true), null),
            });
            labels_button = toggles[0];
            sun_path_button = toggles[1];
            AppState state = AppState.get();
            if (state != null)
            {
                labels_button.set_label(state.show_labels ? "Labels: on" : "Labels: off");
                sun_path_button.set_label(state.show_sun_path ? "Sun path: on" : "Sun path: off");
            }

            // ---- Settings page (screen calibration of the Cardboard fork)
            GazeButton[] calibration = add_row(settings_page, 0, new (string, System.Action, System.Func<bool>)[]
            {
                ("Calibrate screen", () => press_calibrate(), null),
                ("DPI: calibrated", () => toggle_dpi(), null),
                ("Scan viewer QR", () => PlatformHooks.scan_viewer?.Invoke(), null),
            });
            calibrate_button = calibration[0];
            dpi_button = calibration[1];
            GazeButton[] more = add_row(settings_page, 1, new (string, System.Action, System.Func<bool>)[]
            {
                ("Reset calibration", () => press_reset(), null),
                ("Performance tour", () => start_tour(), null),
                ("‹ Back", () => show_settings(false), null),
            });
            reset_button = more[0];
            if (!TourRunner.available || tour_runner == null) more[1].gameObject.SetActive(false);
            if (PlatformHooks.get_dpi_scaling != null) dpi_button.set_label(PlatformHooks.get_dpi_scaling() ? "DPI: calibrated" : "DPI: original");
            if (PlatformHooks.open_calibration == null) calibrate_button.gameObject.SetActive(false);
            if (PlatformHooks.set_dpi_scaling == null) dpi_button.gameObject.SetActive(false);
            if (PlatformHooks.scan_viewer == null) calibration[2].gameObject.SetActive(false);
            if (PlatformHooks.reset_calibration == null) reset_button.gameObject.SetActive(false);

            show_settings(false);
        }

        static string current_place() => AppState.get() != null ? AppState.get().place_key : "";

        void add_place_row(Transform page, int row)
        {
            var items = new (string, System.Action, System.Func<bool>)[PlaceCatalog.keys.Length];
            for (int index = 0; index < PlaceCatalog.keys.Length; index++)
            {
                string key = PlaceCatalog.keys[index];
                items[index] = (PlaceCatalog.title(key), () => place_loader.switch_to(key), () => current_place() == key);
            }
            add_row(page, row, items);
        }

        GazeButton[] add_row(Transform page, int row, (string label, System.Action action, System.Func<bool> selected)[] items)
        {
            var buttons = new GazeButton[items.Length];
            float start = -(items.Length - 1) * 0.5f * column_spacing_m;
            for (int index = 0; index < items.Length; index++)
            {
                var holder = new GameObject("Button " + items[index].label);
                holder.transform.SetParent(page, false);
                holder.transform.localPosition = new Vector3(start + index * column_spacing_m, -row * row_spacing_m, 0f);
                GazeButton button = holder.AddComponent<GazeButton>();
                button.build(items[index].label, new Vector2(button_width_m, button_height_m), panel_material, items[index].action, items[index].selected);
                buttons[index] = button;
            }
            return buttons;
        }

        public void show_settings(bool open)
        {
            settings_open = open;
            main_page.gameObject.SetActive(!open);
            settings_page.gameObject.SetActive(open);
            disarm_confirmations();
            status_timer = 0f;
        }

        void toggle_labels()
        {
            AppState state = AppState.get();
            if (state == null) return;
            state.show_labels = !state.show_labels;
            labels_button.set_label(state.show_labels ? "Labels: on" : "Labels: off");
        }

        void toggle_sun_path()
        {
            AppState state = AppState.get();
            if (state == null) return;
            state.show_sun_path = !state.show_sun_path;
            sun_path_button.set_label(state.show_sun_path ? "Sun path: on" : "Sun path: off");
        }

        void toggle_dpi()
        {
            if (PlatformHooks.get_dpi_scaling == null || PlatformHooks.set_dpi_scaling == null) return;
            bool enabled = !PlatformHooks.get_dpi_scaling();
            PlatformHooks.set_dpi_scaling(enabled);
            dpi_button.set_label(enabled ? "DPI: calibrated" : "DPI: original");
            status_timer = 0f;
        }

        // First press arms the button (it asks to press again), the second one acts.
        void press_calibrate()
        {
            if (PlatformHooks.open_calibration == null || leaving_for_rulers) return;
            if (Time.unscaledTime > calibrate_armed_until)
            {
                calibrate_armed_until = Time.unscaledTime + confirm_seconds;
                calibrate_button.set_label("Press again: rulers");
                say("Screen calibration\nPress again to open the rulers.\nYou will take the phone out of the viewer.", confirm_seconds);
                return;
            }
            StartCoroutine(leave_for_rulers());
        }

        IEnumerator leave_for_rulers()
        {
            leaving_for_rulers = true;
            disarm_confirmations();
            say("Take the phone out of the viewer.\nThe rulers open in a moment.", leave_vr_delay_seconds + 1f);
            yield return new WaitForSecondsRealtime(leave_vr_delay_seconds);
            if (place_loader != null && place_loader.fader != null) yield return place_loader.fader.fade_to(1f, 0.3f);
            Debug.Log("SUNPATH_CALIBRATION opening the rulers from the menu");
            PlatformHooks.open_calibration?.Invoke();
        }

        void press_reset()
        {
            if (PlatformHooks.reset_calibration == null) return;
            if (Time.unscaledTime > reset_armed_until)
            {
                reset_armed_until = Time.unscaledTime + confirm_seconds;
                reset_button.set_label("Press again: reset");
                return;
            }
            PlatformHooks.reset_calibration();
            disarm_confirmations();
            say("Calibration reset\nThe phone's own DPI is used now.\nThe rulers open at the next start.", 5f);
            status_timer = 0f;
        }

        // UnityEngine.Object references are compared with == (not ?.), because Unity's
        // destroyed-object check only works through its == operator.
        void say(string message, float seconds)
        {
            if (place_loader != null && place_loader.toast != null) place_loader.toast.show(message, seconds);
        }

        void disarm_confirmations()
        {
            calibrate_armed_until = 0f;
            reset_armed_until = 0f;
            if (calibrate_button != null) calibrate_button.set_label("Calibrate screen");
            if (reset_button != null) reset_button.set_label("Reset calibration");
        }

        void start_tour()
        {
            if (tour_runner == null) return;
            show_settings(false);
            tour_runner.start_tour();
        }

        IEnumerator recenter()
        {
            PlatformHooks.recenter?.Invoke();
            yield return null;   // the headset pose resets on the next frame
            yield return null;
            if (place_loader != null) place_loader.recenter_to_view();
        }

        void set_visible(bool value)
        {
            visible = value;
            content.gameObject.SetActive(value);
            if (!value && settings_open) show_settings(false);   // always reopens on the main page
        }

        void LateUpdate()
        {
            if (head == null || content == null) return;
            SunPosition.to_azimuth_elevation(head.forward, out float gaze_azimuth, out float gaze_elevation);
            if (!visible && gaze_elevation < show_below_degrees) set_visible(true);
            else if (visible && gaze_elevation > hide_above_degrees && !leaving_for_rulers) set_visible(false);
            if (gaze_elevation > show_below_degrees)
            {
                float follow = 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime);
                hub_azimuth = Mathf.Repeat(Mathf.LerpAngle(hub_azimuth, gaze_azimuth, follow), 360f);
            }
            Vector3 position = head.position + SunPosition.direction(hub_azimuth, elevation_degrees) * distance_m;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - head.position, Vector3.up));

            bool armed_expired = (calibrate_armed_until > 0f && Time.unscaledTime > calibrate_armed_until)
                                 || (reset_armed_until > 0f && Time.unscaledTime > reset_armed_until);
            if (armed_expired && !leaving_for_rulers) disarm_confirmations();

            if (!visible) return;
            status_timer -= Time.unscaledDeltaTime;
            if (status_timer <= 0f)
            {
                status_timer = 0.25f;
                if (settings_open) update_settings_status();
                else update_status();
            }
        }

        void update_settings_status()
        {
            string summary = PlatformHooks.calibration_summary != null ? PlatformHooks.calibration_summary() : "not available in the Editor";
            string scaling = PlatformHooks.get_dpi_scaling == null ? "" : PlatformHooks.get_dpi_scaling() ? "  ·  using calibrated DPI" : "  ·  using the phone's own DPI";
            status_text.text = "<b>SCREEN CALIBRATION</b>\n" + summary + scaling;
        }

        void update_status()
        {
            AppState state = AppState.get();
            if (state == null || sky == null || !sky.has_place) return;
            LocationFile location = sky.location;
            float latitude = location.viewpoint.latitude;
            string hemisphere = latitude >= 0f ? "N" : "S";
            SunPosition.SunSky sun = sky.current_sun;
            status_text.text =
                "<b>" + PlaceCatalog.title(state.place_key).ToUpperInvariant() + "</b> · " + Mathf.Abs(latitude).ToString("0.0") + "°" + hemisphere + "\n" +
                SunTimes.date_label(state.day_of_year) + " · " + SunTimes.clock(state.local_minutes) + " " + PlaceCatalog.zone_name(state.place_key, location, state.day_of_year) +
                "    sun " + sun.elevation_degrees.ToString("0.0") + "°  " + Mathf.RoundToInt(sun.azimuth_degrees) + "° " + SunTimes.compass(sun.azimuth_degrees);
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Interaction/SunTarget.cs`

```csharp
// "Carry the sun": gaze at the sun, hold the Cardboard button and move your head along
// the sun's path; the clock follows. A sphere collider (on the Gaze layer) is kept at the
// sun's position in the sky every frame.
using UnityEngine;

namespace SunPath
{
    [RequireComponent(typeof(SphereCollider))]
    public class SunTarget : GazeTarget
    {
        public SkyController sky;
        public Toast toast;
        public float distance_m = 850f;
        public float grab_radius_degrees = 3f;
        public float search_window_minutes = 240f;

        bool carrying;
        SphereCollider sphere;

        void Awake()
        {
            sphere = GetComponent<SphereCollider>();
            sphere.isTrigger = true;
            gameObject.layer = LayerMask.NameToLayer("Gaze");
        }

        void LateUpdate()
        {
            if (sky == null || !sky.has_place) return;
            transform.position = sky.sun_direction * distance_m;
            sphere.radius = distance_m * Mathf.Tan(grab_radius_degrees * Mathf.Deg2Rad);
            // Only grabbable while visible in the sky (or while already being carried).
            sphere.enabled = carrying || sky.current_sun.elevation_degrees > -3f;
        }

        public override void on_press()
        {
            carrying = sky != null && sky.has_place;
        }

        public override void on_hold(Vector3 gaze_direction)
        {
            if (!carrying) return;
            AppState state = AppState.get();
            if (state == null) return;
            SunPosition.Place place = sky.location.place();
            int day = state.day_of_year;
            float best_minutes = state.local_minutes;
            float best_alignment = -2f;
            // Coarse search along today's path near the current time, then refine.
            for (float offset = -search_window_minutes; offset <= search_window_minutes; offset += 2f)
            {
                float minutes = Mathf.Clamp(state.local_minutes + offset, 0f, 1439.5f);
                float alignment = alignment_at(place, day, minutes, gaze_direction);
                if (alignment > best_alignment) { best_alignment = alignment; best_minutes = minutes; }
            }
            float coarse = best_minutes;
            for (float offset = -2f; offset <= 2f; offset += 0.25f)
            {
                float minutes = Mathf.Clamp(coarse + offset, 0f, 1439.5f);
                float alignment = alignment_at(place, day, minutes, gaze_direction);
                if (alignment > best_alignment) { best_alignment = alignment; best_minutes = minutes; }
            }
            state.set_time(day, best_minutes);
        }

        static float alignment_at(SunPosition.Place place, int day, float minutes, Vector3 gaze_direction)
        {
            SunPosition.SunSky sun = SunPosition.solar_position(place, day, minutes);
            return Vector3.Dot(SunPosition.direction(sun.azimuth_degrees, sun.elevation_degrees), gaze_direction);
        }

        public override void on_release()
        {
            if (!carrying) return;
            carrying = false;
            AppState state = AppState.get();
            if (toast != null && state != null)
            {
                SunPosition.SunSky sun = sky.current_sun;
                toast.show(SunTimes.clock(state.local_minutes) + ": the sun is " + sun.elevation_degrees.ToString("0.0") + "° high, in the " + SunTimes.compass(sun.azimuth_degrees) + ".");
            }
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Interaction/TargetHint.cs`

```csharp
// An orange arrow just below the centre of the view that points toward a sky direction
// (the sun after a preset) until the student looks there. Replaces the web prototype's
// camera turn: in a headset the app must never rotate the student's view.
using UnityEngine;

namespace SunPath
{
    public class TargetHint : MonoBehaviour
    {
        public Transform head;
        public Material overlay_material;        // M_Overlay
        public float distance_m = 1.3f;
        public float drop_m = 0.22f;              // below the centre of the view
        public float found_angle_degrees = 18f;   // hide once the target is this close to the gaze
        public float timeout_seconds = 10f;

        Transform arrow;
        MaterialPropertyBlock block;
        Vector3 target_direction;
        float remaining_seconds;

        void Start()
        {
            var holder = new GameObject("Arrow");
            holder.transform.SetParent(transform, false);
            holder.AddComponent<MeshFilter>().sharedMesh = MeshShapes.arrow();
            var renderer = holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = overlay_material;
            block = new MaterialPropertyBlock();
            block.SetColor("_Color", new Color(1f, 0.62f, 0.2f, 0.95f));
            renderer.SetPropertyBlock(block);
            arrow = holder.transform;
            arrow.localScale = Vector3.one * 0.09f;
            holder.SetActive(false);
        }

        public void point_to(float azimuth_degrees, float elevation_degrees)
        {
            target_direction = SunPosition.direction(azimuth_degrees, elevation_degrees);
            remaining_seconds = timeout_seconds;
        }

        public void clear()
        {
            remaining_seconds = 0f;
        }

        void LateUpdate()
        {
            if (arrow == null || head == null) return;
            remaining_seconds -= Time.unscaledDeltaTime;
            bool found = Vector3.Angle(head.forward, target_direction) < found_angle_degrees;
            if (remaining_seconds <= 0f || found)
            {
                remaining_seconds = 0f;
                if (arrow.gameObject.activeSelf) arrow.gameObject.SetActive(false);
                return;
            }
            if (!arrow.gameObject.activeSelf) arrow.gameObject.SetActive(true);
            Vector3 local = head.InverseTransformDirection(target_direction);
            float angle = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
            arrow.position = head.position + head.forward * distance_m - head.up * drop_m;
            arrow.rotation = head.rotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Interaction/TimeController.cs`

```csharp
// The time presets of the menu: Sunrise, Midday, Sunset, Night, Season.
// Each one moves AppState's clock, tells the student what happened (toast) and, because
// in VR we must never turn the student's head for them, points an arrow at the sun.
// Sunrise/sunset are measured against the place's real skyline (mountains, buildings),
// like the web prototype.
using UnityEngine;

namespace SunPath
{
    public class TimeController : MonoBehaviour
    {
        public SkyController sky;
        public Toast toast;
        public TargetHint hint;

        System.Func<float, float> skyline => azimuth => sky.location.skyline_at(azimuth);

        bool ready(out AppState state)
        {
            state = AppState.get();
            return state != null && sky != null && sky.has_place;
        }

        public void sunrise()
        {
            if (!ready(out AppState state)) return;
            SunPosition.Place place = sky.location.place();
            int day = state.day_of_year;
            if (SunTimes.find_rise(place, skyline, day, out float minutes))
            {
                state.set_time(day, minutes + 1f);   // one minute after: the sun is just visible
                SunPosition.SunSky sun = SunPosition.solar_position(place, day, minutes);
                announce("Sunrise " + SunTimes.clock(minutes) + ", in the " + SunTimes.compass(sun.azimuth_degrees) + " (" + Mathf.RoundToInt(sun.azimuth_degrees) + "°)", sun);
            }
            else
            {
                announce_no_crossing(place, day);
                midday();
            }
        }

        public void midday()
        {
            if (!ready(out AppState state)) return;
            SunPosition.Place place = sky.location.place();
            int day = state.day_of_year;
            float noon = SunTimes.solar_noon(place, day);
            state.set_time(day, noon);
            SunPosition.SunSky sun = SunPosition.solar_position(place, day, noon);
            string where = sun.elevation_degrees >= 0f ? " high in the " : " below the horizon in the ";
            announce("Midday " + SunTimes.clock(noon) + ": the sun is " + sun.elevation_degrees.ToString("0.0") + "°" + where + SunTimes.compass(sun.azimuth_degrees), sun);
        }

        public void sunset()
        {
            if (!ready(out AppState state)) return;
            SunPosition.Place place = sky.location.place();
            int day = state.day_of_year;
            if (SunTimes.find_set(place, skyline, day, out float minutes))
            {
                state.set_time(day, minutes - 1f);
                SunPosition.SunSky sun = SunPosition.solar_position(place, day, minutes);
                announce("Sunset " + SunTimes.clock(minutes) + ", in the " + SunTimes.compass(sun.azimuth_degrees) + " (" + Mathf.RoundToInt(sun.azimuth_degrees) + "°)", sun);
            }
            else
            {
                announce_no_crossing(place, day);
                midday();
            }
        }

        public void night()
        {
            if (!ready(out AppState state)) return;
            SunPosition.Place place = sky.location.place();
            int day = state.day_of_year;
            float midnight = SunTimes.solar_noon(place, day) + 720f;
            SunPosition.SunSky sun = SunPosition.solar_position(place, day, midnight);
            state.set_time(day, midnight);
            string message;
            if (sun.elevation_degrees > 0f) message = "Midnight sun: at solar midnight the sun is still " + sun.elevation_degrees.ToString("0.0") + "° up.";
            else if (sun.elevation_degrees > -6f) message = "Solar midnight: the sun is only " + (-sun.elevation_degrees).ToString("0.0") + "° below the horizon, so the sky stays light.";
            else message = "Solar midnight: the sun is " + Mathf.RoundToInt(-sun.elevation_degrees) + "° below the horizon.";
            if (toast != null) toast.show(message);
            if (hint != null) hint.clear();
        }

        public void next_season()
        {
            if (!ready(out AppState state)) return;
            SunTimes.Season season = SunTimes.next_season(state.day_of_year);
            state.set_time(season.day, state.local_minutes);
            float daylight = SunTimes.daylight_minutes(sky.location.place(), skyline, season.day);
            if (toast != null) toast.show(season.name + ": daylight " + SunTimes.duration(daylight) + ".");
        }

        void announce(string message, SunPosition.SunSky sun)
        {
            if (toast != null) toast.show(message);
            if (hint != null) hint.point_to(sun.azimuth_degrees, sun.elevation_degrees);
        }

        void announce_no_crossing(SunPosition.Place place, int day)
        {
            float noon = SunTimes.solar_noon(place, day);
            bool up_at_noon = SunTimes.clearance(place, skyline, day, noon) >= 0f;
            string message = up_at_noon ? "The sun does not set today: midnight sun." : "The sun stays below the horizon all day today.";
            if (toast != null) toast.show(message);
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Feedback/PerformanceHud.cs`

```csharp
// Frame rate, draw calls and triangles, for the optimisation work (course Part 4).
// Development builds and the Editor only (the profiler counters exist only there).
// Shows a small line of text low in the view (the person testing the phone reads it out)
// and writes a SUNPATH_PERF line to the log every few seconds. TourRunner reads the
// counters below for its end-of-tour summary.
using TMPro;
using Unity.Profiling;
using UnityEngine;

namespace SunPath
{
    public class PerformanceHud : MonoBehaviour
    {
        public Transform head;
        public bool show_text = true;
        public float log_every_seconds = 2f;

        ProfilerRecorder draw_calls;
        ProfilerRecorder triangles;
        ProfilerRecorder set_pass_calls;
        TextMeshPro text;
        float frame_seconds_sum;
        int frame_count;
        float log_timer;

        public float last_fps { get; private set; }
        public float last_frame_ms { get; private set; }
        public long last_draw_calls => draw_calls.Valid ? draw_calls.LastValue : -1;
        public long last_triangles => triangles.Valid ? triangles.LastValue : -1;

        void OnEnable()
        {
            if (!Debug.isDebugBuild) { enabled = false; return; }
            draw_calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            set_pass_calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        }

        void OnDisable()
        {
            if (draw_calls.Valid) draw_calls.Dispose();
            if (triangles.Valid) triangles.Dispose();
            if (set_pass_calls.Valid) set_pass_calls.Dispose();
        }

        void Start()
        {
            if (!show_text || head == null) return;
            text = WorldText.create(transform, "Perf text", new Vector2(0.8f, 0.05f), 0.3f, TextAlignmentOptions.Center, wrap: false);
            text.color = new Color(0.7f, 1f, 0.7f, 0.9f);
        }

        void Update()
        {
            frame_seconds_sum += Time.unscaledDeltaTime;
            frame_count++;
            log_timer += Time.unscaledDeltaTime;
            if (log_timer < log_every_seconds) return;

            last_frame_ms = frame_seconds_sum / Mathf.Max(frame_count, 1) * 1000f;
            last_fps = 1000f / Mathf.Max(last_frame_ms, 0.01f);
            string counters = draw_calls.Valid
                ? " draw_calls=" + draw_calls.LastValue + " set_pass=" + set_pass_calls.LastValue + " triangles=" + triangles.LastValue
                : "";
            AppState state = AppState.get();
            Debug.Log("SUNPATH_PERF place=" + (state != null ? state.place_key : "?") + " fps=" + last_fps.ToString("0.0") + " frame_ms=" + last_frame_ms.ToString("0.00") + counters);
            if (text != null) text.text = last_fps.ToString("0") + " fps  " + last_frame_ms.ToString("0.0") + " ms" + (draw_calls.Valid ? "  " + draw_calls.LastValue + " draws  " + (triangles.LastValue / 1000f).ToString("0.0") + "k tris" : "");
            frame_seconds_sum = 0f;
            frame_count = 0;
            log_timer = 0f;
        }

        void LateUpdate()
        {
            if (text == null || head == null) return;
            Quaternion look = head.rotation * Quaternion.Euler(25f, 0f, 0f);
            text.transform.position = head.position + look * Vector3.forward * 1.6f;
            text.transform.rotation = Quaternion.LookRotation(text.transform.position - head.position, head.up);
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Feedback/ScreenFader.cs`

```csharp
// A black quad just in front of the eyes, used to fade out and in while places switch
// (prevents a jarring jump and hides the frame where the new scene appears).
using System.Collections;
using UnityEngine;

namespace SunPath
{
    public class ScreenFader : MonoBehaviour
    {
        public Material overlay_material;    // M_Fader (SunPath/OverlayUnlit, ZTest Always, queue 4100)

        MeshRenderer quad;
        MaterialPropertyBlock block;
        float alpha;

        public float current_alpha => alpha;

        void Awake()
        {
            var holder = new GameObject("Fade quad");
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = new Vector3(0f, 0f, 0.15f);
            holder.AddComponent<MeshFilter>().sharedMesh = MeshShapes.quad(new Vector2(1f, 1f), "Fade quad");
            quad = holder.AddComponent<MeshRenderer>();
            quad.sharedMaterial = overlay_material;
            block = new MaterialPropertyBlock();
            set_alpha(0f);
        }

        public IEnumerator fade_to(float target, float seconds)
        {
            float start = alpha;
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                set_alpha(Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / seconds)));
                yield return null;
            }
            set_alpha(target);
        }

        void set_alpha(float value)
        {
            alpha = value;
            block.SetColor("_Color", new Color(0f, 0f, 0f, value));
            quad.SetPropertyBlock(block);
            quad.enabled = value > 0.001f;
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Feedback/Toast.cs`

```csharp
// Short messages ("Sunrise 06:37, in the ESE (111°)") floating 1.8 m in front of the
// student, a little below the centre of the view, gently following the head, fading out.
using TMPro;
using UnityEngine;

namespace SunPath
{
    public class Toast : MonoBehaviour
    {
        public Transform head;
        public Material background_material;    // M_ToastPanel (SunPath/OverlayUnlit, ZTest LEqual, queue 3000)
        public float distance_m = 1.8f;
        public float below_centre_degrees = 12f;
        public Vector2 box_size_m = new Vector2(1.1f, 0.24f);

        TextMeshPro text;
        MeshRenderer background;
        MaterialPropertyBlock block;
        float remaining_seconds;
        float total_seconds = 1f;

        public string current_message => text != null ? text.text : "";
        public bool is_showing => remaining_seconds > 0f;

        void Awake()
        {
            var panel = new GameObject("Background");
            panel.transform.SetParent(transform, false);
            panel.transform.localPosition = new Vector3(0f, 0f, 0.004f);
            panel.AddComponent<MeshFilter>().sharedMesh = MeshShapes.quad(box_size_m + new Vector2(0.06f, 0.05f), "Toast panel");
            background = panel.AddComponent<MeshRenderer>();
            background.sharedMaterial = background_material;
            block = new MaterialPropertyBlock();
            text = WorldText.create(transform, "Text", box_size_m, 0.45f, TextAlignmentOptions.Center);
            set_alpha(0f);
        }

        public void show(string message, float seconds = 4f)
        {
            text.text = message;
            total_seconds = Mathf.Max(seconds, 0.5f);
            remaining_seconds = total_seconds;
            Debug.Log("SUNPATH_TOAST " + message.Replace("\n", " | "));
            if (head != null) place(1f);
        }

        void LateUpdate()
        {
            if (remaining_seconds <= 0f) return;
            remaining_seconds -= Time.unscaledDeltaTime;
            float fade_in = Mathf.Clamp01((total_seconds - remaining_seconds) / 0.2f);
            float fade_out = Mathf.Clamp01(remaining_seconds / 0.6f);
            set_alpha(Mathf.Min(fade_in, fade_out));
            if (head != null) place(1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
        }

        void place(float follow)
        {
            Quaternion look = head.rotation * Quaternion.Euler(below_centre_degrees, 0f, 0f);
            Vector3 target = head.position + look * Vector3.forward * distance_m;
            transform.position = Vector3.Lerp(transform.position, target, follow);
            transform.rotation = Quaternion.LookRotation(transform.position - head.position, head.up);
        }

        void set_alpha(float alpha)
        {
            if (text != null) text.alpha = alpha;
            if (background != null)
            {
                block.SetColor("_Color", new Color(0.05f, 0.06f, 0.10f, 0.82f * alpha));
                background.SetPropertyBlock(block);
                background.enabled = alpha > 0.001f;
            }
        }
    }
}
```

#### `Assets/SunPath/Scripts/Runtime/Feedback/TourRunner.cs`

```csharp
// Performance tour for testing on a phone (development builds and the Editor).
// Started by a person from the menu: Settings › Performance tour. Visits every place,
// runs every time preset, measures the frame rate, and at the end shows one line per
// place on a toast for the person to read out (or photograph):
//     oulu  59.6 fps avg · 54.2 worst · 23 draws · 41.0k tris
// "worst" is the slowest one-second window. The same lines go to the log as SUNPATH_TOUR.
// Budget (Phase 8): avg ≥ 55 fps, worst ≥ 45 fps, ≤ 80 draw calls, ≤ 150k triangles.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SunPath
{
    public class TourRunner : MonoBehaviour
    {
        public PlaceLoader place_loader;
        public TimeController time_controller;
        public PerformanceHud performance;
        public Toast toast;
        public float seconds_per_view = 4f;
        public float settle_seconds = 1f;         // ignored after each change (loading, fading)

        public bool is_running { get; private set; }
        public string last_summary { get; private set; } = "";

        public static bool available => Debug.isDebugBuild || Application.isEditor;

        public void start_tour()
        {
            if (is_running || !available) return;
            StartCoroutine(tour());
        }

        IEnumerator tour()
        {
            is_running = true;
            Debug.Log("SUNPATH_TOUR start");
            var lines = new List<string>();
            foreach (string key in PlaceCatalog.keys)
            {
                place_loader.switch_to(key);
                yield return new WaitUntil(() => !place_loader.is_busy && place_loader.loaded_key == key);
                var measure = new Measurement();
                yield return view(measure, null);
                yield return view(measure, time_controller.sunrise);
                yield return view(measure, time_controller.midday);
                yield return view(measure, time_controller.sunset);
                yield return view(measure, time_controller.night);
                string line = key + "  " + measure.average_fps.ToString("0.0") + " fps avg · " + measure.worst_fps.ToString("0.0") + " worst";
                if (performance != null && performance.last_draw_calls >= 0)
                    line += " · " + performance.last_draw_calls + " draws · " + (performance.last_triangles / 1000f).ToString("0.0") + "k tris";
                Debug.Log("SUNPATH_TOUR " + line);
                lines.Add(line);
            }
            last_summary = string.Join("\n", lines);
            Debug.Log("SUNPATH_TOUR_DONE");
            if (toast != null) toast.show("Performance tour\n" + last_summary, 40f);
            is_running = false;
        }

        IEnumerator view(Measurement measure, System.Action preset)
        {
            preset?.Invoke();
            float settle_until = Time.realtimeSinceStartup + settle_seconds;
            while (Time.realtimeSinceStartup < settle_until) yield return null;
            float end = Time.realtimeSinceStartup + seconds_per_view;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                measure.add(Time.unscaledDeltaTime);
            }
        }

        class Measurement
        {
            float total_seconds;
            int total_frames;
            float window_seconds;
            int window_frames;
            float worst_window_fps = float.MaxValue;

            public float average_fps => total_seconds > 0f ? total_frames / total_seconds : 0f;
            public float worst_fps => worst_window_fps == float.MaxValue ? average_fps : worst_window_fps;

            public void add(float frame_seconds)
            {
                total_seconds += frame_seconds;
                total_frames++;
                window_seconds += frame_seconds;
                window_frames++;
                if (window_seconds >= 1f)
                {
                    worst_window_fps = Mathf.Min(worst_window_fps, window_frames / window_seconds);
                    window_seconds = 0f;
                    window_frames = 0;
                }
            }
        }
    }
}
```

### A.5 Platform: Cardboard (calibration fork)

#### `Assets/SunPath/Scripts/Platform/CalibrationFlow.cs`

```csharp
// How Sun Path uses the ruler scenes of the Cardboard DPI-calibration fork
// (com.vrsystems.cardboard-calibration, Runtime/Ruler/):
//
//   build index 0  Ruler_Scene_xdpi   the student matches a ruler on screen → X DPI
//   build index 1  Ruler_Scene_ydpi   same for Y DPI
//   build index 2  Core               our VR scene
// Each ruler scene saves its value in PlayerPrefs (SavedXDPI / SavedYDPI, and the ruler
// size in RulerWidthX / RulerWidthY); its "Done" button (SceneSwap) loads build index + 1.
// The fork's XRLoader reads DPICalculator.CalculatedXDPI/YDPI whenever Cardboard starts.
//
// App start (index 0 opens first):
//   * DPI saved before and skip_rulers_when_saved → restore the saved values and go straight
//     to Core. The menu (Settings › Calibrate screen) reopens the rulers at any time.
//   * Nothing saved (first run, or after Settings › Reset calibration) → the rulers show.
// From the menu: open_rulers_from_menu() remembers place/date/time (AppState), loads index 0;
// the fork's two "Done" buttons lead back to Core, which continues where the student was.
//
// The fork's DisableVR component turns XR off in the ruler scenes and on again for any
// later scene. It sits on each ruler scene's Main Camera and calls DontDestroyOnLoad, so
// those cameras (enabled, tagged MainCamera, with an AudioListener) follow the student into
// Core. Left alone they would draw the whole scene again under ours, twice per frame in
// stereo, and could be returned by Camera.main. In VR scenes we switch their Camera and
// AudioListener off and untag them (DisableVR itself must keep running: it restarts XR),
// and before reopening the rulers we destroy them, so they never pile up.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunPath.Platform
{
    public static class CalibrationFlow
    {
        public const int ruler_x_index = 0;
        public const int ruler_y_index = 1;
        public const int core_index = 2;

        // Classroom default: calibrate once per phone, recalibrate from the menu when needed.
        public const bool skip_rulers_when_saved = true;

        // PlayerPrefs keys written by the fork's DPICalculator.
        public const string saved_x_key = "SavedXDPI";
        public const string saved_y_key = "SavedYDPI";
        public const string ruler_width_x_key = "RulerWidthX";
        public const string ruler_width_y_key = "RulerWidthY";

        static bool opened_from_menu;

        public static bool has_saved_calibration => PlayerPrefs.HasKey(saved_x_key) && PlayerPrefs.HasKey(saved_y_key);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void reset_statics()
        {
            opened_from_menu = false;
            SceneManager.sceneLoaded -= on_scene_loaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void install()
        {
            SceneManager.sceneLoaded += on_scene_loaded;
        }

        static void on_scene_loaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;            // place scenes load additively
            if (scene.buildIndex >= core_index)
            {
                opened_from_menu = false;
                silence_ruler_cameras();
                return;
            }
            if (scene.buildIndex == ruler_x_index && !opened_from_menu && skip_rulers_when_saved && has_saved_calibration)
            {
                restore_saved_values();
                Debug.Log("SUNPATH_CALIBRATION saved DPI restored, rulers skipped (" + summary() + ")");
                SceneManager.LoadScene(core_index);
            }
        }

        public static void restore_saved_values()
        {
            DPICalculator.CalculatedXDPI = PlayerPrefs.GetFloat(saved_x_key, 0f);
            DPICalculator.CalculatedYDPI = PlayerPrefs.GetFloat(saved_y_key, 0f);
        }

        public static void open_rulers_from_menu()
        {
            AppState state = AppState.get();
            if (state != null) state.remember_for_return();
            opened_from_menu = true;
            foreach (DisableVR persisted in Object.FindObjectsByType<DisableVR>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Object.Destroy(persisted.gameObject);   // the ruler scene brings a fresh one
            }
            Debug.Log("SUNPATH_CALIBRATION loading the ruler scenes");
            SceneManager.LoadScene(ruler_x_index);
        }

        public static void forget_saved_calibration()
        {
            foreach (string key in new[] { saved_x_key, saved_y_key, ruler_width_x_key, ruler_width_y_key }) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            DPICalculator.CalculatedXDPI = 0f;   // 0 = the fork falls back to Screen.dpi
            DPICalculator.CalculatedYDPI = 0f;
            CardboardSession.apply_dpi_scaling(CardboardSession.dpi_scaling_enabled);   // pushes the screen parameters again
            Debug.Log("SUNPATH_CALIBRATION reset: using Screen.dpi " + Screen.dpi.ToString("0"));
        }

        public static string summary()
        {
            if (!has_saved_calibration) return "not calibrated: using the phone's own DPI (" + Screen.dpi.ToString("0") + ")";
            return "X " + PlayerPrefs.GetFloat(saved_x_key).ToString("0.0") + " dpi · Y " + PlayerPrefs.GetFloat(saved_y_key).ToString("0.0") + " dpi (saved)";
        }

        static void silence_ruler_cameras()
        {
            foreach (DisableVR persisted in Object.FindObjectsByType<DisableVR>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var ruler_camera = persisted.GetComponent<Camera>();
                if (ruler_camera != null) ruler_camera.enabled = false;
                var listener = persisted.GetComponent<AudioListener>();
                if (listener != null) listener.enabled = false;
                if (persisted.CompareTag("MainCamera")) persisted.gameObject.tag = "Untagged";
            }
        }
    }
}
```

#### `Assets/SunPath/Scripts/Platform/CardboardSession.cs`

```csharp
// Cardboard housekeeping for the Core (VR) scene, based on the plugin sample's
// CardboardStartup, adapted to the DPI-calibration fork (com.vrsystems.cardboard-calibration):
//  - keeps the screen on; once Cardboard is running, scans the viewer's QR code if none is saved;
//  - handles the overlay's gear (re-scan) and X (quit) buttons and applies new viewer params;
//  - does NOT recenter on a held trigger (the sample does): holding the button carries the sun;
//  - fills PlatformHooks for the menu: Recenter and the Settings page (screen calibration):
//    DPI scaling on/off (remembered in PlayerPrefs), open the rulers, reset, scan the viewer.
//    The fork's own DpiScalingToggle flips scaling on EVERY screen tap (= every Cardboard
//    button press), so it is not used; the menu's DPI button replaces it.
// The fork's DisableVR starts XR a frame or two AFTER Core loads. Until then the plugin is
// not running: in this fork Api.UpdateScreenParams() no longer checks for that, and
// Api.HasDeviceParams() just answers false, so everything here waits for xr_running().
using System.Collections;
using Google.XR.Cardboard;
using UnityEngine;

namespace SunPath.Platform
{
    public class CardboardSession : MonoBehaviour
    {
        const string dpi_scaling_key = "SunPath.DpiScaling";

        public static bool dpi_scaling_enabled => PlayerPrefs.GetInt(dpi_scaling_key, 1) == 1;

        public static bool xr_running()
        {
            // Fully qualified: both Google.XR.Cardboard and UnityEngine.XR.Management have an XRLoader.
            UnityEngine.XR.Management.XRGeneralSettings settings = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            return settings != null && settings.Manager != null && settings.Manager.isInitializationComplete && settings.Manager.activeLoader != null;
        }

        void Awake()
        {
            PlatformHooks.recenter = recenter;
            PlatformHooks.get_dpi_scaling = () => dpi_scaling_enabled;
            PlatformHooks.set_dpi_scaling = set_dpi_scaling;
            PlatformHooks.open_calibration = CalibrationFlow.open_rulers_from_menu;
            PlatformHooks.reset_calibration = CalibrationFlow.forget_saved_calibration;
            PlatformHooks.scan_viewer = scan_viewer;
            PlatformHooks.calibration_summary = CalibrationFlow.summary;
        }

        void OnDestroy()
        {
            PlatformHooks.recenter = null;
            PlatformHooks.get_dpi_scaling = null;
            PlatformHooks.set_dpi_scaling = null;
            PlatformHooks.open_calibration = null;
            PlatformHooks.reset_calibration = null;
            PlatformHooks.scan_viewer = null;
            PlatformHooks.calibration_summary = null;
        }

        IEnumerator Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.brightness = 1.0f;
            if (Application.isEditor) yield break;
            float give_up = Time.realtimeSinceStartup + 10f;
            while (!xr_running() && Time.realtimeSinceStartup < give_up) yield return null;
            if (!xr_running())
            {
                Debug.LogWarning("SUNPATH_CARDBOARD XR did not start within 10 s");
                yield break;
            }
            apply_dpi_scaling(dpi_scaling_enabled);
            if (!Api.HasDeviceParams()) Api.ScanDeviceParams();
            Debug.Log("SUNPATH_CARDBOARD running, " + CalibrationFlow.summary() + ", scaling " + (dpi_scaling_enabled ? "calibrated" : "original"));
        }

        void Update()
        {
            if (Application.isEditor || !xr_running()) return;
            if (Api.IsGearButtonPressed) Api.ScanDeviceParams();
            if (Api.IsCloseButtonPressed) Application.Quit();
            if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();
            Api.UpdateScreenParams();
        }

        static void recenter()
        {
            if (!Application.isEditor && xr_running()) Api.Recenter();
        }

        static void scan_viewer()
        {
            if (!Application.isEditor && xr_running()) Api.ScanDeviceParams();
        }

        static void set_dpi_scaling(bool enabled)
        {
            PlayerPrefs.SetInt(dpi_scaling_key, enabled ? 1 : 0);
            PlayerPrefs.Save();
            apply_dpi_scaling(enabled);
            Debug.Log("SUNPATH_DPI scaling=" + (enabled ? "calibrated" : "original"));
        }

        // Also re-sends the screen parameters (with DPICalculator's current values) to the plugin.
        public static void apply_dpi_scaling(bool enabled)
        {
            DpiScalingToggle.DpiScalingEnabled = enabled;
            if (!Application.isEditor && xr_running()) XRLoader.SetDpiScalingEnabled(enabled);
        }
    }
}
```

### A.6 Editor: the project builder and the import rules

#### `Assets/SunPath/Scripts/Editor/ProjectBuilder.cs`

```csharp
// The one editor tool of Sun Path. Everything else in the project is configured with the
// Unity CLI (see the plan, §7). This file generates, from the imported data:
//   Assets/SunPath/Materials/*.mat              6 shared materials + one sky material per place
//   Assets/SunPath/Scenes/Core.unity            camera rig, gaze, menu, sky logic (build index 2)
//   Assets/SunPath/Scenes/Places/Place_<key>    sky sphere, near ground, props (index 3..7)
//   the Build Settings scene list               0/1 = the calibration fork's ruler scenes
// and prepares views for the reference captures (the Unity CLI renders them).
// Generated scenes and materials are never edited by hand: change this file and run it again.
//
// Unity CLI (with the Editor open on the project):
//   unity command script eval 'return SunPath.EditorTools.ProjectBuilder.build_all();' --timeout 900
//   unity command script eval 'return SunPath.EditorTools.ProjectBuilder.prepare_view("oulu", "sunrise");'
//   unity command capture game_view --source camera --camera "Main Camera" --output-path Builds/Captures/oulu_sunrise.png
// Classic command line (fallback, Editor closed):
//   Unity -batchmode -quit -projectPath "$P" -executeMethod SunPath.EditorTools.ProjectBuilder.build_all_from_command_line
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SunPath.EditorTools
{
    // Every project path used by the builder and the tests, in one place.
    public static class SunPathPaths
    {
        public const string root = "Assets/SunPath";
        public const string data = root + "/Data/Locations";
        public const string models = root + "/Models";
        public const string shaders = root + "/Shaders";
        public const string textures = root + "/Textures";
        public const string hour_atlas = textures + "/hour_atlas.png";
        public const string materials = root + "/Materials";
        public const string generated_materials = materials + "/Generated";
        public const string scenes = root + "/Scenes";
        public const string core_scene = scenes + "/Core.unity";
        public const string place_scenes = scenes + "/Places";

        // From the Cardboard DPI-calibration fork (must stay build index 0 and 1).
        public const string ruler_x_scene = "Packages/com.vrsystems.cardboard-calibration/Runtime/Ruler/Ruler_Scene_xdpi.unity";
        public const string ruler_y_scene = "Packages/com.vrsystems.cardboard-calibration/Runtime/Ruler/Ruler_Scene_ydpi.unity";

        public const string mobile_render_pipeline = "Assets/Settings/Mobile_RPAsset.asset";
        public const string build_profile = "Assets/Settings/Build Profiles/SunPath_Android.asset";   // created by the Unity CLI (Phase 2)
        public const string captures_folder = "Builds/Captures";   // relative to the project root (git-ignored)

        public static string place_scene(string key) => place_scenes + "/Place_" + key + ".unity";
        public static string location_folder(string key) => data + "/" + key;
        public static string location_json(string key) => location_folder(key) + "/location.json";
        public static string props_json(string key) => location_folder(key) + "/props.json";
        public static string strip_texture(string key, string file_name) => location_folder(key) + "/Strip/" + file_name;
        public static string near_ground(string key) => location_folder(key) + "/NearGround/near_ground.fbx";
        public static string model(string name) => models + "/" + name + ".fbx";
        public static string sky_material(string key) => generated_materials + "/M_Sky_" + key + ".mat";
    }

    public static class ProjectBuilder
    {
        public const string gaze_layer_name = "Gaze";   // added by the Unity CLI in Phase 2

        public const string vertex_color_lit = SunPathPaths.materials + "/M_VertexColorLit.mat";
        public const string sun_path = SunPathPaths.materials + "/M_SunPath.mat";
        public const string ui_panel = SunPathPaths.materials + "/M_UiPanel.mat";
        public const string overlay = SunPathPaths.materials + "/M_Overlay.mat";
        public const string toast_panel = SunPathPaths.materials + "/M_ToastPanel.mat";
        public const string fader = SunPathPaths.materials + "/M_Fader.mat";

        // Texture slot of SunPath/SkyAndHorizonStrip -> file in Data/Locations/<key>/Strip/
        public static readonly (string slot, string file)[] sky_textures =
        {
            ("_color_north", "strip_color_north_half.png"),
            ("_color_south", "strip_color_south_half.png"),
            ("_surface_north", "strip_surface_north_half.png"),
            ("_surface_south", "strip_surface_south_half.png"),
            ("_lights_map", "strip_lights.png"),
            ("_horizon_a_map", "strip_horizon_a.png"),
            ("_horizon_b_map", "strip_horizon_b.png"),
        };

        public static int build_materials()
        {
            Directory.CreateDirectory(SunPathPaths.generated_materials);
            AssetDatabase.Refresh();
            create_or_update(vertex_color_lit, "SunPath/VertexColorLit", material => material.enableInstancing = true);
            create_or_update(sun_path, "SunPath/SunPathUnlit", material =>
            {
                Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(SunPathPaths.hour_atlas);
                if (atlas == null) throw new Exception("missing " + SunPathPaths.hour_atlas);
                material.SetTexture("_MainTex", atlas);
            });
            create_or_update(ui_panel, "SunPath/UnlitColor", material => material.enableInstancing = true);
            create_or_update(overlay, "SunPath/OverlayUnlit", material =>
            {
                material.SetFloat("_ZTest", (float)CompareFunction.Always);
                material.renderQueue = 4000;
            });
            create_or_update(toast_panel, "SunPath/OverlayUnlit", material =>
            {
                material.SetFloat("_ZTest", (float)CompareFunction.LessEqual);
                material.renderQueue = 3000;
            });
            create_or_update(fader, "SunPath/OverlayUnlit", material =>
            {
                material.SetFloat("_ZTest", (float)CompareFunction.Always);
                material.renderQueue = 4100;
            });
            foreach (string key in PlaceCatalog.keys) build_sky_material(key);
            AssetDatabase.SaveAssets();
            Debug.Log("SUNPATH_MATERIALS done");
            return 6 + PlaceCatalog.keys.Length;
        }

        public static Material build_sky_material(string key)
        {
            return create_or_update(SunPathPaths.sky_material(key), "SunPath/SkyAndHorizonStrip", material =>
            {
                foreach (var (slot, file) in sky_textures)
                {
                    string path = SunPathPaths.strip_texture(key, file);
                    Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (texture == null) throw new Exception("missing strip texture " + path);
                    material.SetTexture(slot, texture);
                }
                var json = AssetDatabase.LoadAssetAtPath<TextAsset>(SunPathPaths.location_json(key));
                if (json == null) throw new Exception("missing " + SunPathPaths.location_json(key));
                SkyController.configure_sky_material(material, LocationFile.from_text_asset(json), PlaceCatalog.city_glow(key));
            });
        }

        static Material create_or_update(string path, string shader_name, Action<Material> configure)
        {
            Shader shader = Shader.Find(shader_name);
            if (shader == null) throw new Exception("shader not found: " + shader_name + " (did Assets/SunPath/Shaders import without errors?)");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }
            configure(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        // 0 when DataImportTests show north = +Z and east = +X (expected). Set to 180 only if BOTH
        // arrows point the wrong way (north -Z, east -X): every imported mesh is then turned
        // around. Positions from props.json are in our own frame and never change.
        public const float import_yaw_fix_degrees = 0f;

        // Unity CLI (Phase 5):
        //   unity command script eval 'return SunPath.EditorTools.ProjectBuilder.build_all();' --timeout 900
        public static string build_all()
        {
            int material_count = build_materials();
            System.IO.Directory.CreateDirectory(SunPathPaths.place_scenes);
            AssetDatabase.Refresh();
            build_core_scene();
            var prop_counts = new List<string>();
            foreach (string key in PlaceCatalog.keys) prop_counts.Add(key + " " + build_place_scene(key) + " props");
            string build_list = update_build_settings();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(SunPathPaths.core_scene, OpenSceneMode.Single);   // the Editor shows Core; Play starts here
            Debug.Log("SUNPATH_SCENES done");
            return "materials " + material_count + "; scenes Core + " + PlaceCatalog.keys.Length + " places (" + string.Join(", ", prop_counts) + "); build list: " + build_list;
        }

        static T load<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new Exception("missing asset " + path);
            return asset;
        }

        static GameObject create(string name, Transform parent = null)
        {
            var created = new GameObject(name);
            if (parent != null) created.transform.SetParent(parent, false);
            return created;
        }

        // ------------------------------------------------------------------ Core scene
        public static void build_core_scene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.fog = false;

            Material overlay = load<Material>(overlay);
            Material toast_panel = load<Material>(toast_panel);
            Material fader_material = load<Material>(fader);
            Material ui_panel = load<Material>(ui_panel);
            Material sun_path_material = load<Material>(sun_path);
            int gaze_layer = LayerMask.NameToLayer(gaze_layer_name);
            if (gaze_layer < 0) throw new Exception("layer 'Gaze' missing: add it with the Unity CLI (Phase 2: settings.tags_layers set)");

            var state = create("AppState").AddComponent<AppState>();
            state.place_key = PlaceCatalog.keys[0];

            // Camera rig: we turn the rig (recentering per place), the headset turns the camera.
            GameObject rig = create("CameraRig");
            GameObject camera_object = create("Main Camera", rig.transform);
            camera_object.tag = "MainCamera";
            var camera = camera_object.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 2000f;
            camera.fieldOfView = 75f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera_object.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camera_data = camera.GetUniversalAdditionalCameraData();
            camera_data.renderPostProcessing = false;
            camera_data.antialiasing = AntialiasingMode.None;
            camera_data.renderShadows = false;
            camera_data.requiresDepthTexture = false;
            camera_data.requiresColorTexture = false;

            var pose = camera_object.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            pose.trackingType = UnityEngine.InputSystem.XR.TrackedPoseDriver.TrackingType.RotationOnly;   // eyes stay at the origin
            pose.updateType = UnityEngine.InputSystem.XR.TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            pose.rotationInput = new InputActionProperty(new InputAction("Head rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
            pose.positionInput = new InputActionProperty(new InputAction("Head position", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
            pose.ignoreTrackingState = true;

            camera_object.AddComponent<EditorMouseLook>();
            var gaze = camera_object.AddComponent<GazePointer>();
            gaze.reticle_material = overlay;
            var fader = camera_object.AddComponent<ScreenFader>();
            fader.overlay_material = fader_material;

            // Sky logic and sun paths.
            var sky = create("Sky").AddComponent<SkyController>();
            GameObject sun_paths_object = create("SunPaths");
            var sun_paths = sun_paths_object.AddComponent<SunPathBuilder>();
            sun_paths.sky = sky;
            sun_paths.ribbon_filter = create_mesh_child("Ribbon", sun_paths_object.transform, sun_path_material);
            sun_paths.marks_filter = create_mesh_child("Marks", sun_paths_object.transform, sun_path_material);

            GameObject sun_target_object = create("SunTarget");
            sun_target_object.layer = gaze_layer;
            sun_target_object.AddComponent<SphereCollider>().isTrigger = true;
            var sun_target = sun_target_object.AddComponent<SunTarget>();
            sun_target.sky = sky;

            var labels = create("Labels").AddComponent<LandmarkLabels>();

            // Feedback.
            var toast = create("Toast").AddComponent<Toast>();
            toast.head = camera_object.transform;
            toast.background_material = toast_panel;
            sun_target.toast = toast;

            var hint = create("TargetHint").AddComponent<TargetHint>();
            hint.head = camera_object.transform;
            hint.overlay_material = overlay;

            // Behaviour.
            var time_controller = create("TimeController").AddComponent<TimeController>();
            time_controller.sky = sky;
            time_controller.toast = toast;
            time_controller.hint = hint;

            var loader = create("PlaceLoader").AddComponent<PlaceLoader>();
            loader.sky = sky;
            loader.sun_paths = sun_paths;
            loader.labels = labels;
            loader.toast = toast;
            loader.fader = fader;
            loader.hint = hint;
            loader.camera_rig = rig.transform;
            loader.head = camera_object.transform;

            var hub = create("Hub").AddComponent<HubMenu>();
            hub.head = camera_object.transform;
            hub.time_controller = time_controller;
            hub.place_loader = loader;
            hub.sky = sky;
            hub.panel_material = ui_panel;

            var performance = create("PerformanceHud").AddComponent<PerformanceHud>();
            performance.head = camera_object.transform;

            var tour = create("TourRunner").AddComponent<TourRunner>();
            tour.place_loader = loader;
            tour.time_controller = time_controller;
            tour.performance = performance;
            tour.toast = toast;
            hub.tour_runner = tour;

            // Cardboard housekeeping lives in SunPath.Platform (it references the Cardboard plugin).
            Type session_type = Type.GetType("SunPath.Platform.CardboardSession, SunPath.Platform");
            if (session_type == null) throw new Exception("SunPath.Platform.CardboardSession not found (does SunPath.Platform compile?)");
            create("CardboardSession").AddComponent(session_type);

            if (!EditorSceneManager.SaveScene(scene, SunPathPaths.core_scene)) throw new Exception("could not save " + SunPathPaths.core_scene);
            Debug.Log("SUNPATH_SCENES saved " + SunPathPaths.core_scene);
        }

        static MeshFilter create_mesh_child(string name, Transform parent, Material material)
        {
            GameObject child = create(name, parent);
            var filter = child.AddComponent<MeshFilter>();
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return filter;
        }

        // ------------------------------------------------------------------ Place scenes
        public static int build_place_scene(string key)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material sky_material = load<Material>(SunPathPaths.sky_material(key));
            Material model_material = load<Material>(vertex_color_lit);
            var props_text = load<TextAsset>(SunPathPaths.props_json(key));

            GameObject root = create("PlaceRoot");
            var definition = root.AddComponent<PlaceDefinition>();
            definition.key = key;
            definition.location_json = load<TextAsset>(SunPathPaths.location_json(key));
            definition.props_json = props_text;
            definition.sky_material = sky_material;
            definition.city_glow = PlaceCatalog.city_glow(key);

            // Sky sphere: a standard Unity sphere, radius 1000 m, centred on the eyes.
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "SkySphere";
            UnityEngine.Object.DestroyImmediate(sphere.GetComponent<Collider>());
            sphere.transform.SetParent(root.transform, false);
            sphere.transform.localScale = Vector3.one * 2000f;
            configure_renderer(sphere.GetComponent<MeshRenderer>(), sky_material);

            // Near ground: the real 3D ground, trees, rocks, boats and the classmate figure.
            var near_ground_prefab = load<GameObject>(SunPathPaths.near_ground(key));
            var near_ground = (GameObject)PrefabUtility.InstantiatePrefab(near_ground_prefab, scene);
            near_ground.name = "NearGround";
            near_ground.transform.SetParent(root.transform, false);
            near_ground.transform.localPosition = Vector3.zero;
            near_ground.transform.localRotation = Quaternion.Euler(0f, import_yaw_fix_degrees, 0f);
            foreach (Transform child in near_ground.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.StartsWith("Compass")) child.gameObject.SetActive(false);   // orientation check arrows
            }
            prepare_static(near_ground, model_material);

            // Library props (stalls, cows, shrines, palms) at the positions in props.json.
            GameObject props_root = create("Props", root.transform);
            PropFile props = PropFile.from_json(props_text.text);
            int placed = 0;
            foreach (PlacedModel prop in props.props ?? new PlacedModel[0])
            {
                var prefab = load<GameObject>(SunPathPaths.model(prop.model));
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.name = prop.model + "_" + placed;
                instance.transform.SetParent(props_root.transform, false);
                instance.transform.localPosition = prop.unity_position;
                instance.transform.localRotation = Quaternion.Euler(0f, prop.heading + import_yaw_fix_degrees, 0f);
                instance.transform.localScale = prop.unity_scale;
                prepare_static(instance, model_material);
                placed++;
            }

            string path = SunPathPaths.place_scene(key);
            if (!EditorSceneManager.SaveScene(scene, path)) throw new Exception("could not save " + path);
            Debug.Log("SUNPATH_SCENES saved " + path + " props=" + placed);
            return placed;
        }

        static void configure_renderer(MeshRenderer renderer, Material material)
        {
            var materials = new Material[Mathf.Max(renderer.sharedMaterials.Length, 1)];
            for (int index = 0; index < materials.Length; index++) materials[index] = material;
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        // Never moves at run time: one shared material + static batching = few draw calls.
        static void prepare_static(GameObject target, Material material)
        {
            foreach (MeshRenderer renderer in target.GetComponentsInChildren<MeshRenderer>(true)) configure_renderer(renderer, material);
            foreach (Transform child in target.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(child.gameObject, StaticEditorFlags.BatchingStatic);
            }
        }

        // ------------------------------------------------------------------ Build settings
        public static string update_build_settings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in new[] { SunPathPaths.ruler_x_scene, SunPathPaths.ruler_y_scene })
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    throw new Exception("calibration scene missing: " + path + " (is com.vrsystems.cardboard-calibration installed?)");
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            scenes.Add(new EditorBuildSettingsScene(SunPathPaths.core_scene, true));
            scenes.AddRange(PlaceCatalog.keys.Select(key => new EditorBuildSettingsScene(SunPathPaths.place_scene(key), true)));
            EditorBuildSettings.scenes = scenes.ToArray();
            string list = string.Join(", ", scenes.Select((item, index) => index + " " + System.IO.Path.GetFileNameWithoutExtension(item.path)));
            Debug.Log("SUNPATH_SCENES build list: " + list);
            return list;
        }

        // ------------------------------------------------------------------ Reference captures
        // Opens Core + Place_<key> in edit mode, sets 21 June and points the camera:
        //   view     10:00, the place's best view       sunrise  3 min after sunrise, at the sun
        //   midday   solar noon, at the sun (≤ 45° up)  sunset   3 min before sunset, at the sun
        // The Unity CLI then renders the camera:  capture game_view --source camera --camera "Main Camera"
        public const int capture_day = 172;

        public static string prepare_view(string key, string shot)
        {
            EditorSceneManager.OpenScene(SunPathPaths.core_scene, OpenSceneMode.Single);
            Scene place_scene = EditorSceneManager.OpenScene(SunPathPaths.place_scene(key), OpenSceneMode.Additive);
            AppState state = UnityEngine.Object.FindFirstObjectByType<AppState>();
            SkyController sky = UnityEngine.Object.FindFirstObjectByType<SkyController>();
            SunPathBuilder sun_paths = UnityEngine.Object.FindFirstObjectByType<SunPathBuilder>();
            LandmarkLabels labels = UnityEngine.Object.FindFirstObjectByType<LandmarkLabels>();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            PlaceDefinition definition = place_scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<PlaceDefinition>(true)).FirstOrDefault(found => found != null);
            if (state == null || sky == null || camera == null || definition == null) throw new Exception("prepare_view: scene objects missing for " + key);

            LocationFile data = definition.get_data();
            SunPosition.Place place = data.place();
            Func<float, float> skyline = azimuth => data.skyline_at(azimuth);
            float minutes;
            switch (shot)
            {
                case "view": minutes = 600f; break;
                case "sunrise": if (!SunTimes.find_rise(place, skyline, capture_day, out minutes)) throw new Exception(key + ": no sunrise on day " + capture_day); minutes += 3f; break;
                case "midday": minutes = SunTimes.solar_noon(place, capture_day); break;
                case "sunset": if (!SunTimes.find_set(place, skyline, capture_day, out minutes)) throw new Exception(key + ": no sunset on day " + capture_day); minutes -= 3f; break;
                default: throw new ArgumentException("shot must be view, sunrise, midday or sunset");
            }
            state.place_key = key;
            state.set_time(capture_day, minutes);
            sky.apply_place(definition);
            sky.refresh();
            sun_paths.rebuild_now();
            labels.build(data);
            float azimuth_degrees = shot == "view" ? data.location.view_azimuth_degrees : sky.current_sun.azimuth_degrees;
            float elevation_degrees = shot == "view" ? 2f : Mathf.Clamp(sky.current_sun.elevation_degrees, 0f, 45f);
            camera.transform.parent.rotation = Quaternion.identity;
            camera.transform.localRotation = Quaternion.Euler(-elevation_degrees, azimuth_degrees, 0f);
            return key + " " + shot + " " + SunTimes.clock(minutes) + " sun " + sky.current_sun.elevation_degrees.ToString("0.0") + "° at " + sky.current_sun.azimuth_degrees.ToString("0") + "°";
        }

        // For the Editor menu and the classic command line (-executeMethod needs a void method;
        // an exception fails the run).
        [MenuItem("Sun Path/Build materials and scenes")]
        public static void build_all_from_command_line()
        {
            Debug.Log("SUNPATH_BUILD " + build_all());
        }
    }
}
```

#### `Assets/SunPath/Scripts/Editor/SunPathAssetPostprocessor.cs`

```csharp
// Import rules, applied automatically whenever these files are imported or re-imported.
// They encode the import settings of the Unity port guide, so nobody has to click them:
//   strip textures: no resizing (Non-Power-of-2 = None), U repeat / V clamp, max 4096,
//     colour = sRGB + ASTC 6x6 on Android; surface/lights/horizon = linear data, uncompressed;
//     horizon maps without mipmaps;
//   hour atlas: sRGB, alpha is transparency, clamp;
//   models (library, near ground): metres, no cameras/lights/animation, no materials
//     (ProjectBuilder assigns M_VertexColorLit), vertex colours kept.
// Bump "version" when a rule changes so Unity re-imports the affected files.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SunPath.EditorTools
{
    public class SunPathAssetPostprocessor : AssetPostprocessor
    {
        const uint version = 1;

        public override uint GetVersion() => version;

        static bool is_strip_texture(string path) => path.StartsWith(SunPathPaths.data) && path.Contains("/Strip/") && path.EndsWith(".png");
        static bool is_model(string path) => (path.StartsWith(SunPathPaths.models) || path.StartsWith(SunPathPaths.data)) && path.EndsWith(".fbx");

        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if (is_strip_texture(assetPath)) configure_strip(importer, Path.GetFileNameWithoutExtension(assetPath));
            else if (assetPath == SunPathPaths.hour_atlas) configure_hour_atlas(importer);
        }

        static void configure_strip(TextureImporter importer, string file_name)
        {
            bool is_color = file_name.StartsWith("strip_color");
            bool is_horizon = file_name.StartsWith("strip_horizon");
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 1;
            importer.maxTextureSize = 4096;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.isReadable = false;
            importer.sRGBTexture = is_color;
            importer.mipmapEnabled = !is_horizon;
            importer.textureCompression = is_color ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 4096;
            android.format = is_color ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.RGBA32;
            android.compressionQuality = 50;
            importer.SetPlatformTextureSettings(android);
        }

        static void configure_hour_atlas(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.RGBA32;
            importer.SetPlatformTextureSettings(android);
        }

        void OnPreprocessModel()
        {
            if (!is_model(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importBlendShapes = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.addCollider = false;
        }
    }
}
```

### A.7 Shaders

#### `Assets/SunPath/Shaders/OverlayUnlit.shader`

```hlsl
// Transparent flat colour for interface overlays: the gaze reticle, the hint arrow and the
// fade-to-black quad (ZTest Always, queue Overlay: drawn on top of everything), and the
// toast background (ZTest LessEqual, queue Transparent, so the toast text draws over it).
// Colour and alpha come from "_Color" (MaterialPropertyBlock per renderer).
Shader "SunPath/OverlayUnlit"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Overlay" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [_ZTest]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _Color;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(v2f, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                return output;
            }

            float4 frag(v2f input) : SV_Target
            {
                return _Color;
            }
            ENDCG
        }
    }
    FallBack Off
}
```

#### `Assets/SunPath/Shaders/SkyAndHorizonStrip.shader`

```hlsl
// Sky + baked horizon strip, relit by the sun. A port of the web prototype's
// sky shader (site/sun_path_vr.html). Put it on a standard Unity Sphere (NOT flipped:
// the shader culls front faces and draws the inside), scale 2000 (radius 1000),
// position (0,0,0), rotation (0,0,0), rendered after the near ground (Queue Geometry+10).
// Works in URP and the Built-in pipeline: one pass without a LightMode tag, all lighting
// done here from the globals set by SkyController. Stereo-instancing safe (XR macros).
//
// Project settings: Color Space = Linear. Textures: strip_color = sRGB on;
// strip_surface, strip_lights, strip_horizon_a/b = sRGB OFF, Wrap U = Repeat,
// Wrap V = Clamp, mipmaps on (horizon maps: mipmaps off).
// The 6144 px strips come as two halves (north half: azimuth 270..90 through
// north, south half: 90..270 through south) because older phones stop at 4096 px.
Shader "SunPath/SkyAndHorizonStrip"
{
    Properties
    {
        _color_north ("Colour, north half", 2D) = "black" {}
        _color_south ("Colour, south half", 2D) = "black" {}
        _surface_north ("Surface, north half", 2D) = "black" {}
        _surface_south ("Surface, south half", 2D) = "black" {}
        _lights_map ("Lights + water", 2D) = "black" {}
        _horizon_a_map ("Horizon N NE E SE", 2D) = "black" {}
        _horizon_b_map ("Horizon S SW W NW", 2D) = "black" {}
        _strip_bottom ("Strip bottom (deg)", Float) = -28
        _strip_top ("Strip top (deg)", Float) = 12.08
        _left_azimuth ("Strip left azimuth (deg)", Float) = 270
        _distance_near ("Distance near (m)", Float) = 100
        _distance_log_range ("ln(far / near)", Float) = 7.31
        _horizon_low ("Horizon low (deg)", Float) = -8
        _horizon_range ("Horizon range (deg)", Float) = 64
        _haze_density ("Haze density (1/m)", Float) = 0.0000105
        _valley_air_strength ("Valley air", Float) = 0
        _city_glow ("City glow: azimuth, width, amount", Vector) = (90, 50, 1, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Geometry+10" "RenderType" = "Opaque" }
        Cull Front
        ZWrite Off
        ZTest LEqual

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _color_north, _color_south, _surface_north, _surface_south;
            sampler2D _lights_map, _horizon_a_map, _horizon_b_map;
            float _strip_bottom, _strip_top, _left_azimuth, _distance_near, _distance_log_range;
            float _horizon_low, _horizon_range, _haze_density, _valley_air_strength;
            float4 _city_glow;

            // Set every frame by SkyController.cs
            float3 _sun_direction;        // unit vector, x = east, y = up, z = north
            float _sun_elevation, _sun_azimuth;
            float3 _sun_radiance, _sun_disc_color;
            float3 _sky_zenith, _sky_horizon, _glow_color, _ambient_color;
            float _glow_strength, _night_amount, _skyglow_amount;
            float3 _city_light_color, _led_light_color;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position : SV_POSITION; float3 direction : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(v2f, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                output.direction = mul(unity_ObjectToWorld, float4(input.vertex.xyz, 0)).xyz;
                return output;
            }

            float hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float3 sky_color(float3 direction, float azimuth)
            {
                float height = saturate(direction.y);
                float3 color = lerp(_sky_horizon, _sky_zenith, pow(height, 0.42));
                if (direction.y < 0.0) color = _sky_horizon * lerp(1.0, 0.8, saturate(-direction.y * 5.0));
                float facing = max(dot(direction, _sun_direction), 0.0);
                float band = 1.0 - smoothstep(0.0, 0.32, abs(direction.y));
                color += _glow_color * _glow_strength * (pow(facing, 18.0) * 0.32 + pow(facing, 3.0) * band * 0.22);
                float glow_offset = abs(fmod(azimuth - _city_glow.x + 540.0, 360.0) - 180.0);
                float city_side = exp(-pow(glow_offset / _city_glow.y, 2.0)) * _city_glow.z;
                color += float3(0.22, 0.11, 0.045) * _skyglow_amount * city_side * exp(-max(direction.y, 0.0) * 9.0);
                return color;
            }

            float horizon_toward_sun(float4 horizon_a, float4 horizon_b)
            {
                float position = _sun_azimuth / 45.0;
                float first = fmod(floor(position), 8.0);
                float second = fmod(first + 1.0, 8.0);
                float blend = frac(position);
                float4 index_a = float4(0, 1, 2, 3);
                float4 index_b = float4(4, 5, 6, 7);
                float4 weights_a = (1.0 - blend) * (1.0 - step(0.5, abs(index_a - first))) + blend * (1.0 - step(0.5, abs(index_a - second)));
                float4 weights_b = (1.0 - blend) * (1.0 - step(0.5, abs(index_b - first))) + blend * (1.0 - step(0.5, abs(index_b - second)));
                return _horizon_low + _horizon_range * (dot(horizon_a, weights_a) + dot(horizon_b, weights_b));
            }

            // One strip texture split into two halves: pick the half, keep derivatives smooth.
            float4 sample_halves(sampler2D north_half, sampler2D south_half, float2 uv, float2 uv_dx, float2 uv_dy)
            {
                if (uv.x < 0.5)
                    return tex2Dgrad(north_half, float2(uv.x * 2.0, uv.y), uv_dx * float2(2, 1), uv_dy * float2(2, 1));
                return tex2Dgrad(south_half, float2(uv.x * 2.0 - 1.0, uv.y), uv_dx * float2(2, 1), uv_dy * float2(2, 1));
            }

            float4 frag(v2f input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 direction = normalize(input.direction);
                float elevation = degrees(asin(clamp(direction.y, -1.0, 1.0)));
                float azimuth = degrees(atan2(direction.x, direction.z));   // 0 = north (+z), 90 = east (+x)
                if (azimuth < 0.0) azimuth += 360.0;

                float3 sky = sky_color(direction, azimuth);
                float sun_angle = degrees(acos(clamp(dot(direction, _sun_direction), -1.0, 1.0)));
                float3 background = sky + _sun_disc_color * (1.0 - smoothstep(0.36, 0.46, sun_angle));
                background += _sun_disc_color * 0.012 * exp(-sun_angle / 1.4);

                // Strip coordinates; two versions of u avoid a mip seam where the strip wraps.
                float u_raw = (azimuth - _left_azimuth) / 360.0;
                float u_first = frac(u_raw);
                float u_second = frac(u_raw + 0.5) - 0.5;
                float u = fwidth(u_first) > fwidth(u_second) + 0.00001 ? frac(u_second) : u_first;
                float v = saturate((elevation - _strip_bottom) / (_strip_top - _strip_bottom));
                float2 uv = float2(u, v);
                float2 smooth_uv = float2(fwidth(u_first) > fwidth(u_second) + 0.00001 ? u_second : u_first, v);
                float2 uv_dx = ddx(smooth_uv);
                float2 uv_dy = ddy(smooth_uv);

                float4 color_sample = sample_halves(_color_north, _color_south, uv, uv_dx, uv_dy);
                float4 surface_sample = sample_halves(_surface_north, _surface_south, uv, uv_dx, uv_dy);
                float4 horizon_a = tex2D(_horizon_a_map, uv);
                float4 horizon_b = tex2D(_horizon_b_map, uv);
                float3 lights_sample = tex2Dgrad(_lights_map, uv, uv_dx, uv_dy).rgb;
                float in_strip = step(_strip_bottom, elevation) * step(elevation, _strip_top);
                float coverage = color_sample.a * in_strip;

                float3 albedo = color_sample.rgb * 0.78;   // texture is sRGB: Unity already made it linear
                float east = surface_sample.r * 2.0 - 1.0;
                float north = surface_sample.g * 2.0 - 1.0;
                float3 normal = normalize(float3(east, sqrt(max(0.0, 1.0 - east * east - north * north)), north));
                float distance_m = _distance_near * exp(surface_sample.b * _distance_log_range);
                float sky_light = surface_sample.a * 1.25;

                float horizon = horizon_toward_sun(horizon_a, horizon_b);
                float sun_visible = smoothstep(horizon - 0.5, horizon + 0.7, _sun_elevation);
                float3 direct = _sun_radiance * max(dot(normal, _sun_direction), 0.0) * sun_visible;
                float3 lit = albedo * (_ambient_color * sky_light + direct);
                lit += (_city_light_color * lights_sample.r * lights_sample.r + _led_light_color * lights_sample.g * lights_sample.g) * _night_amount * 1.6;

                float water = lights_sample.b;
                if (water > 0.02)
                {
                    float2 wave_cell = floor(uv * float2(3072.0, 900.0));
                    float3 wave_normal = normalize(float3((hash12(wave_cell) - 0.5) * 0.16, 1.0, (hash12(wave_cell + 19.7) - 0.5) * 0.16));
                    float3 reflected = reflect(direction, wave_normal);
                    reflected.y = abs(reflected.y);
                    float facing_up = saturate(-direction.y);
                    float fresnel = 0.02 + 0.98 * pow(1.0 - facing_up, 5.0);
                    float3 reflection = sky_color(normalize(reflected), azimuth);
                    float toward_sun = max(dot(normalize(reflected), _sun_direction), 0.0);
                    float3 glint = _sun_radiance * (pow(toward_sun, 700.0) * 40.0 + pow(toward_sun, 40.0) * 0.35) * sun_visible;
                    float3 sea = lit * (1.0 - fresnel) + reflection * fresnel * 0.85 + glint;
                    lit = lerp(lit, sea, saturate(water));
                }

                float valley_air = 1.0 + _valley_air_strength * smoothstep(0.3, -3.5, elevation);
                float transmittance = exp(-distance_m * _haze_density * valley_air);
                float3 land = lit * transmittance + sky * (1.0 - transmittance);
                float3 radiance = lerp(background, land, coverage);

                // Same exponential tone curve as the prototype: display = 1 - exp(-radiance).
                return float4(1.0 - exp(-radiance), 1.0);
            }
            ENDCG
        }
    }
}
```

#### `Assets/SunPath/Shaders/SunPathUnlit.shader`

```hlsl
// Unlit, transparent, vertex-coloured: the sun-path ribbons and hour marks.
// Vertex colour alpha carries "hidden behind the horizon" (faint); uv2.x carries
// the distance along the path in degrees and uv2.y = 1 for dashed (hidden) parts.
// The hour-label quads use _MainTex (the hour atlas); ribbons use its opaque white corner.
// Works in URP and Built-in (no LightMode tag); stereo-instancing safe.
Shader "SunPath/SunPathUnlit"
{
    Properties
    {
        _MainTex ("Atlas (white = tint)", 2D) = "white" {}
        _opacity ("Opacity", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+5" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _opacity;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 path : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 path : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(v2f, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                output.color = input.color;
                output.uv = input.uv;
                output.path = input.path;
                return output;
            }

            float4 frag(v2f input) : SV_Target
            {
                float4 glyph = tex2D(_MainTex, input.uv);
                float dash = lerp(1.0, step(0.45, frac(input.path.x / 2.4)), input.path.y);
                float3 color = lerp(float3(0.03, 0.05, 0.09), input.color.rgb, saturate(glyph.r * 1.2));
                return float4(color, glyph.a * input.color.a * dash * _opacity);
            }
            ENDCG
        }
    }
}
```

#### `Assets/SunPath/Shaders/UnlitColor.shader`

```hlsl
// Opaque flat colour for menu panels and buttons (colour comes from a MaterialPropertyBlock
// "_Color" per button, so all buttons share one material). Two-sided, no lighting.
Shader "SunPath/UnlitColor"
{
    Properties
    {
        _Color ("Colour", Color) = (0.1, 0.12, 0.18, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" }
        Cull Off
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _Color;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(v2f, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                return output;
            }

            float4 frag(v2f input) : SV_Target
            {
                return float4(_Color.rgb, 1.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
```

#### `Assets/SunPath/Shaders/VertexColorLit.shader`

```hlsl
// Near ground and library models (stalls, cows, palms, temples...): vertex colour albedo,
// lit by the SAME sun and ambient values as the baked strip (globals from SkyController),
// with the same tone curve, so the 3D foreground matches the strip behind it.
// No Unity lights, no shadows, no lightmaps. Two-sided (back faces flip their normal),
// because some low-poly faces (palm fronds, canopies) are single quads seen from both sides.
// GPU instancing on; URP and Built-in compatible (single pass without LightMode tag).
Shader "SunPath/VertexColorLit"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _albedo_scale ("Albedo scale (strip uses 0.78)", Float) = 0.78
        _sky_light ("Sky light on up-facing surfaces", Float) = 1.2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _Color;
            float _albedo_scale;
            float _sky_light;

            // Set every frame by SkyController.cs
            float3 _sun_direction;
            float3 _sun_radiance;
            float3 _ambient_color;
            float _near_sun_visible;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float3 normal : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(v2f, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.color = input.color;
                return output;
            }

            float4 frag(v2f input, fixed facing : VFACE) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 normal = normalize(input.normal) * (facing > 0 ? 1.0 : -1.0);
                float3 albedo = input.color.rgb * _Color.rgb * _albedo_scale;   // vertex colours are linear albedo
                float direct = max(dot(normal, _sun_direction), 0.0) * _near_sun_visible;
                float sky = lerp(0.55, _sky_light, saturate(normal.y * 0.5 + 0.5));
                float3 radiance = albedo * (_ambient_color * sky + _sun_radiance * direct);
                return float4(1.0 - exp(-radiance), 1.0);                       // same tone curve as the strip
            }
            ENDCG
        }
    }
    FallBack Off
}
```

### A.8 Tests

#### `Assets/SunPath/Tests/EditMode/DataImportTests.cs`

```csharp
// Phase 3 gate. The Sun Path data is in the project, complete, and imported with the right
// settings (see SunPathAssetPostprocessor), and the models face the right way.
using System.IO;
using System.Linq;
using NUnit.Framework;
using SunPath.EditorTools;
using UnityEditor;
using UnityEngine;

namespace SunPath.Tests
{
    public class DataImportTests
    {
        static readonly string[] strip_files =
        {
            "strip_color_north_half.png", "strip_color_south_half.png", "strip_surface_north_half.png", "strip_surface_south_half.png",
            "strip_lights.png", "strip_horizon_a.png", "strip_horizon_b.png",
        };

        static LocationFile location(string key)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(SunPathPaths.location_json(key));
            Assert.NotNull(json, "missing " + SunPathPaths.location_json(key));
            return LocationFile.from_text_asset(json);
        }

        [Test]
        public void every_place_has_its_files()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                Assert.NotNull(AssetDatabase.LoadAssetAtPath<TextAsset>(SunPathPaths.props_json(key)), key + " props.json");
                Assert.NotNull(AssetDatabase.LoadAssetAtPath<GameObject>(SunPathPaths.near_ground(key)), key + " near_ground.fbx");
                foreach (string file in strip_files)
                    Assert.NotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(SunPathPaths.strip_texture(key, file)), key + " " + file);
            }
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(SunPathPaths.hour_atlas), "hour_atlas.png");
        }

        [Test]
        public void location_files_parse()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                LocationFile data = location(key);
                Assert.AreEqual(key, data.location.key, key);
                Assert.AreEqual(1440, data.skyline_degrees.Length, key + " skyline samples");
                Assert.AreEqual(6144, data.strip.width_px, key + " strip width");
                Assert.Greater(data.location.air.haze_distance_m, 0f, key + " haze");
                Assert.IsNotEmpty(data.location.facts, key + " facts");
                Assert.IsTrue(data.location.time_zone.summer_rule == "eu" || data.location.time_zone.summer_rule == "none", key + " summer rule");
                Assert.IsNotEmpty(data.landmarks, key + " landmarks");
            }
        }

        [Test]
        public void every_prop_model_exists()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                var text = AssetDatabase.LoadAssetAtPath<TextAsset>(SunPathPaths.props_json(key));
                PropFile props = PropFile.from_json(text.text);
                foreach (PlacedModel prop in props.props ?? new PlacedModel[0])
                    Assert.NotNull(AssetDatabase.LoadAssetAtPath<GameObject>(SunPathPaths.model(prop.model)), key + ": model " + prop.model);
            }
        }

        [Test]
        public void strip_textures_are_imported_as_data()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                foreach (string file in strip_files)
                {
                    string path = SunPathPaths.strip_texture(key, file);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    bool is_color = file.StartsWith("strip_color");
                    bool is_horizon = file.StartsWith("strip_horizon");
                    Assert.AreEqual(TextureImporterNPOTScale.None, importer.npotScale, path);
                    Assert.AreEqual(is_color, importer.sRGBTexture, path + " sRGB");
                    Assert.AreEqual(!is_horizon, importer.mipmapEnabled, path + " mipmaps");
                    Assert.AreEqual(TextureWrapMode.Repeat, importer.wrapModeU, path + " wrap U");
                    Assert.AreEqual(TextureWrapMode.Clamp, importer.wrapModeV, path + " wrap V");
                    TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                    Assert.IsTrue(android.overridden, path + " Android override");
                    Assert.AreEqual(is_color ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.RGBA32, android.format, path + " Android format");
                    // Unity must not resize them (the shader maps pixels to exact angles).
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    Vector2Int source = png_size(path);
                    Assert.AreEqual(source.x, texture.width, path + " width changed on import");
                    Assert.AreEqual(source.y, texture.height, path + " height changed on import");
                    Assert.LessOrEqual(texture.width, 4096, path + " wider than old phones allow");
                }
            }
        }

        [Test]
        public void models_are_imported_in_metres_without_materials()
        {
            string[] model_paths = Directory.GetFiles(SunPathPaths.models, "*.fbx").Select(path => path.Replace('\\', '/')).ToArray();
            Assert.GreaterOrEqual(model_paths.Length, 27, "library models");
            foreach (string path in model_paths)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(ModelImporterMaterialImportMode.None, importer.materialImportMode, path);
                Assert.IsTrue(importer.useFileScale, path);
                Assert.AreEqual(1f, importer.globalScale, 1e-6f, path);
            }
        }

        // Every library model and near-ground file must arrive with north = +Z and east = +X.
        [Test]
        public void near_ground_points_north_along_plus_z()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SunPathPaths.near_ground(key));
                Transform north = prefab.GetComponentsInChildren<Transform>(true).FirstOrDefault(item => item.name.StartsWith("Compass_North"));
                Transform east = prefab.GetComponentsInChildren<Transform>(true).FirstOrDefault(item => item.name.StartsWith("Compass_East"));
                Assert.NotNull(north, key + " Compass_North");
                Assert.NotNull(east, key + " Compass_East");
                Bounds north_bounds = world_bounds(north);
                Bounds east_bounds = world_bounds(east);
                Assert.Greater(north_bounds.center.z, Mathf.Abs(north_bounds.center.x), key + ": the north arrow must point to +Z (if north is -Z AND east is -X, set ProjectBuilder.import_yaw_fix_degrees = 180)");
                Assert.Greater(east_bounds.center.x, Mathf.Abs(east_bounds.center.z), key + ": the east arrow must point to +X (if only this fails, the FBX is mirrored: re-export, do not rotate)");
            }
        }

        [Test]
        public void cow_model_faces_plus_z()
        {
            var cow = AssetDatabase.LoadAssetAtPath<GameObject>(SunPathPaths.model("cow_white"));
            Bounds bounds = world_bounds(cow.transform);
            Assert.Greater(bounds.center.z, 0.1f, "the cow's head (its front) must be toward +Z");
            Assert.Less(Mathf.Abs(bounds.center.x), 0.05f, "the cow must be centred on X");
            Assert.Greater(bounds.size.y, 1.0f, "the cow must stand upright, about 1.4 m high");
        }

        // Width and height from the PNG header (bytes 16..23, big-endian).
        static Vector2Int png_size(string path)
        {
            byte[] header = new byte[24];
            using (FileStream stream = File.OpenRead(path)) stream.Read(header, 0, 24);
            int width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
            int height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
            return new Vector2Int(width, height);
        }

        static Bounds world_bounds(Transform root)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            Assert.IsNotEmpty(filters, root.name + " has no mesh");
            Bounds bounds = transform_bounds(filters[0]);
            foreach (MeshFilter filter in filters.Skip(1)) bounds.Encapsulate(transform_bounds(filter));
            return bounds;
        }

        static Bounds transform_bounds(MeshFilter filter)
        {
            Bounds local = filter.sharedMesh.bounds;
            Matrix4x4 matrix = filter.transform.localToWorldMatrix;
            var bounds = new Bounds(matrix.MultiplyPoint3x4(local.center), Vector3.zero);
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 offset = new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                bounds.Encapsulate(matrix.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, offset)));
            }
            return bounds;
        }
    }
}
```

#### `Assets/SunPath/Tests/EditMode/ProjectSettingsTests.cs`

```csharp
// Phase 2 gate. The project was configured with the Unity CLI (plan §7 and Phase 2): the
// packages of the reference project ~/Myproject1 with the Cardboard DPI-calibration fork,
// its XR, Gradle and player settings, plus the Sun Path additions (Gaze layer, tuned URP
// Mobile asset, one Android build profile). These tests only READ the project; if one
// fails, fix the setting with the CLI command named in the message, never in this file.
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SunPath.EditorTools;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace SunPath.Tests
{
    public class ProjectSettingsTests
    {
        const string fork_package = "com.vrsystems.cardboard-calibration";
        const string cardboard_loader_type = "Google.XR.Cardboard.XRLoader";
        const string tmp_settings = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        const string main_gradle_template = "Assets/Plugins/Android/mainTemplate.gradle";
        const string gradle_properties_template = "Assets/Plugins/Android/gradleTemplate.properties";

        static readonly string[] cardboard_gradle_dependencies =
        {
            "implementation 'androidx.appcompat:appcompat:1.6.1'",
            "implementation 'com.google.android.gms:play-services-vision:20.1.3'",
            "implementation 'com.google.android.material:material:1.12.0'",
            "implementation 'com.google.protobuf:protobuf-javalite:3.19.4'",
        };

        [Test]
        public void calibration_fork_of_cardboard_is_installed()
        {
            Assert.NotNull(PackageInfo.FindForAssetPath("Packages/" + fork_package + "/package.json"),
                fork_package + " missing: unity command package add --name https://github.com/epyyny/Cardboard-Calibration-Tool.git#e2f0fb3e8b856bb3630f429424a0b5a30110b27e --confirm --wait");
            Assert.IsNull(PackageInfo.FindForAssetPath("Packages/com.google.xr.cardboard/package.json"),
                "the official com.google.xr.cardboard must NOT be installed: the fork replaces it (same assembly name)");
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(SunPathPaths.ruler_x_scene), "ruler X scene");
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(SunPathPaths.ruler_y_scene), "ruler Y scene");
            foreach (string type_name in new[] { "DPICalculator", "DisableVR", "SceneSwap", "Google.XR.Cardboard.XRLoader" })
                Assert.NotNull(Type.GetType(type_name + ", Google.XR.Cardboard"), type_name + " (the fork's runtime types that Sun Path relies on)");
        }

        [Test]
        public void reference_packages_and_the_cli_bridge_are_installed()
        {
            foreach (string name in new[] { "com.unity.inputsystem", "com.unity.render-pipelines.universal", "com.unity.ugui", "com.unity.test-framework", "com.unity.xr.management" })
                Assert.NotNull(PackageInfo.FindForAssetPath("Packages/" + name + "/package.json"), name);
            Assert.NotNull(PackageInfo.FindForAssetPath("Packages/com.unity.pipeline/package.json"),
                "com.unity.pipeline (lets the Unity CLI drive the Editor): unity pipeline install --project-path \"$P\"");
        }

        [Test]
        public void cardboard_loader_is_enabled_for_android()
        {
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget per_target);
            Assert.NotNull(per_target, "XR settings not registered: copy Assets/XR from Myproject1 and register it (Phase 2, step 4)");
            XRGeneralSettings android = per_target.SettingsForBuildTarget(BuildTargetGroup.Android);
            Assert.NotNull(android, "no XR settings for Android");
            Assert.IsTrue(android.InitManagerOnStart, "Initialize XR on Startup (Android)");
            Assert.IsTrue(android.Manager != null && android.Manager.activeLoaders.Any(loader => loader != null && loader.GetType().FullName == cardboard_loader_type),
                "Project Settings > XR Plug-in Management > Android > Cardboard XR Plugin");
        }

        [Test]
        public void android_build_profile_exists()
        {
            Assert.NotNull(AssetDatabase.LoadMainAssetAtPath(SunPathPaths.build_profile),
                SunPathPaths.build_profile + " missing: unity command build create_profile --name SunPath_Android --platform Android --activate true");
            Assert.AreEqual(BuildTarget.Android, EditorUserBuildSettings.activeBuildTarget, "active build target: unity command build.target switch --target Android --confirm");
        }

        [Test]
        public void player_settings_match_the_reference()
        {
            Assert.AreEqual("Sun Path", PlayerSettings.productName, "product name");
            Assert.AreEqual("University of Oulu", PlayerSettings.companyName, "company name");
            Assert.AreEqual("fi.oulu.sunpath", PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), "package name");
            Assert.AreEqual(ColorSpace.Linear, PlayerSettings.colorSpace, "colour space");
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), "scripting backend");
            Assert.IsTrue((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, "ARM64");
            Assert.GreaterOrEqual((int)PlayerSettings.Android.minSdkVersion, 27, "minimum API level (Myproject1: 27)");
            Assert.AreEqual(UIOrientation.LandscapeRight, PlayerSettings.defaultInterfaceOrientation, "orientation (calibration fork README)");
            Assert.IsFalse(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android), "graphics APIs set by hand");
            CollectionAssert.AreEqual(new[] { GraphicsDeviceType.OpenGLES3 }, PlayerSettings.GetGraphicsAPIs(BuildTarget.Android), "OpenGLES3 only (calibration fork README)");
            Assert.IsTrue(PlayerSettings.Android.forceInternetPermission, "Internet access required (viewer QR codes)");
            Assert.IsFalse(EditorUserBuildSettings.buildAppBundle, "build an APK, not an AAB");
        }

        [Test]
        public void new_input_system_is_active()
        {
#if ENABLE_INPUT_SYSTEM
            Assert.Pass();
#else
            Assert.Fail("Active Input Handling must be 'Input System Package (New)'");
#endif
        }

        [Test]
        public void gaze_layer_exists()
        {
            Assert.AreEqual(8, LayerMask.NameToLayer(ProjectBuilder.gaze_layer_name),
                "unity command settings.tags_layers set --settings '{\"set-layers\":[{\"index\":8,\"name\":\"Gaze\"}]}' --confirm");
        }

        [Test]
        public void textmesh_pro_and_gradle_templates_are_present()
        {
            Assert.IsTrue(File.Exists(tmp_settings), tmp_settings + " (TMP Essential Resources)");
            string main = File.ReadAllText(main_gradle_template);
            foreach (string line in cardboard_gradle_dependencies) StringAssert.Contains(line, main);
            string properties = File.ReadAllText(gradle_properties_template);
            StringAssert.Contains("android.useAndroidX=true", properties);
            StringAssert.Contains("android.enableJetifier=true", properties);
        }

        [Test]
        public void mobile_render_pipeline_is_tuned_for_cardboard()
        {
            RenderPipelineAsset pipeline = GraphicsSettings.defaultRenderPipeline;
            Assert.NotNull(pipeline, "a URP asset must be active");
            Assert.AreEqual(SunPathPaths.mobile_render_pipeline, AssetDatabase.GetAssetPath(pipeline), "default render pipeline = Mobile_RPAsset");
            var serialized = new SerializedObject(pipeline);
            Assert.IsFalse(serialized.FindProperty("m_SupportsHDR").boolValue, "HDR off");
            Assert.AreEqual(2, serialized.FindProperty("m_MSAA").intValue, "MSAA 2x");
            Assert.IsFalse(serialized.FindProperty("m_MainLightShadowsSupported").boolValue, "no shadows");
            Assert.IsFalse(serialized.FindProperty("m_RequireDepthTexture").boolValue, "no depth texture");
            Assert.IsFalse(serialized.FindProperty("m_RequireOpaqueTexture").boolValue, "no opaque texture");
        }
    }
}
```

#### `Assets/SunPath/Tests/EditMode/ShaderAndSceneTests.cs`

```csharp
// Phase 4 gate (shaders) and Phase 5 gate (generated materials and scenes).
using System.Linq;
using NUnit.Framework;
using SunPath.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunPath.Tests
{
    public class ShaderTests
    {
        [Test]
        public void sun_path_shaders_compile()
        {
            foreach (string name in new[] { "SunPath/SkyAndHorizonStrip", "SunPath/SunPathUnlit", "SunPath/VertexColorLit", "SunPath/UnlitColor", "SunPath/OverlayUnlit" })
            {
                Shader shader = Shader.Find(name);
                Assert.NotNull(shader, name + " not found");
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader), name + " has compile errors (see the Console / Editor log)");
                Assert.IsTrue(shader.isSupported, name + " is not supported on this graphics API");
            }
        }
    }

    public class SceneTests
    {
        [Test]
        public void materials_are_complete()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(SunPathPaths.sky_material(key));
                Assert.NotNull(material, key + " sky material");
                foreach (var (slot, _) in ProjectBuilder.sky_textures)
                    Assert.NotNull(material.GetTexture(slot), key + " sky material slot " + slot);
            }
            Assert.IsTrue(AssetDatabase.LoadAssetAtPath<Material>(ProjectBuilder.vertex_color_lit).enableInstancing, "GPU instancing on M_VertexColorLit");
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<Material>(ProjectBuilder.sun_path).GetTexture("_MainTex"), "hour atlas on M_SunPath");
        }

        [Test]
        public void build_settings_list_rulers_core_then_places()
        {
            string[] paths = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            Assert.AreEqual(3 + PlaceCatalog.keys.Length, paths.Length);
            Assert.AreEqual(SunPathPaths.ruler_x_scene, paths[0]);
            Assert.AreEqual(SunPathPaths.ruler_y_scene, paths[1]);
            Assert.AreEqual(SunPathPaths.core_scene, paths[2], "Core must be build index 2: the ruler scenes load index+1 and the fork starts XR for index > 1");
            for (int index = 0; index < PlaceCatalog.keys.Length; index++)
                Assert.AreEqual(SunPathPaths.place_scene(PlaceCatalog.keys[index]), paths[3 + index]);
        }

        [Test]
        public void core_scene_is_wired()
        {
            EditorSceneManager.OpenScene(SunPathPaths.core_scene, OpenSceneMode.Single);
            Assert.NotNull(Object.FindFirstObjectByType<AppState>(), "AppState");
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            Assert.NotNull(camera, "Main Camera");
            Assert.NotNull(camera.transform.parent, "the camera must sit under CameraRig");
            Assert.GreaterOrEqual(camera.farClipPlane, 1500f, "far clip must contain the 1000 m sky sphere");
            Assert.NotNull(camera.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>(), "TrackedPoseDriver");
            Assert.NotNull(camera.GetComponent<GazePointer>().reticle_material, "GazePointer.reticle_material");
            Assert.NotNull(camera.GetComponent<ScreenFader>().overlay_material, "ScreenFader.overlay_material");

            var loader = Object.FindFirstObjectByType<PlaceLoader>();
            Assert.NotNull(loader, "PlaceLoader");
            Assert.NotNull(loader.sky, "PlaceLoader.sky");
            Assert.NotNull(loader.sun_paths, "PlaceLoader.sun_paths");
            Assert.NotNull(loader.labels, "PlaceLoader.labels");
            Assert.NotNull(loader.camera_rig, "PlaceLoader.camera_rig");
            var builder = Object.FindFirstObjectByType<SunPathBuilder>();
            Assert.NotNull(builder.ribbon_filter, "SunPathBuilder.ribbon_filter");
            Assert.NotNull(builder.marks_filter, "SunPathBuilder.marks_filter");
            var hub = Object.FindFirstObjectByType<HubMenu>();
            Assert.NotNull(hub.panel_material, "HubMenu.panel_material");
            Assert.NotNull(hub.time_controller, "HubMenu.time_controller");
            Assert.NotNull(hub.tour_runner, "HubMenu.tour_runner (Settings › Performance tour)");
            var tour = Object.FindFirstObjectByType<TourRunner>();
            Assert.NotNull(tour.performance, "TourRunner.performance");
            Assert.NotNull(tour.toast, "TourRunner.toast");
            Assert.NotNull(Object.FindFirstObjectByType<TimeController>().sky, "TimeController.sky");
            Assert.NotNull(Object.FindFirstObjectByType<SunTarget>(), "SunTarget");
            Assert.NotNull(Object.FindFirstObjectByType<Toast>().background_material, "Toast.background_material");
            Assert.NotNull(GameObject.Find("CardboardSession"), "CardboardSession");
            Assert.IsNull(Object.FindFirstObjectByType<Light>(), "no Unity lights: Sun Path shaders light themselves");
        }

        [Test]
        public void place_scenes_are_complete()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                Scene scene = EditorSceneManager.OpenScene(SunPathPaths.place_scene(key), OpenSceneMode.Single);
                PlaceDefinition definition = scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<PlaceDefinition>(true)).FirstOrDefault(found => found != null);
                Assert.NotNull(definition, key + " PlaceDefinition");
                Assert.AreEqual(key, definition.key);
                Assert.NotNull(definition.location_json, key + " location_json");
                Assert.NotNull(definition.props_json, key + " props_json");
                Assert.NotNull(definition.sky_material, key + " sky_material");
                Assert.NotNull(definition.get_data(), key + " location.json parses");

                Transform root = definition.transform;
                Assert.NotNull(root.Find("SkySphere"), key + " SkySphere");
                Assert.AreEqual(2000f, root.Find("SkySphere").localScale.x, 0.01f, key + " sky sphere radius 1000 m");
                Assert.NotNull(root.Find("NearGround"), key + " NearGround");
                int expected_props = PropFile.from_json(definition.props_json.text).props.Length;
                Assert.AreEqual(expected_props, root.Find("Props").childCount, key + " props placed");
                foreach (MeshRenderer renderer in root.Find("NearGround").GetComponentsInChildren<MeshRenderer>(false))
                    Assert.AreEqual("SunPath/VertexColorLit", renderer.sharedMaterial.shader.name, key + " " + renderer.name);
                Assert.IsNull(Object.FindFirstObjectByType<Camera>(), key + ": place scenes must not contain a camera");
            }
        }
    }
}
```

#### `Assets/SunPath/Tests/EditMode/SunMathTests.cs`

```csharp
// Phase 4 gate. The sun maths against independent reference values (Python "astral" 3.x,
// with refraction), computed for this plan. The NOAA approximation used by the web
// prototype is off by up to ~0.4° near the equinoxes, hence the tolerances.
using NUnit.Framework;
using UnityEngine;

namespace SunPath.Tests
{
    public class SunMathTests
    {
        struct Reference
        {
            public string name;
            public SunPosition.Place place;
            public int day;
            public float sunrise, sunset, noon, noon_elevation, elevation_1500, azimuth_1500;   // local minutes / degrees
        }

        static readonly Reference[] references =
        {
            new Reference { name = "Helsinki 21 June", place = new SunPosition.Place { latitude = 60.155472f, longitude = 24.955417f, standard_offset_hours = 2f, summer_rule = "eu" },
                day = 172, sunrise = 234.72f, sunset = 1369.23f, noon = 801.88f, noon_elevation = 53.295f, elevation_1500 = 49.521f, azimuth_1500 = 215.868f },
            new Reference { name = "Oulu 20 March", place = new SunPosition.Place { latitude = 65.0296f, longitude = 25.4045f, standard_offset_hours = 2f, summer_rule = "eu" },
                day = 79, sunrise = 379.88f, sunset = 1113.50f, noon = 745.95f, noon_elevation = 24.936f, elevation_1500 = 19.298f, azimuth_1500 = 221.308f },
            new Reference { name = "Chennai (Mylapore) 21 December", place = new SunPosition.Place { latitude = 13.03225f, longitude = 80.26711f, standard_offset_hours = 5.5f, summer_rule = "none" },
                day = 355, sunrise = 386.27f, sunset = 1067.52f, noon = 726.75f, noon_elevation = 53.543f, elevation_1500 = 34.167f, azimuth_1500 = 229.440f },
            new Reference { name = "Mexico City 21 June", place = new SunPosition.Place { latitude = 19.36f, longitude = -99.27f, standard_offset_hours = -6f, summer_rule = "none" },
                day = 172, sunrise = 360.15f, sunset = 1157.75f, noon = 758.78f, noon_elevation = 85.922f, elevation_1500 = 57.016f, azimuth_1500 = 283.473f },
        };

        static float flat_horizon(float azimuth) => SunTimes.sea_horizon_degrees;

        [Test]
        public void solar_noon_matches_reference()
        {
            foreach (Reference reference in references)
                Assert.AreEqual(reference.noon, SunTimes.solar_noon(reference.place, reference.day), 1.0f, reference.name);
        }

        [Test]
        public void noon_elevation_matches_reference()
        {
            foreach (Reference reference in references)
            {
                float noon = SunTimes.solar_noon(reference.place, reference.day);
                Assert.AreEqual(reference.noon_elevation, SunPosition.solar_position(reference.place, reference.day, noon).elevation_degrees, 0.5f, reference.name);
            }
        }

        [Test]
        public void afternoon_position_matches_reference()
        {
            foreach (Reference reference in references)
            {
                SunPosition.SunSky sun = SunPosition.solar_position(reference.place, reference.day, 900f);
                Assert.AreEqual(reference.elevation_1500, sun.elevation_degrees, 0.5f, reference.name + " elevation");
                Assert.AreEqual(reference.azimuth_1500, sun.azimuth_degrees, 0.5f, reference.name + " azimuth");
            }
        }

        [Test]
        public void sunrise_and_sunset_match_reference()
        {
            foreach (Reference reference in references)
            {
                Assert.IsTrue(SunTimes.find_rise(reference.place, flat_horizon, reference.day, out float rise), reference.name + " rise");
                Assert.IsTrue(SunTimes.find_set(reference.place, flat_horizon, reference.day, out float set), reference.name + " set");
                Assert.AreEqual(reference.sunrise, rise, 5f, reference.name + " sunrise");
                Assert.AreEqual(reference.sunset, set, 5f, reference.name + " sunset");
            }
        }

        [Test]
        public void mountains_delay_sunrise()
        {
            Reference reference = references[2];
            SunTimes.find_rise(reference.place, flat_horizon, reference.day, out float flat_rise);
            SunTimes.find_rise(reference.place, azimuth => 10f, reference.day, out float mountain_rise);
            Assert.Greater(mountain_rise, flat_rise + 30f);
        }

        [Test]
        public void midnight_sun_and_polar_night_have_no_crossing()
        {
            var oulu = references[1].place;
            Assert.IsFalse(SunTimes.find_rise(oulu, azimuth => -20f, 172, out _), "a horizon far below: no sunrise at midsummer");
            Assert.IsFalse(SunTimes.find_rise(oulu, azimuth => 60f, 172, out _), "a horizon far above: no sunrise either");
        }

        [Test]
        public void eu_summer_time_dates_2026()
        {
            var finland = references[0].place;
            Assert.AreEqual(2f, SunPosition.utc_offset_hours(finland, 87));   // Saturday 28 March
            Assert.AreEqual(3f, SunPosition.utc_offset_hours(finland, 88));   // Sunday 29 March
            Assert.AreEqual(3f, SunPosition.utc_offset_hours(finland, 297));  // Saturday 24 October
            Assert.AreEqual(2f, SunPosition.utc_offset_hours(finland, 298));  // Sunday 25 October
            Assert.AreEqual(5.5f, SunPosition.utc_offset_hours(references[2].place, 172));
        }

        [Test]
        public void directions_follow_the_axes()
        {
            Assert.That(Vector3.Distance(SunPosition.direction(0f, 0f), new Vector3(0, 0, 1)), Is.LessThan(1e-5f), "north = +z");
            Assert.That(Vector3.Distance(SunPosition.direction(90f, 0f), new Vector3(1, 0, 0)), Is.LessThan(1e-5f), "east = +x");
            Assert.That(Vector3.Distance(SunPosition.direction(0f, 90f), new Vector3(0, 1, 0)), Is.LessThan(1e-5f), "up = +y");
            SunPosition.to_azimuth_elevation(SunPosition.direction(237f, 21f), out float azimuth, out float elevation);
            Assert.AreEqual(237f, azimuth, 1e-3f);
            Assert.AreEqual(21f, elevation, 1e-3f);
            // Unity's yaw equals the azimuth: rotating +Z by 90° about +Y gives +X (east).
            Assert.That(Vector3.Distance(Quaternion.Euler(0f, 90f, 0f) * Vector3.forward, SunPosition.direction(90f, 0f)), Is.LessThan(1e-5f));
        }

        [Test]
        public void text_helpers()
        {
            Assert.AreEqual("06:37", SunTimes.clock(396.6f));
            Assert.AreEqual("00:00", SunTimes.clock(1439.8f));
            Assert.AreEqual("ESE", SunTimes.compass(111f));
            Assert.AreEqual("N", SunTimes.compass(355f));
            Assert.AreEqual("18 Nov", SunTimes.date_label(322));
            Assert.AreEqual("400 m away", SunTimes.distance_label(0.4f));
            Assert.AreEqual("5.6 km away", SunTimes.distance_label(5.6f));
            Assert.AreEqual("17 km away", SunTimes.distance_label(16.6f));
            Assert.AreEqual("18 h 52 min", SunTimes.duration(1132f));
        }

        [Test]
        public void seasons_cycle()
        {
            Assert.AreEqual(SunPosition.day_of_year(3, 20), SunTimes.next_season(1).day);
            Assert.AreEqual(SunPosition.day_of_year(6, 21), SunTimes.next_season(SunPosition.day_of_year(3, 20)).day);
            Assert.AreEqual(SunPosition.day_of_year(3, 20), SunTimes.next_season(360).day);
        }

        [Test]
        public void app_state_wraps_time_into_the_next_day()
        {
            var holder = new GameObject("state");
            try
            {
                var state = holder.AddComponent<AppState>();
                state.set_time(365, 1440f + 30f);
                Assert.AreEqual(1, state.day_of_year);
                Assert.AreEqual(30f, state.local_minutes, 1e-3f);
                state.set_time(1, -60f);
                Assert.AreEqual(365, state.day_of_year);
                Assert.AreEqual(1380f, state.local_minutes, 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }
    }
}
```

#### `Assets/SunPath/Tests/PlayMode/CorePlayTests.cs`

```csharp
// Phase 6 gate. Runs the real Core scene in Play mode (no headset): the first place loads,
// the presets move the sun, places switch, the menu exists and its buttons work, and the
// screen calibration of the Cardboard fork works from the menu: Settings › Calibrate screen
// opens the two ruler scenes, their "Done" buttons lead back to Core at the same place and
// time, and the ruler scenes' persisted cameras are switched off.
// Unexpected Debug.LogError/exception messages fail these tests automatically.
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunPath.Tests
{
    public class CorePlayTests
    {
        static IEnumerator wait_until_loaded(PlaceLoader loader, string key, float seconds = 60f)
        {
            float give_up = Time.realtimeSinceStartup + seconds;
            while ((loader.is_busy || loader.loaded_key != key) && Time.realtimeSinceStartup < give_up) yield return null;
            Assert.AreEqual(key, loader.loaded_key, "place did not load in time");
        }

        static IEnumerator open_core()
        {
            SceneManager.LoadScene("Core", LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator first_place_loads_and_presets_move_the_sun()
        {
            yield return open_core();
            var loader = Object.FindFirstObjectByType<PlaceLoader>();
            yield return wait_until_loaded(loader, PlaceCatalog.keys[0]);
            var sky = Object.FindFirstObjectByType<SkyController>();
            var time = Object.FindFirstObjectByType<TimeController>();
            AppState state = AppState.get();
            Assert.IsTrue(sky.has_place);

            state.day_of_year = 172;
            time.midday();
            yield return null;
            Assert.Greater(sky.current_sun.elevation_degrees, 40f, "Oulu midsummer noon sun is about 48° high");

            state.day_of_year = 80;
            time.sunrise();
            yield return null;
            Assert.AreEqual(sky.skyline_at_sun, sky.current_sun.elevation_degrees, 1.5f, "after Sunrise the sun sits on the skyline");

            time.sunset();
            yield return null;
            Assert.AreEqual(sky.skyline_at_sun, sky.current_sun.elevation_degrees, 1.5f, "after Sunset the sun sits on the skyline");

            var builder = Object.FindFirstObjectByType<SunPathBuilder>();
            Assert.NotNull(builder.ribbon_filter.sharedMesh, "sun path mesh");
            Assert.Greater(builder.ribbon_filter.sharedMesh.vertexCount, 100, "sun path ribbons");
            Assert.Greater(Object.FindFirstObjectByType<LandmarkLabels>().transform.childCount, 0, "landmark labels");
        }

        [UnityTest]
        public IEnumerator every_place_loads_and_unloads_the_previous_one()
        {
            yield return open_core();
            var loader = Object.FindFirstObjectByType<PlaceLoader>();
            yield return wait_until_loaded(loader, PlaceCatalog.keys[0]);
            string previous = PlaceCatalog.keys[0];
            foreach (string key in PlaceCatalog.keys.Skip(1))
            {
                loader.switch_to(key);
                yield return wait_until_loaded(loader, key);
                Assert.IsTrue(SceneManager.GetSceneByName(PlaceCatalog.scene_name(key)).isLoaded, key + " loaded");
                Assert.IsFalse(SceneManager.GetSceneByName(PlaceCatalog.scene_name(previous)).isLoaded, previous + " unloaded");
                Assert.AreEqual(key, AppState.get().place_key);
                previous = key;
            }
        }

        [UnityTest]
        public IEnumerator menu_has_all_buttons_and_they_work()
        {
            yield return open_core();
            var loader = Object.FindFirstObjectByType<PlaceLoader>();
            yield return wait_until_loaded(loader, PlaceCatalog.keys[0]);
            GazeButton[] buttons = Object.FindObjectsByType<GazeButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(5 + PlaceCatalog.keys.Length + 4 + 6, buttons.Length, "main page: time, places, toggles (no place sub-menus); settings page: 6");

            AppState.get().day_of_year = 80;   // equinox: the sun sets everywhere (no midnight sun)
            GazeButton sunset = buttons.First(button => button.name == "Button Sunset");
            sunset.on_press();
            yield return null;
            StringAssert.StartsWith("Sunset", Object.FindFirstObjectByType<Toast>().current_message);

            AppState state = AppState.get();
            bool labels_before = state.show_labels;
            buttons.First(button => button.name.StartsWith("Button Labels")).on_press();
            Assert.AreNotEqual(labels_before, state.show_labels, "Labels toggle");

            // Chennai is one place (the collage): one button, no sub-menu.
            buttons.First(button => button.name == "Button Chennai").on_press();
            yield return wait_until_loaded(loader, "chennai");
            buttons.First(button => button.name == "Button Oulu").on_press();
            yield return wait_until_loaded(loader, "oulu");
        }
        static GazeButton button(string name)
        {
            GazeButton[] buttons = Object.FindObjectsByType<GazeButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            GazeButton found = buttons.FirstOrDefault(candidate => candidate.name == "Button " + name);
            Assert.NotNull(found, "menu button '" + name + "'");
            return found;
        }

        [UnityTest]
        public IEnumerator settings_page_opens_and_goes_back()
        {
            yield return open_core();
            var loader = Object.FindFirstObjectByType<PlaceLoader>();
            yield return wait_until_loaded(loader, PlaceCatalog.keys[0]);
            var hub = Object.FindFirstObjectByType<HubMenu>();
            Assert.IsFalse(hub.is_settings_open);
            button("Settings ›").on_press();
            Assert.IsTrue(hub.is_settings_open, "Settings › opens the calibration page");
            Assert.AreEqual("Settings page", button("Calibrate screen").transform.parent.name, "Calibrate screen is on the settings page");
            Assert.IsTrue(button("Calibrate screen").transform.parent.gameObject.activeSelf, "settings page shown");
            Assert.IsFalse(button("Sunrise").transform.parent.gameObject.activeSelf, "main page hidden");
            Assert.NotNull(PlatformHooks.open_calibration, "CardboardSession fills the calibration hooks (also in the Editor)");
            button("‹ Back").on_press();
            Assert.IsFalse(hub.is_settings_open, "Back returns to the main page");
        }

        // The full round trip through the fork's ruler scenes, as a student does it with the
        // phone out of the viewer. The ruler scenes' buttons are pressed through SendMessage
        // (Ruler_Manager has ScaleRuler.IncreaseWidth and SceneSwap.SwapScenes).
        [UnityTest]
        public IEnumerator calibration_round_trip_returns_to_the_same_place_and_time()
        {
            string[] keys = { "SavedXDPI", "SavedYDPI", "RulerWidthX", "RulerWidthY" };
            var backup = keys.Where(PlayerPrefs.HasKey).ToDictionary(key => key, key => PlayerPrefs.GetFloat(key));
            try
            {
                yield return open_core();
                var loader = Object.FindFirstObjectByType<PlaceLoader>();
                yield return wait_until_loaded(loader, PlaceCatalog.keys[0]);
                loader.switch_to("everest");
                yield return wait_until_loaded(loader, "everest");
                AppState.get().set_time(80, 9 * 60f);

                button("Settings ›").on_press();
                button("Calibrate screen").on_press();            // first press asks to confirm
                yield return null;
                Assert.AreEqual(2, SceneManager.GetActiveScene().buildIndex, "one press must not leave VR (it only asks to confirm)");
                button("Calibrate screen").on_press();            // second press opens the rulers

                float give_up = Time.realtimeSinceStartup + 15f;
                while (SceneManager.GetActiveScene().buildIndex != 0 && Time.realtimeSinceStartup < give_up) yield return null;
                Assert.AreEqual(0, SceneManager.GetActiveScene().buildIndex, "Ruler_Scene_xdpi (build index 0) opened");
                yield return null;
                GameObject.Find("Ruler_Manager").SendMessage("IncreaseWidth");
                GameObject.Find("Ruler_Manager").SendMessage("SwapScenes");

                give_up = Time.realtimeSinceStartup + 15f;
                while (SceneManager.GetActiveScene().buildIndex != 1 && Time.realtimeSinceStartup < give_up) yield return null;
                Assert.AreEqual(1, SceneManager.GetActiveScene().buildIndex, "Ruler_Scene_ydpi (build index 1) opened");
                yield return null;
                GameObject.Find("Ruler_Manager").SendMessage("IncreaseWidth");
                GameObject.Find("Ruler_Manager").SendMessage("SwapScenes");

                give_up = Time.realtimeSinceStartup + 15f;
                while (SceneManager.GetActiveScene().buildIndex != 2 && Time.realtimeSinceStartup < give_up) yield return null;
                Assert.AreEqual(2, SceneManager.GetActiveScene().buildIndex, "back in Core (build index 2)");
                yield return null;
                loader = Object.FindFirstObjectByType<PlaceLoader>();
                yield return wait_until_loaded(loader, "everest");
                yield return null;   // PlaceLoader.Start shows the toast right after the place is loaded
                yield return null;
                Assert.AreEqual(80, AppState.get().day_of_year, "date kept");
                Assert.AreEqual(9 * 60f, AppState.get().local_minutes, 0.01f, "time kept");
                Assert.IsTrue(PlayerPrefs.HasKey("SavedXDPI") && PlayerPrefs.HasKey("SavedYDPI"), "the rulers saved both DPI values");
                StringAssert.StartsWith("Screen calibrated", Object.FindFirstObjectByType<Toast>().current_message);

                Camera[] enabled_cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(camera => camera.enabled).ToArray();
                Assert.AreEqual(1, enabled_cameras.Length, "only our camera renders (the rulers' persisted cameras are switched off)");
                Assert.NotNull(enabled_cameras[0].GetComponent<GazePointer>(), "the one camera is Core's Main Camera");
                Assert.AreSame(enabled_cameras[0], Camera.main, "Camera.main is Core's camera");
            }
            finally
            {
                foreach (string key in keys)
                {
                    if (backup.TryGetValue(key, out float value)) PlayerPrefs.SetFloat(key, value);
                    else PlayerPrefs.DeleteKey(key);
                }
                PlayerPrefs.Save();
            }
        }
    }
}
```
