### Slice 672 — Dino: name the 700 to 1600 ms main-thread stalls on the Store page and after a background return, in a Release build
**Product:** Dino

*In progress: built 2026-12-22 (finer timing spans), measured in a Release build on the CI iOS simulator (run 51196275501), merged as PR #2372 (383433721). Items 1 and 3 done; open: item 2 (fix the first Store opening's cost).*

**Unparked 2026-12-22.** Owner, about 21:05Z: "unpark 672". A session may start it again. It goes on from `feat/s672` (draft PR #2372), not from scratch.

**Was parked 2026-12-22, 16:46Z to 21:10Z.** Owner, about Slices 654 and 672: "If by 16.45 they were still running, park them." Its session was still running at 16:45Z and was stopped at 16:46Z. Unfinished work is saved on `feat/s672` (draft PR #2372, 4 commits, all pushed, nothing uncommitted): the finer timing spans are built, reviewed and their findings fixed, and the S21 subscription flow passed. What it lacked: a passing iOS simulator measuring run. The runs failed in turn on a Release build error (fixed), on a dispatch without the measuring flow, and on the flow's own tap unticking the pre-ticked book (fixed in the last commit); the last two runs got no macOS runner from GitHub. At 16:44Z the session had decided to merge the measuring code and leave items 2 and 3 open; that merge did not happen.

*Plan-cleanup check 2026-12-21: keep open. No waits and no outside events. Read on origin/main: `git grep DidBecomeActive -- src/Dino` finds nothing, so the finer spans of item 1 are not built; `MainThreadSpans` is used in StorePage (9 hits) and GalleryPage (24), so the base spans exist. All three items are own work and still open.*

*Plan-cleanup check 2026-12-23: keep open. Read on origin/main (f79253957): PR #2372 is merged (2026-12-23T00:58:54Z, 383433721); run 51196275501 is `success` on 8fe2ae184; the spans are in `Testing/StallSpanProbe.cs` and `ApplyTab.HostContent` in `GalleryPage.xaml.cs`; `reviews/672-s21-big-shelf.logcat.txt` exists. Items 1 and 3 done. Item 2 is decided by its own text ("If it is code of ours, fix it"): the first Store opening is our code, so the fix is the next step and no owner answer is needed.*

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/MainThreadSpans.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines)

**Why.** Slice 606 could not name or fix two iOS stalls (run 49853555216): a, 782 ms with the Store on top at a lapse (`other` 771, in `StorePage` drawing), and b, 1100 to 1300 ms after a return from the background (no span of ours). A no-flip baseline shows 1621 ms for the same background return, so the subscription change does not cause them. On the Debug CI simulator they are inflated; on the S21 they were under 500 ms (part 2).

**Work.**
- [x] 1. In a Release build on a real iPhone or a Release simulator build, add finer spans: `UIApplication.DidBecomeActive` to the first idle run-loop tick, `StorePage` handler creation and attach on a background return, `StorePage` row drawing.
- [ ] 2. Read where the time is. If it is code of ours, fix it; if it is UIKit's own work, record the number and close.
  - Settled: stall b (return from the background) is not our code and is under 500 ms in a Release build (recorded, closed). Stall a (the Store page): the first Store opening spends 594 ms in our `ApplyTab.HostContent` and 72 ms in `StorePage.Build` on the CI simulator (code of ours, one time per app start); the later 1.1 to 1.2 s Store stalls are unnamed time of the same size as the simulator's unnamed stalls elsewhere. ~~Whether to fix the first-opening cost is not decided yet (asked 2026-12-22; no answer recorded yet). Left open for that reason.~~ Replaced 2026-12-23 (plan cleanup): item 2 itself says to fix code of ours, so this is decided.
  - Left: cut the first Store opening's cost (`ApplyTab.HostContent` first, then `StorePage.Build`), measure it again with the same Release simulator flow and on the S21, and record the numbers. The later unnamed Store stalls are only recorded.
- [x] 3. The simulator job's verdict still passes; S21 `subscription` flow stays under 500 ms.
  - Simulator half: the Debug simulator job (`dinoreader-ios` check on PR #2372, run 51135121965) succeeded 2026-12-22 18:23Z on commit 487d9b348, before the merge of main.
  - S21 half: `subscription-big-shelf` (where Slice 648d moved the stall readings) passed on the S21 on 2026-12-22 about 12:05Z, Debug build of 3b900c7f3: the worst stall after each of the 7 subscription steps was 454, 208, 100, 79, 191, 150 and 103 ms, all under 500. The 454 is `since=lapse-store-on-top`, with `ApplyTab.HostContent:194x1` in it (594 on the CI simulator). The app code has not changed since that build (later commits: a doc comment, the measuring flow, the merge of main). `subscription.yaml` itself was not run (it does not fit the 10-minute cap). Evidence: `reviews/672-s21-big-shelf.logcat.txt`.

**Measured 2026-12-22 (run 51196275501).** Run 51196275501 of `dinoreader-ios-sim.yml` (started 23:19Z, runner from 23:25Z, success about 23:50Z) on commit 8fe2ae184, inputs `flow=.maestro/dino/ios-release-stall-spans.yaml` and `release_spans=true`: a Release build with the stall spans on the CI iOS simulator. The flow ran to the end: first run, the real grown-up gate, the Store tab, then twice Home, back to the app, gate, Store tab. Earlier attempts the same day: 51078011631 (failed in onboarding, fixed by b32c3404a), 51078020940 (dispatched with the default Debug flow by mistake, measured nothing), 51108235473 and 51108243142 (no runner, cancelled after 15 min), 51185889625 (stopped at the gate because the shared gate helper reads the Android sum text; fixed by 8fe2ae184 with `helpers/pass-grown-up-gate-ios.yaml`).
- Stall b, return from the background: `[Main] active-to-idle ms=73` and `ms=62` on the two returns (927 on the first launch). The only stall after each return is `stall ms=343 spans=SyncTabViews:0x1 other=343` and `stall ms=331 spans=SyncTabViews:0x1 other=331`: no code of ours inside it. So the 1100 to 1300 ms quoted in Why is not there in a Release build: under 500 ms, and not in our code.
- Stall a, the Store page: the first opening is one fully named stall, `stall ms=913 spans=ApplyTab.HostContent:594x1,UIKit.Layout.ApplyTabShape:190x1,StorePage.Build:72x1,UIKit.Commit.ApplyTabShape:24x1,ApplyShelfBanners:21x1,RenderStore.Home:12x2,UIKit.Commit.RenderStore:12x1,StorePage.Arrange:8x2 other=0`. It is followed by `stall ms=604 spans=RenderStore.Home:232x1,UIKit.Layout.RenderStore:81x1,... other=280` and `stall ms=1195 spans=UIKit.Layout.ApplyTabShape:47x1,ApplyTab.HostVisible:41x1,... other=1098` (our spans under 100 ms together). A later Store opening (trace line 59) is `stall ms=1192 spans=StorePage.Arrange:5x2,StorePage.Measure:0x1 other=1187`.
- Context: the same trace has unnamed stalls `stall ms=1327 spans=- other=1327` (line 8) and `stall ms=1365 spans=- other=1365` (line 12) during the first run, before the Store was opened, so about 1.3 s of unnamed main-thread time also happens on this CI simulator with no Store code involved.

**Android and iOS.** Shared code; a number on both.

resume: the measuring build is merged (PR #2372); left: item 2 only (fix the first Store opening's cost and measure again; no owner answer needed).

#### From review
- Skipped #3 (`reviews/s672-high.md`): "A release_spans run reports "The trace ran: no slow page." although page watching is compiled out of Release." - small, not promoted
- Skipped #4 (`reviews/s672-high.md`): "A measuring run passes this step when the app data container cannot be read." - small, not promoted
- Skipped #5 (`reviews/s672-high.md`): "release_spans=true is accepted with the default flow, which needs test hooks a Release build lacks." - small, not promoted
- Skipped #6 (`reviews/s672-high.md`): "An Android measuring build still includes google-services.json." - small, not promoted (a non-Debug Android build with DinoStallSpans is now refused by the finding 2 fix)
- Skipped #7 (`reviews/s672-high.md`): "Comments still say Debug only for code that now compiles into the Release measuring build." - small, not promoted
- Skipped #2 (`reviews/s672-gate-ios-medium-2.md`): "The sum regex /[0-9]+/g sums every number in the copied text, not exactly two (fork finding 3)." - small, not promoted
- Skipped #3 (`reviews/s672-gate-ios-medium-2.md`): "The hold-step wait and question regex are English-only (fork finding 2)." - small, not promoted
