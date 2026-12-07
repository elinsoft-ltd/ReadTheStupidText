### Slice 530 — Dino: `high-res-choice-phone`, `high-res-swap-on-wifi`, `lock`, `shelf-audio-on-start` fail on the S21
**Product:** Dino

*In progress (wave 2026-12-07), draft PR. Earlier partial: PR #1615 (1f8a28e2c) fixed four flows on the S21; `high-res-swap-on-wifi` (needs a `# needs: tablet` header) and the `lock` flake remain.*

**Touches:** `.maestro/dino/high-res-choice-phone.yaml`, `high-res-swap-on-wifi.yaml`, `lock.yaml`, `shelf-audio-on-start.yaml` and the code they cover, `tools/emulator/lint-flows.ps1`, `tools/phone/run-flows.ps1`, `tools/phone/flows-lib.ps1`, `tools/phone/test-run-flows.ps1`, `tools/emulator/run-flows.ps1`, `tools/emulator/fixtures/lint/needs-ok.yaml`, `high-res-choice-tablet.yaml`, `high-res-limited-then-wifi.yaml`, `.maestro/README.md`, `tools/emulator/README.md` (the `tablet` needs value)

**Why.** run8.log: `high-res-choice-phone` `Assert that id: ReadingSurface is visible` FAILED; `high-res-swap-on-wifi` missing markers `[HighRes] <id>: fetching the high-res pack`, `high-res v`, `swapped` (15 s). run9.log: `lock` `Assert that id: LockChip is not visible` FAILED; `shelf-audio-on-start` missing `[AudioPack] shelf audio fa: finished`. One run each (first failure); rerun once before fixing.

**Evidence.** Device: Samsung S21 R3CR30FQT0V over USB (Android, dev package uk.sirous.dinoreader.dbg), Debug build key 15e0d30ae967 built from origin/main a7974fe4a, run by `tools/phone/run-flows.ps1 -App dino` on 2026-12-06/07 (night devsweep-2141). Logs: D:\ReadTheStupidText-worktrees\reviews\devsweep-2141\run<N>.log (named below); Maestro logs and debug output: D:\ReadTheStupidText-worktrees\.tools\maestro-out\phone\phone-<flow>.log and debug-<flow>\.

**Work.**
1. Rerun each once; the ones that fail again at the same step get their debug folder read.
2. Fix app or flow per flow.

