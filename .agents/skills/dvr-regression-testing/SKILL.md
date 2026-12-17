---
name: dvr-regression-testing
description: Select and run DVR checks for a concrete behavior change.
---

# DVR regression testing

Read the relevant entries in [source map](../../../Docs/Tooling/PROJECT_ARCHITECTURE.md). Commands and tool boundaries are in [setup](../../../Docs/Tooling/TOOLING_SETUP.md); load only what this task needs.

Map playlist changes to CheckPlaylistParser, audio to CheckAudioBridge, model/preprocessing to CheckDepthModel, Drive to server.test.mjs, interactions/transport/display to the existing Quest probes. Definitions live in DvrBuild.Checks.cs and DiscDeck.DeviceProbe.cs.

Use Tools/Check-Tooling.ps1 for tooling/skill smoke checks only; it does not replace playback checks. Run the smallest relevant test first, broaden only for failures or affected callers. Use synthetic data and bundled film, not private captures.

Completion evidence: Record named checks, actual results, revision and artifact when applicable. New nontrivial tooling scripts require meaningful failure-path checks; do not mark unavailable device cases passed.
