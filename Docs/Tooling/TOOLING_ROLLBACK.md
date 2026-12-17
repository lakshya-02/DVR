# Tooling rollback

The only Unity package added is `com.unity.pipeline` 1.0.1. No global CLI, runtime SDK, paid service or MCP client registration was installed. Do not reset the repository or remove unrelated user changes.

## Pipeline

1. Save any user work in Unity. Remove only `com.unity.pipeline` from Packages/manifest.json using the Package Manager or a targeted JSON edit.
2. Let Unity resolve the lockfile. Check that unrelated package versions are unchanged. The initial files are saved locally as `.utmp/tooling/manifest.before.json` and `packages-lock.before.json`; restore whole copies only if no subsequent package changes need preservation.
3. Stop using the CLI live commands; normal batch builds/checks still work with Editor closed. No manual DLL deletion, cache purge or npm uninstall is needed.
4. Local Editor configuration is `UserSettings/Packages/com.unity.pipeline/EditorPipelineConfig.json`. If `.utmp/tooling/EditorPipelineConfig.before.json` exists, restore it; otherwise remove only the file created by this setup. It stores logging/privacy settings, not credentials. Do not delete the whole UserSettings tree.
5. Recheck AndroidManifest and OpenXR settings against the intended application configuration after SDK imports. Runtime server defines must remain absent regardless of whether Pipeline is installed.

Registry archive: 1.0.1, SHA-1 `c0af79690db1fdbc7076658c338a320f40a3b41d`, SHA-256 `C4F60429683149CE5290D839F6D00980CD2EB367CEBA34DCD2A825E53FAC9E22`. Reinstall only that version through Unity's registry after reviewing future advisories; do not use a moving Git branch.

## Documentation, skills and scripts

Remove only the new DVR skill directories and the two new Tools scripts if no longer wanted. Remove their routing paragraph from AGENTS.md and preserve its existing build/security guidance. Docs can remain as historical evidence or be removed together with their links. Preserve pre-existing TODO.md and prior REVIEW.md notes.

Temporary downloaded source/package evidence is under ignored `.utmp/tooling/`. Verify the absolute path is inside this workspace before deleting it. No project source, credentials or signing material belongs in an export of that scratch directory.

## Failed or future trials

No RTK hooks, Serena servers, extra Editor bridges, new Python environments or new account permissions were installed; there is nothing to uninstall for them. Before a future trial, record exact files/processes/packages and their previous state. Restore only those changes. Never kill an unknown port owner, revoke real grants or delete databases as a tooling rollback.
