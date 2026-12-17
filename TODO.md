# DVR next steps

Current implementation and APK evidence: [REVIEW.md](REVIEW.md). Automated signal checks do not establish wearer comfort.

## Next wearer acceptance

- [ ] Confirm seated deck/screen separation, transport placement, reveal-tab readability and table clearance. X should preserve the deck position.
- [ ] Assess dialogue clarity, lip-sync, speaker direction during screen resizing, grab placement and stereo headphones using the bundled film and an audible live segment.
- [ ] Check Flat/Curved and AI depth comfort, faces/text and warm-up. Confirm complete black surroundings in Immersive.
- [ ] Verify B/Y, Library, playback/channel buttons, Settings, left-stick screen adjustment and eject. Closing Settings must stop adjustment; the right stick has no app action.

## Reliability and release

- [ ] Run the [Android loopback fixtures](Docs/Tooling/PLAYBACK_FIXTURES.md) and compare Media3 state changes with DVR frame counts.
- [ ] Test Afterglow entry, exit, controller reach and frame pacing on Quest.

- [ ] Test live playlist loading, categories, search/clear/refresh, paging and unavailable channels. Verify the updated Real Madrid master on Quest; public stream availability is external.
- [ ] Reproduce DD News/Sita startup failures and Sansad 2/Sita silence on the current Media3 build before changing playback. Record generic status, elapsed time, frame/audio activity and APK hash.
- [ ] With the trusted USB companion, verify private MP4 seek, pairing persistence, disconnect/re-pair and official provider handoff. Never capture private media or room imagery.
- [ ] Rebuild and validate the default Android edition after acceptance: non-debuggable, diagnostics omitted, HTTPS Drive origin required. Preserve the tested pilot artifact.
- [ ] Update REVIEW with exact source, APK hash, automated results, wearer findings and the next action at each checkpoint.

## Deferred product work

- Hosted HTTPS Drive, private playlist access policy, media sources beyond Drive and additional CC0 models need separate scope.
- Ambilight is deferred; the current Immersive requirement is complete black surroundings.
- Optimise AI warm-up further only if wearer feedback still identifies a noticeable delay.

## Already implemented

Flat/Curved screen, Off/AI depth, adaptive GPU inference, Media3/native texture playback, stereo screen speakers and headphones, optional movable speaker pairs, six primary controls, public IPTV browsing, Personal Drive and official-service handoff, parser/audio/configuration checks and gated device diagnostics. Wrap, SBS/top-bottom, derived 5.1, deck-height controls and thumbstick channel flipping were retired.
