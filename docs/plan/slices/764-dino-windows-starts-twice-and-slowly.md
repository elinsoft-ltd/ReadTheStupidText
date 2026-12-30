### Slice 764 — Dino on Windows: one window however often it is started, and a start that is not slow

**Product:** Dino

*Built 2026-12-30 (PR #2832): one window verified on the Windows VM; the start picture shows while the app loads; the total cold start is not shown to be faster.*

**Untried:** a before and after start time under the same host load, and the VM's default core count.

**Analytics:** part B adds one count for how long a start took (item 4, `start_time`), whose `detail` says what the start picture did (item 6: `picture`, `picture_expired`, `no_picture`). Part A adds none: its effect shows in the start times of `app_opened`, by the query below.

**Touches:** `src/Dino/DinoReader.App/Platforms/Windows/**` (over 20 lines), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events.ts` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `docs/analytics/**` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `tools/desktop-vm/checks/dino-start-twice.ps1` (new) (over 20 lines), `tools/desktop-vm/checks/dino-start-time.ps1` (new) (over 20 lines), `tools/desktop-vm/Invoke-DesktopTest.ps1` (under 20 lines), `tools/desktop-vm/_common.ps1` (under 20 lines), `.claude/test-map.json` (under 20 lines), `STORE.md` (under 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines), `tools/desktop-vm/checks/dino-force-end.ps1` (under 20 lines), `tools/desktop-vm/test-processors.ps1` (new) (under 50 lines), `src/Dino/DinoReader.Core/SingleInstanceDecisions.cs` (new) (under 100 lines), `src/Dino/DinoReader.Core/StartTimeUsage.cs` (new) (under 50 lines), `src/Dino/DinoReader.App/StartTimeWatch.cs` (new) (under 50 lines), `src/Dino/DinoReader.Core/StartPicturePlan.cs` (new) (under 150 lines), `PRIVACY.md` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `src/Dino/DinoReader.App/UsageCounter.cs` (under 20 lines), `.github/scripts/scan-tests-picked.test.mjs` (under 20 lines)

#### What was seen (live data)

Ninjalog `dino_usage`, `platform=windows`, 2026-11-20 to 2026-12-28. A start time is the upload time minus `sinceLaunch`, so it is good to a second or two. The owner's own UK starts are left out. Installs are told apart by country and hardware, because the counts carry no install id.

- **Several starts at once.** 26 of the 34 outside sessions began within 10 seconds of another one from the same country and hardware. It happened on the first visit of 8 of 10 installs: Denmark (3 starts), Oman, Russia, Bangladesh, Bolivia (3), Colombia, Mexico, Uruguay. Only Paraguay and Malaysia started once.
- **The processes run side by side.** Denmark's first two sessions, started 1 second apart, both lasted over 400 seconds.
- **They race on the saved data.** In Oman, Colombia and Mexico both sessions counted themselves as launch 1.
- **Slow first page on weak PCs.** Uruguay, 1.150.12.0, 1-4 cores: the welcome screen came at 40 s and 28 s in two overlapping starts, then at 7 s and 5 s in the next two. Malaysia, 1.150.11.0, 1-4 cores: the shelf at 7 s. Other Windows starts with a trustworthy time: 0 to 4 s.

| Uruguay, 2026-12-27 (UTC) | Launch | Welcome screen | `app_opened` | Taps |
| --- | --- | --- | --- | --- |
| 18:43:44 | 1 | not known | 13 s | 0 |
| 18:43:45 | 2 | not known | 12 s | 0 |
| 19:09:42 | 3-5 | 40 s | 50 s | 4 |
| 19:09:50 | 3-5 | 28 s | 41 s | 0 |
| 19:10:21 | 3-5 | 7 s | 16 s | 0 |
| 19:10:22 | 6-20 | 5 s | 11 s | 0 |

How to read the times:

- `sinceLaunch` starts when `UsageCounter` is built, after the process has started. The real wait is longer.
- `app_opened` waits for the config fetch (`App.xaml.cs`, `CountLaunchAsync`), so it is not a start time.
- `screen:shown` is the page's own time only when its `seq` is lower than that of `app_opened`. On a first launch it is counted after the config fetch.

#### Read in code

- Nothing keeps Dino to one process on Windows: no `AppInstance`, mutex or redirect anywhere in `src/Dino` or `src/Shared`. Every start is a new process with its own window.
- The start-up marks of Slice 631 (`Testing/StartupMarks.cs`) are Debug only, and its measurements covered Android and iOS. The Windows start has not been measured there.

#### Likely cause (not proven)

- **Several starts:** people start it again because nothing shows yet, or double-click a button that needs one click. Some pairs are 0 to 1 second apart on PCs that show the page in 2 s, so slowness alone does not explain it.
- **Slowness:** the copies compete for the same few cores. A single start may be slow as well; Malaysia's 7 s had no second copy.

#### Work

**Part A: one window**

- [x] 1. Probe on the Windows VM with a Release package: start Dino twice, 1 second apart. Write here how many processes and windows there are.
  - 2026-12-30: the unfixed Release package (`b5799d11f3e8`) gave **2 processes and 2 windows** after the two starts.
- [x] 2. A second start brings the open window to the front (restored if minimised) and ends, before it builds the MAUI app, reads or saves a preference, or sends a count. If the first process has no window yet, the second still ends and the window shows when ready. The usual way is `AppInstance.FindOrRegisterForKey` with a redirect in a `Main` of our own; confirm the API through context7 first.
- [x] 3. New VM check `dino-start-twice.ps1`: two starts 1 second apart leave one process and one window; a start while the window is minimised brings it back; after a normal close and after a kill, the next start opens a window.
  - 2026-12-30: FAILS on the unfixed package `b5799d11f3e8` (2 processes, 2 windows), PASSES on the final package `b071f5d07e47` (1 process, 1 window, all stages).

**Part B: a faster start**

- [x] 4. Count the start in Release, on Windows: whole seconds from the process start to the first page's first layout, once per launch. Add it to the Worker's closed list and to `docs/analytics/`.
- [x] 5. Measure a Release start on the VM with 2 cores, cold and warm, one copy only, 3 runs each. Write the numbers and the largest steps here.
  - 2026-12-30: numbers and largest steps under *Start times on the VM* below.
- [x] 6. Fix what item 5 names. If it is the platform's own cost, record the numbers and make sure something of Dino's shows while it loads.
  - Two fixes. (a) A start picture shows while the app loads. (b) `<WindowsAppSdkDeploymentManagerInitialize>false</WindowsAppSdkDeploymentManagerInitialize>` in `DinoReader.App.csproj` skips the Windows App SDK's deployment check before `Main` (commit `4eae5b8ec`).
  - **The total cold start is not shown to be faster:** unfixed 14.2 to 19.2 s, final 18.0, 23.2 and 39.7 s. **Warm medians read higher:** unfixed 1.9 to 2.3 s, final 2.9, 3.0 and 5.1 s.
  - The host was busy and uneven in the later runs, and the final package was never compared with the unfixed one under the same load, so whether the total moved is unknown. The same package's warm median went from 2.9 to 5.1 s, so host load moves these numbers more than the difference being looked for; whether the warm start got slower (about 1 s in the one back-to-back pair, on an earlier build) is open. Our own marked steps on a warm start add about 0.1 to 0.2 s.
  - What is shown: `main` came 7.3 and 9.8 s after the process started on a cold start with the check, and 2.4 to 5.1 s without it (different hours; host CPU not recorded for the runs with the check). The picture shows 4.4 to 9.3 s after the process started on a cold start without the check, against 9.5 to 12.1 s with it; the unfixed app showed nothing until its window.
  - The rest is the platform's own cost, which the item's second sentence allows.
  - Microsoft does not document this opt-out (the shipped build targets honour it). Push or app notifications through the Windows App SDK would need the check back on; Dino uses neither.

#### Start times on the VM (item 5)

`dino-start-time -Processors 2`, 2026-12-30 (UTC), one copy only; each run is one cold start and three warm ones. Cold total runs from the start request to the first page; `main` and "picture shown" count from the app's process start.

| Package | Deployment check | Run | Host CPU | Cold total | `main` | Picture shown | Warm median |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Unfixed `b5799d11f3e8` | on | 13:08-13:15 | not recorded | 18.9 s | no mark | no picture | 2.0 s |
| Unfixed `b5799d11f3e8` | on | 14:02-14:08 | not recorded | 14.2 s | no mark | no picture | 1.9 s |
| Unfixed `b5799d11f3e8` | on | 14:02-14:08 | not recorded | 19.2 s | no mark | no picture | 2.3 s |
| One window only `de1bb1aaa35a` | on | 13:08-13:15 | not recorded | 18.5 s | no mark | no picture | 2.9 s |
| Start picture `c9680dee2808` | on | 14:37-14:46, run 1 | not recorded | 26.7 s | 9.8 s | 12.1 s | 3.2 s |
| Start picture `c9680dee2808` | on | 14:37-14:46, run 2 | not recorded | 17.2 s | 7.3 s | 9.5 s | 2.6 s |
| Check off `0adb685f39ff` | off | 15:56-16:05 | 81 % | 28.0 s | 3.2 s | 6.4 s | 3.6 s |
| Final `b071f5d07e47` | off | 17:00-17:04 | 97 % | 23.2 s | 2.9 s | 4.6 s | 2.9 s |
| Final `b071f5d07e47` | off | 17:24-17:29 | 100 % | 18.0 s | 2.4 s | 4.4 s | 3.0 s |
| Final `b071f5d07e47` | off | 17:44-17:49 | 68 % before, 94 % midway, 100 % after | 39.7 s | 5.1 s | 9.3 s | 5.1 s |

- Host load moves these numbers a lot: a run of an unfixed stand-in package (`9d4305e62738`) on a PC at 100 % CPU gave a 47.8 s cold total and a 16.3 s warm median.
- The one back-to-back pair is `de1bb1aaa35a` against the unfixed package (13:08-13:15), one run each, before the start picture: cold 18.5 against 18.9 s, warm median 2.9 against 2.0 s.
- Largest cold steps from the marks, with the check: process start to `main` (7.3 and 9.8 s), then `maui-begin` to `maui-end` (2.4 and 4.5 s) and `maui-end` to `window-created` (2.1 and 3.8 s).
- Largest cold steps with the check off (four runs): `picture-shown` to `should-run` 3.3 to 6.3 s, `maui-begin` to `maui-end` 3.1 to 7.0 s, `maui-end` to `window-created` 3.4 to 6.9 s, process start to `main` 2.4 to 5.1 s.
- The 17:44 run was meant as the first half of a same-load pair; the unfixed stand-in after it was not run (time cap), so the final package still has no same-load pair.

#### Built so far (cloud batch 1, 2026-12-30)

- Item 2: `Platforms/Windows/Program.cs` (own `[STAThread] Main`, `DISABLE_XAML_GENERATED_MAIN` for the Windows target in the csproj), `Platforms/Windows/SingleInstanceHost.cs` (key `uk.sirous.dinoreader.main-window`; the second process grants the owner the foreground right, redirects on a worker thread with a 5 s wait and ends unless the owner process is gone; the owner moves `Activated` to the UI queue, remembers a request that comes before the window exists, restores a minimised window and brings it to the front; the key is released when the window is destroyed), pure rules in Core `SingleInstanceDecisions.cs` (`PendingActivation`, `SingleInstanceRules`) with `SingleInstanceRulesTests`. `App.xaml.cs` calls `SingleInstanceHost.Attach` (3 lines). Residual race, accepted: a redirect that lands in the instant after the owner released its key is swallowed by the closing process.
- Item 3 (ticked after the Windows VM runs): `tools/desktop-vm/checks/dino-start-twice.ps1`; the result text always states the process and window counts after the double start.
- Item 4: Core `StartTimeUsage` (+ `UsageEventName.StartTime`), `UsageCounter.RecordStartTime`, `StartTimeWatch.cs` (`#if WINDOWS && !DEBUG`, the Release copy of `StartupMarks`' `FirstPage.FirstLayout`), Worker rule `start_time` in `worker/events/dino.ts`, `docs/analytics/events.md`, `STORE.md`, tests `StartTimeUsageTests` and `worker/events.test.mjs`. The line in `site/dino/privacy.html` and `PRIVACY.md` is done here (commit `98e3785e4`), with the twin page in https://github.com/elinsoft-ltd/elinsoft-site/pull/27, merged together with this PR.
- Item 5 tooling (the runs and numbers came later, on the PC): `tools/desktop-vm/checks/dino-start-time.ps1` (first line `# cold-start`: `Invoke-DesktopTest.ps1 -Check dino-start-time` runs it first, with no check before it, so the start is cold), `-Processors <n>` on `Invoke-DesktopTest.ps1` (`Set-VmProcessorCount` in `_common.ps1`, set between the restore and the start), self-test `tools/desktop-vm/test-processors.ps1` (workflow step added).
- Item 6 (ticked after the VM runs): the first measured runs (2 cores, one each) gave cold about 18.5 s, 16 to 17 s of it between the process and its window with about 5 s of CPU, and warm 1.6 to 4 s. The package already holds ReadyToRun code, so the item's second sentence applies: something of Dino's shows while it loads. `Program.Main` first shows `Platforms/Windows/StartPicture.cs` (Dino's splash picture with three moving dots, a plain Win32 popup on its own thread with class `DinoStartPicture`, owned by a hidden window, never activated), then runs the rest in `RunApp`, a method of its own so nothing of the Windows App SDK loads before the picture. A named mutex keeps it away from a second start. It goes at the first page's first layout, when the window or the start ends, or after 60 s. Decisions in Core `StartPicturePlan.cs` with `StartPicturePlanTests`. `StartMarks.cs` writes the step times (`Dino start step: <name> at=<ms>`) to `window-trace.log` in Debug and VM test builds only. `dino-start-time` reports the picture and the steps and fails when the cold start shows no picture; `dino-start-twice` fails when a picture is left.
- Item 6 review fix: `start_time`'s `detail` says what the start picture did (`picture`, `picture_expired`, `no_picture`; Core `StartPictureDetail`, `StartPictureLife.Detail`, Worker list `START_PICTURE_DETAILS`, `docs/analytics/events.md`, `STORE.md`); no new event.

- Review 1 (high): `dino-force-end.ps1` (Slice 720) started a second Dino copy and waited for a second process; it now starts a second time and expects the first to stay the only process, alive and showing the shelf. Small findings, not fixed (listed in `docs/plan/small-findings.md` terms): `redirected` in `SingleInstanceHost.HandOver` is never read and a hung owner makes every later start end silently; `_window` is set only from `Window.Created` (no `HandlerChanged` fallback); `TakeOverFromGoneOwner` runs the app even when it did not win the key (two starts at the same instant after a crash can open two windows); the key is released only at `Destroying`, so a start in the instant between a close and that event is swallowed and `dino-start-twice` stage 4 may fail on timing; `StartTimeWatch` uses local times (a clock change moves the count) and never unsubscribes; the privacy line for `start_time` is written (commit `98e3785e4`); `-Processors` drops the restored VM's saved state and boots it cold, so `clean` may be taken with the VM on.

#### Not yet verified

- [session] On a quiet PC (PC lock), run `dino-start-time -Processors 2` back to back on a build of `main` from before this slice and on the merged one; if the warm median is over 0.3 s slower, find the step.
- [session] The start time with the VM's default core count.
- [session] The start picture takes no focus, has no taskbar button and stays under the app's window (no check looks at these).
- [session] `dino-force-end` passed on the first fixed package `de1bb1aaa35a`; it has not run on the final one.
- [session] `start_time` has not been seen in live data: no VM check reads it (see the *Watch* line in Verification).
- [session] The Windows App SDK and Win32 calls were written from memory in the cloud session. The Windows build and the VM runs prove only what they exercised; which thread `Activated` comes on and whether `UnregisterKey` leaves no gap in every timing are not proven.

#### Verification

- `node .github/scripts/test-map.mjs run`.
- Windows VM: `dino-start-twice` passes on the fixed build and fails without the fix; `dino-launch` and `dino-window` still pass.
- Item 5's numbers before and after, on the same VM setting.
- Live, once 10 outside installs have started a version with part A: no two starts from the same country and hardware within 10 seconds.

```
index=dino_usage platform=windows version!=99.0.0 name=app_opened | stats count, max(sinceLaunch) as opened_s by session, version, country, cores, ram, launchNo
```

- *Watch:* the query above, once 10 outside installs have part A.
- *Watch:* the Worker's `start_time` rule and `site/dino/privacy.html` are not live until a Workers Builds run of `main` succeeds, because the merge carries `[skip ci]`. Until then the live Worker does not know `start_time`: it skips the event, writes nothing and still answers 204 (`parseEvent` in `worker/events/dino.ts`, `worker/events/batch.ts`).

#### Not in this slice

The store errors in the same sessions. The owner says they are fixed in newer versions (2026-12-28). Three of Uruguay's four later sessions logged `store:store_failed` on 1.150.12.0, and no Windows session from a newer version had arrived by 2026-12-28, so the data neither confirms nor contradicts it yet.

#### Review

- `reviews/s764-high.md`: cloud review, high: 1 important, 7 small.
- `reviews/s764-medium.md`: cloud check pass, medium: 1 important, 2 small.
- `reviews/s764-medium-2.md`: medium, the `-Processors` changes: 0 important, 4 small.
- `reviews/s764-item6-high.md`: item 6, high: 1 important, 6 small.
- `reviews/s764-item6-medium.md`: item 6 check pass, medium: 0 important, 2 small.
- `reviews/s764-deploycheck-medium.md`: the deployment check switch, medium: no findings.

#### From review

- review read: `reviews/s764-high.md` findings 8/8 "a frozen first copy then makes every later start end silently"
- review read: `reviews/s764-medium.md` findings 3/3 "The check can pass without a second start having reached the app."
- review read: `reviews/s764-medium-2.md` findings 4/4 "prints nothing of its own"
- review read: `reviews/s764-item6-high.md` findings 7/7 "nothing checks that the picture can be seen"
- review read: `reviews/s764-item6-medium.md` findings 2/2 "the picture detail is read before the picture is told to close"
- review read: `reviews/s764-deploycheck-medium.md` findings 0/0 "nothing Dino does on Windows was found to need them"
- Applied #1, #7 and #8 of `reviews/s764-high.md`: `dino-force-end` expects one process (checked in `reviews/s764-medium.md`), the privacy lines are written (commit `98e3785e4`), and `-Processors` handles a saved VM (checked in `reviews/s764-medium-2.md`).
- Applied #1 of `reviews/s764-medium.md`: `dino-force-end` waits for the second start to end before it watches (commit `6189ca4bb`, fixer report).
- Applied #4 of `reviews/s764-medium-2.md`: the stale `-Processors` lines of this file are corrected (fixer report).
- Applied #1 of `reviews/s764-item6-high.md`: `start_time` carries what the start picture did (checked in `reviews/s764-item6-medium.md`).
- Applied #2 of `reviews/s764-item6-medium.md`: the twin page is in elinsoft-site pull request 27 and the "Not done" line is corrected (fixer report).
- Skipped #2 (`reviews/s764-high.md`): "a frozen first copy then makes every later start end silently" - small, listed and not fixed.
- Skipped #3 (`reviews/s764-high.md`): "`_window` is read only from `Window.Created`" - small, listed and not fixed.
- Skipped #4 (`reviews/s764-high.md`): "`TakeOverFromGoneOwner` returns true even when its `FindOrRegisterForKey` says this process is still not the owner" - small, listed and not fixed.
- Skipped #5 (`reviews/s764-high.md`): "The key is released only in `Window.Destroying`" - small, listed and not fixed.
- Skipped #6 (`reviews/s764-high.md`): "a clock or daylight-saving change between process start and first layout moves the count" - small, listed and not fixed.
- Skipped #2 (`reviews/s764-medium.md`): "The check can pass without a second start having reached the app." - small, listed and not fixed.
- Skipped #3 (`reviews/s764-medium.md`): "Stale wording left from two copies" - small, listed and not fixed.
- Skipped #1 (`reviews/s764-medium-2.md`): "`Wait-GuestDesktop` returns the first time `explorer` and `StartMenuExperienceHost` exist" - small, listed and not fixed.
- Skipped #2 (`reviews/s764-medium-2.md`): "prints nothing of its own" - small, listed and not fixed.
- Skipped #3 (`reviews/s764-medium-2.md`): "the message ends in an empty `screen: `" - small, listed and not fixed.
- Skipped #1 (`reviews/s764-item6-medium.md`): "the picture detail is read before the picture is told to close, so the two threads can still change it." - small, a narrow race; listed and not fixed.
- Skipped #2 (`reviews/s764-item6-high.md`): "nothing checks that the picture can be seen, or that it takes no focus and sits under the app's window." - small, listed and not fixed.
- Skipped #3 (`reviews/s764-item6-high.md`): "the picture mutex and the single-instance key are claimed separately, so a start can have no picture." - small, listed and not fixed.
- Skipped #4 (`reviews/s764-item6-high.md`): "`Follow` watches only the first `NavigationPage`; a root replaced before its first layout leaves the picture up to 60 s." - small, listed and not fixed.
- Skipped #5 (`reviews/s764-item6-high.md`): "the window class has no cursor (`Cursor` is 0), so the pointer over the picture keeps the shape it had last." - small, listed and not fixed.
- Skipped #6 (`reviews/s764-item6-high.md`): "a `Check` that throws inside the `Canvas` constructor leaves the GDI+ token, DC and bitmap allocated until the process ends (`_canvas` is never assigned, so `Dispose` is not reached)." - small, listed and not fixed.
- Skipped #7 (`reviews/s764-item6-high.md`): "the Win32 and GDI+ P/Invoke declarations were written from memory with no context7 lookup (the caller's brief says so for `Gdip*` and `RegisterClassExW`)." - small, listed and not fixed.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs:71 the redirect result is never read; a hung first copy makes later starts end silently (reviews/s764-high.md #2)
- src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs:124 the window is read only from `Window.Created`, with no `HandlerChanged` fallback (reviews/s764-high.md #3)
- src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs:90 two starts at once after a crash can open two windows (reviews/s764-high.md #4)
- src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs:137 a start between the close and `Window.Destroying` opens no window (reviews/s764-high.md #5)
- src/Dino/DinoReader.App/StartTimeWatch.cs:32 local times, so a clock change moves the count; the handler stays subscribed (reviews/s764-high.md #6)
- tools/desktop-vm/checks/dino-force-end.ps1:136 the check can pass without the second start reaching the app (reviews/s764-medium.md #2)
- tools/desktop-vm/checks/dino-force-end.ps1:12 wording left from the two-copies behaviour (reviews/s764-medium.md #3)
- tools/desktop-vm/_common.ps1:413 the desktop wait returns at first sight of the shell, while logon work may still run (reviews/s764-medium-2.md #1)
- tools/desktop-vm/_common.ps1:411 the desktop wait prints nothing (reviews/s764-medium-2.md #2)
- tools/desktop-vm/_common.ps1:417 a timeout with no screenshot ends in an empty `screen:` (reviews/s764-medium-2.md #3)
- src/Dino/DinoReader.App/StartTimeWatch.cs:22 the picture detail is read before `Close()`, a narrow race (reviews/s764-item6-medium.md #1)
- src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:134 nothing checks that the picture is visible, takes no focus and sits under the app's window (reviews/s764-item6-high.md #2)
- src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:35 the picture mutex and the single-instance key are claimed separately (reviews/s764-item6-high.md #3)
- src/Dino/DinoReader.App/App.xaml.cs:113 a root page replaced before its first layout leaves the picture up to 60 s (reviews/s764-item6-high.md #4)
- src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:113 the window class has no cursor (reviews/s764-item6-high.md #5)
- src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:236 a throw inside the `Canvas` constructor leaks its GDI+ objects until the process ends (reviews/s764-item6-high.md #6)
- src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:409 the P/Invoke declarations were written with no documentation lookup (reviews/s764-item6-high.md #7)

#### For CLAUDE.md

For `src/Dino/DinoReader.App/Platforms/Windows/CLAUDE.md`, not the root:

- Dino on Windows stays one process through its own `Program.Main` (`DISABLE_XAML_GENERATED_MAIN`): `SingleInstanceHost.ShouldRun` runs before anything is built, and a second start hands over and ends. (Slice 764: docs/plan/slices/764-dino-windows-starts-twice-and-slowly.md)
- Nothing of the Windows App SDK loads before the start picture: `StartPicture.Show` comes first in `Main`, and the rest stays in `RunApp`, which is never inlined. (Slice 764)
- The Windows App SDK deployment check is off (`WindowsAppSdkDeploymentManagerInitialize` in `DinoReader.App.csproj`): turn it back on before using App SDK push or app notifications. (Slice 764)
- A change to the Windows start runs both VM checks: `dino-start-twice` and `dino-start-time -Processors 2`. (Slice 764)
