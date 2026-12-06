### Slice 512 — Dino: small follow-ups skipped in the review passes of Slices 466, 473, 500 and 506
**Product:** Dino

*In progress (wave 2026-12-06), draft PR.* (Planned 2026-12-05 by plan cleanup from the Outstanding work lines of Slices 466, 473, 500 and 506.)

**Touches:** `src/Dino/DinoReader.Core/StoryTranslation.cs`, `tools/dino/promo/youtube/make_voice.py`, `tools/dino/promo/youtube/upload.mjs`, `worker/sonos.ts`, `worker/sonos-link.ts`, `src/Dino/DinoReader.App/Purchases/**`, `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Dino/DinoReader.App/UsageLaunchStore.cs`, `worker/stats.ts`, `worker/*.test.mjs`, `tools/dino/promo/youtube/` tests, `tests/Dino/DinoReader.Tests/**`.

**Why:** low findings that four merged slices skipped on purpose; each is real but none was that slice's own work. Read each slice's *From review* block on `origin/main` for the exact finding.

## Work
- [ ] 1. (Slice 506) `CutLong` hard-cut fragments keep a " " gap in ja/zh: carry an empty gap for the rest of a hard cut at `MaxSpokenChars`, with a test.
- [ ] 2. (Slice 473) `make_voice.py`: a negative `retry_after` waits 0 s on each of three tries: treat it as missing (default wait). `upload.mjs`: a quota stop after an update failure still exits 2: make the exit code say which.
- [ ] 3. (Slice 466) the s466 check-pass nits: stored pending claim shape check, `claimStored` reporting, a distinct `unknown_claim` answer, throttle `renewCall` D1 reads, plus the low follow-ups in its *From review* block.
- [ ] 4. (Slice 500) trial-seen also noted outside `Merge` and cleared on Active/Expired; cache the plan state; lock `CountListen`/`ListenNo`; `staying: null` under a platform or book filter.
