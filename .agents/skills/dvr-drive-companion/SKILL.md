---
name: dvr-drive-companion
description: Change or debug DVR mocked Google integration, private browsing, session storage or media proxy.
---

# DVR drive companion

Read the relevant entries in [source map](../../../Docs/Tooling/PROJECT_ARCHITECTURE.md). Commands and tool boundaries are in [setup](../../../Docs/Tooling/TOOLING_SETUP.md); load only what this task needs.

Read DriveService/README.md and SECURITY.md. server.mjs exports readConfig, countPairingAttempt and createDriveServer; injected Google fetch already provides a mock seam in server.test.mjs. PersonalDrivePanel and DriveDeviceCredential own headset session behavior.

Run npm test from DriveService. Reuse native node:test and injected fetch before adding Nock or MockAgent. Preserve query/session binding, encrypted grants, hashed device credentials, no-store responses, redirect restrictions and pending-revocation blocking.

Completion evidence: Report mock test results and affected authorization cases. Real pairing/private seek remain separate opt-in acceptance; never copy .env, data, Google tokens or private names into evidence.
