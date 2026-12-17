# DVR

DVR is a mixed-reality cinema prototype for Meta Quest 3. Insert a virtual disc with a tracked controller or choose a source from the library.

## What works

- Play the bundled short film or browse public IPTV. On Android, Media3 and the native OpenGLES3 bridge deliver streamed frames to the cinema screen. Channel availability varies by provider.
- Watch on a flat or curved screen, switch to a dark cinema, or enable optional AI depth relief. The depth effect estimates surface relief from decoded video.
- Listen through the front stereo pair, add copies of that pair, or use headphones. Room sources follow the screen and can be repositioned.
- Browse authorized Google Drive media through the optional companion. Official streaming services open in their own web players.

**Experimental** — Afterglow is an original animated 3D performance. Choose it in the library and select **Step inside** to explore the scene used for the cinema feed. Turning ordinary movies into walkable scenes remains future research.

## Run it

1. Open the repository root in Unity **6000.3.19f1**, with Android Build Support, SDK, NDK and OpenJDK. Open the generated scene at `Assets/DVR/DVR.unity`.
2. Follow the [build and device commands](AGENTS.md) for Quest and the [simulator and fixture guide](Docs/Tooling/PLAYBACK_FIXTURES.md) for Windows.
3. Press **B** or **Y** to show transport or reveal the return control in Afterglow. Press **X** to recenter the screen while keeping the deck in place. The left stick adjusts the screen while **Move screen** is active.

The Android build and Windows tests have separate evidence. Quest playback, controls, comfort and sustained performance on the current branch are pending. See [test results](REVIEW.md) and [remaining work](TODO.md).

[Architecture](Docs/Tooling/PROJECT_ARCHITECTURE.md) · [Drive setup](DriveService/README.md) · [Media and attribution](MEDIA.md) · [Security](SECURITY.md)
