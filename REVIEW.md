# DVR � Quest 3 checkpoint

## Current build

Implementation revision: branch `premium-pass`, M1 (playback engine, speakers and UI system), 22 November 2026. Earlier wearer-tested revision `f088259`. Open this repository directly in Unity 6000.3.19f1. [Build and test commands](AGENTS.md) � [Drive setup](DriveService/README.md) � [Security boundaries](SECURITY.md)

| Edition | Private Drive connection | APK size | SHA-256 |
| --- | --- | ---: | --- |
| Installed wired pilot | Trusted development headset and PC, USB | 235,336,779 | `DD631EDA1016D1E627236FAEE3607682E1B3B55FC9AED198639CB4808F54FA7A` |
| Default Android build (not rebuilt after the asset pass) | Requires a configured HTTPS companion for Drive | 130,395,997 | `5F837C6E26ACD57A610E14B470E132273FB77034041CF6B2C4C7D763FDB29AE4` |

## Premium pass M2a: curved screen and 3D video, 22 November 2026

- [x] The picture is a generated mesh (`ScreenSurface`, `DVR/Screen` shader) instead of a UI image. **Curve** cycles Flat, Curved (45 degree arc) and Wrap (110 degrees) with an animated change; the flat bezel hides when curved and the overlay canvas moves forward with the sag. The screen now scales uniformly so curve and depth stay true in Immersive.
- [x] **3D** cycles Off, AI depth, side-by-side and top-bottom. AI depth runs Depth Anything V2 Small (fp16 ONNX, Apache-2.0) through Unity Inference Engine 2.6.1 on GPU compute at 280x154: an ImageNet-normalising blit, the network, then a separate range normaliser (fusing them crashes the Inference Engine 2.6 graph optimiser), temporal blending and mip blur. The screen vertex shader displaces toward the viewer, so each eye gets real parallax. SBS and top-bottom pick each eye's half with `unity_StereoEyeIndex`.
- [x] A fixed 60 layers per frame dropped Quest 3 to about 10 FPS with a 576 ms stall. An adaptive layer budget plus sustained-high CPU/GPU levels while AI depth runs now hold **72 FPS** in steady state (13 estimates in 15 s). The first ~3 s after enabling dip to 42-58 FPS while kernels compile.
- [x] `DvrBuild.CheckDepthModel` runs the graph on CPU over disc artwork (normalised 0..1, spread 0.12, 155 ms). Full probe: 54 passes, 0 failures. Display probe (`dvr_preview=offline`, `dvr_display=true`, about 1.5 min): curve sag, AI estimates and average FPS.
- [ ] Wearer: comfort at the default 0.18 m relief, faces and text under AI depth, Wrap at seated distance, a real SBS file from Drive.

## Premium pass M1: playback engine and room speakers, 22 November 2026

Plan: `premium-pass` milestones M1 to M6 (engine and speakers, curved display and Ambilight, UI system, channel guide and private 18+ playlists, own media and OTT, CC0 models). ani-cli is excluded because it scrapes unlicensed streams.

- [x] Media3 1.11.1 ExoPlayer (`Assets/Plugins/Android/DvrPlayer.java`, dependencies added by `DvrGradle`) replaces Android MediaPlayer for live, streamed film and Drive playback. Video still reaches the native SurfaceTexture copy. Drive requests keep the bearer on the companion host and refuse cross-host redirects.
- [x] Decoded audio is mirrored into a shared buffer with input PTS and the audio clock. The device output is muted, and `AudioBridge` resamples the programme to the frame on screen. The bundled film reaches the same path through `AudioTap`.
- [x] Six procedural speakers (L, R, C, two surrounds, sub) with Meta XR Audio HRTF, ray and hand grab, and station-relative positions saved per speaker. `Speakers:` on the transport row cycles Stereo, 5.1 and Headphones.
- [x] `DvrBuild.CheckAudioBridge` passes (one mix per tick, amplitude, no clicks, silence after detach). It caught two bugs: a negative ring index at start-up and inconsistent results between speakers for an unprimed tick. Unity 6 needs `allowUnsafeCode` for one buffer-address helper.
- [x] **Device result: 48 passes, 3 failures.** Red Bull, Real Madrid, Sansad 1, DW and the bundled film reach the speakers. DD News now plays on Media3 (it never did on MediaPlayer) but stalled in this run; Sansad 2 measured silence (it passed the run before); Sita's stereo AAC measured silence in the 4 s after a 32 s start. The probe now waits 8 s for sound.
- [x] Fixed on device: Media3 reported the video size only after a frame reached the surface, while Unity waited for the size before attaching it (now read from the selected track); Unity's device-default audio rate was 24 kHz (pinned to 48 kHz); a 512-frame DSP buffer made Meta XR Audio fail with error 2001 (back to 1024). First-frame limits: 20 s live, 10 s while flipping, 45 s for films.
- [x] UI system: TextMeshPro with Anton (display, tracked, uppercase buttons) and Atkinson Hyperlegible (reading), one palette with a single marquee accent, rounded 9-slice plates, an even 10 mm grid on the control bar, rich text off for untrusted names, Noto system fallbacks for Indic, Arabic and CJK names. TMP Essential Resources are committed (unpacked from com.unity.ugui; the editor import is asynchronous in batch mode).
- [x] Speakers: Meta room acoustics (living room, or cinema hall in Immersive), per-speaker acoustic sends, and a level ring that glows with each speaker's signal.

