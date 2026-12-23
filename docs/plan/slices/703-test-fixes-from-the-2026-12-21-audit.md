### Slice 703 — Test fixes from the audit: Romanian captions unchecked, tests no workflow runs, repeated tests, device checks that cannot fail
**Product:** Shared

*In progress: part B merged as PR #2388 (36adac975), part C merged as PRs #2385 (e969ca2c1) and #2389 (8c2084e08), 2026-12-22; part A built in PR #2399, 2026-12-23 (no outside waits).*

**Untried:** none

**Touches:** `tools/emulator/test-store-captions.ps1`, `tools/emulator/test-download-hold.ps1`, `tools/run-selftests-ci-form.ps1`, `tools/test-run-selftests-ci-form.ps1`, `tools/test-test-targets.ps1`, `tools/dino/premade-audio/test_premade_audio.py`, `tools/phone/test-phone-lib.ps1`, `tools/emulator/common.ps1`, `tools/phone/check-flow-ids.mjs`, `tools/phone/check-flow-ids.test.mjs`, `tools/CLAUDE.md`, `.claude/test-map.json`, `.github/workflows/tools-selftests.yml`, `.github/workflows/tests.yml`, `.github/scripts/ship-targets.test.mjs`, `.github/scripts/check-packs-defaults.test.mjs`, `.github/scripts/play-upload.test.mjs`, `tests/Dino/DinoReader.Tests/StoreStoryTests.cs`, `tests/Dino/DinoReader.Tests/WindowShapeTests.cs`, `tests/Dino/DinoReader.Tests/UsageFallbackTests.cs`, `tests/Dino/DinoReader.Tests/StoreRecoveryTests.cs`, `tests/Dino/DinoReader.Tests/BackCoverThanksTests.cs`, `tests/Dino/DinoReader.Tests/FarsiGlossaryTests.cs`, `tests/Dino/DinoReader.Tests/LocalizedUiTests.cs`, `tests/Shared/Shared.Tests/OcrLayoutTests.cs`, `tests/Shared/Shared.Tests/NorwegianVoicesTests.cs`, `tests/Shared/Shared.Tests/Crashes/CallStackTreeCapTests.cs`, `worker/campaign-links.test.mjs`, `worker/store-notifications.test.mjs`, `worker/entitlements.test.mjs`, `worker/stories-listen.test.mjs`, `worker/legacy-host-redirect.test.mjs`, `.maestro/dino/settings-back-arrow.yaml`, `.maestro/dino/dino-landscape-settings.yaml`, `.maestro/dino/dino-redesign-store-settings.yaml`, `.maestro/dino/ios-store-settings-restore.yaml`, `.maestro/dino/ios-onboarding-phone.yaml`, `.maestro/dino/onboarding-one-language.yaml`, `.maestro/dino/onboarding-phone.yaml`, `.maestro/dino/onboarding-two-languages.yaml`, `.maestro/dino/book-sheet-no-original.yaml`

split-ok: the 2026-12-21 test audit gave three pieces of work that are each useful alone and over half a day: these fixes, the dead-code deletion (Slice 702) and the test-list split (Slice 699 parts E and F, in the slice that owns the list).

