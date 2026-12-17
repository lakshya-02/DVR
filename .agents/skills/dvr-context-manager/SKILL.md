---
name: dvr-context-manager
description: Maintain concise DVR agent context, tool guidance and evidence after verified changes.
---

# DVR context manager

Read the relevant entries in [source map](../../../Docs/Tooling/PROJECT_ARCHITECTURE.md). Commands and tool boundaries are in [setup](../../../Docs/Tooling/TOOLING_SETUP.md); load only what this task needs.

AGENTS.md routes work, PROJECT_ARCHITECTURE.md owns the source map, REVIEW.md owns tested revision/artifact/results, TODO.md own pending product work. Do not duplicate historical baselines into every skill.

Use rg on responsible roots and bounded file ranges. Ignore caches/binaries for routine search but retain explicit access for diagnosis. Load only relevant skills/references. Preserve document encoding and unrelated edits; source context must not contain secrets.

Completion evidence: Update only changed ownership/decisions and observed evidence. Measure output bytes independently from actual model tokens; never invent savings or benchmark results.
