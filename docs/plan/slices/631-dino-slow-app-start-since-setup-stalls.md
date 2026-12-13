### Slice 631 — Dino: the slow app start (`since=setup` stalls), Android and iOS
**Product:** Dino

*Built, merged as PR #1968 (eba69e0) and #1974 (698ce26); the iOS numbers and two more S21 Release cold starts are open in `docs/plan/unverified.md`. Planned 2026-12-12 (split out of Slice 606 item e by the plan-cleanup check; number given by the index pass).*

**Why.** The stall meter's first window, `since=setup`, holds 802 to 844 ms on the S21 and 1467 to 3153 ms on the iOS simulator (Slice 606 part 2 runs 48975203048, 48984648876, 48989165724, 48995373224; Debug builds). `CreateWindow` is only 103 to 153 ms of it; the rest is platform window, handler and first-layout work that no span of ours names. Split out of Slice 606 item e.

**Touches:** `src/Dino/DinoReader.App/App.xaml.cs`, `src/Dino/DinoReader.App/MauiProgram.cs`, `src/Dino/DinoReader.App/Testing/**`

**Work.**
- [x] 1. Finer Debug-only spans: handler creation of the first page, Android activity creation, iOS scene connect, first layout. Start the meter before `CreateMauiApp` returns so the app object's build shows.
- [x] 2. Measure on a Release build (S21 and an iOS device or simulator), since Debug on a CI simulator inflates it. *(S21 done 2026-12-12; the iOS simulator or device part is not done, see Not yet verified.)*
- [x] 3. Fix what the spans name, or record that it is the platform's own cost, with the Release numbers. *(Android: recorded, no code fix; iOS still open.)*

**Verification.** `since=setup` before and after on both platforms.

*Findings (items 2 and 3)* (S21 R3CR30FQT0V, Android, 2026-12-12; Debug arm64 build of this branch, cache key 320f3cbfc283, 3 cold starts by force-stop + `am start -W`; raw lines `D:/ReadTheStupidText-worktrees/reviews/631-items23-cold-debug.log`, script `D:/ReadTheStupidText-worktrees/reviews/631-coldstart.sh`):
- Per mark `at=` ms (delta), runs 1/2/3: CreateMauiApp.Begin 579/426/437 (35/18/17); BuilderConfigured 817/627/633 (238/201/196); Built 857/665/674 (40/38/41); End 947/726/731 (90/61/57); Activity.OnCreate 1134/901/898 (187/175/167); CreateWindow.PageBuilt 1347/1113/1107 (213/212/209); FirstPage.HandlerCreated 1733/1485/1420 (386/372/313); Window.Created 2126/1861/1792 (393/376/372); OnPostCreate, Window.Activated, OnResume within 2132-2136 / 1868-1872 / 1799-1803 (deltas 1-7); FirstPage.FirstLayout 2351/2079/2048 (215/207/245).
- `[Main] worst stall since=setup`: 1020 / 991 / 909 ms; spans `CreateWindow` 157/144/142, `GalleryPage.Build` 65/66/65, `SyncTabViews` 0, `other` 798/781/702. An earlier stall inside `CreateMauiApp`: 416 / 321 / 312 ms (`CreateMauiApp.Build` span only 37-39, `other` 274-377).
- Debug `am start -W` TotalTime 2418 / 2114 / 2103 ms (WaitTime 2423 / 2117 / 2109).
- Release (Play install 1.139.1, `uk.sirous.dinoreader`, not running before, `LaunchState: COLD`): `am start -W` TotalTime 1062 ms, WaitTime 1065 ms, ONE run (a store install is never force-stopped, so no second cold start). Release has no `[Start]` or `[Main]` lines (Debug only); `am start -W` is the only Release equivalent, and it ends at the first frame, so it brackets the whole `since=setup` window. A different version from the Debug build.
- Reading: of the ~1 s setup stall our own spans name only `CreateWindow` (~145 ms) and `GalleryPage.Build` (~65 ms), about 20 percent; `other` (700-800 ms) is platform handler, view and first-layout work (HandlerCreated to Window.Created is ~375 ms with no span of ours inside it). Debug is about 2x Release to first frame (2.1-2.4 s against 1.06 s), so the Debug stall overstates what users see. No span names a safe fix in our code, so no app code changed: on Android the stall is recorded as the platform's own cost.
- Not done: iOS (simulator or device) numbers, and more than one Release cold start.