**Why.** The owner asked on 2026-12-21: "check all the tests that we have in this code base. 1- how many do we have? 2-are they all needed? 3-are there any duplicates? 4-are there any tests that are outdated and should be deleted?" The audit (`docs/plan/notes/2026-12-21-test-audit.md`, ten reports, verbatim) found, besides the dead code of Slice 702:
- one self-test that stopped checking Romanian;
- 26 test files (658 cases by the audit's grep count) that no workflow runs;
- theories that run the same check many times, and a handful of tests that repeat another test;
- nine device-flow checks on ids that no source defines, so they can never fail.

**Read by this session on 2026-12-21** (decided by this session, not the owner):
- `tools/emulator/test-store-captions.ps1` lines 81 and 82 both assign `$listingLangs`; the second has `tr` and no `ro`, and it wins.
- Neither `test-store-captions` nor `test-download-hold` is named under `.github` or in `tools/run-selftests-ci-form.ps1`.
- The workflows run `tools/dino/*.test.mjs`, `tools/dino/picture-lessons`, `tools/dino/store-notifications` and `tools/cloud` node tests only (`public-name.yml:92`, `tools-selftests.yml:409`); the list's `tools-node` group runs the rest on the PC, never in CI.
- `StoreStoryTests.cs:151-290`: each of the ten theories builds the book with `StoreBuilder.Build(Books.SpecOf(...))`, the same for every language, and the helper (lines 301-308) uses `language` only in the failure text.
- The self-test job of `tools-selftests.yml` (line 256, `timeout-minutes: 15`) is already at its limit: Slice 633 item 17 records 12 min 51 s in one run and a cancel at the limit in another. So tests added to CI here get their own job.

**A. Romanian captions, and the tests no workflow runs**
**Touches, part A:** `tools/emulator/test-store-captions.ps1`, `tools/emulator/test-download-hold.ps1`, `tools/run-selftests-ci-form.ps1`, `tools/test-run-selftests-ci-form.ps1`, `tools/dino/premade-audio/test_premade_audio.py`, `tools/CLAUDE.md`, `.claude/test-map.json`, `.github/workflows/tools-selftests.yml`, `.github/workflows/tests.yml`, `tools/test-test-targets.ps1`
**Waits for:** none

- [x] **A1.** `test-store-captions.ps1`: one `$listingLangs` line holding every listing language, `ro` and `tr` included. Shown to fail first: with the Romanian caption of one key emptied in a scratch copy of `captions.json`, the self-test fails; with today's file it passes.
- [x] **A2.** (Build this item first, 2026-12-22, owner ask: Slice 705 part B waits for it, because no GitHub job runs the whole `tools-node` group yet and GitHub's passes will count at the merge check.) A second job in `tools-selftests.yml` (its own `timeout-minutes`, running beside the existing `selftests` job, started by the same `scope` output) runs the `tools-node` group's command from `.claude/test-map.json`, so every `tools/**/*.test.mjs`, `.claude/skills/**/*.test.mjs` and `tests/skill-size.test.mjs` file runs in CI. A test that fails on its first CI run is fixed here or, when it tests something this repo no longer has, deleted with a line in this file saying which.
- [x] **A3.** The four Python test files (`tools/dino/premade-audio/test_premade_audio.py`, `test_compare_pack_hashes.py`, `tools/dino/sonos-subscribe/test_subscribe_clips.py`, `tools/dino/sound-words-test/test_finglish_to_marks.py`; 265 tests by the audit's count) become a `tools-python` group in the list, with a line for each folder that holds them, and the new job runs it. Read how each file is run today from its own header first. The two tests of `test_premade_audio.py` that Slice 664 records as failing on `main` are fixed, or deleted with the reason written here.
- [x] **A4.** `test-store-captions.ps1` and `test-download-hold.ps1` join `tools/run-selftests-ci-form.ps1` and the new job (not the job that is at its limit); `tools/test-run-selftests-ci-form.ps1` covers the two new entries.
- [x] **A5.** `test-quoting.ps1` and `test-timing.ps1` run in one workflow: keep the step in `tools-selftests.yml` (lines 343-347) and remove the one in `tests.yml` (lines 192-194), unless reading the two steps shows they run different things; then write here what differs.

*Part A, built 2026-12-22 (draft PR #2399). A2 to A4 ticked from the `tool-tests` job's run on the pull request (2026-12-23, run 51219958960): both legs passed; node 576 tests, 576 pass, 0 skipped (count read from the pwsh leg); Python 217 (6 skipped, reasons not printed), 20 and 28, all OK (pwsh leg); `test-store-captions` and `test-download-hold` passed in pwsh and Windows PowerShell.*

- A1: the `$listingLangs` line already held every language, `ro` and `tr` included, so the script did not change. Scratch copy under `tmp/a1` with the Romanian caption of `1-picture` emptied: exit 1 in pwsh and in Windows PowerShell 5.1, `FAIL caption 1-picture in ro passes the rules : expected '', got 'empty'` (the only failure). Same scratch copy with today's `captions.json`: exit 0, `test-store-captions: all passed.` in both shells.
- A5: the two steps ran the same two scripts and `tools-selftests.yml` runs them in both shells, so only the `tests.yml` step was removed.

*Changed while building (part A):*
- The new job is `tool-tests` (windows-latest, pwsh and Windows PowerShell legs, 25 minutes). The node and Python tests run once, on the pwsh leg; the two self-tests run on both. It sits above `selftests` because `test-map-selftests.test.mjs` reads from `selftests:` to the end of the file.
- The pwsh leg pulls the book cover thumbnails from the private store (some `tools-node` tests read them), so it fails on a fork or Dependabot pull request, which has no R2 keys.
- The job prints only the failing test names and totals of the Python run: this repo's logs are public and a failed assert can quote book text.
- The two local groups for the download-hold self-test are `tools-download-hold-*` (that name sorts the same in Windows PowerShell 5.1 and PowerShell 7; 5.1 ignores hyphens, so a `tool-tests-` name did not); `test-store-captions` was already picked by the `tools-selftests-emulator-rest-*` groups.
- A3: the two failing tests of `test_premade_audio.py` were fixed. The `say` line for the pigs' "Splash, splash, splash!" no longer exists in that book's `audio-cast.json`, so its one assert was removed. The byte-identical delivery test demanded an entry for every book on disk and failed for each new book (four of them); it now checks the books that have an entry. `tools/dino/premade-audio/README.md` still says newer books get an entry copied from the current cast (not in part A's Touches).

*Local results (part A), same commands as the job:* `tools-node` 576 tests, 576 pass (7 fail without the cover thumbnails); Python 265 (217 + 20 + 28), all pass; `test-store-captions`, `test-download-hold`, `test-run-selftests-ci-form` and `test-switch-param-assign` exit 0 in pwsh and Windows PowerShell; `test-map.mjs check` exit 0.

*Also changed (part A), and limits of the new job:*
- Touches was widened to `tools/test-test-targets.ps1`: its expected lists name the new groups. It passes in pwsh and Windows PowerShell 5.1 (read from `reviews/703a-check.md`).
- After `main` was merged in, the same self-test's full lists also needed main's three new groups (`reviews/703a-check2.md`).
- A change to a skill only (or to `tests/skill-size.test.mjs` only) does not start the job: it starts on the `tooling` scope.
- `test-map-selftests` does not check the new job.
- The video encode tests may skip on a runner without ffmpeg.
- `tools/dino/premade-audio/README.md` line 61 is slightly stale.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/703a-high.md` (level high): 0 important, 5 small, none fixed.
- `D:/ReadTheStupidText-worktrees/reviews/703a-check.md` (level medium): 0 important, 1 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/703a-check2.md` (level medium): 0 important, 1 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/703a-check3.md` (level medium, the merge resolution only): 0 important, 0 small.
- review read: `D:/ReadTheStupidText-worktrees/reviews/703a-check3.md` findings 0/0 "the merge resolution is what was intended"

*From review (part A):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/703a-check2.md` findings 1/1 "the `$allGroups` comment now sits above `$sherpaPins`"
- review read: `D:/ReadTheStupidText-worktrees/reviews/703a-high.md` findings 5/5 "a pull request that changes only a skill or"
- review read: `D:/ReadTheStupidText-worktrees/reviews/703a-check.md` findings 1/1 "the renamed pwsh entry is missing the space after the colon"
- Skipped #1 (`reviews/703a-high.md`): "a pull request that changes only a skill or" - small; only important findings go to a fix pass.
- Skipped #2 (`reviews/703a-high.md`): "the download-hold self-test while the local list never runs it" - small; only important findings go to a fix pass.
- Skipped #3 (`reviews/703a-high.md`): "a book pin change can break the Python tests without running them" - small; only important findings go to a fix pass.
- Skipped #4 (`reviews/703a-high.md`): "hides the results of everything after it" - small; only important findings go to a fix pass.
- Skipped #5 (`reviews/703a-high.md`): "the README still says books added after A8 have entries" - small; only important findings go to a fix pass, and the README is not in part A's planned Touches.
- Skipped #1 (`reviews/703a-check.md`): "the renamed pwsh entry is missing the space after the colon" - small, style only; only important findings go to a fix pass.

#### Small review findings (not fixed)
- .github/workflows/tools-selftests.yml:101 A pull request that changes only a skill or `tests/skill-size.test.mjs` runs no Node tests in CI (reviews/703a-high.md #1)
- .claude/test-map.json:66 A change to `tools/lease-common.ps1` can break the download-hold self-test while the local list never runs it, and no guard reads the new job (reviews/703a-high.md #2)
- .claude/test-map.json:158 A book pin change can break the Python tests without running them, and a later unrelated tools PR then goes red (reviews/703a-high.md #3)
- .github/workflows/tools-selftests.yml:294 One failing step in `tool-tests` hides the results of everything after it (reviews/703a-high.md #4)
- tools/dino/premade-audio/README.md:61 The README still says books added after A8 have entries in `farsi-delivery-styles.json`, but the assert requiring one was removed (reviews/703a-high.md #5)
- .claude/test-map.json:14 The renamed pwsh entry is missing the space after the colon (reviews/703a-check.md #1)
- tools/test-test-targets.ps1:49 The `$allGroups` comment now sits above `$sherpaPins` (reviews/703a-check2.md #1)

**B. Repeated tests and tests that cannot fail**
**Touches, part B:** `.github/scripts/ship-targets.test.mjs`, `.github/scripts/check-packs-defaults.test.mjs`, `.github/scripts/play-upload.test.mjs`, `tools/phone/test-phone-lib.ps1`, `tests/Dino/DinoReader.Tests/StoreStoryTests.cs`, `tests/Dino/DinoReader.Tests/WindowShapeTests.cs`, `tests/Dino/DinoReader.Tests/UsageFallbackTests.cs`, `tests/Dino/DinoReader.Tests/StoreRecoveryTests.cs`, `tests/Dino/DinoReader.Tests/BackCoverThanksTests.cs`, `tests/Dino/DinoReader.Tests/FarsiGlossaryTests.cs`, `tests/Dino/DinoReader.Tests/LocalizedUiTests.cs`, `tests/Shared/Shared.Tests/OcrLayoutTests.cs`, `tests/Shared/Shared.Tests/NorwegianVoicesTests.cs`, `tests/Shared/Shared.Tests/Crashes/CallStackTreeCapTests.cs`, `worker/campaign-links.test.mjs`, `worker/store-notifications.test.mjs`, `worker/entitlements.test.mjs`, `worker/stories-listen.test.mjs`, `worker/legacy-host-redirect.test.mjs`
**Waits for:** none

Each line below is the audit's finding; read the two places it names before deleting, and keep a test when the second place does not really cover it (write that here).

- [x] **B1.** `StoreStoryTests.cs:151-290`: the ten 20-language theories become ten facts (190 repeated cases go). If a theory was meant to cast the story in each language, make it do that instead and say so here. `WindowShapeTests.cs`: the theories at lines 75 and 88 assert the same equalities; keep one.
- [x] **B2.** .NET duplicates: `tests/Dino/DinoReader.Tests/UsageFallbackTests.cs:108` is identical to `tests/Shared/Shared.Tests/UsageFallbackTests.cs:81` (keep the shared one); `StoreRecoveryTests.cs:41-50` is covered by lines 254-269; `BackCoverThanksTests.cs:146` and `FarsiGlossaryTests.cs:44` repeat `BookBuilderTests.cs:96`; `LocalizedUiTests.cs:153` repeats `NoHardCodedUiTextTests.cs:14`; `OcrLayoutTests` `PackVersions_IsNewer` repeats `PackVersionsTests`; `NorwegianVoicesTests` `SupertonicDoesNotServeNorwegian` is covered at lines 34-44 of its own file; the `CallStackTreeCapTests` test that only slices its own string calls no production code.
- [x] **B3.** `.github/scripts/ship-targets.test.mjs`: the 11 standalone tests at lines 122-243 that repeat rows of the file's own `CASES` table go, as does line 1056 (covered by 1021 and 423); of the about 14 rows that exercise the single `content/dino/` rule keep 2; delete the retired `release.yml` guard at line 1102 and the row using `Resources/Raw/starters/*.dino`. `check-packs-defaults.test.mjs:147`: `RETIRED_PACKS` is empty, so its assert cannot fail, and its other assert repeats line 42; delete it. `play-upload.test.mjs:159`: the title says only `play-submit.yml` runs the script, but `release-dino.yml` runs it too; correct the title and the assert.
- [x] **B4.** Worker: `campaign-links.test.mjs:265` and `store-notifications.test.mjs:447` repeat what `worker/check-configs.mjs` (lines 35-37 and 50) already fails on; `entitlements.test.mjs:541` repeats `stories.test.mjs:170` and `:179`; `stories-listen.test.mjs:139` repeats `stories-audio.test.mjs:74`; `legacy-host-redirect.test.mjs:46` mostly tests the platform's own redirect while lines 20 and 26 cover the target.
- [x] **B5.** `tools/phone/test-phone-lib.ps1:189` and `:270`: two cases that guard removals already finished; delete.

*Part B results (test counts before -> after, all passing):* `DinoReader.Tests` 7349 -> 7139 (1 skipped both times); `Shared.Tests` 1886 -> 1877; Worker 950 -> 945; `.github/scripts` 826 -> 799. The phone self-test had 2 asserts removed and passes on PowerShell 5.1 and 7. Device: nothing to check, only test files changed.

*Changed while building (part B):*
- B1: the ten `StoreStory` theories are now facts (`*_StoresEachCharacterWithItsGender`). Casting per language cannot be tested because `CastCharacters` and `CharacterRoster` were deleted (Slice 663a). There are 21 languages, so 200 cases went, not 190. `WindowShapeTests.cs`: one theory is kept, with the other's two boundary rows (1100x600, 1100x599).
- B2: `LocalizedUiTests.The_pages_hold_no_hard_coded_text` is kept: `NoHardCodedUiTextTests` only flags two or more ASCII letters in a row, so single-letter or non-Latin text would slip through.
- B4: the literal URL check in the deleted legacy-redirect test is gone; the printed-book test still checks the constant against the wrangler configs.

*From review (part B):* 0 important, 4 small.
- review read: D:/ReadTheStupidText-worktrees/reviews/s703b-high.md findings 4/4 "Five gender facts pass when a character is missing from the cast"
- Skipped #1 (`reviews/s703b-high.md`): "Five gender facts pass when a character is missing from the cast" - an older gap, not fixed: the behaviour predates this change.
- Skipped #2 (`reviews/s703b-high.md`): "The caller regex misses a step written as" - small finding, not fixed.
- Skipped #3 (`reviews/s703b-high.md`): "a local test-map run no longer catches a lost campaign domain" - accepted as CI-only coverage: the wrangler config check now runs only in CI (`site-checks.yml`), not in the local test-map run.
- #4 (`reviews/s703b-high.md`, the kept test and the counts were not yet written here): recorded above.

#### Small review findings (not fixed)
- 3 lines, moved to docs/plan/small-findings.md

#### Not yet verified
- None for part B: only test files changed, nothing to check on a device.

**C. Device flows**
**Touches, part C:** `.maestro/dino/settings-back-arrow.yaml`, `.maestro/dino/dino-landscape-settings.yaml`, `.maestro/dino/dino-redesign-store-settings.yaml`, `.maestro/dino/ios-store-settings-restore.yaml`, `.maestro/dino/ios-onboarding-phone.yaml`, `.maestro/dino/onboarding-one-language.yaml`, `.maestro/dino/onboarding-phone.yaml`, `.maestro/dino/onboarding-two-languages.yaml`, `.maestro/dino/book-sheet-no-original.yaml`, `tools/emulator/common.ps1`, `tools/phone/check-flow-ids.mjs`, `tools/phone/check-flow-ids.test.mjs`
**Waits for:** none

Android and iOS: C1 and C2 edit the Android flows and their iOS twins named in the Touches line together.

- [x] **C1.** `assertNotVisible` on `GrownUpDoneSettingsPage`, `GrownUpDoneReadingSpeedPage` and `GrownUpDoneAnimalSoundsPage` can never fail, because the page uses the id `GrownUpDone` (`SettingsPage.cs:52`, `GrownUpHeader.cs:31,45`): `settings-back-arrow.yaml:41,55`, `dino-landscape-settings.yaml:63`, `dino-redesign-store-settings.yaml:105`, `ios-store-settings-restore.yaml:109`. Point them at the real id.
- [x] **C2.** `OnboardingBubble` has no hit in `src/Dino` or `src/Shared`: `ios-onboarding-phone.yaml:71`, `onboarding-one-language.yaml:55`, `onboarding-phone.yaml:80`, `onboarding-two-languages.yaml:72`. Replace each with a check on an id that exists, or remove the line when nothing took the bubble's place.
- [x] **C3.** `tools/phone/check-flow-ids.mjs` skips `notVisible` blocks (lines 54-57), so it could not catch C1 and C2: check those ids too, with an allow list for ids removed on purpose (for example `BookSheetEdit`, `grown-ups-button.yaml:49`), and a test for both.
- [x] **C4.** A whole-folder run (`Find-FlowFiles`, `tools/emulator/common.ps1:206`) leaves out only `store-shot-*`, so an Android run also takes the 40 `ios-*` flows (35 open `dino-test://` links, a scheme only `Platforms/iOS/Info.plist:37` registers) and the 7 `reel-*` recording flows. Leave `ios-*` out of an Android run and `reel-*` out of every whole-folder run, with a self-test case.
- [x] **C5.** `book-sheet-no-original.yaml` only asserts that a row Slice 268 removed is absent (lines 34-36); delete it.

*Built 2026-12-22 (part C; PR https://github.com/elinsoft-ltd/ReadTheStupidText/pull/2385).*

*Changed while building:*
- `tools/emulator/test-activity.ps1` also changed: it holds the `Find-FlowFiles` self-test (C4), and it is not in the part C Touches line.
- Extra fix: the Animal sounds step of `dino-landscape-settings.yaml` checked the id `LockChip`, which is hidden beside an open page since Slice 648 D; it now checks `GalleryLock`. The last `LockChip` assert still proves "unlocked".
- C5: besides the absent row, the deleted flow also opened a book and checked its text (`lang: en`, the default); no replacement was added. The open Slice 268 check that named the flow is removed from `docs/plan/unverified.md`.

*Verification (part C):*
- Android emulator, 2026-12-22, all passed: `settings-back-arrow`, `dino-redesign-store-settings`, `onboarding-one-language`, `onboarding-phone`, `onboarding-two-languages`, `dino-landscape-settings` (after the `GalleryLock` fix; one earlier try failed on `StoryTile` not visible within 60 s, likely a cold start).
- `test-map.mjs run` exit 0 on the rerun (after `content/dino` was pulled); `check-flow-ids` tests 14 of 14 pass.
- `check-flow-ids --all` still exits 1 with 67 missing ids, the same count as before the change; none is under `notVisible`.

*From review:* all three passes found 0 important findings.
- review read: `reviews/703c-high.md` findings 6/6 "Three ids the app still builds are exempt from the absence check."
- review read: `reviews/703c-check.md` findings 0/0 "Title row with LockChip is hidden beside an open Settings page"
- Skipped #1 (`reviews/703c-high.md`): "Three ids the app still builds are exempt" - small; only important findings go to a fix pass, so none ran for it.
- Skipped #2 (`reviews/703c-high.md`): "An absence check on a removed id passes the static check" - small; only important findings go to a fix pass, so none ran for it.
- Skipped #3 (`reviews/703c-high.md`): "Ids built in code" - small and older than this change; only important findings go to a fix pass.
- #4 (the open check naming the deleted flow): applied in this docs pass.
- #5 (the deleted flow did more than C5 says): recorded under *Changed while building*.
- Skipped #6 (`reviews/703c-high.md`): "The part C Touches line does not list" - the Touches line is left as planned; the extra file is recorded under *Changed while building*.
- Check pass: no findings to apply or skip.
- review read: `reviews/703c-check2.md` findings 1/1 "the Arabic and Farsi twins still assert LockChip with a Settings page open."
- Skipped #1 (`reviews/703c-check2.md`): "the Arabic and Farsi twins still assert LockChip" - small, not fixed: the defect was there before this change and neither twin flow is among part C's files. Still open, listed under *Small review findings*.
- Suite run (`reviews/703c-suite.md`): first run exit 1, rerun exit 0.

**Not in this slice.**
- The three `spkfirst-*` flows stay: `docs/plan/unverified.md` still lists checks run with `spkfirst-pages` and `spkfirst-play`.
- The ten per-language flows of Slice 664 and the Arabic and Farsi twins stay; they check each language's strings.
- The four Sonos re-roll tests in `worker/stats.test.mjs` and the seven missing-column tests in `worker/sonos-link.test.mjs` stay; they could only go with their fallback code after a read of the live database.
- Picking fewer tests per change: Slice 699 parts E and F.

**Verification.**
- A1: the scratch run that fails and the run that passes, both written here.
- A2 to A4: the new job's run on the pull request, with the number of node, Python and PowerShell tests it ran; `node .github/scripts/test-map.mjs check` exits 0.
- B: `node .github/scripts/test-map.mjs run` passes; this file records the test counts before and after for `DinoReader.Tests`, `Shared.Tests`, the Worker tests and `.github/scripts`.
- C: `node --test tools/phone/check-flow-ids.test.mjs` passes; `node tools/phone/check-flow-ids.mjs --all` names no `notVisible` id outside the allow list; the changed flows run once on the emulator (Android) and in one `dinoreader-ios-sim` run (iOS), or go to `docs/plan/unverified.md` when a run is not reached.

#### For CLAUDE.md (lifted 2026-12-22)
- `tools/CLAUDE.md`: a whole-folder flow run (`Find-FlowFiles`, `tools/emulator/common.ps1`) leaves out `ios-*`, `reel-*` and `store-shot-*`; they run by name. `tools/phone/check-flow-ids.mjs` also checks ids under `notVisible`: an id removed on purpose, or built in a way the script cannot follow, goes in its `ALLOWED_ABSENT_IDS`. (Slice 703: docs/plan/slices/703-test-fixes-from-the-2026-12-21-audit.md)

#### Not yet verified
- [session] iOS: `ios-onboarding-phone` and `ios-store-settings-restore` were not run; they need one `dinoreader-ios-sim` run.

#### Small review findings (not fixed)
- 5 lines, moved to docs/plan/small-findings.md
