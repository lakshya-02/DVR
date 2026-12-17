---
name: dvr-audio-debugger
description: Diagnose DVR silence, clicks, drift or spatial output problems.
---

# DVR audio debugger

Read the relevant entries in [source map](../../../Docs/Tooling/PROJECT_ARCHITECTURE.md). Commands and tool boundaries are in [setup](../../../Docs/Tooling/TOOLING_SETUP.md); load only what this task needs.

Follow Java Tap/ClockSink to AudioBridge native ring, or AudioTap to ManagedRing, then SpeakerOutput/SpeakerRig. Compare decoded writes, PTS/clock, ring generation and cursor, underruns and output level. Six-speaker surround is derived from stereo.

Run DvrBuild.CheckAudioBridge through the connected Editor or the documented batch command with Editor closed. Preserve Java/C# buffer layout and detach-before-release. Keep 48 kHz/1024 until device evidence supports changes; do not enable verbose private-media logging.

Completion evidence: Show the failing layer and regression result; separately request wearer lip-sync, speaker placement and headphone listening evidence.
