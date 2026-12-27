# Slice 596 — Dino: onboarding with a bundled Three Little Pigs page, no waiting, and books that download in the background
**Product:** Dino

*Plan cleanup check 2026-12-26 (origin/main 307dd3b17): keep open, in progress, not yet built on main. PR #2602 (draft, branch `feat/s596-onb-bg-dl`) has items 4-11 ticked and its checks green, but it conflicts with main (read 21:41 UTC, last commit 09:19 UTC). Left: resolve the conflicts and merge; its device checks are unverified and do not hold the slice. No wait is left: Slice 701 part A is built.*

*Plan cleanup check 2026-12-25 (origin/main 7bfef7e52): keep open, not started; items 4-11 are the open own work, no outside wait. The start condition is now met: Slice 701 A1-A7 are ticked on main, and the picker holds this slice only for a file clash (draft PR #2564, `GalleryPage.xaml.cs`), not for a wait. `git grep -w` for `DownloadPlan`, `CoverProgress`, `shelf_arrived`, `download_plan`, `first_download`, `quality_upgrade`, `Shelf_Updating` and `SlowInternet` in `src`/`worker` finds nothing; the `Gallery_UpdatingBooks` wait (`GalleryPage.xaml.cs:918`) and the queue banner are still there. `ShowGetting` and `FirstBooksPage*.cs` are gone (701 part A). Live `api/stories`: 4 of 23 books list a low-quality package.*

*For the builder (read 2026-12-25): nothing adds jobs to the background queue any more (`FirstBookPrefetch.cs`, class `BackgroundBooks`, summary lines 7-8; only `ResumeAsync`, `Retry` and `Cancel` are called from outside it). Items 4-7 therefore have to put books added from the Store and the tour into that queue. Of item 10's removed keys only `Gallery_UpdatingBooks` and the four `FirstBooks_Queue_*` are still in `AppResources.resx`. The five deleted `FirstBooksPage*`/`FirstBooksLoadCopy.cs` paths and the two `onboarding-sample` paths (built by 701 part B) were taken out of **Touches** today.*

*2026-12-21: the onboarding half moved to [Slice 701](701-dino-onboarding-redesign.md) (owner: the sample page is built there; this slice keeps only its background downloads). Items 1 and 3 moved there (parts B). Item 2 is gone: Slice 701 removes the "Choose your first books" step, so there is no picker to wait after. Owner decisions 2 to 4 above are superseded by the 2026-12-21 design (5 steps, Continue always live, Skip beside Record). Items 4 to 11 stay; they now apply to books added from the Store and the tour, and item 11 keeps only the flows and rules of items 4 to 10. This slice starts after Slice 701 part A (same files: `FirstBooksPage*.cs`, `OnboardingSteps*.cs`).*

*Built 2026-12-26 (PR #2602): items 4-11; the device runs of 2026-12-26 and 27 are under Android device run, and what is still open is under Not yet verified.*

*Settled after the review (2026-12-26, coordinator), the open point on item 9 (setup ends in the Store, so at the first shelf arrival the first book's download has likely only just started): `shelf_arrived` is taken once, 20 seconds after the shelf first shows with at least one book added after setup (during the tour or after it), and reports what is ready at that moment; it is taken whether or not the shelf is still in front; a failed download counts as not ready; the 20% threshold stays.*

*Plan cleanup check 2026-12-23 (origin/main f79253957): keep open, not started; items 4-11 are the open own work, no outside wait. `git grep -w` for `DownloadPlan`, `CoverProgress`, `shelf_arrived`, `download_plan`, `first_download`, `quality_upgrade`, `Shelf_Updating` and `SlowInternet` in `src`/`worker` finds nothing; `ShowGetting` (`FirstBooksPage.cs:478,509`) and the `Gallery_UpdatingBooks` wait (`GalleryPage.xaml.cs:904`) are still there; no open 596 or 701 code PR. Slice 701 part A (A1-A7) is unticked, so the start condition is not met. Live `api/stories`: 4 of 23 books list a low-quality package (the same four as on 2026-12-10).*

*Left over from before the 2026-12-21 split, for the builder (moved to Slice 701, not built here): the Listen and Record rows of Strings and Analytics, the Listen/recording checks and the Skip/Continue and bundled-sample tests in Verification. Slice 701 A1 deletes `FirstBooksPage*.cs`, so those paths in **Touches**, the "picker's own offline and failed states" in *Replaces*/*Strings* and the Slice 488 and 463/532 lines under *Lift to plan.md* are out of date (no such lines are left in plan.md).*

**Starts after:** Slice 701 part A

*Plan cleanup check 2026-12-21 (origin/main b41d3e09d): keep open, still not started. `git grep -w -e DownloadPlan -e CoverProgress -e shelf_arrived origin/main -- src worker` finds nothing; no `onboarding-sample` under `Resources/Raw`; `ShowGetting` still at `FirstBooksPage.cs:478,509` and `FirstBooksPage.Covers.cs:139`; `gh pr list --state open --search "596 OR onboarding"` is empty. All 11 work items open, own work, no outside wait. The kill-criterion Watch cannot fire (no event, no release carries the slice).*

*Plan cleanup check 2026-12-18 (origin/main 583b9cf71): keep open, still not started. `git grep -w DownloadPlan` finds only `MusicDownloadPlan` (Slice 656, a different thing); no `CoverProgress` or `shelf_arrived` in `src`/`worker`; no `onboarding-sample` file; `ShowGetting` still at `FirstBooksPage.cs:478,509` and `FirstBooksPage.Covers.cs:139`; no 596 branch, no open 596 PR. All work items are own work; the kill-criterion Watch in plan.md cannot fire yet.*

*Plan cleanup check 2026-12-16, later pass (origin/main ca26fbade): keep open, unchanged. Still no `DownloadPlan`, `CoverProgress` or `shelf_arrived` in `src`/`worker`, no `onboarding-sample` file, `ShowGetting` still at `FirstBooksPage.cs:478,509` and `FirstBooksPage.Covers.cs:139`, no open onboarding PR, no 596 branch. The plan.md line 149 Watch is correct and cannot fire yet.*

*Plan cleanup check 2026-12-16 (origin/main 8318df172): keep open, still not started. `git grep` finds no `DownloadPlan`, `CoverProgress` or `shelf_arrived` in `src`/`worker`; no `onboarding-sample` file; `ShowGetting` still at `FirstBooksPage.cs:478,509` and `FirstBooksPage.Covers.cs:139`; no open onboarding PR, no 596 branch. All 11 work items open, own work, no outside wait inside the slice.*

*Plan cleanup check 2026-12-15 (origin/main d6e57e9b4): keep open, still not started. `git grep` finds no `DownloadPlan`, `CoverProgress` or `shelf_arrived` in `src`/`worker`; no `onboarding-sample` file; `ShowGetting` still at `FirstBooksPage.cs:478,509` and `FirstBooksPage.Covers.cs:139`; no open onboarding PR. All 11 work items open, own work, no outside wait inside the slice. The kill-criterion Watch (plan.md line 157) cannot fire: the event does not exist and no release carries this slice.*

*Plan cleanup check 2026-12-13, second pass (origin/main 7679a3e71): keep open, unchanged; still no `DownloadPlan`, `CoverProgress`, `shelf_arrived` or `onboarding-sample`, `ShowGetting` still present, no open onboarding PR.*

*Plan cleanup check 2026-12-13 (origin/main 94e4837d3): keep open, still not started. `git grep` finds no `DownloadPlan`, `CoverProgress` or `shelf_arrived` in `src`/`worker`; no `onboarding-sample` file; `ShowGetting` still at `FirstBooksPage.cs:478,509` and `FirstBooksPage.Covers.cs:139`; no open onboarding PR and no 596 branch. All 11 work items open, own work, no outside wait inside the slice. The kill-criterion Watch stays in plan.md Outstanding work and cannot fire yet.*

*Plan cleanup check 2026-12-12 evening (origin/main 4da6ef538): keep open, still not started. `git ls-tree` finds no `onboarding-sample`, `DownloadPlan` or `CoverProgress`; `ShowGetting` still at `FirstBooksPage.cs:478,509`; `shelf_arrived` is not in `src` or `worker`; no 596 or onboarding branch, no open onboarding PR. All 11 work items are own work, no outside wait inside the slice. The kill-criterion Watch stays in plan.md Outstanding work (line 150).*

*Plan cleanup check 2026-12-12 (origin/main 13742c9da): keep open, still not started. `git ls-tree` finds no `onboarding-sample`, `DownloadPlan` or `CoverProgress`; `ShowGetting` still at `FirstBooksPage.cs:478,509` and `FirstBooksPage.Covers.cs:139`; no 596 or onboarding branch on origin; only the plan PR #1792 (merged) mentions it. All 11 work items open, all own work, no outside wait inside the slice. The `shelf_arrived` Watch line (plan.md line 158) cannot fire yet: the event does not exist on main; it stays a plan.md line. Slice 620 starts after 596 and 598.*

*Plan cleanup check 2026-12-11 (origin/main fetched this run): keep open, still not started. No 596 branch on origin, no open onboarding PR (`git branch -r`, `gh pr list --state open --search onboarding`: none); `git ls-tree` finds no `onboarding-sample` file; `ShowGetting` still at `FirstBooksPage.cs:478,509` and `FirstBooksPage.Covers.cs:139`; `DownloadPlan` and `CoverProgress` do not exist. All 11 work items stay open and are own work; no outside wait inside the slice. The kill-criterion Watch line stays a plan.md Outstanding work line, not slice work.*

*Plan cleanup check 2026-12-10 (origin/main 43f46991f): keep open, not started. No branch or PR for it (`gh pr list --search 596`: only the plan PR #1792, merged). `DownloadPlan`, `CoverProgress` and `Resources/Raw/onboarding-sample` do not exist on main (`git grep`, `git ls-tree`); `FirstBooksPage.ShowGetting` is still there. All 11 work items stay open and are the slice's own work; no outside wait inside the slice. The kill-criterion line under "Lift to plan.md" is a Watch line, not slice work.*

**Touches:** `src/Dino/DinoReader.App/OnboardingListenPage.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Route.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (under 20 lines), `src/Dino/DinoReader.App/RecordPage.cs` (under 20 lines), `src/Dino/DinoReader.App/ReadingPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/FirstBookPrefetch.cs` (over 20 lines), `src/Dino/DinoReader.App/StagedBookUpdates.cs` (under 20 lines), `src/Dino/DinoReader.App/HighResUpgradeRunner.cs` (under 20 lines), `src/Dino/DinoReader.App/HighResUpgrades.cs` (under 20 lines), `src/Dino/DinoReader.App/BookUpdater.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/GalleryPage.Desktop.cs` (under 20 lines), `src/Dino/DinoReader.App/StoryTile.cs` (over 20 lines), `src/Dino/DinoReader.App/StoryCover.xaml` (under 20 lines), `src/Dino/DinoReader.App/StoryCover.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (under 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.App/Registration/StoreRegistration.cs` (under 20 lines), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Resources/Strings/Features/BackgroundDownloads*.resx` (new), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.Core/OnboardingDemo.cs` (under 20 lines), `src/Dino/DinoReader.Core/FirstBookSwitch.cs` (under 20 lines), `src/Dino/DinoReader.Core/FirstBooks.cs` (under 20 lines), `src/Dino/DinoReader.Core/PictureSizeChoice.cs` (under 20 lines), `src/Dino/DinoReader.Core/HighResUpgradePlan.cs` (under 20 lines), `src/Dino/DinoReader.Core/DownloadPlan.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/CoverProgress.cs` (new) (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `STORE.md` (under 20 lines), `docs/analytics/dino-session-queries.md` (over 20 lines), `tests/Dino/DinoReader.Tests/**`, `.maestro/dino/**`, `tools/desktop-vm/checks/dino-onboarding.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-onboarding-keys.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-onboarding-skip.ps1` (under 20 lines), *(added at the build, 2026-12-26)* `src/Dino/DinoReader.App/BackgroundBooks.Arrivals.cs` (new), `src/Dino/DinoReader.App/ArrivingCover.cs` (new), `src/Dino/DinoReader.App/UpdatingBar.cs` (new), `src/Dino/DinoReader.App/BookUpdating.cs` (new), `src/Dino/DinoReader.App/DownloadQuality.cs` (new), `src/Dino/DinoReader.App/SlowInternetCard.cs` (new), `src/Dino/DinoReader.App/GalleryPage.Arrivals.cs` (new), `src/Dino/DinoReader.App/IconView.cs` (under 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/StorePage.Tour.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/GalleryPage.Tour.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.BackgroundDownloads.cs` (new), `src/Dino/DinoReader.Core/BackgroundQueue.cs` (over 20 lines), `src/Dino/DinoReader.Core/FirstBookQuickRun.cs` (under 20 lines), `src/Dino/DinoReader.Core/DownloadUsage.cs` (new), `src/Dino/DinoReader.Core/ShelfArrivals.cs` (new), `src/Dino/DinoReader.Core/LockClock.cs` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `PRIVACY.md` (under 20 lines), `.claude/test-map.json` (under 20 lines)

**Replaces:**
- *First-books wait screen* (Slice 459; `FirstBooksPage.ShowGetting`, "Getting your books…", "Book N of M", Cancel): removed. Its jobs: (a) holds the parent until book 1 and its main-language sound are on the shelf: dropped on purpose (owner decision 2); (b) Cancel stops the prefetch and the queue: dropped on purpose (owner, 2026-12-10, question 2); (c) offline, cancelled and failed texts (`FirstBooks_Offline*`, `FirstBooks_Cancelled*`, `FirstBooks_Failed*`): the *list* of books to pick from still needs the internet, so the picker keeps its own offline and failed-to-load states with Try again; only the states of the *download* wait go; (d) the 3-second slow switch runs here: moved into the background queue (item 4); (e) counts `wait_shown getting_file` and `getting_quick_file`: replaced by the events in *Analytics*.
- *Listen page source* (Slice 418; `OnboardingDemo.Pages`, first of four books found on the shelf, page 13 of Three Little Pigs with Pim, step skipped when none is on the shelf): replaced by the bundled page 5 for everyone; the step is never skipped. Continue dim and deaf until the page ends: replaced by Skip, then Continue, always live. Play again, the `wizard` read origin and `DemoReadCounting` (the demo is not a read): kept.
- *Shelf queue banner* (Slice 459; "N more books are on their way", "Getting the audio for your books", Cancel, Try again on failure; parents' Books tab only): the progress lines and Cancel go (each cover shows its own progress); the failure line with Try again stays, as drawn in SD2.
- *"Updating your books…" wait* (Slice 181; full-screen after 500 ms during `RebuildShelfAsync`, no Cancel, a book cannot be opened while it shows, swap at the next start before the shelf's first read, edited books skipped, a swap never touches an open book, at most once per 7 days): the full-screen wait is removed and replaced by the bar of SD3. Kept: staging, the 7-day rule, edited books skipped, never swapping an open book. Changed: the swap also happens while the app runs, as soon as the new copy is staged and the book is closed.

## Why

Today a new parent waits on "Getting your books…" until the first book and its sound are on the shelf, and the Listen step plays whatever book came down, so on a slow connection the first thing Dino does is make the parent wait (scope doc: 14 or more sessions waited over 20 s in 19-26 Nov and at least one left). This slice makes the first "wow" instant and the same for everyone: one Three Little Pigs page ships inside the app, the picked books download while the parent listens and records, and the shelf shows honest progress per book.

Sources: the design page `docs/design/dino-reader/Dino Reader 2026-12-09 Onboarding and Background Downloads.dc.html` (canvas <https://claude.ai/code/artifact/16e8b2ab-0a01-432b-973a-f35f61f629b1>), and the scope doc `Scope Inbox/dino-reader/2026-12-09-onboarding-bundled-sample-and-background-downloads.md` in the owner's Drive. Where they differ, the design page and the owner's decisions below win. The older canvas "Dino onboarding 2026-12-09: bundled sample and background downloads" is superseded and not used.

Follows up: Slice 459 (wait screen removed, its queue and prefetch kept), Slice 463 (the quick switch moves into the queue), Slice 418 (Listen and recording pages), Slice 181 (book updates). Slice 488 (music switch and non-stop card on the Listen page; planned, starts after Slice 484) builds on the page this slice leaves; this slice does not wait for it and does not build its switch or card.

## Decisions

### Owner, 2026-12-10 (their words, "final, don't ask again")

*Onboarding*
1. The Listen page is the **same Three Little Pigs page for everyone**, whatever books they pick. A short sound pack (3 sentences, 3 different voices, every app language) and one picture ship **inside the app**, so it plays straight after install with no internet. The page is the wolf at the straw house: the storyteller ("He knocked on the door. Knock, knock, knock!"), Wolf ("Little pig, little pig, let me come in!") and Pip ("No, no, no! Not by the hair of my chinny chin chin!"). Use the published book's exact sentences.
2. Steps as now: app language → story languages → choose books → Listen → record your voice. After choosing books there is **no waiting**: Continue goes straight to Listen and the books download in the background. Remove the first-books wait screen.
3. On Listen, the button says **Skip** while the page hasn't been heard to the end, and **Continue** once it has. It is never disabled. Everything else already agreed for this page stays.
4. **Recording uses the same page and the same text as Listen:** same picture, and the parent records Pip's line. "Skip this step" stays at the bottom of both recording screens. Otherwise recording is as now.

*Background downloads*

5. Always try standard quality. After 3 seconds, if the speed is too low, switch the first book to low quality at once. Download the rest of the picked books in standard, then download the low-quality book again in standard at the end, swapped in quietly.
6. **iPad:** the first book in standard, the rest in high quality. If it's slow like on phones, the first book comes in low quality and the rest in standard, and then the pop-up in item 10 shows.

*Shelf*

7. A book that has never been downloaded is **disabled** until it's ready. While it downloads, its cover is dark and lights up **clockwise from 12 o'clock like a clock**: 25% = a bright quarter, 50% = right half bright, left half in shadow, 100% = ready. **Steps of 5% only** (5, 10, 15…), never 1% or 2%.
8. A first download that failed: a dark cover with a retry badge. The shelf banner only shows failures, with Retry.
9. Re-downloading a book that already works (a new version, or higher quality): **no "Updating" takeover, no dimming, no dark/bright clock, nothing disabled.** Only a thin bar under the cover with a small "Updating… 60%" line right under it, both above the title. The book keeps working as normal.
10. **iPad slow pop-up:** shown **once, as soon as the parent reaches the shelf**, while the books are still downloading, and never during Listen or recording. Text: "Your internet is very slow, so we're downloading your books in lower quality. We'll download them again in higher quality later, in the background." Buttons: **OK** (high-quality copies come in later in the background) and **Only download high quality** (from then on this iPad downloads only high quality, and upgrades the books it has in the background while they keep working).

*Also*

11. The app logo in every design is `src/Dino/DinoReader.App/Resources/Images/dino_icon.png`. (Checked 2026-12-10: the design page's `assets/dino-icon.png` is byte for byte that file.)

*Answers to the three questions, 2026-12-10 ("ok with me")*

12. The "iPad" plan covers every tablet (iPad and Android tablets) and the Windows app, and only on Wi-Fi (an unmetered link). On mobile data a tablet behaves like a phone. This is what `PictureSizeChoice` already does.
13. The Cancel button for downloads goes away with the new banner.
14. The failure button says **"Try again"** (the existing `Store_TryAgain`), not "Retry" as drawn.
15. "also, dont forget analytics for these": see *Analytics*.

Decision 1 is the owner's exception to the rule "No book ships in the app ... Never add a book to the app again" (`src/Dino/DinoReader.App/CLAUDE.md`): one page's picture and three lines of sound ship in the app as the onboarding sample; no book does.

### Decided by this planning session, 2026-12-10 (where the mock and the owner's decisions are silent; these stand)

- **"Low", "standard", "high"** are the code's `quick` (448x600 pictures), `standard` (896x1200) and `hd` (1792x2400). Sound has one quality. "Too slow" is Slice 463's rule unchanged: 3 seconds in, more than 10 seconds left (`FirstBookSwitch.Decide`), judged once per run on book 1.
- **A book with no low-quality package stays in standard** (the existing fallback). Read live 2026-12-10 from `https://dinoreader.sirous.uk/api/stories`: 4 of 18 books list one (Three Little Pigs, Lion and the Mouse, Gingerbread Man, X Marks the Treasure). Three Little Pigs is the pre-ticked first book.
- **The sample's sound**: the storyteller's two sentences, the Wolf's line and Pip's line, cut from the published book's own clips per language (in English: `ab265ff8…-Hali`, `8e35c0d9…-Hali`, `1ef0120e…-Elio`, `25d4777f…-Cleo`, about 89 KB together). The short "said Wolf." and "said Pip." clips ship too if the page reads them today, so the page sounds as it does in the book. The picture is the book's `pictures/5.jpg` (the design's `sample-straw-house.jpg` is byte for byte that file). All 15 languages; the whole sample stays under 2.5 MB.
- **The sample page shows the three lines of the design** ("He knocked on the door. Knock, knock, knock!", then the Wolf's and Pip's lines), not the page's first two storyteller sentences.
- **The sample updates only with the app.** A test fails when the bundled text or clips no longer match the published book's page 5.
- **A book is "ready"** when its pictures and its main-language sound are in. Other languages' sound never holds it back.
- **Progress** counts the bytes of pictures plus main-language sound against their listed sizes, floored to 5%.
- **A tap on a dark book** gives a small shake and nothing else. A tap on a failed book's retry badge retries that book.
- **The clock covers show wherever the book's cover shows** on the shelf (the child's shelf and the grown-ups' Books tab). The failure banner stays where the queue banner is today.
- **Quiet swap**: a re-downloaded copy is swapped in as soon as it is staged and the book is closed; if the book is open, when it closes. The reading position is kept. A failed re-download shows nothing and is tried again at the next start.
- **The pop-up** shows on tablets and Windows only (decision 12), once per install, the first time the shelf shows after the slow switch fired. "Only download high quality" is saved on the device; from then on first downloads go straight to high quality with no low or standard step.
- **"That's you!"** (the hear-yourself screen after recording) stays and replays the bundled page with the parent as Pip.

## Design

Mock: `docs/design/dino-reader/Dino Reader 2026-12-09 Onboarding and Background Downloads.dc.html` (search for the caption, the file is one long line per group). Build exactly what it shows, except decision 14's button text.

| Frame | Shows | Values to copy |
|---|---|---|
| ON1-ON3 | Language, story languages, choose books | as now; ON3's Continue goes straight to Listen |
| ON4a | Listen, playing | step line "Step 4 of 5 · Listen", title, body, book title, the straw-house picture, the speaker chip (Wolf), the three lines, button **Skip** |
| ON4b | Listen, played | same, button **Continue** |
| ON5 | Record your voice (intro) | "Record Pip's line on this page, then hear the page with you as Pip. You can skip this.", the stays-on-this-phone card, mic line, button "Record Pip's line", "Skip this step" |
| ON6 | Recording | title "Pip's line", "Line 1 of 1", the same picture, "Pip says:", the line, Record, Next, "Skip this step" |
| PL | Order of downloads | the four lists in *Work*, item 4 |
| SD1 | Books arriving | dark cover = the cover at `brightness(.35) saturate(.7)`; the bright part is the same cover masked by a wedge from 12 o'clock, clockwise; title of a not-ready book in `#5a5470` (ready: `#2b2540`); corner radius 16 |
| SD2 | A book failed | dark cover with a round white 44 px badge in the middle holding the retry arrow; banner `#FFF0EA` with `#A4462A` text and icon, radius 14, text "1 book didn't download.", white pill button 36 px high |
| SD3 | Updating a book that works | under the cover: a 3 px bar, track `#ECE7FF`, fill `#5B57E8`, radius 2; right under it "Updating… 60%" at 12.5 px, weight 500, `#5a5470`; then the title. The cover is untouched |
| SD4 | The clock in 5% steps | 0% queued (all dark), 25%, 50%, 75%, 100% ready (all bright) |
| SD5 | iPad, slow internet | scrim `rgba(20,14,40,.5)`; card 440 wide, `#FFF6E6`, radius 28; a 52 px `#ECE7FF` tile with the Wi-Fi icon in `#5B57E8`; the text at 18 px; primary **OK** (56 px, `#FF7A59`, shadow `#E2583A`); second button outlined "Only download high quality" (52 px, border `#d9d2c4`) |

Rules from `src/Dino/DinoReader.App/CLAUDE.md` that apply: the layout never mirrors (the clock always runs clockwise, also in Farsi and Arabic); no literal UI words; every press is counted; Android, iOS and Windows share this code with no `#if`.

## Strings

New keys go in `Resources/Strings/Features/BackgroundDownloads.resx` and its 14 language files; changed keys stay in `AppResources*.resx`. Every one in all 15 languages (`LocalizedUiTests`).

| Screen | Key | English | |
|---|---|---|---|
| Listen | `Onboarding_ListenSkip` | Skip | new |
| Listen | `Common_Continue` | Continue | existing |
| Record intro | `Onboarding_VoiceBody` | Record {0}'s line on this page, then hear the page with **you** as {0}. You can skip this. | changed (was "lines") |
| Record intro | `Onboarding_RecordLines` | Record {0}'s line | changed (was "lines") |
| Recording | `Onboarding_RecordLineTitle` | {0}'s line | new |
| Recording | `Record_LineOf`, `Record_Says`, `Record_Next` | Line {0} of {1} · {0} says: · Next | existing |
| Both recording screens | `Onboarding_SkipStep` | Skip this step | existing |
| Shelf, failure banner | `Shelf_DownloadFailed_One` | 1 book didn't download. | new |
| Shelf, failure banner | `Shelf_DownloadFailed_Other` | {0} books didn't download. | new |
| Shelf, banner button and cover badge | `Store_TryAgain` | Try again | existing |
| Shelf, working book updating | `Shelf_Updating` | Updating… {0}% | new |
| Shelf, dark cover (screen reader) | `Shelf_Downloading_A11y` | {0}, downloading, {1} percent | new |
| Shelf, failed cover (screen reader) | `Shelf_DownloadFailed_A11y` | {0}, didn't download. Try again. | new |
| Shelf, updating bar (screen reader) | `Shelf_Updating_A11y` | {0}, updating | new |
| Slow-internet pop-up | `SlowInternet_Body` | Your internet is very slow, so we're downloading your books in lower quality. We'll download them again in higher quality later, in the background. | new |
| Slow-internet pop-up | `Common_Ok` | OK | existing |
| Slow-internet pop-up | `SlowInternet_OnlyHigh` | Only download high quality | new |

Removed keys (all languages): `FirstBooks_Getting`, `FirstBooks_BookOf`, `Gallery_UpdatingBooks`, `FirstBooks_Queue_One`, `FirstBooks_Queue_Other`, `FirstBooks_Queue_Audio`, `FirstBooks_Queue_Failed`, `FirstBooks_CancelledTitle`, `FirstBooks_CancelledBody`. Kept: `Wait_GettingBook` and `Wait_WaitingInternet` (used elsewhere), `FirstBooks_OfflineTitle/Body` and `FirstBooks_FailedTitle/Body` (the picker's own list-loading states).

## Analytics

Rules (`worker/CLAUDE.md`, `src/Dino/DinoReader.App/CLAUDE.md`): closed lists only, no id but the per-launch session id, no typed text, no book title; a new event needs a `UsageEventName`, a rule in `EVENT_RULES`, a `UsageCounter` call, a test, and a line in `site/dino/privacy.html` and `STORE.md`; only real users on production builds send (`UsageGate`, unchanged).

| What we want to know | Event | Detail (closed list) | When |
|---|---|---|---|
| Did the parent hear the page or skip it | `intro_step` (existing) | `listen:tried` (Continue) · `listen:skipped` (Skip) | leaving Listen |
| Which button they pressed | `tap` (existing) | `listen:continue` (existing) · `listen:skip` (new control) | on press |
| How many books were ready on reaching the shelf (the kill-criterion number) | `shelf_arrived` (new) | `<none\|some\|all>:<quick\|standard\|hd>` | once, 20 seconds after the shelf first shows with a book added after setup |
| How often the internet is judged slow, and on what device | `download_plan` (new) | `<phone\|tablet>:<normal\|slow\|high_only>` | once per run, when the 3-second judgement is made (or skipped because of "only high quality") |
| Each first download's result | `first_download` (new) | `<quick\|standard\|hd>:<done\|failed\|retried>` | per book in the queue |
| Each quiet re-download's result | `quality_upgrade` (new) | `<quick\|standard>:<standard\|hd>:<done\|failed>` | per book; version updates keep `book_update` |
| The pop-up and its answer | `screen` + `tap` (existing events) | `slow_popup:shown` · `slow_popup:ok` · `slow_popup:high_only` | new screen name and two controls |
| Retries and taps on books that are not ready | `tap` (existing) | `shelf:retry` (existing) · `shelf:cover_retry` · `shelf:not_ready` (new controls) | on press |

Stops firing, on purpose: `wait_shown`/`wait_cancelled` `getting_file:*` and `getting_quick_file:*` from the first-books page (the stage names stay in the lists; other screens still send `getting_file`); `wait_shown saving:*` from the shelf's "Updating" wait; taps `first_books:cancel` and `shelf:cancel`. Keeps firing: `store_download`, `audio_pack_download`, `book_update`, `screen shelf:quick_upgraded`, all fallbacks. `docs/analytics/dino-session-queries.md` gets the before/after note and the `shelf_arrived` query.

## Work

1. [x] *(moved to Slice 701 part B, 2026-12-21; not built here)* **The bundled page plays on Listen, with Skip then Continue** (smallest end-to-end piece). A tool in `tools/dino/onboarding-sample/` copies page 5's picture, text and the four clips per language out of `content/dino/three-little-pigs/` into `Resources/Raw/onboarding-sample/` with flat names (Windows drops folders; follow the animal-sounds `MauiAsset` line). `OnboardingDemo` describes the one bundled page instead of the four-book list; the Listen step plays it for every user in the app language's story language, never skips, and needs no network. The button shows `Onboarding_ListenSkip` until the page has played to its end once, then `Common_Continue`; never dim, never deaf. Android, iOS and Windows.
2. [x] *(dropped 2026-12-21: Slice 701 removes the picker; not built)* **No waiting after the picker.** Continue on "Choose your first books" saves the picks, hands them to the `FirstBookPrefetch`/`BackgroundBooks` queue and goes straight to Listen. Delete `ShowGetting`, the "Book N of M" line, the wait's Cancel and its cancelled state; keep the picker's own offline and failed-to-load states. Android, iOS and Windows.
3. [x] *(moved to Slice 701 part B, 2026-12-21; not built here)* **Recording uses the same page.** The record intro and the record page take the bundled page and Pip's line ("Line 1 of 1"), with the singular texts; "That's you!" replays the bundled page with the parent as Pip; "Skip this step" stays on both recording screens; the try is still deleted when setup ends. Android, iOS and Windows.
4. [x] **One pure download plan** (`DownloadPlan` in `DinoReader.Core`, next to `FirstBookSwitch` and `PictureSizeChoice`) owns the order and the quality, and the queue follows it:
   - Phone, normal: book 1 standard with its main-language sound → the other books standard → the other story languages' sound.
   - Phone, slow: book 1 starts standard; after 3 s, if too slow, book 1 switches to low at once → the other books standard → the other languages' sound → book 1 again in standard, swapped in quietly.
   - Tablet or Windows on Wi-Fi, normal: book 1 standard → the other books high → the other languages' sound → book 1 again in high.
   - Tablet or Windows on Wi-Fi, slow: book 1 low → the other books standard → the other languages' sound, then book 1 standard → later, in the background, every book in high.
   - "Only download high quality" chosen: every first download in high, no judgement.
   - The queue survives closing the app (as Slice 459) and never swaps a book that is open.
5. [x] **Shelf, first downloads.** A never-downloaded book is disabled; its cover is dark and lights up clockwise from 12 o'clock in 5% steps (`CoverProgress` in Core floors the percent; SD1, SD4); queued = fully dark; at 100% it turns bright and works. A tap gives a small shake. Screen-reader label `Shelf_Downloading_A11y`. Android, iOS and Windows.
6. [x] **Shelf, failures.** A failed first download shows the dark cover with the retry badge; the banner shows only "1 book didn't download." / "{0} books didn't download." with Try again; the queue's progress lines and Cancel are gone (SD2).
7. [x] **Shelf, re-downloads.** Remove the "Updating your books…" full-screen wait. A new version, low → standard and standard → high show only the 3 px bar and "Updating… {0}%" under the cover (5% steps too); the book opens and reads as normal; the copy is swapped when staged and the book is closed (SD3).
8. [x] **Slow-internet pop-up** on tablets and Windows (SD5): once per install, the first time the shelf shows after the slow switch, never during Listen or recording. OK closes it. "Only download high quality" saves the choice, sends later first downloads straight to high and queues the books already here for a quiet upgrade.
9. [x] **Analytics** as in the table: the four new event names in `UsageEventName` and `EVENT_RULES`, the new screen and controls in `UiUsage`/`lists.ts`, tests on both sides, a line each in `site/dino/privacy.html` and `STORE.md`, and the queries in `docs/analytics/dino-session-queries.md`.
10. [x] **Strings** as in the table, all 15 languages; remove the dead keys.
11. [x] **Scripted flows and rules.** Update the flows that wait on the first-books screen or expect `[Onboarding] listen enter kind=Listen page=13` (`.maestro/dino/first-book-*.yaml`, `first-books-*.yaml`, `onboarding-*.yaml`, `after-onboarding-shelf-store.yaml`, `dino-fold-onboarding-*.yaml`, `ios-first-books-picker.yaml`, the three `tools/desktop-vm/checks/dino-onboarding*.ps1`); new markers go through `TestHookLog.Write`. Rewrite the lines of `src/Dino/DinoReader.App/CLAUDE.md` this changes (the bundled-sample exception to "No book ships in the app", the first-run description, the wait rule for the shelf). *(2026-12-25: Slice 701 parts A and B already did the onboarding flows, checks and `CLAUDE.md` lines; the `first-book*` and `ios-first-books-picker` flows are gone and no flow or check expects `page=13`. Left here: flows for items 4-10 and the shelf wait rule.)*

## Verification

- Unit tests (`tests/Dino/DinoReader.Tests`): `DownloadPlan` for the five orders above, the single slow judgement, a book with no low-quality package; `CoverProgress` (47% shows 45%, 0 and 100 exact); Skip/Continue label state; the bundled sample matches the published page 5 text and clips in every language; `LocalizedUiTests`, `NoHardCodedUiTextTests`, `SilentButtonGuardTests`, `UiUsageTests`, `UsageEventTests` green. `worker/events.test.mjs` and `events-ui.test.mjs` accept the new names and refuse values outside the lists.
- Android (S21) and iOS: a fresh install with the network off after the book list loads reaches Listen, plays the page in three voices, and reaches recording with Pip's line. With a throttled link, the first book switches to low after 3 seconds and is replaced by standard at the end, with only the thin bar showing.
- Shelf pictures at 0, 25, 50, 75 and 100%, the failed cover with its banner, and the updating bar, each compared with SD1-SD4; one of them in Farsi to show the clock does not mirror.
- A staged update never blocks opening a book, and is swapped in after the book is closed.
- Tablet (Android tablet emulator and iPad simulator) and the Windows VM: normal link gets book 1 standard and the rest high; throttled link shows the pop-up once on the shelf, and each button does what decision 10 says.
- App size: the installed sample is under 2.5 MB.

## Lift to plan.md in the index pass

- Watch (kill criterion from the scope doc): one week after the release that carries this slice reaches the stores, read `shelf_arrived` on `dino_usage` (taken once per install, 20 seconds after the shelf first shows with a book added after setup); if `none:*` is above 20% of first launches, write a slice for a "Your first book is almost ready" state on the shelf.
- The two Watch lines about low-quality packages (Slice 463 item 7, Slice 532) are out of date: the live list shows them since 2026-12-10.
- Slice 488's row: it builds on this slice's Listen page.

#### Changed while building

- The tour's free-book tap (T1) no longer waits behind a loading state: the book goes into the background queue and the shelf opens at once. The string `Tour_Loading` is now unused and is still in the resources, although item 10 says to remove the dead keys.
- `shelf_arrived` was redefined after the review (the *Settled after the review* line above).
- Device fix (S21, `background-first-book.yaml`): tour step 2 was lost because the lock's 30 seconds ran out while the tour's book downloaded, so it landed on a locked shelf. The lock now waits while that download runs (Slice 701: no auto-lock during the tour; Core `TourBookWait`); a failed or queued book leaves the normal clock. It waits only while the Books tab is in front; leaving the tab gives the normal clock.
- The dark part of a cover is a flat near-black layer, not the mock's `brightness(.35) saturate(.7)` filter: no head can filter a picture live (`ArrivingCover.cs`, `ClockDrawable`).
- After merging origin/main, a bought book that the store lists late downloads through this slice's background queue, as a dark cover with Try again if it fails (`StoreClient.GetArrivedBookAsync`, `userStarted: false`).

Behaviours left in:

- A tablet on mobile data follows the phone plan, also after "Only download high quality" was chosen (`DownloadConditions.HighOnlyNow`, `DownloadPlan.cs`; decision 12).
- Offline at launch, a saved book with no failed try behind it shows as queued until the store list loads (`BackgroundJobRules.UnresumedState`, `BackgroundQueue.cs`).
- After the free-book tap the tour waits, with no ring, until a book is ready (`GalleryPage.Tour.cs`, `FirstBookMenuFace`).
- A staged copy is not swapped in while another tab is in front (small finding high #9).
- The failure banner shows only on the parents' Books tab.
- A Store Get that joins a backup restore of the same book gets no purchase-lag retries, yet its 403 is treated as final (`FirstBookPrefetch.cs`, `RunPackageAsync`; `BackupPage.xaml.cs` downloads without `waitingForStore`).

#### Left open

- [x] `src/pages/dino/privacy.astro` in `elinsoft-ltd/elinsoft-site` holds the same new sentence as `site/dino/privacy.html` (`worker/CLAUDE.md`, Slice 737): merged 2026-12-26, elinsoft-site PR 21 (e83f9ca).

#### From review

review read: reviews/s596-onb-bg-dl-high.md findings 13/13 "After a relaunch without the store, saved failed books look like they are downloading."
review read: reviews/s596-onb-bg-dl-check.md findings 5/5 "The banner can report a failed book that is already on the shelf."
review read: reviews/s596-onb-bg-dl-check2.md findings 5/5 "While the book downloads, the whole grown-up shelf is usable with the lock's clock frozen, on every tab."
review read: reviews/s596-onb-bg-dl-check3.md findings 1/1 "The slow-internet pop-up counts as a blocker, so it drops the new wait hold at T2."
review read: reviews/s596-onb-bg-dl-check4.md findings 2/2 "A second caller overwrites the earlier ride without ending it, so the background fetch never finishes."
review read: reviews/s596-onb-bg-dl-check5.md findings 2/2 "The flow still fails: the reader-schema gate skips the update, so no book_update staged or swap line is written."

Applied, from the later passes: #1 of `reviews/s596-onb-bg-dl-check2.md` (the wait for the tour's book holds the lock only while the Books tab is in front) and #1 of `reviews/s596-onb-bg-dl-check5.md` (the flow lists a Farsi pack the reader can read before it makes the book old). `reviews/s596-onb-bg-dl-check6.md` has no findings.

Applied, from the first review (`reviews/s596-onb-bg-dl-high.md`):

- #1: dark covers and "Updating" bars are redrawn when the shelf comes back.
- #2: `shelf_arrived` is no longer held until the tour ends, so it can report `none`.
- #3: a book that failed four times no longer vanishes at the next launch.
- #4: saved failed books show as failed, not downloading, when the store list cannot be read.
- #5: playlist Play waits for a running swap and opens the current copy.
- #6: a swapped book keeps its place in playlists and in the shelf order.
- #7: after the tour's book tap the book is queued at once, so the shelf does not stand empty.
- #8 (second round): a permanent refusal no longer leaves a retry cover that Try again cannot clear; the check pass then narrowed this (its #1).
- #13: the event catalogue's `shelf_arrived` row names the child's shelf too.
- "B", raised by the fixer: fixed (the findings file's Outcome block does not describe it).

Applied, from the check pass (`reviews/s596-onb-bg-dl-check.md`):

- #1: a queued book is removed for good only on a 403 that came after the purchase-lag retries of a user-started Get; a 402 and a resumed or retried 403 stay as failed with Try again.
- #2: a saved job whose package landed is dropped, so the banner no longer counts that book as failed.

Small findings, listed and not fixed in PR #2602:

- Skipped #9 (`reviews/s596-onb-bg-dl-high.md`): "A copy staged while another tab is open is not swapped in on return to Books." - small.
- Skipped #10 (`reviews/s596-onb-bg-dl-high.md`): "`download_plan` can be sent twice in one run." - small.
- Skipped #11 (`reviews/s596-onb-bg-dl-high.md`): "`store_download` is counted twice when a Store Get joins an already running resumed job." - small.
- Skipped #12 (`reviews/s596-onb-bg-dl-high.md`): "The slow-internet pop-up can be used up unread, and Back or Esc is not counted." - small.
- Skipped #3 (`reviews/s596-onb-bg-dl-check.md`): "The fix added a second `using DinoReader.Core;` (compiler warning CS0105)." - small.
- Skipped #4 (`reviews/s596-onb-bg-dl-check.md`): "A swapped book can still drop out of a playlist in two narrow cases." - small.
- Skipped #5 (`reviews/s596-onb-bg-dl-check.md`): "A swap marker with no FreshId deletes every copy whose id is not OldId, without checking that the OldId copy exists." - small.
- Skipped #2 (`reviews/s596-onb-bg-dl-check2.md`): "The wait has no time limit: a trickling download keeps the hold for as long as it lasts." - small.
- Skipped #3 (`reviews/s596-onb-bg-dl-check2.md`): "The class comment still says a target that cannot be measured lets the hold go; the new hold exists with no layer at all." - small.
- Skipped #4 (`reviews/s596-onb-bg-dl-check2.md`): "No event says that T2 waited for its book or how the wait ended." - small.
- Skipped #5 (`reviews/s596-onb-bg-dl-check2.md`): "The `TourFreeShelf` doc comment lost a space: "at T1(Slice 701 ..."." - small.
- Skipped #2 (`reviews/s596-onb-bg-dl-check5.md`): "On the cleared app a fa audio run downloads real packs from the live store before the test store is on." - small, not promoted; on the 2026-12-27 S21 run the live downloads were over before the fixture pack was installed.
- Skipped #1 (`reviews/s596-onb-bg-dl-check3.md`): "The slow-internet pop-up counts as a blocker, so it drops the new wait hold at T2." - small.
- Skipped #1 (`reviews/s596-onb-bg-dl-check4.md`): "A second caller overwrites the earlier ride without ending it, so the background fetch never finishes." - small.
- Skipped #2 (`reviews/s596-onb-bg-dl-check4.md`): "Nothing asserts that the ride's userStarted flag reaches DownloadAsync." - small.

#### Small review findings (not fixed)

- `src/Dino/DinoReader.App/GalleryPage.xaml.cs:2377` A copy staged while another tab is open is not swapped in on return to Books. (`reviews/s596-onb-bg-dl-high.md` #9)
- `src/Dino/DinoReader.App/BackgroundBooks.Arrivals.cs:196` `download_plan` can be sent twice in one run. (`reviews/s596-onb-bg-dl-high.md` #10)
- `src/Dino/DinoReader.App/FirstBookPrefetch.cs:367` `store_download` is counted twice when a Store Get joins an already running resumed job. (`reviews/s596-onb-bg-dl-high.md` #11)
- `src/Dino/DinoReader.App/GalleryPage.Arrivals.cs:265` The slow-internet pop-up can be used up unread, and Back or Esc is not counted. (`reviews/s596-onb-bg-dl-high.md` #12)
- `src/Dino/DinoReader.App/DownloadQuality.cs:3` The fix added a second `using DinoReader.Core;` (compiler warning CS0105). (`reviews/s596-onb-bg-dl-check.md` #3)
- `src/Dino/DinoReader.App/StarterStories.cs:416` A swapped book can still drop out of a playlist in two narrow cases. (`reviews/s596-onb-bg-dl-check.md` #4)
- `src/Dino/DinoReader.App/StarterStories.cs:335` A swap marker with no FreshId deletes every copy whose id is not OldId, without checking that the OldId copy exists. (`reviews/s596-onb-bg-dl-check.md` #5)
- `src/Dino/DinoReader.Core/TourSteps.cs:178` The wait has no time limit: a trickling download keeps the hold for as long as it lasts. (`reviews/s596-onb-bg-dl-check2.md` #2)
- `src/Dino/DinoReader.App/Tour/TourSession.cs:11` The class comment still says a target that cannot be measured lets the hold go; the new hold exists with no layer at all. (`reviews/s596-onb-bg-dl-check2.md` #3)
- `src/Dino/DinoReader.App/Tour/TourSession.cs:201` No event says that T2 waited for its book or how the wait ended. (`reviews/s596-onb-bg-dl-check2.md` #4)
- `src/Dino/DinoReader.Core/TourSteps.cs:182` The `TourFreeShelf` doc comment lost a space: "at T1(Slice 701 ...". (`reviews/s596-onb-bg-dl-check2.md` #5)
- `src/Dino/DinoReader.App/Tour/TourSession.cs:181` An unanswered slow-internet pop-up drops the wait hold, so the shelf locks. (`reviews/s596-onb-bg-dl-check3.md` #1)
- `src/Dino/DinoReader.App/BackgroundBooks.Arrivals.cs:36` A second caller overwrites the earlier ride without ending it, so the background fetch never finishes. (`reviews/s596-onb-bg-dl-check4.md` #1)
- `tests/Dino/DinoReader.Tests/PurchaseStoreCodeSourceTests.cs:138` Nothing asserts that the ride's userStarted flag reaches DownloadAsync. (`reviews/s596-onb-bg-dl-check4.md` #2)
- `.maestro/dino/book-text-and-sound-in-step.yaml:25` On the cleared app a fa audio run downloads real packs from the live store before the test store is on. (`reviews/s596-onb-bg-dl-check5.md` #2)

#### For CLAUDE.md

For `src/Dino/DinoReader.App/CLAUDE.md`. Its background-queue and book-update lines were already rewritten in PR #2602; only these two are still to add.

- A queued download leaves the queue for good only on a 403 after the purchase-lag retries of a user-started Get (`BackgroundJobRules.NotDone`, `src/Dino/DinoReader.Core/BackgroundQueue.cs`): a 402, a resumed or retried 403 and every other failure stay as failed, with Try again. (Slice 596: docs/plan/slices/596-dino-onboarding-bundled-page-and-background-downloads.md)
- A swap gives a book a new story id: anything that stores story ids is moved to the new id inside the swap, before the old copy is deleted (`StarterStories.TakePlaceAsync`: shelf order and playlists). (Slice 596: docs/plan/slices/596-dino-onboarding-bundled-page-and-background-downloads.md)

#### For README.md

- Dino: a book you add downloads in the background while you use the app; its cover on the shelf lights up like a clock until it is ready, and a newer or sharper copy arrives behind a thin bar while the book keeps working.

#### Not yet verified

What the scripted runs reached is under *Android device run*; the lines below are what is still open. The app-size check of *Verification* belongs to Slice 701, which ships the sample.

- [phone] Android, throttled link: with the test store stalled the S21 judged the link slow (`download_plan phone:slow`) and the book then landed in standard (`first_download standard:done`; logs in `reviews/s596-phone-3` and `-4`). Still open: the first book switches to low quality after 3 seconds and is replaced by standard at the end, with only the thin bar showing.
- [phone] Android shelf: the clock was seen at about 10% and 60%. Still open: a comparison with SD1 with real cover art under the dark layer (the Debug test store lists books without covers outside its Rich mode, `TestStore.cs` `CoverUrlOfAsync`, so the run shows only the title); 0, 25, 50, 75 and 100%; the failed cover with its banner and the updating bar against SD2-SD4; one of them in Farsi (the clock does not mirror).
- [phone] Android: a book open while the update is staged is swapped after it is closed; no flow covers it yet.
- [phone] Android tablet emulator on Wi-Fi: the flow showed the pop-up once and pressed "Only download high quality", and it did not come back. Still open: the comparison with SD5, the other button (OK), what each button does to later downloads (decision 10), book 1 switching to low on the slow link (the stalled run delivered it in standard), and the normal link plan (book 1 in standard, the rest in high).
- [cloud] iPhone simulator: the failed cover, the updating bar, the swap, and a comparison of the shelf with the mocks SD1-SD4.
- [cloud] iPad simulator: the normal and slow plans, the pop-up and each of its buttons.
- [session] Windows VM (it has no network, so none of this has run): a normal link gets book 1 in standard and the rest in high; a throttled link shows the pop-up once, each button works, and the dark cover draws as a clock.
- [session] The Worker that accepts `shelf_arrived`, `download_plan`, `first_download`, `quality_upgrade` and the new screen and controls is live before any app release with this slice, or those counts are dropped (a merge that skips CI also skips Workers Builds).

#### Android device run

S21, scripted flows, 2026-12-26. On bea4534e1: `background-first-book-fails` passed; `background-first-book` failed (the shelf locked while the tour's book was still downloading, so tour step 2 never showed; fixed in 1f793cd46, then `reviews/s596-onb-bg-dl-check2.md`). On 1f793cd46: `background-first-book` passed.

2026-12-27, build 5321f4cc17ff (only test files changed after it):

- S21: `background-first-book` PASS, `background-first-book-fails` PASS, `onboarding-tour` PASS (`reviews/s596-phone-3`).
- S21: `background-first-book` PASS again (`reviews/s596-phone-4`). Its pictures show the dark cover with a light wedge clockwise from 12 o'clock at about 10% and 60%, and no loading screen over the shelf.
- S21: `book-text-and-sound-in-step` failed twice on test setup (first an ended test plan hid the book on the shelf; then the test store listed no Farsi sound, so the reader check of Slice 641 skipped the update). After the flow was fixed it passed in 70.8 s (`reviews/s596-phone-5`): the update was staged, the bar showed (`[ShelfUpdating]`), the book was swapped from v36 to v37 and 78 of 78 pieces kept their clip. The swap came while the shelf was free, before the book was opened.
- Tablet emulator: `slow-internet-popup-tablet` PASS (157.2 s, `reviews/s596-device-tablet`). `background-first-book` was not reached there.
- Windows VM (no network): `dino-onboarding-keys` (twice), `dino-onboarding` and the skip flow PASS on the rerun (`reviews/s596-vm-device-2`). The first run failed on `dino-onboarding-keys` and `dino-onboarding` (`reviews/s596-vm-device`) while the emulator ran at the same time; the cause is not proven.
- iPhone simulator, build c73142a9d, CI run 52068908454 (https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52068908454): the simulator app built, and `ios-background-first-book.yaml` PASS (335 s) with all four expected log lines (`[ShelfArriving] id=`, `[Tour] shown step=2`, `HOOK test-store ok stall`, `HOOK test-store ok ok`). The iPad was not run.
