### Slice 739 — Dino: book downloads are not held back by the store page, and carry on after a dropped connection
**Product:** Dino

*Plan-cleanup check 2027-01-02, the Watch line: read, no new slice, line removed. `dino_usage` (Analytics Engine SQL API, weighted, rows since 2026-12-27, without version 99.0.0 and x64 Android): every stage time is under 5 s (`book_fetch` mostly 0.5-2 s, `audio_fetch` mostly under 1 s, `book_import` and `audio_unpack` under 1 s); `store_download_ended` is 17 `done` (PL Android 7, US iPhone 6, DE Android 4), none `failed` or `cancelled`; no `store_download_resume` row at all, so no `gave_up`. Iran has one `purchase_check` row and no download; Afghanistan has none, so nothing is known about downloads there. The sample is small and may hold test phones.*

*Plan-cleanup check 2026-12-31, the Watch line: fired, the counts not yet read. App Store (GB) serves 1.150.6, the public Play page 1.150.18, the Microsoft Store 1.152.3, so all three are 1.150 or later. The Ninjalog query was blocked by the permission check in the cleanup agent's session, so nothing is known about download times or resumes yet; the read is due.*

*Plan cleanup 2026-12-27, the Watch line: not fired for the phones. Read today: App Store (GB) 1.149.1, public Play page 1.148.0; only the Microsoft Store serves 1.150 or later (1.150.11).*

*Plan cleanup 2026-12-26: keep open (C1, C2, D1-D8). Read today: `origin/main` 307dd3b17 has no `download_cancel_*` or `store_download_ended` and the book page's Cancel still shows only in the purchase wait, so part D is not built; no open PR builds this slice; the picker holds it back only for a clash (PR #2624, `.claude/test-map.json`), not for a wait. App Store 1.149.1 and public Play 1.148.0, so the Watch line in `plan.md` stands.*

*Plan cleanup 2026-12-25: keep open (C1, C2, D1-D8; both parts can start, A6 is written and part B is merged, #2557). Corrected: #2557 is merged (2a3a5b214, in tag `dino-v1.150.1`), and iOS queue entries #11 and #12 answered PASS. The "after release" count reading left this slice as a Watch line (App Store served 1.149.1 and the public Play page 1.148.0 on 2026-12-25, both without parts A and B).*

*Built 2026-12-27, all parts merged; part C's C2 and part D are not live yet (they wait for the driver's batched release): part A built, measured on a phone 2026-12-25 (A6) and merged as PR #2546 (8e947a884), verified on the iPhone simulator 2026-12-25 (iPad not run), not verified on Windows; part B built in the cloud, checked on an Android emulator and merged 2026-12-25 (#2557), its two iPhone simulator store flows passed (the cut-and-resume itself not run on iOS), not verified on Windows; part C (C1 measured; C2, book and audio side by side) built in the cloud, reviewed and checked 2026-12-27 on a Samsung S21, the Android emulator, the Windows VM and the iPhone simulator, and merged 2026-12-27 as PR #2666 (861bb4331); part D (Cancel during a download, owner 2026-12-25) built, checked on the Android emulator, in the Windows VM and on the iPhone simulator, and merged 2026-12-27 (#2657, 620a81a7e). Planned 2026-12-25, owner ask. **Priority: 7** (owner: "priority 6 or 7, depending on what do you think it is worth"; 7 chosen by the planning session, read as 10 = most important: every store download on Android passes through part A, and part B is for families on weak connections, who today start again from zero). No outside waits.* Part A ships on its own, before part B.

**Untried:** that the redraws are the cause of the slow Android download. It is read from the code and fits the usage counts, but was not profiled on a phone; A1 settles it. Whether parallel ranges help on slow or filtered networks (part C).

**Analytics:** `store_download_time`, detail `<stage>:<duration bucket>` (stage `purchase_check`, `book_fetch`, `book_import`, `audio_fetch`, `audio_unpack`; the buckets are the ones `wait_shown` uses): where the time of a store download goes. `store_download_resume`, detail `<file>:<outcome>` (file `book`, `audio`; outcome `resumed`, `restarted`, `gave_up`): how often a dropped download carries on. Names are the builder's to adjust to the closed lists. Part D: `download_cancel_shown` when the book page first shows Cancel in a download run (book, language): on how many downloads it could be used; `download_cancel_tapped` when it is tapped (book, language, stage `purchase_wait`, `network_wait`, `book` or `audio`): where people give up; `store_download_ended` once per run started on the store page (book, language, outcome `done`, `failed`, `cancelled`, `audio_cancelled`): how downloads end.

