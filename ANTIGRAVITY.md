# Antigravity guide for DVR

Open a local checkout of this repository. The root is the Unity project. Open `Assets/DVR/DVR.unity` with Unity **6000.3.19f1**. Read [REVIEW.md](REVIEW.md) first, then [AGENTS.md](AGENTS.md), [overview](Docs/DVR-Project-Overview.md), [architecture](Docs/Tooling/PROJECT_ARCHITECTURE.md), [tooling](Docs/Tooling/TOOLING_SETUP.md) and [media terms](MEDIA.md) as relevant.

## Start every change, large or small

```powershell
git status --short
git diff --stat
Get-Content ProjectSettings/ProjectVersion.txt
```

The working tree already contains user changes and new files. Preserve them, including Unity .meta files. Never reset the whole checkout to solve a local problem. Identify the symptom, reproduce it, name one observable success condition and find the responsible file. Keep changes to that scope. For a larger change, test each usable part before adding the next. Keep logs, private links, account details, caches and build outputs out of commits. Keep both Unity Pipeline runtime defines disabled.

## Which file to edit

| Change | Owner | Smallest useful check |
| --- | --- | --- |
| Button label, typography, alignment, deck, screen, object or serialized binding | `Assets/DVR/Editor/DvrBuild.ProjectionRoom.cs`, other DvrBuild partials and `DvrBuild.Preview.cs` | Regenerate and inspect the cinema, Library and Personal views. Point at each changed control. |
| B/Y, X, disc, settings and placement | `Assets/DVR/Scripts/DiscDeck.cs` | Check with either hand. X preserves deck pose. Leave the right stick unbound. |
| Step Inside button, fade, visibility and restoration | `DiscDeck.Stage.cs` in the scripts folder | Enter twice, return, eject and load the bundled film. Verify prior screen shape and Immersive state. |
| Choreography, music, timing or camera | `Afterglow.cs` | Check preview, pause, seek, loop boundary and return without a restart. |
| Venue, performer art and lighting | `Afterglow.Venue.cs`, `StageMesh.cs`, `Assets/DVR/EditorSupport/Afterglow.shader` | Inspect front, sides and rear, including overlaps, feet and ceiling. |
| Playback, screen and AI | `Television.cs`, `ScreenSurface.cs`, `DepthEstimator.cs`, `EditorSupport/Screen.shader` | Check moving video on both screen shapes and cold AI startup. |
| IPTV and streams | `ChannelCatalog.cs`, `IptvPlaylist.cs`, `AndroidLiveVideo.cs`, `Assets/Plugins/Android/DvrPlayer.java`, `Native/VideoTexture.cpp` | Test selection, timeout, fallback and audio on Android. Follow AGENTS.md for rebuilding native changes. |
| Cinema sound | `AudioBridge.cs`, `SpeakerRig.cs`, `SpeakerOutput.cs` | Compare speaker and headphone levels and verify mute, movement and single playback. |
| Simulator and tests | `Tools/Start-Simulator.ps1`, `DvrBuild.Simulator.cs`, `DiscDeck.Simulator.cs`, `DiscDeck.ControlProbe.cs` | Reproduce in Play mode and inspect the simulator log. |

**Generated scene** — before regeneration save any hand edits separately. Change the generator first. Run `DvrBuild.Assemble()` in the Editor via Unity CLI or the corresponding DVR menu, then inspect the generated diff. Regeneration replaces scene contents. A runtime-only logic change needs compilation and its relevant test.

## Headset-free workflow

1. Check the original system runtime with `Get-ItemPropertyValue 'HKLM:/SOFTWARE/Khronos/OpenXR/1' ActiveRuntime`. The original on this laptop is `C:\Program Files\Oculus\Support\oculus-runtime\oculus_openxr_64.json`. Keep the simulator scoped to Unity. If an update leaves an invalid global path, restore Meta Quest Link as the active OpenXR runtime in its desktop settings and verify the value.
2. Close this project in Unity. Run `.\Tools\Start-Simulator.ps1` for manual viewing or `.\Tools\Start-Simulator.ps1 -Probe` for the Editor baseline. Use the Windows build target, Quest 3 profile, both Touch controllers and keyboard/mouse input. Focus the Game view. The first shader compilation can take time.
3. Inspect `Select-String -Path Logs/DVR-Simulator.log -Pattern '\[DVR sim\]|error CS|Exception:' | Select-Object -Last 25`. Wait for **Ready for walkthrough**. With the local Unity Pipeline connected, run the opt-in test below. It moves the simulated rig for 16 seconds. Run only in the simulator.
4. Check for **Walkthrough complete** and no failures. Run `.\Tools\Check-Tooling.ps1` for the repository checks. Verify the OpenXR system setting again. Use the Android build instructions in AGENTS.md when a device is available.

```powershell
unity command script eval --project-path . --code 'var deck = UnityEngine.Object.FindAnyObjectByType<DVR.DiscDeck>(); deck.StartCoroutine(deck.Walkthrough());'
```

## Work remaining and how to finish

- Confirm the installed Meta XR Simulator runtime after updates. During development the installation changed from v207.0 to v207.1. Do not rely on the old directory.
- Review a recorded orbit and listen for stereo movement. Manually test B and Y separately, since the scripted test invokes their handler. Check entry from adjusted screen sizes and return after walking away.
- On Quest, run the current build and check sustained frame rate, comfort, passthrough restoration, speaker placement, IPTV and Drive. Keep the last verified APK fingerprint separate from simulator results.
- Keep reconstruction offline and optional. Use one short licensed shot, measure the 8 GB laptop GPU budget and verify unseen surfaces manually. Regular films and live TV must stay usable without scene data.

## Hand off every change

Summarize the request, edited files, proof, what remains untested and the next action. Update REVIEW.md when the tested revision changes. Update the overview for new capabilities, MEDIA.md for new sources, and this guide if paths or commands change. For a small fix, one reproducible check and a short note can be enough. For larger work, include before/after evidence, migration or rollback steps and device results where relevant.
