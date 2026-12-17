---
name: dvr-release-manager
description: Prepare DVR pilot/default artifacts and evidence for a release checkpoint.
---

# DVR release manager

Read the relevant entries in [source map](../../../Docs/Tooling/PROJECT_ARCHITECTURE.md). Commands and tool boundaries are in [setup](../../../Docs/Tooling/TOOLING_SETUP.md); load only what this task needs.

Read AGENTS.md, REVIEW.md, MEDIA.md and SECURITY.md. Wired pilot and default builds have different network/diagnostic boundaries. Capture source revision and dirty state; an APK hash alone does not identify its source.

Run relevant existing checks before builds; use pinned Unity and regenerate only as required. Native compilation only after native edits. Keep Pipeline runtime automation disabled. Do not publish, distribute, revoke accounts or overwrite signing material without task authorization.

Completion evidence: Record artifact sizes/SHA-256, build configuration, actual launch/probe results, wearer observations and one next action in REVIEW.md. Keep unperformed acceptance pending and retain rollback to the prior verified artifact.
