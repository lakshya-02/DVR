---
name: dvr-build-validator
description: Validate a DVR compile or Android artifact without unnecessary scene/native rebuilds.
---

# DVR build validator

Read the relevant entries in [source map](../../../Docs/Tooling/PROJECT_ARCHITECTURE.md). Commands and tool boundaries are in [setup](../../../Docs/Tooling/TOOLING_SETUP.md); load only what this task needs.

DvrBuild.cs owns build settings; DvrGradle.cs pins Media3; DvrDriveNetworkPolicy.cs separates editions. Generator changes require Assemble/rebuild; runtime-only changes can build the existing scene. Native/Build-VideoTexture.ps1 writes the tracked .so, so run it only for native edits.

Use focused Editor checks before APK builds. Keep the pinned Editor, ARM64/GLES3 and 48 kHz/1024 audio settings. Do not run batch Unity against an open project. Check Pipeline runtime defines remain absent; inspect build evidence for unwanted automation assemblies/resources.

Completion evidence: Report compiler/check results and exact artifact hash. Verify default edition has no debuggable/diagnostic/pilot support before distribution; record device launch only when actually observed.
