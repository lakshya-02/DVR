# Tool comparison

Evaluated 1 December 2026 against DVR at `cd23982`. Scores are evidence-informed engineering judgments, not measured speed/security guarantees. S=security/authenticity, C=compatibility, B=practical benefit, E=token/time efficiency, M=maintenance, I=integration, O=low overhead, L=cost/license. Every column is 0-10. Total uses the user's 20/20/20/15/10/5/5/5 weights.

85-100 is a strong candidate, 70-84 is a trial candidate, 50-69 is optional/on-demand, below 50 is rejected. A high score does not require installation when the need is already met. Hold gates override scores; unreviewed installers and unresolved licenses/compatibility may not be installed. Scores for untested alternatives are provisional, with efficiency estimates explicitly unmeasured.

| Candidate | S | C | B | E | M | I | O | L | Total | Band | Decision and evidence |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- | --- |
| Existing rg/Git/PowerShell | 9 | 10 | 9 | 10 | 9 | 10 | 10 | 10 | 95.0 | Strong | **Keep**: Local commands and navigation checks work; no additional service. |
| Unity CLI 1.0.0 + Pipeline 1.0.1 | 8 | 9 | 10 | 9 | 8 | 8 | 8 | 9 | 88.0 | Strong | **Keep**: Registry/archive inspected; real 6000.3.19f1 Editor status ready. Runtime server disabled. |
| Legacy official AI Assistant MCP | 8 | 5 | 3 | 3 | 2 | 3 | 5 | 4 | 44.5 | Reject | **Reject**: Deprecated; duplicate path and possible account requirements. |
| Coplay Unity MCP | 7 | 8 | 6 | 5 | 8 | 5 | 5 | 9 | 67.0 | Optional | **On demand**: MIT, maintained; broad bridge overlaps installed Pipeline. No binary/transport trial or security pass. |
| IvanMurzak Unity-MCP | 7 | 7 | 6 | 5 | 8 | 5 | 5 | 9 | 65.0 | Optional | **On demand**: Apache-2.0, maintained; runtime/agent surface exceeds this task; untested. |
| CoderGamester mcp-unity | 7 | 7 | 5 | 5 | 7 | 6 | 6 | 9 | 63.0 | Optional | **On demand**: MIT, maintained; second Editor bridge adds overlap; untested. |
| Existing MetaVR CLI | 9 | 10 | 10 | 9 | 9 | 10 | 9 | 9 | 94.5 | Strong | **Keep**: Version/docs/device listing verified; no device presently connected. |
| MetaVR MCP transport | 8 | 9 | 6 | 5 | 9 | 7 | 6 | 9 | 73.5 | Trial | **Defer**: Same backend as working CLI; schema overhead benefit not measured. |
| Serena | 6 | 4 | 7 | 7 | 7 | 3 | 4 | 8 | 59.0 | Optional | **Hold gate**: GPL-3.0-or-later app; Windows C# issue and .NET 10 requirement unresolved on installed SDK 9. |
| ast-grep | 8 | 8 | 6 | 7 | 8 | 8 | 9 | 10 | 76.0 | Trial | **Defer trial**: MIT; structural patterns useful, but current small-source searches already bounded. No demonstrated installation benefit. |
| RTK | 5 | 6 | 6 | 7 | 8 | 5 | 9 | 10 | 64.5 | Optional | **Hold gate**: Apache-2.0; history/filter/privacy issue needs pinned-release verification. No global hooks. |
| Repomix | 7 | 8 | 4 | 4 | 8 | 8 | 7 | 10 | 64.5 | Optional | **On demand**: MIT; local subset export useful occasionally; whole-repo packing increases routine context. |
| Existing Context7 connector | 7 | 8 | 7 | 7 | 8 | 10 | 10 | 7 | 76.0 | Trial | **Reuse selectively**: Already available; remote queries only for public library names/questions; no private payloads. |
| Existing GitHub connector | 8 | 8 | 7 | 7 | 9 | 10 | 10 | 8 | 79.5 | Trial | **Reuse selectively**: Already available; upstream public source/issues. No new permissions or private uploads. |
| Unity official skills | 8 | 8 | 8 | 7 | 8 | 9 | 10 | 8 | 80.0 | Trial | **Reuse selectively**: Unity Companion License; installed CLI skills. Prefer current published guidance over stale provider preference. |
| Meta official skills | 8 | 9 | 9 | 7 | 8 | 9 | 10 | 9 | 84.5 | Trial | **Reuse selectively**: Apache-2.0; existing duplicate user/catalog entries do not justify reinstall. |
| Unity Workbench skills | 7 | 8 | 8 | 7 | 7 | 10 | 10 | 9 | 78.0 | Trial | **Reuse selectively**: Available workflow instructions, not an Editor bridge; older provider recommendation overridden by current evidence. |
| Superpowers skills | 8 | 9 | 6 | 5 | 8 | 10 | 10 | 10 | 76.5 | Trial | **Reuse selectively**: MIT; targeted debugging/review useful, full framework loading adds context. |
| Unity Profiler | 9 | 10 | 10 | 8 | 9 | 9 | 7 | 9 | 91.5 | Strong | **Keep**: Built into Editor; collect profile only for relevant workload; attachment changes overhead. |
| MetaVR / Perfetto | 9 | 9 | 10 | 8 | 9 | 8 | 7 | 9 | 89.0 | Strong | **Keep route**: Existing CLI profiling path; device capture cannot be validated without hardware. |
| RenderDoc Meta Fork | 8 | 8 | 9 | 7 | 8 | 5 | 5 | 8 | 77.5 | Trial | **On demand**: Official OpenGL support; GPU counters require supported OS; installer/release not yet validated locally. |
| OVR Metrics Tool | 8 | 9 | 9 | 8 | 8 | 7 | 8 | 8 | 83.5 | Trial | **On demand**: Official device metric source; installed headset state unknown. |
| Simpleperf / NDK diagnostics | 9 | 9 | 8 | 7 | 9 | 6 | 7 | 10 | 83.0 | Trial | **On demand**: Official Android CPU/native path; symbols and attached device required. |
| ovrgpuprofiler | 8 | 9 | 9 | 8 | 8 | 8 | 8 | 9 | 84.5 | Trial | **On demand**: Meta documents runtime-bundled tool; check actual device before using; no separate PC install. |
| Unity Profile Analyzer | 9 | 9 | 8 | 7 | 9 | 7 | 7 | 9 | 83.0 | Trial | **On demand**: Official package for frame comparison; package compatibility/version still requires trial. |
| Unity Memory Profiler | 9 | 9 | 8 | 6 | 9 | 6 | 5 | 9 | 80.0 | Trial | **On demand**: Only add for suspected leaks; snapshots may expose private data. |
| Unity Project Auditor | 8 | 8 | 7 | 6 | 8 | 6 | 7 | 8 | 73.5 | Trial | **On demand**: Use current registry package, not unsupported old GitHub package; Unity package license applies. |
| Unity Performance Testing | 9 | 9 | 7 | 6 | 9 | 6 | 8 | 9 | 79.5 | Trial | **On demand**: Existing custom checks sufficient now; package for repeatable CPU regressions when a target test exists. |
| Existing MQDH / XR Simulator | 8 | 9 | 7 | 6 | 8 | 10 | 5 | 8 | 76.5 | Trial | **Keep installed**: Applications found; not reinstalled or represented as validated headset substitutes. |
| Android Studio Profiler | 9 | 8 | 6 | 5 | 9 | 4 | 3 | 9 | 70.5 | Trial | **On demand**: Large overlapping IDE; install only if ADB/Perfetto cannot isolate a Java/codec issue. |
| Existing FFmpeg / FFprobe | 8 | 10 | 10 | 9 | 9 | 10 | 9 | 8 | 92.0 | Strong | **Keep**: Offline probe passed; build-specific GPL/LGPL options matter if redistributing, not bundled in APK. |
| MediaInfo / Audacity | 8 | 9 | 5 | 5 | 9 | 6 | 6 | 9 | 71.0 | Trial | **On demand**: Useful GUI metadata/waveforms; no current gap beyond FFprobe and existing checks. |
| Media3 AnalyticsListener | 9 | 10 | 9 | 8 | 9 | 8 | 9 | 10 | 90.5 | Strong | **Reuse API when needed**: In installed Media3; whitelist diagnostic fields. No runtime change in this tooling pass. |
| Unrestricted Media3 EventLogger | 7 | 9 | 6 | 5 | 9 | 9 | 9 | 10 | 74.5 | Trial | **Reject private use**: Convenient logs are not a privacy review; do not enable for private Drive sessions. |
| Netron local | 8 | 9 | 7 | 6 | 9 | 8 | 7 | 10 | 78.5 | Trial | **On demand**: MIT, maintained; local viewer for public model only when graph inspection needed. |
| ONNX checker / ORT CPU | 8 | 8 | 7 | 6 | 9 | 6 | 6 | 10 | 75.0 | Trial | **On demand**: Apache-2.0 ONNX/MIT ORT; isolated dev environment only; not Quest runtime/performance proof. |
| Node native test + injected fetch | 9 | 10 | 10 | 9 | 9 | 10 | 10 | 10 | 95.5 | Strong | **Keep**: Eight mocks pass; no new HTTP mocking library necessary. |
| Nock / Undici MockAgent | 8 | 9 | 4 | 5 | 9 | 7 | 9 | 10 | 71.5 | Trial | **Defer**: Official repos MIT; duplicates injected fetch seam for present tests. |
| Playwright CLI | 8 | 9 | 6 | 7 | 9 | 7 | 6 | 10 | 77.0 | Trial | **On demand**: Microsoft Apache-2.0; future mocked pairing-browser test, not real-account consent automation. |
| Playwright MCP | 8 | 8 | 4 | 4 | 9 | 6 | 5 | 10 | 65.5 | Optional | **Defer**: Overlaps existing browser surface; CLI documented as lower-context option. |
| Toxiproxy | 8 | 7 | 6 | 6 | 8 | 5 | 6 | 10 | 69.5 | Optional | **On demand**: Shopify MIT; controlled synthetic network failures, Windows release still needs trial. |
| Bruno | 8 | 8 | 4 | 5 | 8 | 6 | 6 | 8 | 65.5 | Optional | **Defer**: Free core plus paid features; Node integration tests already own API regression evidence. |