## TV, apps and animation pass, 20 November 2026

- [x] Live discs act like a TV: curated channels first, then the iptv-org playlist for the disc (see MEDIA.md). CH + / CH - on the transport row or a thumbstick flick changes channel, a category button filters the list, and dead channels are skipped (12 s live timeout, up to 8 in a row). The headset downloaded the 928-entry news list and cached it.
- [x] Screen effects: tuning static, CRT power on and off, and a channel banner. Panels fade and lift in, buttons grow under the ray, and Immersive dims passthrough to 15 % while the screen grows smoothly.
- [x] The disc library shows Netflix, Prime Video, YouTube and JioHotstar. Live channels and the streamed film offer Open in another player (Android chooser). Private Drive links are never passed to other apps.
- [x] The Personal panel no longer overlaps: title, Drive badge, status and buttons have separate rows. `DvrBuild.RenderPreview` now also writes `personal.png`, and `DvrBuild.CheckPlaylistParser` checks the M3U parser.
- [x] Drive was unavailable because the PC companion was not running and Unity's build had reset the ADB reverse. `Start-WiredPilot.ps1` restored both; `/health` answered `wired-pilot`.

The probe disables playlist loading so its result does not depend on public streams. It reported **42 passes and 2 failures**: Sita Sings the Blues and DD News Hindi again delivered no frames.

## Asset and UI pass, 20 November 2026

- [x] Beveled parts are generated at their real size (`Profile WxHxD` meshes). A single unit mesh had been scaled non-uniformly, which stretched corner radii and gave the shelf and cradles 7 cm diagonal chamfers. Caps now have flat normals and walls use metric UVs, so the walnut grain runs along the plank.
- [x] Disc, hub, well and spindle rings have separate top, bottom and wall vertices. Smoothed normals had shaded the printed artwork darker toward the rim. Disc artwork is 512 px with anisotropic filtering.
- [x] A generated warm studio cubemap is the scene reflection source. Without it the bronze and polycarbonate metals reflected black under passthrough.
- [x] The tray moved 26 mm left. DVR, the transport light and X Recenter sit above the opening, and Eject and Controls are stacked to its right. The open tray had hidden the fascia labels and the Controls button from a seated eye.
- [x] The transport row was respaced: Pause / Play is 130 wide, the volume readout no longer touches its buttons, and the footer fits on one line. The idle picture is saved disabled.
- [x] Seven unreferenced prototype assets and the unused `MaterialAsset` helper were removed. `DvrBuild.RenderPreview` (menu DVR > Render preview images) writes seated-eye PNGs to `Builds/Preview` without a headset or room imagery.

On the new wired pilot the probe reported **44 passes and 2 failures**. Sita Sings the Blues failed with MediaPlayer I/O error -1004. DD News Hindi delivered 0 frames. Both URLs answered from the PC (206). DD News also failed on the previous build in the same session, so treat these as stream-path issues to investigate rather than results of the asset pass.

## What changed after the wearer test

The wearer approved the DVD models, cinema picture and playback quality. Their table obscured transport controls, the eject label was hard to see, and the Personal disc had no account identity or folder view.

