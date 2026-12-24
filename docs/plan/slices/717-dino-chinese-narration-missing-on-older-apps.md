### Slice 717 — Dino: Chinese books play with no voice on every app older than 1.149.9
**Product:** Dino

*Planned (new 2026-12-23, owner ask; no outside waits). Live now: do part A first, it reaches phones without an app update. Extended 2026-12-23 on the owner's second message: limits of 50, Korean and Hindi last.*

**Untried:** the cause is read from the code and the live list; it has not been reproduced on a device.

**Touches:** `worker/stories.ts` (over 20 lines), `worker/stories*.test.mjs` (over 20 lines), `src/Dino/DinoReader.Core/StoreCatalog.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `worker/CLAUDE.md` (under 20 lines), `src/Shared/Sirous.Reading.Application/Reading/AppLanguage.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `site/dino/books.html` (under 20 lines), `tests/Shared/Shared.Tests/**` (under 20 lines)

**Migrations:** none

**Overlaps:** Slice 664 part G (Hindi) adds the 22nd audio language: part A merges before it publishes.

**Why.** Owner, 2026-12-23: "why we have cases you say with no sound?", then "cant u add a silce to the plan?". Two new Android users that day read in Chinese with no narration: Hong Kong on 1.140.4 (session `1df094c767e52dfe84ee629743e8af49`) and Malaysia on 1.148.0 (`58d3e83f6e6143d5d204486d8eabe2c8`). Both logged `premade_audio:no_pack` on every book they opened and no `audio_pack_download` at all, while the book packages arrived. The Malaysian user left the book after 8 seconds.

**Code and live facts** (read 2026-12-23, `origin/main` e044b0ed2)

