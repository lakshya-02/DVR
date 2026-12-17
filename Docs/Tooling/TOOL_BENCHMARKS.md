# Tool benchmarks and completion evidence

Measured 1 December 2026 on this Windows workspace, Unity 6000.3.19f1. Values below are observed unless labeled otherwise. No tool vendor's savings percentage is treated as a result.

## Navigation baseline

Run `Tools/Measure-Tooling.ps1` from any working directory. It runs three fixed rg queries three times and asserts that every returned source line matches an independent case-sensitive scan. JSON goes to stdout; retained local raw run is `.utmp/tooling/navigation.json`.

| Task | Matches | rg output bytes | Entire file bytes | Calls 1 / 2 / 3 (ms) | Median (ms) |
| --- | ---: | ---: | ---: | --- | ---: |
| AudioBridge AttachNative / Detach | 2 | 110 | 8,572 | 19.535 / 11.972 / 11.588 | 11.972 |
| DepthEstimator scheduling / Publish | 3 | 128 | 7,874 | 14.725 / 11.873 / 22.259 | 14.725 |
| Wired-pilot / Android build methods | 4 | 166 | 13,027 | 13.097 / 11.660 / 11.068 | 11.660 |

These measure navigation output, not equivalent whole-module understanding. Full-file reading contains additional information. Timings include process startup and Windows cache effects; first call is not guaranteed filesystem-cold. rg output is UTF-8 bytes with LF separators. No inference of token savings from byte ratios.

A validation failure caught PowerShell's default case-insensitive matching: RebuildAndroid incorrectly matched the independent BuildAndroid search. The script now uses case-sensitive matching, agrees with rg, and completes all nine queries.

## Editor bridge trial

Before: CLI installed but no Pipeline in project; no reachable connected Editor. After: Pipeline 1.0.1 resolves and returns ready on the pinned Editor. This fills a required capability, independent of speed improvements.

Three warm `unity command editor status --project-path . --json` calls: 652.89, 553.91, 562.32 ms; median 562.32 ms. All reported ready/not compiling. No prior live bridge exists for an equivalent before/after speed claim. No Coplay/Serena/RTK speed comparison was run, so none is presented as a measured loser.

Live Editor execution:

| Check | Observed result |
| --- | --- |
| DvrBuild.CheckPlaylistParser | Passed |
| DvrBuild.CheckAudioBridge | Passed at 48,000 Hz |
| DvrBuild.CheckDepthModel | Passed, spread 0.120, CPU inference 403 ms |
| Console inspection | Works; found separate Meta AgentBridge port collision |
| Compilation ground truth | Not compiling; compilationFailed false |

Evaluation commands return null for void checks; pass messages were verified in captured console entries, not inferred from a null result. Depth timing is a single desktop CPU run, not a statistically meaningful model benchmark or a Quest measurement.

## Local regression evidence

`Tools/Check-Tooling.ps1` passed: twelve skill headers and references, absence of runtime Pipeline defines, eight Drive mocked integration tests, offline H.264/AAC metadata inspection. The bundled file was 74,809,624 bytes, 1280x720, two-channel 48 kHz AAC, duration 596.461667 seconds. All twelve skills also passed the skill-creator quick validator using existing PyYAML.

Local raw package/navigation/Editor evidence is kept in ignored `.utmp/tooling/`. Complete original Editor logs remain in Unity's local log directory; shared reports contain only relevant generic messages. Private-media logs were not collected.

The smoke checker also rejected a deliberately malformed skill header before starting other checks; the original file was restored in a finally block. Sanitized raw navigation/Editor trials and public repository metadata are retained in [EVIDENCE.json](EVIDENCE.json).

## Not measured

Actual Codex tokens, model latency, comparable bug-investigation completion time, full compile/build deltas, cold package-load time, peak CPU/RAM, Quest sustained FPS, decoder latency, audio lip-sync and thermal behavior. No APK/native rebuild or real Google pairing was needed for this tooling change. No claims of faster builds or improved runtime performance follow from installation alone.

For future candidates use the same task/input/revision, three baseline and three trial runs with cold/warm conditions identified. Require complete/correct evidence plus a missing capability or at least 20% median time/output improvement. Record process memory separately when available. Roll back a tool that only compresses away diagnostic evidence.