- [x] Placement follows the viewer's eye height and horizontal heading on entry and recenter. A two-row floating panel brings transport and a red Eject button below the picture. Either controller ray can select a disc or eject it. Either thumbstick can adjust deck height or screen position.
- [x] Atkinson Hyperlegible Regular and Bold, a translucent transport background and a distinct account badge with the official Google Drive mark. The layout was authored in Unity. Figma's connector was unavailable.
- [x] Personal opens to folder sources and displays the Google account name and email. Users can browse My Drive, shared items and shared drives, search for a folder by name, follow folder shortcuts, page and return to the parent.
- [x] The repository root contains Assets, Packages, ProjectSettings and the agent handoff. Native and companion scripts resolve the project from this layout.

## Verification

- The installed wired APK completed **46 Quest checks with zero failures**, including two simulated controller-ray origins, load and eject through the Meta event path, transport placement relative to the theater screen, both films, all six live sources, pause, seek, volume, and left/right-eye captures of the public demo. Guardian stayed enabled. Proximity sensing was restored.
- The existing pairing survived an app update and cold launch. The headset obtained identity from the real Google account, opened My Drive, searched across Drive, found the requested folder and opened its contents. No MP4 or WebM appeared directly inside the matched folder. The wearer chose to check private playback and seeking personally.
- Eight mocked companion tests passed. The dependency lockfile audit reported zero known npm advisories. The defensive review covered account and folder authorization, callback and redirect handling, logging, build flags, credential storage, rate limits and Git exclusions. Both editions cold-launched on the Quest. The USB pilot was reinstalled for the wearer. The regular APK manifest omits the debuggable flag. Its managed metadata omits the one-use diagnostic marker. The pilot requires that marker for intent-driven checks.
- Separate provider handoff tests in the preceding build reached the official Netflix and Prime Video players. Their subscription and entitlement flows belong to the providers.

## Resume here

0. **Wearer 3D check.** Curve, 3D AI on Big Buck Bunny and a live channel, an SBS file. Then M2b Ambilight, and hide the AI warm-up behind disc loading.
0. **Wearer listen.** Lip-sync on Red Bull TV, moving speakers, 5.1 and Headphones, Immersive reverb. Then M2: curved screen, AI 2D-to-3D video and SBS files, Ambilight (plan file).
0. **TV check.** Load Indian TV, flip with the thumbstick and CH + / CH -, cycle categories, and try Open in another player with VLC installed. Rerun `Start-WiredPilot.ps1` after every Unity build before using Personal.
0. **Asset pass review.** Wear the headset and check the new fascia layout, disc shading and metal finish. Rebuild the default edition and record its hash. Investigate the archive.org redirect and the DD News stream on the headset (MediaPlayer -1004).
1. **Wearer check.** In the usual seat, press X, use Discs and Eject from the floating panel, and confirm table clearance and text size. Use Deck height to adjust the physical model if needed.
2. **Private media.** Open Personal, check the account badge, open the desired subfolder and choose a movie. Use Show controls to pause or skip ten seconds. Keep the companion running and the trusted USB cable connected. Google testing grants can expire after seven days.
3. **Untethered Drive.** Configure a stable HTTPS service and Google redirect URI before distributing an edition with private Drive enabled. The wired pilot has no hosted service or subscription cost of its own.

## Device evidence · 19 November 2026

The earlier automated probe on Quest 3 reported **41 passes, zero failures**. It exercised the Meta pointer-event path. The samples below count advancing video frames on the projection surface. Network conditions and broadcaster scheduling can affect later runs.

| Disc or channel | Frames over approximately 1.25 seconds |
| --- | --- |
| Big Buck Bunny, bundled 720p | 0 → 30 |
| Sita Sings the Blues | 2 → 31 |
| Red Bull TV | 2 → 39 |
| Real Madrid TV | 1 → 24 |
| Sansad TV 1 | 1 → 22 |
| Sansad TV 2 | 1 → 26 |
| DW News | 2 → 65 |
| DD News | 1 → 36 |

Separate left-eye and right-eye screenshots contain the film projected in the scene. The probe verified passthrough, insertion with an occupied tray, an unavailable stream, switching channels, ejection during loading and playback, end-of-film recovery, pause, seek, volume, recentering and switching screen sizes. Guardian and proximity sensing were restored after bench testing.

Six mocked Drive integration tests passed. They cover Google OAuth, paging and search, range requests, access revocation, and the development-only USB loopback restriction. The connected headset separately initiated a real pairing, and its PC companion completed the Google consent callback. Credentials, pairing codes, private movie titles and room imagery are excluded from the source handoff.
