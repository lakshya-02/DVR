# DVR architecture and source map

The repository root is the Unity project. See REVIEW.md for the tested revisions and build fingerprints.

## Owners and data flow

| Responsibility | Source relative to repository root |
| --- | --- |
| Scene composition and Android build | `Assets/DVR/Editor/DvrBuild.cs` and its UI, ProjectionRoom, ProjectionArt, Preview and Checks partial files |
| Meta rig, pointer events, disc lifecycle, controls, placement, live channel selection | `Assets/DVR/Scripts/DiscDeck.cs`; diagnostics in `DiscDeck.DeviceProbe.cs` |
| Afterglow performance and transition | Afterglow.cs, Afterglow.Venue.cs, DiscDeck.Stage.cs |
| Loopback playback fixtures | DiscDeck.FixtureProbe.cs, Tools/Playback-Fixtures.mjs |
| Catalog and public HTTPS M3U parsing/cache | `ChannelCatalog.cs`, `IptvPlaylist.cs` in the scripts directory |
| Playback lifetime, first-frame deadline, pause/seek/volume | `Assets/DVR/Scripts/Television.cs` |
| Android player adapter and render events | `Assets/DVR/Scripts/AndroidLiveVideo.cs` |
| Stream/Drive decoding, PCM tap and clock | `Assets/Plugins/Android/DvrPlayer.java`; Gradle dependencies owned by `DvrGradle.cs` |
| Render-thread SurfaceTexture to shared stereo picture copy | `Native/VideoTexture.cpp`; binary in `Assets/Plugins/Android/arm64-v8a/` |
| Bundled film decoding/audio tap | Unity VideoPlayer in Television; `AudioTap.cs` |
| PCM resampling, source attach/detach, one mix per DSP tick | `AudioBridge.cs`; ManagedRing in the same file |
| Screen-following stereo outputs, headphones and position persistence | `SpeakerOutput.cs`, `SpeakerRig.cs` |
| Flat/curved picture geometry, aspect and AI depth relief | `ScreenSurface.cs`, `Assets/DVR/EditorSupport/Screen.shader` |
| GPU model scheduling and temporal depth | `DepthEstimator.cs`, DepthPrep/DepthBlend shaders; model under `Assets/DVR/Models/` |
| Screen transitions and banners | `ScreenEffects.cs`; virtual Ambilight is deferred; Immersive hides the room |
| Private Drive UI, cancellation and session | `PersonalDrivePanel.cs`, `DriveDeviceCredential.cs` |
| OAuth grant, device authorization, media proxy and SQLite | `DriveService/server.mjs`; exports readConfig, countPairingAttempt, createDriveServer |
| Development loopback policy and dependencies | `DvrDriveNetworkPolicy.cs`, `DriveService/Start-WiredPilot.ps1` |

Network video: DiscDeck/PersonalDrivePanel -> Television -> AndroidLiveVideo -> Java Media3 -> Android SurfaceTexture -> native GLES3 copy -> ScreenSurface -> both eyes. The bundled film uses Unity VideoPlayer instead. Do not replace one path to solve tooling problems.

Audio: Java PCM tap/shared ring or bundled AudioTap/ManagedRing -> AudioBridge -> speaker outputs -> Meta spatializer. The default L/R pair follows screen position and width; optional pairs share the stereo programme with normalised gain. Headphones bypass spatialisation. Configure device audio before creating carrier clips. Native buffer detach must precede release. Ring frame count/header offsets must match between Java and C#.

Drive: headset credential -> companion device session -> read-only Google grant -> authorized list/media request. The companion owns Google tokens; Android Keystore protects the headset credential. Preserve same-host bearer/redirect restrictions, private no-store responses, revocation blocking and sanitized logs. Never pass private URLs to another app.

## Environment and invariants

- Unity 6000.3.19f1, built-in rendering with custom shaders, linear color, ARM64/OpenGLES3. OpenXR 1.16.1, Meta Core/Interaction/Audio 209.0.0, Inference 2.6.1 and TMP/uGUI. See Packages/manifest.json and lockfile for authoritative versions.
- `Assets/DVR/DVR.unity` is generated. Assemble replaces authored contents. Edit the generator for durable geometry/UI/serialized changes; do not use arbitrary MCP scene editing as the primary authoring path.
- No first-party asmdef split was found. Runtime and Editor folder compilation boundaries are used. Do not add assembly boundaries solely for tooling.
- The normal APK omits development diagnostics and requires HTTPS for Drive. The explicitly selected wired pilot permits the fixed development loopback companion.
- Probe intents require a consumed one-use marker. Capture only licensed offline film; keep real room/private media out of shared evidence.
- Existing checks: DvrBuild.CheckPlaylistParser, CheckAudioBridge, CheckPlaybackConfiguration, CheckDepthModel; device and display probes; eight mocked Node tests. No claim of automated wearer comfort.
- Current depth input is 280x154. Keep normalisation separate from the imported model: graph fusion crashed the installed optimizer. Inference is time-sliced; CPU reference/model correctness is not a GPU speed benchmark.
- Preserve the 48 kHz/1024 audio settings until measured evidence supports change. Historical 512 DSP buffer spatializer failures and 24 kHz device-default output are recorded in REVIEW.md.

## Known issues and decisions

See [TODO.md](../../TODO.md) for playback/audio reliability, AI startup and wearer acceptance. Historical device evidence includes intermittent DD News/Sita stalls and Sansad/Sita silence. Reproduce on the current APK before declaring a cause. Public playlist availability is external to app correctness.

Tooling decisions, versions, privacy boundaries and rollback live beside this document. Update this map when ownership changes; update REVIEW.md only with actual tested revision, artifact and observed outcomes.