**Touches:** `.claude/test-map.json`, `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StoreCardView.cs` (under 20 lines), `src/Dino/DinoReader.App/AudioPackStore.cs` (over 20 lines), `src/Dino/DinoReader.App/FirstBookPrefetch.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoreBodyReader.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoreDownloadRun.cs` (under 20 lines), `src/Dino/DinoReader.Core/ResumableDownload.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/*.cs` (over 20 lines), `worker/events/dino.ts`, `worker/events/lists.ts` and their test (under 20 lines each), `docs/analytics/events.md` (under 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoreDownloadStages.cs` (new) (over 20 lines), `site/dino/privacy.html`, `PRIVACY.md`, `STORE.md` (under 20 lines each)

## Why

The owner downloaded a book in English and Farsi on a 1 gigabit line (2026-12-25) and it took 10 to 20 seconds, while Google Play updated the app almost at once. The owner then asked for downloads that also work well on a slow or flimsy connection, for example in Afghanistan or Iran, or on mobile data.

Read in Ninjalog (`dino_usage`, `audio_pack_download` `started` to `done` by `sinceLaunch`, whole seconds only), 2026-12-11 to 2026-12-25:

| Where | Time per audio pack |
| --- | --- |
| UK Android phone, book page in the store, 1.149.16, 2026-12-25 (the likely owner test) | 5 s Farsi, 5 s English; about 19 s from the tap to the finished book |
| The same book and pack versions, UK iPhone, 1.149.1, 2026-12-24 | 0 s and 1 s |
| UK Android phones, packs fetched while the shelf shows (43 packs) | about 0.4 s on average |

Different books have different sizes, and other store downloads on Android were faster (often 1 to 3 s), so the counts point at the store page but do not prove it.

Read in the code on `origin/main` (4835fa6):

- **Redraws.** `StoreClient.CopyCappedAsync` reports progress after every read. `StoreRow.SetProgress` raises four property changes each time, also when the shown percentage is the same. `StorePage.BookPage.cs` `OnBookRowChanged` then queues `RefreshBookPage`, which works out the whole button plan and walks the page with `DinoFonts.ApplyBoldTree`. `StoreCardView.OnRowChanged` queues a card redraw that builds a new label. The shelf's own path (`PackRepair` `OnBytes`) tells its listeners only when the percentage moves.
- **Main thread.** `StoreBodyReader.CopyAsync` awaits without `ConfigureAwait(false)`, so a download started from the page carries on reading on the main thread, behind those redraws. `AudioPackStore.Unpack` is synchronous on the caller's thread.
- **One after another.** The book package, then each audio pack (`InstallPacksAsync`).
- **Nothing resumes.** `RunDownloadAsync` and `InstallCoreAsync` write to a new random `.part` name and delete it in `finally`. A dropped connection fails the download, and Try again starts from zero. The first-books prefetch deletes leftovers for the same reason (`DeleteLeftoverParts`).
- **The server is ready.** The Worker answers `Range`, `If-Range` and `ETag` for paid books (`worker/downloads.ts` `serveObject`) and passes them to the CDN for free ones (`worker/stories.ts` `readThroughCdn`). `MusicPackFetcher` already resumes music tracks with `Range`.

Sizes (dino-content `files.json`): standard pictures about 2 to 5 MB a book, audio about 3 to 12 MB per language.

## Decisions (by the planning session, 2026-12-25)

1. Fix the redraws first and measure, before anything that opens more connections.
2. Resuming matters more than parallel chunks on a flimsy connection: it keeps what already arrived. Parallel chunks (part C) are tried only with numbers, because they do not help when the line itself is the limit.
3. A resumed file is used only when it is still the same file: `If-Range` with the stored `ETag`, and a matching total length. Anything else starts clean from zero. A file of another version or picture size is never continued.
4. The grown-up's own Cancel deletes the part file, as today. Only a dropped connection, a stall or a killed app keeps it.
5. Android, iOS and Windows share this code, so all three change together. The app's download addresses and the Worker's paid check do not change.

## Work items

### Part A: the store page no longer slows the download

- [x] A1. Measure first: on an Android phone, a Release build, one book in two languages from the book page, with the five stage times in the log; then the same with progress reporting off. Write both here. If they do not differ, stop part A and write what the time is spent on instead.

  **A1 measured 2026-12-25** (S21, Wi-Fi, Release build of ac366c444 under the dev package, no Firebase file, "X Marks the Treasure!" in English and Farsi, book 3.45 MB and audio 2.42 + 2.67 MB, removed from the shelf between runs, times in ms from `adb logcat -s DinoStore`). The two differ about ten times, so part A goes on.

  | Progress | Run | purchase_check | book_fetch | book_import | audio_fetch (two packs) | audio_unpack | total |
  | --- | --- | --- | --- | --- | --- | --- | --- |
  | on | 1 | 25 | 4115 | 154 | 2971, 3272 | 26, 20 | 10654 |
  | on | 2 | 0 | 4175 | 75 | 2965, 3192 | 19, 16 | 10549 |
  | on | 3 | 26 | 4116 | 76 | 2935, 3483 | 16, 21 | 10747 |
  | on | 4 | 32 | 5163 | 100 | 2843, 3156 | 15, 14 | 11368 |
  | off | 1 | 26 | 338 | 150 | 284, 275 | 45, 23 | 1250 |
  | off | 2 | 0 | 314 | 54 | 242, 224 | 17, 14 | 950 |
  | off | 3 | 0 | 282 | 59 | 232, 480 | 15, 12 | 1167 |

  The "off" build was a throwaway, never committed: `StorePage` passed an `IProgress<double>` that does nothing.
- [x] A2. Progress reaches the row only when the whole percentage changes (the rule in `DinoReader.Core`, with a test that feeds thousands of small reads and counts at most 101 reports). Built as `PercentGate` (in `StoreDownloadRun.cs`, no new file), one per `RunDownloadAsync`, in front of `SummedProgress` and so before the `Progress<double>` post; every `DownloadAsync` caller (store page, restore, background queue) goes through it. Tests: `StoreDownloadSpeedTests`.
- [x] A3. A progress step updates only the ring, the percentage and its spoken description, on the book page and on the card. The full `RefreshBookPage` runs only when the row's state changes. Built: `StoreRowChange.IsProgressOnly` / `CardNeedsFullRedraw` (Core, tested); the book page's `OnBookRowChanged` queues `DrawBookProgress` for the four progress names and `RefreshBookPage` for any other; the card's `RedrawOrStep` sets only the existing label's text. The other listener of `StoreRow.PropertyChanged` is `WhenNotDownloadingAsync` (reads `IsDownloading` only); no XAML binding names these properties (`BookProgressText` is set in code).
- [x] A4. Reading, writing to disk, importing and unpacking run off the main thread; only the progress and the final state come back to it. Built: `DownloadAsync` starts the run with `Task.Run` (the join behaviour, the in-flight entry and the awaiting caller are unchanged) and `StoreBodyReader` uses `ConfigureAwait(false)`; test: the body reader makes no post to a captured synchronization context. Not measured on a phone (A6).
- [x] A5. The `store_download_time` count, its Worker rule and test, and its line in `events.md` (and the privacy page and `STORE.md` if the rules there ask for it). The Worker rule is live before an app version sends it. Built: counted only through `StoreClient.DownloadAsync` (`CountStage`/`CountOnly`; shelf audio, book updates and previews pass no sink). **Release order:** merges are batched with the skip-CI marker and the batch release posts the Workers Builds deploy hook when `workerPaths` changed (`worker/**` and `site/**` here), the app versions reach users only after that release, and the Worker drops only the row of an event it does not know (`worker/events/batch.ts` loops over the batch and skips a null `parseEvent`, still answering 204), so an app sending the count early would lose just those rows.
- [x] A6. Repeat A1's measurement and write it here.

  **A6 measured 2026-12-25** (Galaxy S21, Wi-Fi 6, "X Marks the Treasure!" (free) in English and Farsi, book page, Release build of the reviewed head 5d752d7c2, 4 downloads; before is A1 with progress on).

  | | Before (A1) | After (A6) |
  | --- | --- | --- |
  | total, ms (4 runs) | 10654, 10549, 10747, 11368 | 1703, 1441, 1054, 1343 |
  | book_fetch, ms | about 4100-5200 | 258-734 |
  | audio_fetch per pack, ms | about 2800-3500 | 211-472 |

  Each audio pack now takes about what it takes from the shelf, so the target is met. A 5th, screen-recorded run (1156 ms) showed the book page's ring and percentage stepping 0, 23, 35, 40, 68, 83, then "On the shelf", with no crash.

*Changed while building:* part A was built and reviewed in the cloud.

*iOS, 2026-12-25:* part A is verified on the iPhone simulator, [run 51823557888](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51823557888) (main a62379960, one batch): `ios-two-picture-sizes` PASS (131 s: first-run page on a fresh install, a live-store book downloaded to "On the shelf") and `ios-store-server-errors` PASS (572 s), 0 crash reports. The run was dispatched directly on the workflow, outside the iOS queue, because the shared queue was stuck on batch 95b9b3ca. The earlier failure (run 51806514614) did not happen again; its cause is not proved (a slow simulator is likely). iPad and a physical iPhone were not run.

#### From review

- review read: `reviews/s739a-high.md` findings 3/3 "`CountStage` counts every stage of every `DownloadAsync` run"
- review read: `reviews/s739a-medium.md` findings 1/1 "does not say a store-page tap that joins a run"
- Review 1 (high), 1 important finding (#1: downloads the user did not start were counted): fixed (07810531d). #2 (small, the usage test): the same commit added a test that only a run the user started is counted.
- Check pass (medium), 0 important. #1 (small, the `store_download_time` row): applied in `docs/analytics/events.md`.
- Skipped #3 (`reviews/s739a-high.md`): "manifest check and `PublishFolder`, not just the unpack" - small, so listed and not fixed (only important findings go to the fixer).

### Part B: a dropped download carries on

- [x] B1. The smallest end-to-end step: a book package whose connection drops half-way continues from the bytes on disk. A fixed part name per book, version and size, the `ETag` kept beside it, `Range` with `If-Range`; 206 appends, 200 starts again, 416 or a wrong length deletes and starts again. Tests with a fake server for each answer.
- [x] B2. The same for audio packs. The length check against the listing and the unzip check stay the last word.
- [x] B3. A drop or stall is retried by itself a few times with growing waits before the row shows Try again; coming back online retries at once. The bar keeps its place instead of going back to zero. A refusal (402, 403, 404) is never retried here (`PurchaseLagRetry` keeps its own rule).
- [x] B4. Try again, and the next start of the app, continue from what is on disk. `DeleteLeftoverParts` keeps a part that can be continued; parts of old versions, and parts older than 7 days, are deleted.
- [x] B5. The slow-link switch still works: when the quick package replaces the standard one, the standard part is dropped and never read as quick bytes.
- [x] B6. The `store_download_resume` count, as A5.

  **Part B built 2026-12-25 (cloud, PR #2557, merged 2026-12-25 as 2a3a5b214).** `context7: unavailable, learn.microsoft.com API pages` (`RangeHeaderValue`, `RangeConditionHeaderValue`, `EntityTagHeaderValue.IsWeak`, `ContentRangeHeaderValue`, `Connectivity.ConnectivityChanged`). `ACCESS_NETWORK_STATE` is already in the Android manifest.
  - Logic is in Core `ResumableDownload.cs`: `ResumableDownload.FetchAsync` (part file plus `<part>.meta` with the strong ETag and total; Range + If-Range; 206 appends only when `Content-Range` starts at the part's length with the same total and ETag; 200 starts again; 416, a different ETag or total, and a wrong final length delete the part and start clean; a weak or missing ETag, or an unknown length, writes no sidecar so nothing is ever continued), `ResumeRetry` (waits 2, 5, 10, 20 s then the failure reaches the caller; a back-online signal retries at once; `IsDrop` is false for the grown-up's Cancel, 4xx such as 402/403/404, a package over the cap), `PartFiles` (part names `<book>-v<version>-<standard|high|quick>.part`, `<book>-<lang>-v<n>.part`; keep/delete rule: old random-name parts, over 7 days, another version, or not newer than the installed audio pack are deleted).
  - App: `StoreClient.FetchPackageAsync` takes a `ResumeContext` for book and audio fetches (the book update, the preview and covers do not resume); `RunDownloadAsync` keeps the parts only after a drop or stall (`ResumeRetry.IsDrop`), and deletes them after a finished download, a bad package and the grown-up's Cancel; the retry wait has no row state of its own (changed by review finding #1, below); `DeleteLeftoverParts` keeps a part it can continue; `AudioPackStore` uses a fixed part name, keeps a dropped part that has a sidecar, and its start-up cleanup judges parts instead of deleting all. The slow-link switch (`FetchQuickInsteadAsync`) deletes the standard and high-res parts and fetches the quick package into its own part name.
  - `store_download_resume` (`<file>:<outcome>`, `book`/`audio` and `resumed`/`restarted`/`gave_up`): `UsageEvent.cs`, `UsageCounter.RecordStoreDownloadResume`, `worker/events/{dino,lists}.ts` with `events.test.mjs`, `docs/analytics/events.md`, `site/dino/privacy.html`, `PRIVACY.md`, `STORE.md`. Counted only for a run the store page started (as A5); the outcome is one per file: `resumed` when an attempt finished by continuing, else `restarted` when a part had to be thrown away, `gave_up` when the retries ran out; a download that was never cut counts nothing.
  - Tests: `ResumableDownloadTests`, `ResumeRetryTests`, `StoreDownloadResumeUsageTests` (fake handler for 206, 200, 416, different ETag and total, wrong length, weak ETag, refusal, drop then retry, restart of the app, the quick switch's part never read as standard bytes).
  - *Changed while building:* the part name no longer has a random part, so a part of the old naming is deleted at the next start. The first-books prefetch comment on `DeleteLeftoverParts` was updated. `.claude/test-map.json` lists the three new test classes in `dino-packs`.
  - Files outside the Touches line: `App.xaml.cs` (the app-start sweep call); `FirstBookPrefetch.cs` got a comment only.

  **Review findings 1-3 fixed (942481e23, 584d1af7f; cloud):** the network wait has no row state of its own (no `waitingForStore`, no new words; Cancel ends it at once and deletes the part; `ResumeRetry.RunAsync` lost its `waiting` argument); `PartFiles.SweepBookFolder` runs at app start through `StoreClient.SweepDownloadParts` (over 7 days, other version, no sidecar, old naming; never a running book) and a drop-kept run also deletes sidecar-less parts at its end; a 200 deletes the old part before the new sidecar is written.

  **Part B checked on the Android emulator 2026-12-25** (head 584d1af7f, evidence `reviews/s739b-device`): the first Android compile was OK. A free book cut half-way resumed by itself (1,306,304 bytes kept, count `store_download_resume` `book:resumed`), and so did a second book. The app-start sweep ran with no crash (no stale part was seeded).

#### From review

- review read: `reviews/s739b-high.md` findings 6/6 "A child whose Wi-Fi dropped sees"
- review read: `reviews/s739b-medium.md` findings 3/3 "the running check and the delete are not one step"
- Review 1 (high), 3 important findings, all fixed (942481e23, 584d1af7f): #1, the network wait no longer shows the purchase-check state; #2, the book part folder is swept at app start; #3, a 200 answer deletes the old part before the new sidecar is written.
- Check pass (medium), 0 important.
- Skipped #4 (`reviews/s739b-high.md`): "A flapping link can burn all four retries within seconds" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #5 (`reviews/s739b-high.md`): "background and restore downloads (the ones on weak links the slice cares about) report nothing" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #6 (`reviews/s739b-high.md`): "the pack shows no loading change" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #1 (`reviews/s739b-medium.md`): "the import then fails and the update is tried again at the next check" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #2 (`reviews/s739b-medium.md`): "the running check and the delete are not one step" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #3 (`reviews/s739b-medium.md`): "throws OverflowException for a 10-digit version in a file name" - small, so listed and not fixed (only important findings go to the fixer).

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/StoreClient.cs:1316 `BackOnline` returns on any `ConnectivityChanged` with Internet access, so a flapping link can use up all four retries within seconds (reviews/s739b-high.md #4)
- src/Dino/DinoReader.App/StoreClient.cs:528 Resume counts are recorded only for a run the user started; background and restore downloads report nothing (reviews/s739b-high.md #5)
- src/Dino/DinoReader.App/StoreClient.cs:974 An audio pack shows no loading change during a drop's retry wait of up to 37 s (reviews/s739b-high.md #6)
- src/Dino/DinoReader.Core/ResumableDownload.cs:436 The sweep can delete the running `update-<guid>.part` of a book update or HD upgrade, which then fails and is tried again at the next check (reviews/s739b-medium.md #1)
- src/Dino/DinoReader.App/StoreClient.cs:627 A download that starts between the sweep's running check and its delete loses its part, so that book fails once (reviews/s739b-medium.md #2)
- src/Dino/DinoReader.Core/ResumableDownload.cs:464 A 10-digit version in a part file name makes `int.Parse` throw and the rest of the sweep is skipped (reviews/s739b-medium.md #3)

### Part C: more than one connection (only if the numbers say so)

**Touches, part C:** `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/AudioPackStore.cs` (over 20 lines), `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (under 20 lines), `src/Dino/DinoReader.App/BookUpdater.cs` (under 20 lines), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.Core/StoreDownloadRun.cs` (over 20 lines), `src/Dino/DinoReader.Core/DownloadCancel.cs` (under 20 lines), `src/Dino/DinoReader.Core/SideBySideAudio.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/FirstBookSwitch.cs` (under 20 lines), `src/Dino/DinoReader.Core/FirstBookQuickRun.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/*.cs` (over 20 lines), `.claude/test-map.json` (under 20 lines), `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt` (under 20 lines), `tests/Shared/Shared.Tests/FallbackGuardBaseline.txt` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `.maestro/dino/ios-store-cancel-audio.yaml` (under 20 lines), `.maestro/dino/ios-store-cancel-download.yaml` (under 20 lines), `.maestro/dino/ios-store-cancel-purchase-wait.yaml` (under 20 lines)

- [x] C1. After part A, compare one connection with the book and its audio side by side, and with one file in 2 and 4 ranges: on normal Wi-Fi, on a slow link, and on a link with long delay and lost packets. Write the times here.
  - Measured 2026-12-27 on the free book "X Marks the Treasure!" (book 3.45 MB, English audio 2.42 MB). Median seconds, "book ready / both on disk":

    | Way | Fast link (PC, wired), 7 runs | 2 Mbit/s, 5 runs | 300 ms delay, 2 % lost packets, 11-12 runs |
    |---|---|---|---|
    | One connection, book then audio (today) | 0.37 / 0.72 | 15.6 / 25.9 | 79.9 / 131.9 |
    | Book and audio side by side | 0.35 / 0.43 | 24.2 / 25.7 | 76.0 / 76.0 |
    | Book in 2 ranges, then audio | 0.47 / 0.69 | 15.5 / 25.9 | 36.3 / 88.8 |
    | Book in 4 ranges, then audio | 0.47 / 0.64 | 15.6 / 25.9 | 22.1 / 77.3 |

  - The limits of these numbers: the fast link was wired, not Wi-Fi. The two weak links were simulated in the Android emulator with a test program that sends the app's kind of requests, not the app itself. The PC was 85-100 % busy, and four loops ran at once on the lossy link. Parallel requests used separate connections on Android and Windows. iOS was not measured, nor was HTTP/2 or HTTP/3 on a weak link.
- [x] C2. Build only what is clearly faster on the weak links and no slower on Wi-Fi; otherwise write "not worth it" with the numbers and close the part. Side by side needs the audio store's one-at-a-time gate changed, and the book must still count as downloaded when an audio pack fails.
  - Decided 2026-12-27 from C1, by the session: **build book and audio side by side; do not build ranges.** What the reader waits for is both files. Side by side cuts that from 131.9 to 76.0 s on the lossy link, changes nothing on the 2 Mbit/s link (25.9 and 25.7 s), and is no slower on the fast link (0.72 and 0.43 s). Its price: on the 2 Mbit/s link the book file alone lands later (24.2 s instead of 15.6 s), so a cancel or a dropped audio pack comes before the book more often. Four ranges reach about the same total on the lossy link (77.3 s), but need several part files and resume points per book on top of part B.
  - Built after part D is merged (both change `StoreClient.cs`), as its own pull request.
  - Built in the cloud (batch 1, PR #2666, branch feat/s739c), reviewed, and checked 2026-12-27 on a Samsung S21, the Android emulator, the Windows VM and the iPhone simulator (iPad not run). iPhone simulator flows PASS at 223b61c3d: `ios-store-cancel-download` 425 s (run 52119773748), `ios-store-cancel-audio` 249 s (run 52122204473), `ios-store-cancel-purchase-wait` 1535 s (run 52124483801: the simulator shut down during the first try, the run made a new one and the second try passed).
  - What was built: Core `SideBySideAudio` (when the audio may start, when a pack may publish, how the two ends combine: `BookAccepted` from the book's first body bytes via `SummedProgress.WhenBookStarts`, `Judged` from `SlowLinkWatch`'s new `onDecided` or the end of the watched fetch, `OnShelf`, `AbandonAsync` waits for the audio task); `StoreDownloadRun` starts it after `Prepare`, lands it after the import and abandons it on every other exit (a drop keeps the audio's unfinished part, anything else deletes it). `AudioPackStore.InstallBesideAsync`: download under a new `_downloadGate`, no gate while it waits for the book, publish under `_gate` after a generation check (`DeleteBookAsync` and `RemoveAsync` raise it); a per-pack gate stops one pack downloading twice; `_partsInFlight` keeps `CleanupInterrupted` off a part in flight; the old `InstallAsync` also takes the pack gate and `_downloadGate`, so callers that pass no book task keep today's behaviour. `SummedProgress` shows nothing from the audio until the book has started. `StoreClient` wires it (`InstallPacksBesideAsync`); the stage turns to audio at `RecordImported`. No new event, screen or text. Tests: `SideBySideAudioTests` (19), `AudioPackStoreBesideTests` (10), each mutation-checked (a rule broken once, the test failed, restored).
  - Limits of the build: the stage timings `store_download_time` still time the book fetch alone (`BookFetch` wraps only the book). A watch that is restarted after it judged (the high-res fall-back) does not hold the audio back a second time.
  - Device results, all 2026-12-27, app code of 223b61c3d:
    - S21, live store, Wi-Fi, PASS: on the second free book the book fetch started about 14:18:28.995 and ended 29.236, the audio started 29.150 (during it), the import was done 29.289 and the audio installed 29.824 (after the shelf). The percentage never went back (0, 27, 59, 59, 60, 82, 100). The first book of a fresh install starts its audio only when the book's fetch has ended (it waits for the speed judgement, by design).
    - S21, Cancel during the first steps of a live download (17 ms before any `book_fetch` line was logged): back to Get, no part file, no audio folder. Cancel after the import, with the audio held by the Debug hook `force-pack-failure mode=stall`: the book stays on the shelf, "cancelled, nothing kept", `audio_cancelled`, no part left.
    - Android emulator, slow link, live store, PASS: the Wi-Fi interface was policed to about 1.2 Mbit/s measured (the emulator's own network speed setting had no effect). "first-book download too slow (458743 of 3627047 bytes in 3.0 s), switching to the quick package" at 14:39:00.546, first audio start 14:39:05.613, installed 14:39:18.694.
    - Android emulator flows PASS: `store-cancel-download` 185.6 s, `store-cancel-audio` 98.1 s, `store-cancel-purchase-wait` 87.1 s (no audio line during the purchase wait or before the book's fetch; the store is a pretend one, so the server's real 403 was not exercised).
    - Windows VM, Release MSIX, `dino-store-cancel` PASS: keyboard 0.2 s, mouse 0.4 s, no part file, the next Get puts the book on the shelf (offline test store, no app trace, so an audio pack beside the book was not seen on Windows).

#### From review (part C, batch 1)

- review read: `reviews/s739c-high.md` findings 7/7 "A kept resume part is deleted when a side-by-side install is cancelled"
- review read: `reviews/s739c-medium.md` findings 2/2 "a kept part is not shielded from a first"
- review read: `reviews/s739c-medium2.md` findings 2/2 "so the new comment and the new events.md sentence overstate"
- review read: `reviews/s739c-medium3.md` findings 0/0 "No findings."
- Review 1 (high, 335de9ac): 2 important, both fixed with a test each. #1 a stop while a pack waited for the download gate deleted an earlier kept part (the gate is now taken before the part is registered). #2 a switch to the quick package started the audio beside it on the slow link (the audio now waits until the quick package is whole; a slow verdict that does not drop the download still releases it).
- Review 1, findings #5 and #6, fixed after the review because C2 keeps the analytics events' meaning: `audio_pack_download` `cancelled` is reported only for the grown-up's own Cancel (a book that failed, dropped or was removed reports no end for the pack), and `store_download_ended` `audio_cancelled` is marked exactly when that Cancel stopped or prevented a wanted pack of a book that landed, also before the audio had started (decided in `SideBySideAudio`, mutation-checked). The three `ios-store-cancel-*` flows got their `# run-alone:` marker.
- Check pass (medium, 5479b09f3), 0 important.
- Third check pass (medium, over the one added test class in `.claude/test-map.json`, `reviews/s739c-medium3.md`), 0 findings.
- Second check pass (medium, over the counting fix for #5 and #6), 0 important. #1 (small): only its `docs/analytics/events.md` sentence was corrected; the code and its comment are unchanged.
- Skipped #3 (`reviews/s739c-high.md`): "for as long as a beside download runs, which delays the publish" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #4 (`reviews/s739c-high.md`): "an attempt that stays 3 s or more before failing" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #7 (`reviews/s739c-high.md`): "the bar sits still for 1 to 3 s and then goes back once" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #1 (`reviews/s739c-medium.md`): "No shipped path loses a usable part" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #2 (`reviews/s739c-medium.md`): "a later edit that adds a throwing statement there would leak the gate" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #1 (`reviews/s739c-medium2.md`): "The events behaviour on these paths is unchanged from before the fix" - small, so the code is not fixed (only important findings go to the fixer).
- Skipped #2 (`reviews/s739c-medium2.md`): "every listed pack is counted, installed or not" - small, so listed and not fixed (only important findings go to the fixer).

#### Small review findings (not fixed, part C)

- `AudioPackStore.InstallHoldingGatesAsync` holds `_gate` while it queues on `_downloadGate`, so a full install of another pack can delay a publish, a delete or a remove by one download (no deadlock).
- `SideBySideAudio` judgement is one-shot per run but the watch is made per attempt: a failed attempt that ran 3 s or more (a slow purchase-lag 403) can release the audio early during the retry.
- `SummedProgress.ResetBook` is swallowed by the new guard while the audio has bytes: the bar sits still for a moment, then goes back once.
- `AudioPackStore.BesideGatedAsync` registers the part only after the gate wait, so a kept part that is already too old or out of date can be cleaned up in that wait (one that can continue never is): not fixed, small (reviews/s739c-medium.md #1)
- `AudioPackStore.BesideGatedAsync` takes the download gate one line before the `try` that releases it; nothing can throw there today: not fixed, small (reviews/s739c-medium.md #2)
- `AudioPackStore.InstallCoreAsync` (`AudioPackStore.cs:1148`, the path not beside a book) still counts a stop nobody pressed Cancel for, such as leaving a preview or a shelf restart, as `audio_pack_download` `cancelled`, and its comment there says the only stop is the grown-up's Cancel: not fixed, small (reviews/s739c-medium2.md #1)
- `SideBySideAudio` (`SideBySideAudio.cs:89`) can end a run as `audio_cancelled` although the Cancel took no sound away, when the wanted pack was already installed: not fixed, small (reviews/s739c-medium2.md #2)

#### Not yet verified (part C)

- [session] C2 on Windows: a live book with its audio side by side was not seen (it compiled, and one test-store download was done).
- [session] C2 with a paid book: the server's real 403 right after a purchase was not exercised; no audio request should arrive before the book's own 200.
- [session] C2 on iOS: an audio pack starting during a live book's download was not timed there (the three simulator flows use the pretend store).

### Part D: Cancel during a book download

**Touches, part D:** `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (over 20 lines), `src/Dino/DinoReader.App/FirstBookPrefetch.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.FirstBooks.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoreDownloadRun.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/*.cs` (over 20 lines), `.claude/test-map.json` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `PRIVACY.md` (under 20 lines), `STORE.md` (under 20 lines), `src/Dino/DinoReader.Core/DownloadCancel.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/ResumableDownload.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/TestStore.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.App/BackgroundBooks.Arrivals.cs` (under 20 lines)

**Waits for:** B (its Cancel covers B's retry waits and part files; B is merged)

**Owner's decision, 2026-12-25.** Asked "should book downloads show a Cancel button?", explained just before as "including while it waits for the connection (up to about 37 seconds)", the owner answered "yes it should". Everything else in this part was decided by the planning session, not by the owner.

**Today (read on `origin/main`, 2a3a5b214).**

- The download display with a button to act on is the store's book page: ring, percentage and `BookCancelWait` (`StorePage.xaml`, AutomationId `StoreRowCancelWait`), an underlined "Cancel" (`Common_Cancel`, 15 pt, `BrandEdge`), visible only while `row.IsWaitingForStore` (`DrawBookMain`). A store card (`StoreCardView`) shows the percentage only.
- That Cancel calls `StoreRow.CancelDownload`: it trips the run's token (`DownloadCancelSlot`), shows a bare ellipsis until the run has really ended, then the row goes back to On the shelf or to what the plan says (Get or Buy), with no error (`ShowDownloadResultAsync`).
- The same token already cancels a running download: the fetches, B's retry wait (`ResumeRetry`) and the audio install all observe it. The book's parts are deleted (`RunDownloadAsync`, `keepParts` false) and so are the audio part and its sidecar (`AudioPackStore`). A cancel after the book was imported ends as Done: the book stays and only the audio stops (`StoreDownloadRun`).
- One gap: `StoreClient.DownloadAsync` joins a run already in flight for that book (the first-books prefetch, a restore), and a joiner's token does not stop that run.

**Design.** No mock in `docs/design/` draws a Cancel on a store book's download (no file in the 2026-12-14 store screens has a ring or a downloading state; the 2026-11-15 ring has no Cancel; the Cancel in Batch 37 is for a voice pack, and in Batch 47 and the 2026-11-08 setup for full-page waits). So the existing purchase-wait Cancel's look, place and word are reused, with no new text in any language.

**Decided by the planning session.** Cancel is on the book page only, for the whole time the row is downloading (book, audio, purchase wait, network wait); cards stay as they are, and the book page is where a card's book is cancelled. It asks no confirmation. A cancel during the audio keeps the book, as today; the missing audio comes later by the existing book check. Get starts again from zero. The restore-from-backup wait keeps no Cancel (Slice 143).

- [x] D1. Smallest step: the book page shows Cancel whenever the row is downloading and not already cancelling, and a tap ends the download through `CancelDownload`. It is a real press target like the page's other buttons (at least 44 high, reachable by keyboard, TalkBack and VoiceOver, also with the spoken description on `BookDownloading`), with the same look. The visibility rule is in Core with a test. A tap on a downloading card still opens its book page (check it).
- [x] D2. A Cancel also stops a run the page joined: the in-flight entry has its own cancel source. Whoever started the run gets Cancelled, and the first-books prefetch does not start that book again by itself in this launch. Tests for a joined run cancelled from the joiner.
- [x] D3. Tests for the three moments: mid-book, mid-audio and during the retry wait. Each ends at once, leaves no `.part` or sidecar, shows no error and counts no fallback; the next Get downloads the whole file and finishes.
- [x] D4. The three analytics events, each with a test that it fires once with its fields (`network_wait` comes from the retry wait in `StoreClient`, with no new row state), the Worker rules and their test, `events.md`, the privacy page, `PRIVACY.md` and `STORE.md`. The Worker rules are live before an app version sends them (A5's release order).
- [x] D5. A Debug hook that holds a book download mid-way or in the retry wait, so a flow can tap Cancel (start from `test-store mode=stall`).
  - **Commands (Debug only, `#if DEBUG` / `DINO_TEST_BOOKS`, none in a Release build; Android broadcast and iOS URL alike):** mid-book: `test-store mode=stall` (existing, 30 s per chunk). Retry wait: `test-store mode=retrywait` (new `TestStoreMode.RetryWait`, `TestStore.cs`): every book fetch drops at once and sits in the real `ResumeRetry` waits (2, 5, 10, 20 s, about 37 s in all, or until the phone is back online), then the row shows Try again. Audio: `test-store mode=rich` (a paid test book, main language `en`) and then `force-pack-failure mode=stall` (existing, Slice 320), because the Get's own run fetches the main language's pack only and `mode=ok` lists a Swedish pack only: the book lands, its audio pack hangs until Cancel. Tap `StoreRowCancelWait` on the book page. Outcome logs: `HOOK test-store ok retrywait`. Documented in `Testing/CLAUDE.md`.
  - Built here: D1 to D5 code, Core tests (`DownloadCancel*`), Worker rules and test. Not built here: the MAUI app project (Android, iOS, Windows heads), so `StorePage.xaml`, `StorePage.BookPage.cs`, `StoreClient.cs`, `FirstBookPrefetch.cs`, `TestStore.cs`, `UsageCounter.cs` were written in the cloud and not compiled there.
- [x] D6. Android: on the emulator, cancel mid-download and with the connection off, then Get again with the connection on.
  - Android emulator, 2026-12-27, Debug build key f9d1b414561d, from the pushed head 546982229 (the flow text is 07a8fb0ea). The network wait was made with D5's hook, not by turning the connection off.
  - `store-cancel-download` PASS (210.8 s): `download_cancel_tapped` with `detail=book` and `detail=network_wait` logged, each followed by `store_download_ended detail=cancelled`; Get again ended `done`; `cache/store-downloads` held no file.
  - `store-cancel-purchase-wait` PASS (130.4 s): `detail=purchase_wait`, cancelled, later done.
  - `store-cancel-audio`: the first run FAILED from a fault in the test flow (it held the Swedish pack, a side language, which runs as a separate job); fixed with `test-store mode=rich`. The rerun PASSED (120.4 s): `detail=audio` at 09:29:31.640, "en v1: cancelled, nothing kept", `store_download_ended detail=audio_cancelled`, the book on the shelf, no second fetch of the pack after the tap.
- [x] D7. iOS: the same on the iPhone simulator with D5's hook, and VoiceOver reaches Cancel.
  - iPhone simulator, 2026-12-27, all three PASS: `ios-store-cancel-download` (355 s, `download_cancel_tapped` with `detail=book` and `detail=network_wait`, [run 52087573701](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52087573701)); `ios-store-cancel-audio` (365 s, `detail=audio`, "cancelled, nothing kept", [run 52090931404](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52090931404)); `ios-store-cancel-purchase-wait` (401 s, [run 52093559316](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52093559316)).
  - The flows find Cancel by its accessible name; VoiceOver itself was not run (*Not yet verified*).
- [x] D8. Windows: the same in the desktop VM with D5's hook, by mouse and by keyboard.
  - Hyper-V VM, Release MSIX, check `dino-store-cancel`: PASS. Keyboard: Cancel reached with 2 Tabs, ended in 0.7 s, no part file. Mouse, in the retry pauses: ended in 0.9 s, no part file, nothing fetched in the 45 s after. The next press put the book on the shelf.

*Checks, part D:* `DownloadCancel*` 25/25, and the Worker events test and typecheck (cloud); `StoreFakeRequestPlan*` with `DownloadCancel*` 31/31; guard tests 77/77; `lint-flows` 331 flows, 0 findings. Full suite on 3245af1d9, 2026-12-27: every group passed except one test in `scripts-node`, `test-map-copy` (the branch held an older `test-map.mjs` than `main`); after merging `main` (ae15e2293) that test passes.

*Found while checking:* the audio for the other story languages runs as its own queue job after the book and has no Cancel on the book page. Cancel covers the row's own run (the book plus the main-language audio).

#### From review

- review read: `reviews/s739-high.md` findings 8/8 "A Cancel on a book whose queue job started before the page's ride existed"
- review read: `reviews/s739-medium.md` findings 3/3 "ends whatever ride is registered for the book"
- review read: `reviews/s739-hooks-medium.md` findings 4/4 "the retrywait phase taps Cancel the moment the button shows"
- review read: `reviews/s739-audio-flow-medium.md` findings 2/2 "code comments still say to use"
- Review 1 (high), 1 important finding (#1: a Cancel could leave the store row stuck on the cancelling ring): fixed (d0aa24f37).
- Check pass (medium) over that fix, 1 important finding (#1: a Get just after a Cancel could have its new ride ended as cancelled): fixed (8f8ca865b).
- The hooks review and the audio-flow review (both medium): 0 important.
- Skipped #2 (`reviews/s739-high.md`): "is still joined while it unwinds" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #3 (`reviews/s739-high.md`): "belongs to the page, not to one book's download" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #4 (`reviews/s739-high.md`): "with Cancelled although the book landed" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #5 (`reviews/s739-high.md`): "so a Cancel pressed then is counted as stage" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #6 (`reviews/s739-high.md`): "disappears after a press only by accident" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #7 (`reviews/s739-high.md`): "can add native padding or a pressed state of its own" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #8 (`reviews/s739-high.md`): "none checks part-file cleanup or a second Get" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #2 (`reviews/s739-medium.md`): "The note is cleared only by a user-started" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #3 (`reviews/s739-medium.md`): "only matches source text" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #1 (`reviews/s739-hooks-medium.md`): "taps Cancel the moment the button shows" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #2 (`reviews/s739-hooks-medium.md`): "list fewer log markers than their Android twins" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #3 (`reviews/s739-hooks-medium.md`): "overriding whatever mode was set before" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #4 (`reviews/s739-hooks-medium.md`): "nothing shows that the download stood in a retry pause" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #1 (`reviews/s739-audio-flow-medium.md`): "code comments still say to use" - small, so listed and not fixed (only important findings go to the fixer).
- Skipped #2 (`reviews/s739-audio-flow-medium.md`): "without saying how one becomes paid" - small, so listed and not fixed (only important findings go to the fixer).

#### Small review findings (not fixed)

- src/Dino/DinoReader.Core/DownloadCancel.cs:143 A run stopped through its starter's token is still joined while it unwinds, so the joiner gets a Cancelled it did not ask for: not fixed, small (reviews/s739-high.md #2)
- src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:199 `download_cancel_shown` can be missed when the page moves from one downloading book to another: not fixed, small (reviews/s739-high.md #3)
- src/Dino/DinoReader.App/FirstBookPrefetch.cs:388 A Cancel during the audio loses the `store_download` count for a book that is on the shelf: not fixed, small (reviews/s739-high.md #4)
- src/Dino/DinoReader.App/StoreClient.cs:695 A Cancel on a run with no pack to fetch can be counted as stage `audio`: not fixed, small (reviews/s739-high.md #5)
- src/Dino/DinoReader.App/StorePage.xaml.cs:231 `IsCancelling` has no change notification, so Cancel hides only because other properties are raised: not fixed, small (reviews/s739-high.md #6)
- src/Dino/DinoReader.App/StorePage.xaml:477 Cancel is now a `Button` with no underline, unlike the old look: not fixed, small (reviews/s739-high.md #7)
- tests/Dino/DinoReader.Tests/DownloadCancelTests.cs:74 No test checks part-file cleanup or a second Get, and the wiring tests only read source text: not fixed, small (reviews/s739-high.md #8)
- src/Dino/DinoReader.App/FirstBookPrefetch.cs:341 The "cancelled by user" note stays set after a re-queue nobody tapped for: not fixed, small (reviews/s739-medium.md #2)
- tests/Dino/DinoReader.Tests/DownloadCancelUsageTests.cs:76 The ride test only matches source text, so it cannot catch the race: not fixed, small (reviews/s739-medium.md #3)
- .maestro/dino/ios-store-cancel-download.yaml:134 The retry-wait Cancel can be tapped before the first retry pause: not fixed, small (reviews/s739-hooks-medium.md #1)
- .maestro/dino/ios-store-cancel-download.yaml:7 The three iOS flows list fewer log markers than the Android ones: not fixed, small (reviews/s739-hooks-medium.md #2)
- src/Dino/DinoReader.App/Testing/StoreFakeHook.cs:23 A store-fake request without `downloads=` sets the test store mode to Ok: not fixed, small (reviews/s739-hooks-medium.md #3)
- tools/desktop-vm/checks/dino-store-cancel.ps1:173 Nothing shows that the mouse Cancel happened during a retry pause: not fixed, small (reviews/s739-hooks-medium.md #4)
- src/Dino/DinoReader.App/Testing/TestStore.cs:29 This comment and `DinoTestCommands.FirstBooks.cs:10` still say `test-store mode=ok` for Cancel during the audio: not fixed, small (reviews/s739-audio-flow-medium.md #1)
- src/Dino/DinoReader.App/Testing/CLAUDE.md:6 The audio-cancel recipe leaves out the `fake-purchases` step: not fixed, small (reviews/s739-audio-flow-medium.md #2)

**Verification, part D.** `node .github/scripts/test-map.mjs run`, then on each platform (D6-D8):

1. Cancel mid-download: the row goes back to Get (or Buy), no error, no part file left.
2. Cancel during the network wait (connection off, or D5's hook): it ends at once, not after the wait, and no retry follows when the connection returns.
3. Get again after each: the download starts from 0% and ends "On the shelf".
4. Cancel during the audio: the book is on the shelf without that audio.
5. The purchase-wait Cancel behaves as before.

## Verification

- `node .github/scripts/test-map.mjs run`.
- Part A: the owner's case (one book, English and Farsi, book page, fast Wi-Fi, Android) before and after, in A1 and A6. Target: each audio pack about as fast as when it is fetched from the shelf.
- Part B, on the Android emulator and the iPhone simulator: turn the connection off half-way through a book and through an audio pack, turn it on again, and see the download finish without the bar going back to zero; the Worker's answer is 206. The same after killing the app. Once with a free book and once with a paid one.
- The flow `high-res-limited-then-wifi` still passes. No flow on `main` covers the first book's slow-link switch any more (`first-book-slow-link` is gone), so B5 needs a unit test.
- Moved 2026-12-25 to a *Watch* line in `plan.md` *Outstanding work* (not part of closing this slice): after release, `store_download_time` and `store_download_resume` by country, with Iran and Afghanistan looked at on their own.

#### Not yet verified

- [phone] Part B: an audio pack cut half-way and then continued was not reached in the 10-minute cap; unit tests only.
- [phone] Part B: force-stop the app half-way through a download, then see it continue.
- [session] Part B: Cancel during a network wait was not run, because no button showed it then. The owner answered 2026-12-25 that book downloads should have one (part D), which checks it.
- [session] Part B with a paid book: no debug hook gives a paid entitlement over real HTTP.
- [phone] Part B: the flow `high-res-limited-then-wifi` was not run.
- [phone] Part B: `BackOnline` (`Connectivity.ConnectivityChanged` subscribed from a thread-pool thread) was not checked on its own, on Android, iOS or Windows.
- [ios] Part B: the cut-and-resume was not run on the iPhone simulator (no hook cuts its network). The flows `ios-store-server-errors` (#11, run 51836916099, 321 s) and `ios-store-payment-required` (#12, run 51843587105, 646 s) on 584d1af7f both PASSED 2026-12-25 (read in `ios-queue.json`).
- [windows] Part B was not run in the desktop VM.
- [phone] The store card's ring on the Store home during a download (part A): not seen on a device, the download is too short to catch.
- [windows] Part A in the desktop VM (5d752d7c2): launch and onboarding passed, onboarding got its 2 books through the changed download path, no errors in the event log. The `dino-store` check stopped before any store download ("no book in All books has both a free preview and cards in its 'If you like this one' row"), so the book page's download, ring and Buy are not verified on Windows; not run on origin/main. Evidence: `reviews/s739a-dino-store`.
- [ios] Part A on iPad: not run (the iPhone simulator passed, run 51823557888).
- [phone] Part D: the VoiceOver reading order on iPhone.
- [phone] Part D: "starts again from 0%" was not seen on screen, on any platform.
- [cloud] Part D: the part file after a Cancel on iOS.
- [session] Part D on Windows: Cancel during the audio and during the purchase wait (their hooks are Debug only).
- [session] Part D on Windows: the network-wait stage (a Release build logs no usage lines, so no trace proves it).
- [phone] Part D on Android: the network wait was proven with the hook, not with a real connection turned off.

#### Small review findings (not fixed)

- 1 line, moved to docs/plan/small-findings.md

## Review

Part D. The findings files are under `D:/ReadTheStupidText-worktrees/reviews/`; parts A and B are recorded in their *From review* blocks above.

- `D:/ReadTheStupidText-worktrees/reviews/s739-high.md`
- `D:/ReadTheStupidText-worktrees/reviews/s739-medium.md`
- `D:/ReadTheStupidText-worktrees/reviews/s739-hooks-medium.md`
- `D:/ReadTheStupidText-worktrees/reviews/s739-audio-flow-medium.md`
- `D:/ReadTheStupidText-worktrees/reviews/s739-merge-medium.md` (the files the merge of `main` combined)
