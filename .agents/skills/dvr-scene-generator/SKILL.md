---
name: dvr-scene-generator
description: Change DVR generated geometry, UI, artwork or serialized scene bindings.
---

# DVR scene generator

Read the relevant entries in [source map](../../../Docs/Tooling/PROJECT_ARCHITECTURE.md). Commands and tool boundaries are in [setup](../../../Docs/Tooling/TOOLING_SETUP.md); load only what this task needs.

The durable source is DvrBuild and its ProjectionRoom/UI/ProjectionArt partial files. DiscDeck.SceneLinks owns serialized runtime bindings. Assemble replaces Assets/DVR/DVR.unity contents; inspect all binding consumers first.

Edit generator owners, then regenerate only when necessary. Use DvrBuild.RenderPreview for seated-eye previews without room imagery. Prefer read-only Editor inspection over manual scene edits that the next rebuild discards.

Completion evidence: Show the generator change, regenerated binding/scene evidence, relevant compile/check result and preview where available. Wearer clearance, readability and fit are separate acceptance.