## Verified source index and review limits

- [Unity Pipeline](https://docs.unity3d.com/Packages/com.unity.pipeline@1.0/manual/index.html)
- [Unity skills/CLI and legacy deprecation](https://github.com/Unity-Technologies/skills/blob/main/skills/unity-cli/references/integration-advanced.md)
- [Unity skills license](https://github.com/Unity-Technologies/skills/blob/main/LICENSE.md)
- [Meta official tools/skills](https://github.com/meta-quest/agentic-tools)
- [Coplay](https://github.com/CoplayDev/unity-mcp)
- [IvanMurzak](https://github.com/IvanMurzak/Unity-MCP)
- [CoderGamester](https://github.com/CoderGamester/mcp-unity)
- [Serena license](https://github.com/oraios/serena/blob/main/LICENSE)
- [Serena Windows C# issue](https://github.com/oraios/serena/issues/1597)
- [RTK source](https://github.com/rtk-ai/rtk)
- [RTK privacy issue (verify resolution before trial)](https://github.com/rtk-ai/rtk/issues/1875)
- [ast-grep](https://github.com/ast-grep/ast-grep)
- [Repomix](https://github.com/yamadashy/repomix)
- [Context7](https://github.com/upstash/context7)
- [GitHub MCP publisher](https://github.com/github/github-mcp-server)
- [Superpowers](https://github.com/obra/superpowers)
- [RenderDoc Meta Fork](https://developers.meta.com/vr/documentation/unity/ts-renderdoc-for-oculus/)
- [Meta GPU profiler](https://developers.meta.com/vr/documentation/spatial-sdk/ts-ovrgpuprofiler/)
- [Meta metrics/performance workflow](https://developers.meta.com/vr/documentation/native/android/ts-mqdh-logs-metrics/)
- [Unity Inference profiling 2.6](https://docs.unity3d.com/Packages/com.unity.ai.inference@2.6/manual/profile-a-model.html)
- [Project Auditor old-repo warning](https://github.com/Unity-Technologies/ProjectAuditor)
- [Media3 debug logging](https://developer.android.com/media/media3/exoplayer/debug-logging)
- [FFmpeg legal](https://ffmpeg.org/legal.html)
- [Netron](https://github.com/lutzroeder/netron)
- [ONNX](https://github.com/onnx/onnx)
- [ONNX Runtime](https://onnxruntime.ai/docs/)
- [Node native testing](https://nodejs.org/api/test.html)
- [Nock](https://github.com/nock/nock)
- [Undici](https://github.com/nodejs/undici)
- [Playwright CLI](https://github.com/microsoft/playwright-cli)
- [Toxiproxy](https://github.com/Shopify/toxiproxy)
- [Bruno](https://github.com/usebruno/bruno)

Public GitHub metadata checked for the principal MCP/context/skill candidates: none of those checked was archived; activity dates ranged from September to December 2026. This is maintenance evidence, not a security endorsement. README and user issue claims are untrusted leads. Only the selected Pipeline archive was downloaded and inspected before executing its installation; optional tools have not received binary/install-script/telemetry validation. No opaque community executable or remote install script was run. A missing source fetch is not proof a tool does not exist.

Alternatives beyond the seed list included IvanMurzak/CoderGamester bridges and Unity CLI's current Pipeline path. Existing host tools and connectors were inspected; no additional marketplace integration was needed. The host's exposed tools are not the complete global installed-plugin inventory. No GitHub stars were used in scoring.

The host plugin-directory search for Unity returned an unrelated Databricks result; it supplied no useful discovery evidence and nothing was installed from it. Use the verified Unity publisher/registry sources above. Public repository metadata is retained in [EVIDENCE.json](EVIDENCE.json); NOASSERTION was resolved by reading the actual Unity skills/Serena licenses, not treated as approval.
