# DVR tooling setup

[Tool comparison](TOOL_COMPARISON.md) explains additions and deferrals. [Benchmarks](TOOL_BENCHMARKS.md) preserve the measured baseline.

## Installed and reused

- Reuse Unity CLI 1.0.0, Unity 6000.3.19f1, MetaVR 1.10.0.30.10, ADB 36.0.2, Unity NDK 27.2.12479018, Node 25.4.0, Python 3.11.9, uv 0.12.5, .NET SDK 9.0.305 and existing FFmpeg 9.0 tools. No global CLI upgrade, SDK replacement or account sign-in is required.
- Add only pinned `com.unity.pipeline` 1.0.1 from `packages.unity.com`. Archive SHA-1 matched registry value `c0af79690db1fdbc7076658c338a320f40a3b41d`. Unity Terms of Service apply; package source was inspected for listener, logging and runtime defaults. This is not a full dependency security audit.
- The twelve project skills live under `.agents/skills/`. They are repository instructions, not executable services. Reopen a Codex session if discovery does not refresh immediately.
- Existing Workbench/Unity/Meta/Superpowers skills are reused on demand. No duplicate global skills, connectors or permanent MCP schema registrations are added. Context7/GitHub are already exposed by the host; use only public queries without private payloads.

## Commands and workflow

```powershell
# Local smoke checks: skill links, runtime symbol guard, mocked Drive tests, offline film
.\Tools\Check-Tooling.ps1
# Reproducible navigation measurements, JSON to stdout
.\Tools\Measure-Tooling.ps1
# Editor connection; pin project on subsequent commands
unity status --json
unity command --project-path . --query status --json
# These existing void checks report pass/fail in the captured console
unity command script eval --project-path . --code 'DvrBuild.CheckPlaylistParser();' --json
unity command script eval --project-path . --code 'DvrBuild.CheckAudioBridge();' --json
unity command script eval --project-path . --code 'DvrBuild.CheckDepthModel();' --json
unity command console get --project-path . --tail 12 --json
metavr device list
```

Use `unity command <group> --help`/filtered discovery for the installed bridge before invoking commands. Keep the Editor alive for compile/check iterations. Do not start a batch process against the same open project. Do not close Unity with unsaved work merely to unblock automation.

Task -> relevant DVR skill -> source owner -> reproduction -> focused edit -> smallest existing check -> build only when needed -> Quest when available -> evidence update. Diagnostics use a development APK and a fresh one-use marker. Original logs stay local in ignored Logs; shared summaries omit credentials, private names and room data.

Use `DvrBuild.Android` to build an existing generated scene after runtime-only edits. Use RebuildAndroid/RebuildWiredPilot after generator geometry, source rows or serialized binding changes. Native compilation is needed only after native changes. Never delete Library or Gradle caches as routine optimization. Existing build commands and marker instructions remain in AGENTS.md.

## Boundaries

Keep runtime Pipeline defines `ENABLE_RUNTIME_PIPELINE` and `ENABLE_RUNTIME_PIPELINE_DEV` absent for every target. No runtime automation resources, method-reload attributes or server are needed in DVR. Editor listener is loopback and browser clients are disabled. Raw request logging and eval source storage stay off; local eval telemetry is disabled in ignored UserSettings for this machine.

Search explicit source roots with rg first; read relevant declarations/callers rather than entire large files. Use .gitignore for generated data and secrets. Do not introduce an undocumented 'Codex ignore' file or blanket-ignore generated scenes required for diagnosis. Force explicit paths when a relevant file is ignored.

Context7 and GitHub are network services, not local processing. Do not send private repository contents, model inputs, tokens or logs. Do not connect real Google consent to browser automation; use mocked browser fixtures for future Playwright tests.

See TOOLING_ROLLBACK.md before changing tool versions. See TOOL_BENCHMARKS.md for actual evidence and incomplete checks.
