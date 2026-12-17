---
name: dvr-quest-benchmark
description: Collect repeatable Quest frame timing and playback evidence for DVR.
---

# DVR quest benchmark

Read the relevant entries in [source map](../../../Docs/Tooling/PROJECT_ARCHITECTURE.md). Commands and tool boundaries are in [setup](../../../Docs/Tooling/TOOLING_SETUP.md); load only what this task needs.

Read REVIEW.md for the named historical build and AGENTS.md for one-use diagnostic markers. List devices with metavr before selecting one; record serial only in local evidence, not shared docs. Use the licensed offline film for graphics captures.

Fix refresh rate, source sequence, AI/curve/speaker state and cold/warm conditions. Use existing probe then MetaVR/Perfetto or OVR Metrics if available. Keep guardian/proximity behavior intact. Never confuse absent hardware with a passed test.

Completion evidence: Record revision, APK SHA-256, OS/tool versions, trial conditions, first-picture/audio metrics and sustained frame timing. State missing hardware or wearer findings explicitly.
