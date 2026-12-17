# DVR local playback regression

Run from the Unity project root. Uses the existing Node.js, FFmpeg, Unity and Meta XR Simulator installations. The fixtures are synthetic and the server binds to localhost. The buffer scenario resets its gate at the start of each run. Use one playback client at a time.

```powershell
.\Tools\Check-SimulatorLauncher.ps1
.\Tools\Start-Simulator.ps1 -ResolveOnly
node Tools/Playback-Fixtures.mjs --check
.\Tools\Check-Tooling.ps1
```

Close the DVR project in Unity. Start the fixture server in one terminal and leave it running during the test.

```powershell
node Tools/Playback-Fixtures.mjs
```

Run in a second terminal.

```powershell
$before = Get-ItemPropertyValue 'HKLM:/SOFTWARE/Khronos/OpenXR/1' ActiveRuntime
.\Tools\Start-Simulator.ps1 -Probe -FixtureOrigin http://127.0.0.1:48848
Select-String -Path Logs/DVR-Simulator.log -Pattern '\[DVR playback\]|\[DVR sim\]'
if ($before -ne (Get-ItemPropertyValue 'HKLM:/SOFTWARE/Khronos/OpenXR/1' ActiveRuntime)) {
    throw 'Windows OpenXR default changed'
}
```

After the probe, stop the server with Ctrl+C. The fixture MP4 and HLS files live under `.utmp/playback-fixtures` and are excluded from Git and the APK.

| Path | Behavior | Check |
| --- | --- | --- |
| `/timeout.mp4` | Accepts the request but withholds the response. | The Editor probe times out in two seconds and records whether a picture appeared. |
| `/channels.mp4` | H.264 moving pattern and stereo AAC. The six-second cycle plays left at 0–2 s, right at 2–4 s, then silence at 4–6 s. | FFmpeg checks the decoded level of each channel. The simulator probe checks advancing video. |
| `/buffer/stream.m3u8` | Serves four two-second segments, then holds segment requests from index 4 onward. | The shared probe calls `POST /buffer/reset` before playback, waits for the stall diagnostic and sends `POST /buffer/release`. The server requires a pending segment. Recovery requires fresh frames. |
| `/stall/stream.m3u8` | Same HLS sequence with no release endpoint for this route. | The transport check confirms the hold. On a supported player, look for one stall warning or a terminal player error. |

The local `--check` test uses FFmpeg to decode both HLS routes over HTTP. It checks that decoded frame counts stop for 5.5 seconds and that the released route completes all 576 frames. The Windows simulator uses Unity VideoPlayer. Its HLS result cannot establish Android Media3 behavior.

The MP4 probe also pauses through DVR’s transport and checks for silence in the stall diagnostic. Then it pauses the underlying VideoPlayer directly while DVR still expects frames. This controlled freeze verifies that the diagnostic warns once and logs recovery on resume. It exercises DVR’s presentation check without relying on Windows HLS support.

## Explain the pipeline

- `Tools/Start-Simulator.ps1` resolves a complete installation and passes OpenXR environment overrides to Unity’s process. The resolver test creates fake installation directories and checks numeric ordering and missing files.
- `Television.cs` owns the first-frame deadline and frame-progress observation. The deadline applies while the picture is still hidden. After the first frame, an unchanged counter for at least five sampled seconds produces one warning. A later frame produces one recovery message. A deliberate pause, seek, or stop clears the observation window.
- `DvrPlayer.java` labels Media3’s own playback-state callbacks. **BUFFERING** is a player state. **No frame progress** is an observation at the DVR presentation layer. It can also come from a decoder or render problem.
- `AudioTap.cs` writes the local video’s PCM into the managed stereo ring and silences its original output. `AudioBridge.cs` provides the samples to `SpeakerOutput.cs`. The synthetic clip gives you a known left/right signal. The managed CheckAudioBridge command verifies channel separation in the ring and mixer. Spatial direction and distance need a listening check on Quest.

Run **DVR > Check audio bridge** with Unity out of Play Mode. The checker and the live speakers share the same mixer buffers. A Play Mode run failed a channel assertion during this batch, while the isolated Edit Mode run passed at 48 kHz.

## January device check

Use a Quest with USB debugging enabled and a development APK built with `DvrBuild.RebuildWiredPilot`. The default distribution build excludes this probe. Keep the headset awake and leave the disc tray empty. Start the Node server as above. The PC and headset use the same loopback port via ADB reverse. No Drive account is needed.

After installing the identified development APK, use a separate PowerShell terminal. Start a fresh Logcat capture first with `adb logcat -T 1 -v time Unity:I DvrPlayer:I DvrVideo:I AndroidRuntime:E '*:S'`.

```powershell
adb reverse tcp:48848 tcp:48848
adb shell am force-stop com.lakshya.dvr
adb shell run-as com.lakshya.dvr mkdir -p files
adb shell run-as com.lakshya.dvr touch files/dvr-diagnostics-once
adb shell am start -W -n com.lakshya.dvr/com.unity3d.player.UnityPlayerGameActivity --es dvr_fixture all
```

The device consumes the private marker once on startup. Repeat the force-stop, marker and launch steps for another run. Replace `all` with `timeout`, `channels`, `buffer`, or `stall` for a single test. The app accepts only these names and uses the fixed origin `http://127.0.0.1:48848`. Wait for `[DVR probe] Fixtures complete` and check the failure count. If a run is interrupted, clear any unused marker with `adb shell run-as com.lakshya.dvr rm -f files/dvr-diagnostics-once`. Remove only this test's reverse mapping with `adb reverse --remove tcp:48848` when finished.

- **Timeout** requires the DVR first-frame deadline to expire. A connection refusal means the server or reverse mapping needs checking.
- **Channels** plays for 12 seconds. Confirm left, right and silence twice by ear. Repeat with the front pair and headphones. The automatic result checks video progress only.
- **Buffer** requires advancing frames, a freeze, an acknowledged release and new frames. Confirm the corresponding Media3 `BUFFERING` and `READY` transitions in Logcat.
- **Stall** requires advancing frames followed by a freeze that persists for another second after the warning. A terminal player error is recorded as a failed scenario. Check the log for the backend error.

Save the APK hash, device OS, scenario, and result. Keep the listening assessment separate from automated frame counts.
