---
name: dvr-ai-optimizer
description: Profile DVR Depth Anything inference startup, scheduling, memory or depth artifacts.
---

# DVR ai optimizer

Read the relevant entries in [source map](../../../Docs/Tooling/PROJECT_ARCHITECTURE.md). Commands and tool boundaries are in [setup](../../../Docs/Tooling/TOOLING_SETUP.md); load only what this task needs.

Inspect DepthEstimator.cs, ScreenSurface.cs and DepthPrep/DepthBlend/Screen shaders. Input is 280x154. Imported model and range normaliser stay separate because fusion crashed the installed optimizer. Trace lifecycle and temporal history before optimizing.

Use DvrBuild.CheckDepthModel for correctness and dvr_preview=offline plus dvr_display=true for device estimates/FPS. Use Unity profiling then Perfetto for measured bottlenecks. Optional local Netron/ONNX tools are reference tools, not replacements for Unity inference.

Completion evidence: Report cold/warm latency, estimates per window, frame spikes, sustained FPS and memory where measured. Preserve flat fallback and mark subjective depth comfort pending wearer input.
