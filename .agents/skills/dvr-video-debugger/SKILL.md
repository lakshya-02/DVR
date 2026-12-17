---
name: dvr-video-debugger
description: Diagnose DVR first-frame timeouts, stalled pictures, seek failures or source-switch errors.
---

# DVR video debugger

Read the relevant entries in [source map](../../../Docs/Tooling/PROJECT_ARCHITECTURE.md). Commands and tool boundaries are in [setup](../../../Docs/Tooling/TOOLING_SETUP.md); load only what this task needs.

Start in Television.cs, AndroidLiveVideo.cs, DvrPlayer.java and Native/VideoTexture.cpp. Separate selected video size, Java ready state, SurfaceTexture attachment and advancing presented frames. Historical MediaPlayer -1004 is not a diagnosis of current Media3.

Use filtered local logcat, existing dvr_probe/dvr_preview checks and FFprobe on licensed public media. Preserve same-host bearer policy and detach/release ownership. Capture only the offline film; never export private URLs.

Completion evidence: Record APK hash, source category, first-frame latency, frame advancement and sanitized error class. Regression-check stop/eject/seek and failure recovery.