**Rerun and fixes (2026-12-07, S21 over USB, `tools/phone/run-flows.ps1 -App dino`, preflight GO).**
- `lock`: PASSED on rerun (60.0 s), no code change. Flaky: run9 failed once at `Assert that id: LockChip is not visible` (69.4 s), the rerun passed with every `[Lock]` marker present. Not seen failing a second time, so no cause was found.
- `high-res-choice-phone`: failed again, same step. Cause (debug-high-res-choice-phone logcat): `HOOK open-book failed no book lion-and-mouse` 23 s after `HOOK open-book ok`. The `open-book` hook only waits 20 s for a book already on the shelf; the Debug shelf holds the four test books, and it never downloads. Flow fixed: `fetch-audio-pack` (lang fa, the book's 32-hex id) downloads the book from the live listing first (EnsureOnShelfAsync, through the store client, so the `[HighRes] choice` line is written), then `open-book` takes the id. Passes (24.6 s).
- `shelf-audio-on-start`: failed again, flow ran to the end but `[AudioPack] shelf audio fa: finished,` is missing. Cause (logcat): importing the test books already installs the Farsi packs (`pack <book>/fa v4: installed` at 01:35:54, before the cold start), so the cold start logged `shelf audio fa: nothing to fetch (0 book(s) without a pack)`. Flow fixed: `remove-audio-pack` (three-little-pigs, fa) before the cold start so the launch run has a pack to fetch (the state an old install had). Passes (49.4 s).
- `high-res-swap-on-wifi`: failed again, not fixed: it is not a phone flow. It continues from `high-res-limited-then-wifi` (cellular-only, skipped on the phone), and a phone always takes the standard pack (`device=Phone ... highres=False/Standard`), so no book is ever pending and the shelf never swaps. Fixed in fix pass 1: the flow carries `# needs: tablet`; `tools/emulator/lint-flows.ps1` accepts the value and `tools/phone/flows-lib.ps1` refuses it on the phone (Slice 532's PR #1616 is at the base). Fix pass 2: the stale `[HighRes] state <id> applied v` expect-log (no longer written anywhere) is removed; the `swapped to the high-res pictures` line (StagedBookUpdates.cs) covers the swap.

**Same cause, other flows (review finding 1).** `high-res-choice-tablet` and `high-res-limited-then-wifi` also opened `lion-and-mouse` with `open-book` alone; both now run `fetch-audio-pack` (fa, the 32-hex id) first and open by that id, like `high-res-choice-phone`. They are tablet and cellular-only emulator flows.
`shelf-audio-on-start`: the 5 s settle is now 15 s, and `remove-audio-pack` runs twice with a settle between, so an install still in flight at the first removal is deleted by the second (Maestro cannot wait on a log line; the hook shows nothing on screen).

**Emulator runner.** `tools/emulator/run-flows.ps1` now skips a `# needs: tablet` flow on any instance but the tablet (`Test-TabletSkip`, `New-TabletSkipResult`; built in fix pass 2, tested in `tools/phone/test-run-flows.ps1`). `high-res-choice-tablet`, `high-res-limited-then-wifi` and `high-res-swap-on-wifi` all carry `# needs: tablet` (fix pass 3).

**Follow-ups.** The `lock` flake (passed on rerun, no cause found) stays open: if it fails again, read its debug folder then. Check-pass nit 1 (`tools/emulator/common.ps1:222`: a tablet-only skip on the phone instance is labelled "skipped, no voice") is a wart outside this slice's files: it needs its own planned slice (not yet written).

**resume:** partial, slice stays in progress. Next: (1) rerun `high-res-swap-on-wifi` on the tablet emulator right after `high-res-limited-then-wifi` (its header says so, and it needs the book's high-res pack live in the store); (2) make the emulator link Unmetered for `high-res-choice-tablet` (it read Limited throughout, so the marker `network=Unmetered highres=True size=High` never appeared); (3) the `lock` flake stays open; (4) write a separate planned slice for the skip-label wart in `common.ps1`.

**Device run 2 (tablet emulator `-Instance tablet`, phone instance 1; `reviews/s530-device-2.md`).** `high-res-limited-then-wifi` PASS (34 s). `high-res-choice-tablet` FAIL: marker `network=Unmetered highres=True size=High` missing, emulator link read Limited throughout. `high-res-swap-on-wifi` FAIL: `StoryTile` not visible in 60 s; it was run first, not right after `high-res-limited-then-wifi`, so no book was pending (not rerun in the right order). Phone instance: the three tablet-only flows print SKIP.

**Verified on the S21 (2026-12-07, after both fix passes).** `shelf-audio-on-start` passed 3 times, `lock` passed, `high-res-choice-phone` passed. `run-checks` PASS (`reviews/s530-suite.md`: lint-flows exit 0, 186 flows, 0 findings; line endings, control chars and review-skips checks exit 0).

**Not yet verified.**
- [emulator] `high-res-choice-tablet` failed on the tablet emulator (device run 2): the emulator link read Limited, the Unmetered marker never appeared. Needs an Unmetered link, then a rerun.
- [emulator] `high-res-swap-on-wifi` failed on the tablet emulator because it ran first, not right after `high-res-limited-then-wifi`; rerun in that order with the high-res pack live in the store.
- [emulator] `high-res-limited-then-wifi` passed once on the tablet emulator (34 s, device run 2); not rerun after that.
- [phone] The phone instance prints 3 SKIP lines for the tablet-only flows and exits 0; check-pass nit 2 (`tools/emulator/run-flows.ps1:672`): a run of only tablet-only flows on the phone exits 0 though nothing ran, so do not read that exit as verified.
- [phone] The `lock` flake: it passed on every rerun but failed once in run9 with no cause found; if it fails again, read its debug folder.

#### From review
Reviews high and medium, then a check pass, all done; the fixer applied the other findings.
- review read: `reviews/s530-high.md` findings 6/6 "Two flows still use `open-book id: lion-and-mouse`, the pattern this slice proves never downloads."
- review read: `reviews/s530-medium.md` findings 7/7 "fetch-audio-pack downloads the book only if the live listing carries an fa pack"
- review read: `reviews/s530-check.md` findings 5/5 "Pack removal still timing-based (15 s settle, removals 8 s apart)"
- review read: `reviews/s530-high-2.md` findings 5/5 "The `tablet` refusal is a one-off string compare inside the needs loop"
- review read: `reviews/s530-medium-2.md` findings 6/6 "`tablet` is covered only inside the combined `cellular-only, tablet` line"
- review read: `reviews/s530-check-2.md` findings 3/3 "Format-FlowsSummary labels tablet skips as"
- Skipped #1 (`reviews/s530-check-2.md`): "Format-FlowsSummary labels tablet skips as" "skipped, no voice" - `tools/emulator/common.ps1:222` is outside this slice's files; it needs its own planned slice (not yet written).
- Skipped #2 (`reviews/s530-check-2.md`): "A phone-instance run whose selected flows are all tablet-only exits 0 with only SKIP lines." - left open as a nit in `tools/emulator/run-flows.ps1:672`; a skip is not a failure by the runner's existing convention, and no scripted caller of this slice relies on the exit code.
- Skipped #3 (`reviews/s530-check-2.md`): "The `[HighRes] state ... applied v` expect-log was removed" - no code writes that line any more, so asserting it would always fail; the `swapped to the high-res pictures` line still covers the swap.
- Skipped #1 (`reviews/s530-check.md`): "Pack removal still timing-based (15 s settle, removals 8 s apart); a slow Farsi install lands after the last removal" - important, repeat of medium #2; the settles are bounded in time, Maestro cannot wait on a log line and the flow passed 3 times on the S21. Check nits #2-#5 are not recorded as applied or skipped by the brief.
- Skipped #3 (`reviews/s530-high.md`): "The download is triggered through `fetch-audio-pack`, which first requires the live listing to carry a Farsi pack for the book and logs `failed no listed pack ...` before reaching `EnsureOnShelfAsync`; it also installs a Farsi pack the test does not need." - the extra fa pack is harmless and the test books already carry fa.
- Skipped #4 (`reviews/s530-high.md`): "The 32-hex id `1ca50c6936cc44788b992726784e8132` is repeated three times (lines 5, 28, 34) and nothing says it is lion-and-mouse." - a comment-only nit.
- Skipped #5 (`reviews/s530-high.md`): "The 3 s optional wait after `remove-audio-pack` is a sleep; the next step is `stopApp`." - the 3 s pause before stopApp is long enough in the passing run (49.4 s).
- Skipped #2 (`reviews/s530-medium.md`): ".maestro/dino/shelf-audio-on-start.yaml:37-63, important. Pack removal relies on fixed settles (15 s, 8 s, 3 s) with a double removal; a slow install landing later reinstalls the pack, so cold start logs "nothing to fetch" and "finished," is missing." - Maestro cannot wait on a log line; the two removals already cover a slow install and the settles are bounded in time.
- Skipped #4 (`reviews/s530-medium.md`): "On the metered emulator the new step also installs an fa pack over the limited link; may alter pending state / timing that high-res-swap-on-wifi depends on." - the fa pack install is needed to download the book, and the pending state under test comes from the high-res pack.
- Skipped #5 (`reviews/s530-medium.md`): "`expect-log: HOOK remove-audio-pack ok` also passes when the pack was absent (no-op removal); does not prove the test premise." - the expect-log proves the hook ran, and the next launch proves the removal.
- Skipped #7 (`reviews/s530-medium.md`): "open-book's 120 s pack wait only tracks fetch-audio-pack hook fetches, not the launch-time ShelfAudioPacks run, so the comment is wrong and the read may start on the device voice." - pre-existing in open-book, not this slice.
- Applied #1 (`reviews/s530-high-2.md`): "`# needs: tablet` is accepted by lint and skipped by the phone runner (`tools/phone/flows-lib.ps1`), but the emulator runner never reads it." - built in fix pass 2: `tools/emulator/run-flows.ps1` now skips a `# needs: tablet` flow off the tablet (`Test-TabletSkip`, `New-TabletSkipResult`).
- Skipped #4 (`reviews/s530-high-2.md`): "The `tablet` refusal is a one-off string compare inside the needs loop in `Get-FlowRefusal`, beside the `$script:FlowNetworkNeeds` list; `tools/phone/run-flows.ps1:63` has `Get-SlowLinkRefusal` as a third style." - the refusal is one line beside the existing voice refusal; a table for two entries adds structure without a benefit.
- Skipped #4 (`reviews/s530-medium-2.md`): "`Test-TabletSkip` / `New-TabletSkipResult` have no self-test (sibling `Test-NoVoiceSkip` has `test-no-voice-skip.ps1`)." - the two helpers are a few lines each, `run-flows.ps1` cannot be dot-sourced and moving them to `common.ps1` is outside this slice's files.
- Skipped #5 (`reviews/s530-medium-2.md`): "`tablet` is covered only inside the combined `cellular-only, tablet` line; no standalone fixture, so a regression in `needs:` list parsing for the lone value is unseen." - the combined needs line in the fixture and the phone runner test already cover the `tablet` value.
- Skipped #6 (`reviews/s530-medium-2.md`): "The probe-line filter matches the message text `*no voice*` in `$_.NotRun`; rewording `Format-NoVoiceSkipLine` silently drops the probe line, and adding "voice" to the tablet skip text would wrongly trigger it." - the message-text filter follows the existing convention of that block and a typed marker would change `common.ps1`, outside this slice.

**Done when.** The named flow passes on the S21 with the Debug build (same command), and, where the fix touches shared code, the other flows named in its header still pass.
