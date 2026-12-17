# DVR agent guide

Read [REVIEW.md](REVIEW.md) first for the last tested revision, APK fingerprint and outstanding wearer checks. [MEDIA.md](MEDIA.md) records source URLs, playback terms and the bundled film attribution.

## Build and run

Open the repository root with the editor pinned in `ProjectSettings/ProjectVersion.txt`, including the Android SDK, NDK and OpenJDK. The Meta Interaction SDK provides the rig, controller grabs and ray canvases. Meta XR Core provides passthrough. The scene generator owns the screen, deck, disc artwork, cradles and controls. Rebuild it after changing geometry, source rows or serialized bindings. Rebuilding replaces authored scene contents.

From the repository root with the Editor closed:

```powershell
$project = (Resolve-Path .).Path
$apk = Join-Path $project 'Builds/DVR-Cinema.apk'
unity build $project --target Android --execute-method DvrBuild.RebuildAndroid --output $apk --no-tail
metavr device list
metavr app install --replace $apk
metavr app launch com.lakshya.dvr --cold-start --verify
```

If the Unity process stops the ADB server, run `adb start-server` and check `metavr device list` again. The APK targets Quest 3, ARM64 and OpenGLES3. Android Media3 feeds a SurfaceTexture for streamed media; the bundled film uses Unity VideoPlayer. The native render-thread code copies new frames into the same Unity picture drawn for both eyes. Rebuild the bundled native library after edits to `Native/VideoTexture.cpp` using `Native/Build-VideoTexture.ps1 -Ndk <Unity-Android-NDK-path>`.

## Controls and testing

Point either controller at Library or insert a physical disc. Choose Personal for Drive and official streaming services. B, Y or the tab under the screen restores transport. X recenters the screen while preserving the deck world pose. Settings > Move screen enables only the left thumbstick; closing settings stops adjustment. The right stick has no app binding. Settings contains volume, AI depth, Flat/Curved, speaker setup and Eject. Default deck height is 0.75 m above the tracking floor; initial deck/screen distances are 0.8/1.9 m. Immersive hides passthrough, deck and speaker models and moves the larger screen farther back.

## Task context and tools

Use [architecture/source map](Docs/Tooling/PROJECT_ARCHITECTURE.md) for ownership and [tooling setup](Docs/Tooling/TOOLING_SETUP.md) for validated tools, commands and privacy boundaries. Load only the relevant `dvr-*` skill from `.agents/skills/`; do not load all twelve. Start with bounded rg searches in the responsible source root. Keep caches, binaries and private logs out of routine context; explicit diagnostic access remains available.

`Tools/Check-Tooling.ps1` checks skill references, the tooling pin/runtime guard, mocked Drive tests and offline media. `Tools/Measure-Tooling.ps1` measures navigation output. Unity Pipeline 1.0.1 is for local Editor automation only: keep both runtime Pipeline defines disabled. Inspect [comparison](Docs/Tooling/TOOL_COMPARISON.md) before adding overlapping tools.
