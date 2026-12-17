---
name: dvr-ambilight-optimizer
description: Plan or profile DVR virtual screen glow when implementing the pending Ambilight feature.
---

# DVR ambilight optimizer

Read the relevant entries in [source map](../../../Docs/Tooling/PROJECT_ARCHITECTURE.md). Commands and tool boundaries are in [setup](../../../Docs/Tooling/TOOLING_SETUP.md); load only what this task needs.

Ambilight is deferred; preserve complete black surroundings in Immersive unless the user changes that requirement. Start at ScreenSurface/Screen.shader and DvrBuild.ProjectionRoom.cs bindings. Reuse current texture, aspect and curve ownership; physical room illumination is a different scope.

Prefer bounded GPU edge sampling without CPU frame readback or export. Compare glow off/on, then with AI on, using the same offline sequence. Use synthetic colored edge patterns and RenderDoc only if a GPU bottleneck needs it.

Completion evidence: Provide mapping tests for letterboxing and Flat/Curved geometry, both-eye visual checks and measured combined workload performance. Do not claim private media or comfort verified automatically.