*Changed while building (item 1):*
- New `src/Dino/DinoReader.App/Testing/StartupMarks.cs` writes `[Start] <name> at=<ms> delta=<ms>` lines through `LayoutPassTrace`, Debug only.
- `MainThreadStallTrace.Start` is now the first call in `CreateMauiApp` on Android and iOS (Windows keeps its later start from the big-shelf hook). A `CreateMauiApp.Build` span wraps `builder.Build()` on Android and iOS only.
- Lifecycle marks: Android `OnCreate`, `OnPostCreate`, `OnResume`; iOS `SceneWillConnect`, `SceneOnActivated`. `App.xaml.cs` marks `Window.Created`, `Window.Activated`, `FirstPage.HandlerCreated` and `FirstPage.FirstLayout`.
- `LayoutPassTrace` holds lines written before the first `Attach` and writes them after its started line, so a `layout-trace.log` that exists still means the trace ran.
- Deviation from the item text: no `FirstPage.Loaded` mark, because `LifecycleSubscriptionTests` keeps `Loaded` subscriptions off iOS.
- Known limit, to check against the device lines: `WatchFirstPage` is given the `NavigationPage` (`App.xaml.cs:81`), not the gallery page, so `FirstPage.*` can fire earlier than the gallery's own first layout; a small `FirstPage.FirstLayout` delta does not by itself clear page build as the cause.
- The marks and the `[Main]` stall lines exist only in Debug builds. Release timing needs the stall numbers from a Release path if one exists; otherwise item 3 records Debug against Release in its findings.

