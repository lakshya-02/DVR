---
name: dvr-architecture
description: Understand DVR ownership and data flow before a change spanning playback, display, audio or Drive.
---

# DVR architecture

Read the relevant entries in [source map](../../../Docs/Tooling/PROJECT_ARCHITECTURE.md). Commands and tool boundaries are in [setup](../../../Docs/Tooling/TOOLING_SETUP.md); load only what this task needs.

Trace DiscDeck or PersonalDrivePanel into Television, then AndroidLiveVideo/Java/native for streams or VideoPlayer for the bundled film. For display follow ScreenSurface and DepthEstimator; for audio follow AudioBridge into SpeakerOutput. Search references with rg before reading whole files.

Use source searches and read-only Unity CLI inspection. Identify all callers, generated bindings and affected checks before proposing edits. No new player, service or runtime dependency for tooling.

Completion evidence: Provide an owner/caller map and the smallest relevant validation path; distinguish confirmed code behavior from historical Quest results.