- `StoreCatalog.AudioOf` reads only the first `MaxTitleLanguages` entries of a book's `audio` map (`.Take(MaxTitleLanguages)`, before the supported-language check). Later ones are dropped with no log line.
- The constant is **20** in every tag from `dino-v1.130.0` to `dino-v1.149.8`, and 40 from `dino-v1.149.9` (Slice 664 part D).
- The live `GET /api/stories` lists `audio` alphabetically, 21 languages in the entries read: ar da de en es fa fi fr it ja ko nb nl pl pt ro ru sv tr uk **zh**. Chinese is number 21, so an older app never sees it. It then has no pack to ask for, no failure to report and nothing to retry.
- Live versions on 2026-12-23: App Store 1.149.1 and Play production 1.148.0, both with the limit of 20. So iPhones are affected too.
- `previewAudio` has the same 21 languages in the same order. `blurbs` too, so older apps likely show the English blurb in Chinese. `titles` has 20 (no `en`), so Chinese titles still fit.
- Last `zh` pack download in `dino_usage` is 2026-12-20. Korean, the 21st language, merged 2026-12-22T13:46Z (#2291), and a store publish run succeeded at 20:49Z (51164725061). Likely the moment it broke, not proven.
- Korean ships first in 1.149.9, the same release as the limit of 40. No app with the limit of 20 can use it, so listing it last costs nobody anything.

**Owner, 2026-12-23 (second message, in the planning session):** "make sure the plan address both the quick fix and the long time fix with app expecting up to 50 languages! Also, the list of languages would be 22 I assume, make sure the 2 new languages would land at the end of the list."

**More code facts** (read 2026-12-23, `origin/main` b9bed98fa)

- Three limits stood at 40 when read on 2026-12-23. Since part A (PR #2438) and part B (PR #2439) they are 50: `StoreCatalog.MaxTitleLanguages` and `StoreCatalog.MaxAudioLanguages` in the app, and one Worker constant `MAX_LANGUAGES_PER_MAP` in `worker/stories.ts`, which replaced `MAX_TITLE_LANGUAGES` and `MAX_AUDIO_LANGUAGES`.
- The app's own language order is the `AppLanguage` enum: en fa fr es pt zh ar ru ja da fi sv nb nl de it pl uk **ko** ro tr. Korean is place 19, before Romanian and Turkish, though it merged last. Hindi is not in yet; it will be number 22.
- The same order is copied in `worker/events/lists.ts:37`. `site/dino/books.html:216` has its own order with ko, ro, tr last. `worker/sonos-link.ts:42` and `tools/dino/sonos-subscribe/subscribe_clips.py:38` are alphabetical and stay so.
- No other count limit, bit mask or fixed-size per-language array was found by search (not a full read).

**Decisions**

- Decided by this session: fix the order in the Worker first. It reaches every installed app at once, with no store review.
- Decided by this session: the Worker's order rule is by language, not by app version. Nothing new is sent by the app.
- Owner, 2026-12-23: the app and the Worker accept up to 50 languages.
- Owner, 2026-12-23: the two new languages (Korean, Hindi) are at the end of the list.
- Decided by this session: "the list" is both the Worker's per-language maps and the list the app shows. If the chosen language is saved on the phone by its place in the enum, only the shown order changes and the enum numbers stay, so nobody's saved language flips.

**Work items**

**A. The Worker lists the languages older apps know first (the quick fix)**
**Touches, part A:** `worker/stories.ts` (over 20 lines), `worker/stories*.test.mjs` (over 20 lines), `worker/CLAUDE.md` (under 20 lines)
**Waits for:** none

- [x] **A1.** Worker: in `toListItem`, every per-language map (`audio`, `previewAudio`, `titles`, `creditsByLanguage`, `blurbs`) lists the languages older apps know first, and the languages first shipped with the limit of 40 last (`ko` now, `hi` when it comes). One named list and one ordering function; an unknown new language also goes last.
- [x] **A2.** Worker test: with all 21 languages, and again with `hi` added, the first 20 `audio` keys hold every language that an app up to 1.149.8 supports (`en ar da de es fa fi fr it ja nb nl pl pt ro ru sv tr uk zh`). This test must fail on today's order.
- [x] **A3.** Worker: both limits in `worker/stories.ts` go from 40 to 50, under one named constant. A test with 50 languages passes all 50 through.
- [x] **A4.** `worker/CLAUDE.md`: one line on the order rule and the limit of 50, for whoever adds the next language.

**Built (part A, PR #2438):** `worker/stories.ts` has one constant `MAX_LANGUAGES_PER_MAP` = 50 (it replaces `MAX_TITLE_LANGUAGES` and `MAX_AUDIO_LANGUAGES`), the lists `OLDER_APP_LANGUAGES` and `NEWER_APP_LANGUAGES` (`ko`, `hi`) and `inOlderAppsOrder`, used for `audio`, `previewAudio`, `titles`, `creditsByLanguage` and `blurbs`. An unknown language goes last. New test file `worker/stories-language-order.test.mjs`; on the old order it failed (`zh` missing from the first 20 `audio` keys, `ko` in its place).

**From review:** (`reviews/s717a-high.md`) one cloud `high` review of commit 6c88a0fa1: 0 important findings, 1 small one, not fixed: it asked for proof that the A2 test fails on the old order; that proof is in the PR's `CLOUD CHECKS` comment, quoted above.

**Checks:** group `worker-node` passed on GitHub (job `test-downloads`) for commit 6c88a0fa1.

**Live before the change** (read 2026-12-24 from `https://dinoreader.sirous.uk/api/stories`): 23 books, each with 21 `audio` languages, `zh` at place 21 in every one.

**Not yet verified:**
- `[session]` After the Worker deploy: in the live `/api/stories`, `zh` is within the first 20 `audio` keys of every book, and every book still lists all 21 languages. A merge marked skip-CI does not deploy the Worker (Workers Builds skips it), so this waits for the next Workers Builds run of `main`.
- `[phone]` S21, dev app only: a `dino-v1.148.0` debug build, clean first run, Chinese picked, downloads the `zh` pack of The Three Little Pigs and plays, once part A is live. Not run on 2026-12-24, neither before nor after: no debug build with the limit of 20 was in the build cache (all three cached ones have 40), and the session was not allowed to make a second worktree to build one. The cause is therefore still not reproduced on a device.
- `[session]` The Ninjalog check of the week after (last line of Verification).

**B. The app counts only languages it knows, and takes up to 50**
**Touches, part B:** `src/Dino/DinoReader.Core/StoreCatalog.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (under 20 lines), `src/Dino/DinoReader.App/PackRepair.cs` (under 20 lines)
**Waits for:** none

*Added at the claim, 2026-12-24:* `StoreClient.cs` is where the listing's losses are reported (`Fallbacks.Report` after `ParseListing`), so B1's report goes there with an existing `FallbackReason` (a new one would also need the Worker's list). `ShelfAudioPacks.cs` and `PackRepair.cs` change only if B4 finds that recovery does not work. B3's test reads the language limits in `worker/stories.ts` whatever their constant names are and only asks that each holds every `AppLanguage`, so it passes before and after part A merges.

- [x] **B1.** App: `AudioOf` drops unsupported languages before it counts, as the text maps already do, so a language this app does not know can never push out one it does. Audio gets its own limit name instead of borrowing the titles one. If a limit is ever hit, report it as a fallback instead of dropping it silently.
- [x] **B2.** App: the titles limit and the new audio limit are 50.
- [x] **B3.** App test: a list with 45 languages, most of them unknown, still gives the `zh` pack; a list with 50 known-shaped entries is read in full. A test ties the app's and the Worker's limits to the number of languages in `AppLanguage`, so adding a language past a limit fails the build.
- [x] **B4.** Check that a phone that already has silent books recovers by itself: after part A is live, the next launch or opening the book downloads the `zh` pack (`PackRepair`, `ShelfAudioPacks`). If it does not, fix that here.

*B4 trace, 2026-12-24 (code read, no phone).* For a phone whose saved listing had no `zh` and whose next live listing has it:

- Launch and every return to the app: `App.xaml.cs:291` `ShelfAudioPacks.Resume` → `ResumeWith` (`ShelfAudioPacks.cs:302`) → `Begin` per family language → `PlanAsync` (`:559`) reads the live listing with `_store.ListAsync`, which fills the live listing (`StoreClient.cs:417-425`) and saves it. The plan (`ShelfAudioPlan.For`, `:571`) takes every shelf book without a pack in that language whose listing now names one.
- `OnlyDue` (`:597`) → `PackRepair.IsDue` (`PackRepair.cs:62`) → `PackRepairDue.IsDue` (`PackRepairDue.cs:25`): a pack never tried has no log entry, so it is due at once. The old listing named no `zh` pack, so no try, and no failure entry, was ever recorded.
- Opening a book: `SoundPackStatus.RepairMissingSound` (`SoundPackStatus.cs:136`) → `MissingExpectedLanguages` (`ShelfAudioPacks.cs:125`) → `ExpectationFor` (`:117`) → `StoreClient.ListedItem` (`StoreClient.cs:71`), which prefers the live listing once it is read this launch, so `zh` is Expected (`PackExpectation.cs:33-36`) and missing (`PackIsMissing`, `:137`), and `PackRepair.OnBookOpened` (`PackRepair.cs:156`) forces the try.
- Limit: a phone that stays offline keeps the old saved listing and recovers on the first online launch. Pinned in `StoreCatalogLanguageLimitTests` (`A_pack_the_old_listing_did_not_name...`). `ShelfAudioPacks.cs` and `PackRepair.cs` are unchanged.

**Built (part B, PR #2439):** `StoreCatalog.AudioOf` drops languages this app does not know before it counts. `MaxTitleLanguages` went from 40 to 50 and the new `MaxAudioLanguages` is 50. The parser counts the entries cut at a limit (`languagesCut`) and `StoreClient` reports them with `Fallbacks.Report(FallbackArea.Store, FallbackReason.StoreFailed)`. New tests are in `StoreCatalogLanguageLimitTests.cs`, among them the one that ties the app's and the Worker's limits to the number of languages in `AppLanguage`. `ShelfAudioPacks.cs` and `PackRepair.cs` did not change.

**From review (part B):** two cloud reviews: `reviews/s717b-high.md` (`high`, commit 9e86726c, 0 important, 3 small) and `reviews/s717b-medium.md` (`medium`, commit 05a6bee, 0 important, 2 small). The coordinator found one important fault itself (finding 4): the limit test did not match the Worker's constant once part A exported it (`export const`). Fixed in 05a6bee and proven to fail: with the Worker limit set to 5 the test failed.

#### Small review findings (not fixed)

- `StoreCatalogLanguageLimitTests.cs:1`: no test asserts `languagesCut` above 0 (the cut branches at `StoreCatalog.cs:251` and `:330`).
- `StoreClient.cs:417`: the B4 trace leaves out one edge: a failed try with no recorded listed version is retried at the hourly tick or at once on opening the book.
- `StoreCatalog.cs:114` and `:117`: the comments still name `MAX_TITLE_LANGUAGES` and `MAX_AUDIO_LANGUAGES`, now `MAX_LANGUAGES_PER_MAP`.
- `.claude/test-map.json:151`: a change to only `worker/stories.ts` does not pick `StoreCatalogLanguageLimitTests`, which compares the app limit with the Worker limit.

The other two findings were a note that the Worker still had 40 (outdated, part A is merged) and the stale line in this file, corrected here.

**Checks (part B):** at commit 05a6bee: on the PC `dino-store` and `dino-tests` passed (8596 cases together, 0 failures) and the Android debug app and the Windows test package both built. On GitHub `shared` (run 51477428124) and `test` (run 51477428158) passed. On the S21, dev app only, 2026-12-24: flow `premade-audio-zh` passed (Chinese pack v4, 78 of 78 pieces have a clip, a premade clip plays) and `language-change-fetches-audio` passed. Flow `reading-sound-retry-on-open` failed twice at the same step (`ReadingSoundNote` never shows). Likely cause, read from the code and matching both phone logs (`nothing to fetch (3 book(s) without a pack)`), not yet shown by a rerun: the Debug test store lists its sound pack with no reader version, which counts as version 1, and since Slice 695 (b9f76a17e, 2026-12-22) the app's reader is version 2 and does not offer such a pack. The test store's list does not go through the parser this part changed. It is planned as Slice 723. The flow was not run on a build of `main`. After the docs commit the GitHub check `test-map-check` failed: the new test class was missing from two groups of `.claude/test-map.json`. It is now in `dino-packs` (665 cases passed) and `dino-shelf` (2091 passed), and `test-map-areas.mjs` exits 0. A third check pass covers it: `reviews/s717b-medium-2.md` (`medium`, 0 important, 1 small).

**C. Korean and Hindi are last in the list the app shows**
**Touches, part C:** `src/Shared/Sirous.Reading.Application/Reading/AppLanguage.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `site/dino/books.html` (under 20 lines), `tests/Shared/Shared.Tests/**` (under 20 lines), `src/Dino/DinoReader.App/Resources/Raw/testbooks/*.dino` (under 20 lines)
**Waits for:** none

- [x] **C1.** Read how the chosen language is saved on the phone and sent in usage events (by name or by enum number), and write the answer here. By name: move `Ko` to the end of the enum. By number: keep the numbers and order the shown list by a named display order.
  *Answer: by name.* The language is a code string (`ISettingsStore.Language`, read as `AppLanguages.Code(...)` in `MobileSharedServices.{Android,iOS,Windows}.cs`; usage events carry the code and `READING_LANGUAGES` lists codes). No cast of `AppLanguage` to or from a number exists in `src/` (searched `(int)`, `(AppLanguage)`, `Enum.Parse/ToObject`); the only use of position is `Enum.GetValues<AppLanguage>()` in `LanguageNames.All` (`LanguageNames.cs:12`), `RuleSets.Codes` (`RuleSets.cs:52`) and `AndroidSpeechReader.cs:127`, which is the shown order. So `Korean` moves to the end of the enum.
- [x] **C2.** The language list in the app shows Korean after Turkish, on Android, iOS and Windows. `worker/events/lists.ts` and `site/dino/books.html` follow the same order.
  The shown list is confirmed on Android and iOS (2026-12-24). Windows uses the same shared `LanguageNames.All`; Windows was not looked at.
- [x] **C3.** A test fixes the rule: a language added to `AppLanguage` is last in the shown list, and the 20 languages of apps up to 1.149.8 keep their order.

**Built (part C, commit e705dcd):** `Korean` is now last in `AppLanguage`, so `LanguageNames.All` and `RuleSets.Codes` end Romanian, Turkish, Korean. `worker/events/lists.ts` and `site/dino/books.html` have the same order. New test file `tests/Shared/Shared.Tests/AppLanguageOrderTests.cs`.

**Changed while building:** the four built test books in `src/Dino/DinoReader.App/Resources/Raw/testbooks/` were rebuilt, because the book builder writes the translation tables in the app's language order (`StarterBuilder.WithTranslations`). Only `story.json` differs in each, and it is equal once keys are sorted. Book versions are unchanged. They are test assets (Debug and the VM test package), never in a store build.

**From review:** (`reviews/s717c-medium.md`) one `medium` review of commit e705dcd: 0 important findings. Finding 1 is small and is listed under *Small review findings* at the end of this file. Finding 2 reports no defect. The test books were rebuilt after that review and had their own `medium` check pass (`reviews/s717c-fixes-medium.md`): 0 findings.
review read: reviews/s717c-medium.md findings 2/2 "The test's own copy of the 21 codes still lists"

**Checks:** `test-map.mjs run` on the PC exit 0: `dino-tests` 6964 total, `shared-dino` 1280, `shared-tests` 1867, `shared-windows-tests` 3, `shared-debug-hooks` passed. `worker-node` is run by GitHub.

**Device (2026-12-24):**
- S21, dev app 99.0.0: flows `tr-language-onboarding-read` and `ko-language-onboarding-read` passed; the first-run list ends Română, Türkçe, 한국어 (`reviews/s717c-android-list-end.png`).
- iPad Pro 13-inch simulator, run 51479202348: a screenshot shows the whole list, ending Română, Türkçe, 한국어 (`reviews/s717c-ios/`). The flow run itself FAILED (finding 2 under *Found while testing part C*).

**Not yet verified:**
- `[phone]` Windows VM: the first-run language list ends Turkish, Korean (`tools/desktop-vm/checks/dino-onboarding-keys.ps1` takes no picture of that page today).
- `[chrome]` After the Worker deploy: the language chooser on the live books page ends Romanian, Turkish, Korean.

Slice 664 part G now says Hindi is appended last (edited in the same plan change).

**Device check (the S21 is connected, owner 2026-12-23)**

- Only the dev app `uk.sirous.dinoreader.dbg`, through `tools/phone/run-checks.ps1` or `run-flows.ps1`. Never clear or uninstall the store app `uk.sirous.dinoreader`: it may hold family recordings.
- Before part A is live: a build from `dino-v1.148.0`, clean first run, Chinese picked, opens The Three Little Pigs with no `zh` pack. After part A is live: the same build downloads it and plays.
- How the language is chosen should not matter. The earlier idea that a regional tag (`zh-HK`) was the cause does not hold: `BundledTranslations.Key` already reduces it to `zh`.

**Verification**

- `node .github/scripts/test-map.mjs run` is green, with the new Worker test in it.
- After the Worker deploy: in the live `/api/stories`, `zh` is within the first 20 `audio` keys of every book.
- Every book in the live `/api/stories` still lists all its languages after the limit change (none cut at 40 or 50).
- The language list on the S21 dev app and an iOS simulator build ends with Turkish, Korean.
- Ninjalog, the week after: `index=dino_usage language=zh name=audio_pack_download detail=done` has rows again on versions below 1.149.9, and `detail="premade_audio:no_pack" language=zh` has none from new sessions.

**Not yet verified (part B)**

- `[phone]` B4 on the S21, dev app only: a `dino-v1.148.0` debug build downloads the `zh` pack of The Three Little Pigs and plays, once the Worker lists `zh` within the first 20 (read live 2026-12-24 01:43Z: `zh` is still number 21 of 21 in all 23 books, part A's Worker is not deployed yet). Same check as part A's `[phone]` line. In this part the recovery is only traced in the code.
- `[session]` B1's report cannot fire until a book lists more than 50 known languages, and no test reaches the call in `StoreClient`: read `dino_usage` for it when the language count nears 50.

**Not in this slice**

- Three sessions with some books silent while other packs downloaded. English, Farsi and Swedish are all within the first 20, so this is a different cause: `d7e7de905ed597045c2226f00115b90d` (2026-12-11, 1.136.0, sv), `24300cd10fd5136790d8ead79092e8eb` (2026-12-19, 1.140.4, fa), `afb82819639316769bf5de9779dc1196` (2026-12-22, 1.140.5, en).

#### For CLAUDE.md

- (`tools/CLAUDE.md`, book builder) Changing the order of `AppLanguage` changes all four built test books; rebuild them with `dotnet run --project tools/dino/DinoReader.BookBuilder -- build three-little-pigs gingerbread-man tortoise-and-hare good-enough` in the same pull request. (Slice 717: docs/plan/slices/717-dino-chinese-narration-missing-on-older-apps.md)

#### Small review findings (not fixed)

- worker/catalogue.test.mjs:10 The test's own copy of the 21 codes still lists `ko` after `uk` (compared after `.sort()`, so it still passes), and the comment above it says 15 languages (reviews/s717c-medium.md #1)

#### Found while testing part C (each needs its own slice at the index pass)

1. On the S21's first-run language page the names "Nederlands" and "Українська" are cut off ("Nederlan...", "Українсь..."): 2 columns, font 16, `LineBreakMode.TailTruncation` at `src/Dino/DinoReader.App/FirstRunPage.xaml.cs:341`. They fit on the iPad.
2. `.maestro/dino/ios-onboarding-phone.yaml` failed on the iPad Pro 13-inch simulator (run 51479202348): it waited for ".*Step [1-5] of 5.*" while the failure screenshot shows "Step 1 of 5 · Language" on screen. Cause unknown. Run 51476343002 before it never got a macOS runner.