*From review:* (findings files outside the repo: `D:/ReadTheStupidText-worktrees/reviews/`)
- review read: `reviews/631-high.md` findings 6/6 "Stall timer now starts first in CreateMauiApp; main-thread posting may throw on Windows Debug."
- review read: `reviews/631-medium.md` findings 5/5 "Lines written before the first Attach pile up in `Held`; the file appears only at the first Attach."
- review read: `reviews/631-medium2.md` findings 4/4 "StartFile clears Held even when the first write failed."
- review read: `reviews/631-medium3.md` findings 4/4 "The class doc says `at=` counts ms since the process started and that the marks are the same on both platforms."
- Applied after CI: the iOS compile check failed once on CA1416 (`Process.StartTime` is not available on iOS). `StartupMarks.ProcessAge()` now returns 0 under an `OperatingSystem.IsIOS()` guard, so on iOS `at=` counts from the class load. iOS was compiled locally with `net11.0-ios` after the fix.
- Applied high #1: the early `MainThreadStallTrace.Start` is under `#if ANDROID || IOS`; Windows keeps the late start. Applied medium #5 the same way (the `CreateMauiApp.Build` span is Android and iOS only).
- Applied high #2: `LayoutPassTrace` holds pre-Attach lines until `StartFile`, which writes the started line first, so the file's existence still proves the trace ran.
- Skipped #3 (`reviews/631-high.md`): "OnResume / SceneOnActivated (and Window.Activated in StartupMarks.cs:59) are marked on every foreground, not only cold start." - Debug-only log wording; a reader takes the first `[Start]` line per name for a cold start, no effect on the app.
- Skipped #4 (`reviews/631-high.md`): "WatchFirstPage runs on every CreateWindow, so a recreated activity adds handlers and new latches" - Debug-only; a second set of `FirstPage.*` lines after a recreation is readable as such and does no harm to the app.
- Skipped #5 (`reviews/631-high.md`): "Flush writes pending lines after releasing the lock while Mark can already write directly, so lines can land out of order" - Debug-only log ordering; each line carries `at=`, so a reader sorts on it.
- Skipped #6 (`reviews/631-high.md`): "`at=` is approximate and may be 0-based on iOS." - Debug-only; deltas between marks stay exact, and the stall lines are what the comparison uses.
- Skipped #1 (`reviews/631-medium.md`): "Lines written before the first Attach pile up in `Held`; the file appears only at the first Attach." - the hold is the fix for high #2 (the file must not exist before the trace starts); a launch that never reaches a page is a failure the lack of a file shows; no cap needed for a Debug log of a few lines.
- Skipped #2 (`reviews/631-medium.md`): "`_attached` is set before the first write; if that write fails the exception is swallowed" - Debug-only; a failed first write on a not-ready data folder loses diagnostics only, and the next lines still show.
- Skipped #3 (`reviews/631-medium.md`): "`WatchFirstPage` gets the NavigationPage (App.xaml.cs:81), so `FirstPage.*` marks fire for the wrapper, not the gallery page." - kept as a known limit (see Changed while building): the device lines will show whether it matters, and `Window.Activated` and the stall line bracket the gap.
- Skipped #4 (`reviews/631-medium.md`): "`Mark` writes to `LayoutPassTrace.Note` after releasing `Gate`, and `Flush` writes outside the lock too" - same Debug-only ordering as high #5.
- Skipped #1 (`reviews/631-medium2.md`): "StartFile clears Held even when the first write failed." - same as medium #2: Debug-only diagnostics lost on a failed first write.
- Skipped #2 (`reviews/631-medium2.md`): "File does not exist until the first Attach; Held is unbounded." - same as medium #1: the late file is intended, and a Debug launch holds only a handful of lines.
- Skipped #3 (`reviews/631-medium2.md`): "WatchFirstPage is given the NavigationPage, not the gallery page." - same known limit as medium #3.
- Skipped #4 (`reviews/631-medium2.md`): "Flush writes pending lines after releasing the lock, so a concurrent Mark can be written first." - same Debug-only ordering as high #5.
- Skipped #1 (`reviews/631-medium3.md`): "The class doc says `at=` counts ms since the process started and that the marks are the same on both platforms." - comment wording only; the doc line is slightly off for iOS (`at=` counts from class load there) and has no effect on the app.
- Skipped #2 (`reviews/631-medium3.md`): "It also uses `<c>` markup inside a `//` comment." - comment wording only, in a Debug-only file; no effect on the app.
- Skipped #3 (`reviews/631-medium3.md`): "`Clock` starts before `ProcessAge()` runs, so the first-call cost of Process.GetCurrentProcess()/StartTime (tens of ms) is counted twice in `at=` on Android and Windows." - Debug-only diagnostics accuracy of a few tens of ms in `at=`; deltas and the stall lines used for the comparison are unaffected, and the app is not affected.
- Skipped #4 (`reviews/631-medium3.md`): "Today `IsIOS()` is enough, since net11.0-ios is the only Apple target." - hypothetical future target (Mac Catalyst or tvOS); the reviewer says no change is needed now.

#### Not yet verified
- [phone] iOS compile of the new lifecycle hooks and marks: the local iOS compile (`net11.0-ios`) passed after the CA1416 fix; the CI iOS build rechecks it. A later session reads that run.
- [phone] Items 2 and 3, iOS part: the iOS simulator CI run (or a device) reading the `[Start]` lines and the `[Main]` `since=setup` stall lines in `layout-trace.log`, and a Release number for iOS. The S21 part is done (see Findings). A later session reads the CI run.
- [x] (live check 2026-12-13, passed) A second and third Release cold start on the S21: Play 1.139.1 (versionCode 1139001), HOME then `am kill` (no pid left; a Play install is never force-stopped), `am start -W` LaunchState COLD, TotalTime 1060, 976 and 1034 ms (the earlier one was 1062 ms).
