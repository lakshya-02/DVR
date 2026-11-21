# DVR � Quest 3 checkpoint

## Current build

Implementation revision: uncommitted asset, UI and TV pass on top of `0e0bb0b`, 20 November 2026. Earlier wearer-tested revision `f088259`. Open this repository directly in Unity 6000.3.19f1. [Build and test commands](AGENTS.md) � [Drive setup](DriveService/README.md) � [Security boundaries](SECURITY.md)

| Edition | Private Drive connection | APK size | SHA-256 |
| --- | --- | ---: | --- |
| Installed wired pilot | Trusted development headset and PC, USB | 164,193,042 | `175EBC92DD931618B71B9A047FAFF65E5FC5D9DAD59F3C90566DB91F4CBCCEC5` |
| Default Android build (not rebuilt after the asset pass) | Requires a configured HTTPS companion for Drive | 130,395,997 | `5F837C6E26ACD57A610E14B470E132273FB77034041CF6B2C4C7D763FDB29AE4` |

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
