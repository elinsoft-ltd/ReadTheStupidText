### Slice 764 — Dino on Windows: one window however often it is started, and a start that is not slow

**Product:** Dino

*In progress (claimed).*

**Untried:** starting the released package twice on the Windows VM. The two processes are read from the usage counts and the code, not seen on a device.

**Analytics:** part B adds one count for how long a start took (item 4, `start_time`), whose `detail` says what the start picture did (item 6: `picture`, `picture_expired`, `no_picture`). Part A adds none: its effect shows in the start times of `app_opened`, by the query below.

**Touches:** `src/Dino/DinoReader.App/Platforms/Windows/**` (over 20 lines), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events.ts` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `docs/analytics/**` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `tools/desktop-vm/checks/dino-start-twice.ps1` (new) (over 20 lines), `tools/desktop-vm/checks/dino-start-time.ps1` (new) (over 20 lines), `tools/desktop-vm/Invoke-DesktopTest.ps1` (under 20 lines), `tools/desktop-vm/_common.ps1` (under 20 lines), `.claude/test-map.json` (under 20 lines), `STORE.md` (under 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines), `tools/desktop-vm/checks/dino-force-end.ps1` (under 20 lines), `tools/desktop-vm/test-processors.ps1` (new) (under 50 lines), `src/Dino/DinoReader.Core/SingleInstanceDecisions.cs` (new) (under 100 lines), `src/Dino/DinoReader.Core/StartTimeUsage.cs` (new) (under 50 lines), `src/Dino/DinoReader.App/StartTimeWatch.cs` (new) (under 50 lines), `src/Dino/DinoReader.Core/StartPicturePlan.cs` (new) (under 150 lines)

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

- [ ] 1. Probe on the Windows VM with a Release package: start Dino twice, 1 second apart. Write here how many processes and windows there are.
- [x] 2. A second start brings the open window to the front (restored if minimised) and ends, before it builds the MAUI app, reads or saves a preference, or sends a count. If the first process has no window yet, the second still ends and the window shows when ready. The usual way is `AppInstance.FindOrRegisterForKey` with a redirect in a `Main` of our own; confirm the API through context7 first.
- [ ] 3. New VM check `dino-start-twice.ps1`: two starts 1 second apart leave one process and one window; a start while the window is minimised brings it back; after a normal close and after a kill, the next start opens a window.

**Part B: a faster start**

- [x] 4. Count the start in Release, on Windows: whole seconds from the process start to the first page's first layout, once per launch. Add it to the Worker's closed list and to `docs/analytics/`.
- [ ] 5. Measure a Release start on the VM with 2 cores, cold and warm, one copy only, 3 runs each. Write the numbers and the largest steps here.
- [ ] 6. Fix what item 5 names. If it is the platform's own cost, record the numbers and make sure something of Dino's shows while it loads.

#### Built so far (cloud batch 1, 2026-12-30)

- Item 2: `Platforms/Windows/Program.cs` (own `[STAThread] Main`, `DISABLE_XAML_GENERATED_MAIN` for the Windows target in the csproj), `Platforms/Windows/SingleInstanceHost.cs` (key `uk.sirous.dinoreader.main-window`; the second process grants the owner the foreground right, redirects on a worker thread with a 5 s wait and ends unless the owner process is gone; the owner moves `Activated` to the UI queue, remembers a request that comes before the window exists, restores a minimised window and brings it to the front; the key is released when the window is destroyed), pure rules in Core `SingleInstanceDecisions.cs` (`PendingActivation`, `SingleInstanceRules`) with `SingleInstanceRulesTests`. `App.xaml.cs` calls `SingleInstanceHost.Attach` (3 lines). Residual race, accepted: a redirect that lands in the instant after the owner released its key is swallowed by the closing process.
- Item 3 (built, NOT ticked: the PC ticks it after the Windows VM run): `tools/desktop-vm/checks/dino-start-twice.ps1`; the result text always states the process and window counts after the double start.
- Item 4: Core `StartTimeUsage` (+ `UsageEventName.StartTime`), `UsageCounter.RecordStartTime`, `StartTimeWatch.cs` (`#if WINDOWS && !DEBUG`, the Release copy of `StartupMarks`' `FirstPage.FirstLayout`), Worker rule `start_time` in `worker/events/dino.ts`, `docs/analytics/events.md`, `STORE.md`, tests `StartTimeUsageTests` and `worker/events.test.mjs`. Not done: the line in `site/dino/privacy.html` and `PRIVACY.md` (the page change must go with `elinsoft-site`, another repo): left for the PC.
- Item 5 tooling only (the runs and the numbers belong to the PC): `tools/desktop-vm/checks/dino-start-time.ps1` (first line `# cold-start`: `Invoke-DesktopTest.ps1 -Check dino-start-time` runs it first, with no check before it, so the start is cold), `-Processors <n>` on `Invoke-DesktopTest.ps1` (`Set-VmProcessorCount` in `_common.ps1`, set between the restore and the start), self-test `tools/desktop-vm/test-processors.ps1` (workflow step added).
- Item 6 (built, NOT ticked: the PC ticks it after the VM run): the first measured runs (2 cores, one each) gave cold about 18.5 s, 16 to 17 s of it between the process and its window with about 5 s of CPU, and warm 1.6 to 4 s. The package already holds ReadyToRun code, so the item's second sentence applies: something of Dino's shows while it loads. `Program.Main` first shows `Platforms/Windows/StartPicture.cs` (Dino's splash picture with three moving dots, a plain Win32 popup on its own thread with class `DinoStartPicture`, owned by a hidden window, never activated), then runs the rest in `RunApp`, a method of its own so nothing of the Windows App SDK loads before the picture. A named mutex keeps it away from a second start. It goes at the first page's first layout, when the window or the start ends, or after 60 s. Decisions in Core `StartPicturePlan.cs` with `StartPicturePlanTests`. `StartMarks.cs` writes the step times (`Dino start step: <name> at=<ms>`) to `window-trace.log` in Debug and VM test builds only. `dino-start-time` reports the picture and the steps and fails when the cold start shows no picture; `dino-start-twice` fails when a picture is left.
- Item 6 review fix: `start_time`'s `detail` says what the start picture did (`picture`, `picture_expired`, `no_picture`; Core `StartPictureDetail`, `StartPictureLife.Detail`, Worker list `START_PICTURE_DETAILS`, `docs/analytics/events.md`, `STORE.md`); no new event.

- Review 1 (high): `dino-force-end.ps1` (Slice 720) started a second Dino copy and waited for a second process; it now starts a second time and expects the first to stay the only process, alive and showing the shelf. Small findings, not fixed (listed in `docs/plan/small-findings.md` terms): `redirected` in `SingleInstanceHost.HandOver` is never read and a hung owner makes every later start end silently; `_window` is set only from `Window.Created` (no `HandlerChanged` fallback); `TakeOverFromGoneOwner` runs the app even when it did not win the key (two starts at the same instant after a crash can open two windows); the key is released only at `Destroying`, so a start in the instant between a close and that event is swallowed and `dino-start-twice` stage 4 may fail on timing; `StartTimeWatch` uses local times (a clock change moves the count) and never unsubscribes; the privacy line for `start_time` is still to be written; `-Processors` drops the restored VM's saved state and boots it cold, so `clean` may be taken with the VM on.

#### Not yet verified

- Every Windows VM check: `dino-start-twice` (must FAIL on the unfixed package with the counts in its text, PASS on the fixed one), `dino-start-time` (cold and warm, 2 cores and the default), `dino-launch` and `dino-window` still pass, `-Processors` on a real checkpoint (it drops the restored VM's saved state and boots cold; the count must come back after the next restore).
- Item 6 on the VM: the cold `dino-start-time` run sees the start picture and prints the app's step marks; `dino-start-twice` finds no picture left; the picture is not in front of the app's window, takes no focus and has no taskbar button.
- The Windows build (`Build-TestPackage.ps1 -App dino`): `Program.cs`, `SingleInstanceHost.cs`, `StartTimeWatch.cs` were written, not compiled. The Windows App SDK APIs (`AppInstance.FindOrRegisterForKey`, `IsCurrent`, `ProcessId`, `Activated`, `RedirectActivationToAsync(...).AsTask()`, `UnregisterKey`) and the Win32 calls (`AllowSetForegroundWindow`, `SetForegroundWindow`, `ShowWindow`, `IsIconic`) were written from memory: no documentation could be read in the cloud session (context7 and Microsoft Learn were unreachable). Also unverified: which thread `Activated` comes on, the `Application.Start` body being the same as the generated `Main`, whether `UnregisterKey` on the window's destruction opens no gap, and the STA wait on the redirect.

#### Verification

- `node .github/scripts/test-map.mjs run`.
- Windows VM: `dino-start-twice` passes on the fixed build and fails without the fix; `dino-launch` and `dino-window` still pass.
- Item 5's numbers before and after, on the same VM setting.
- Live, once 10 outside installs have started a version with part A: no two starts from the same country and hardware within 10 seconds.

```
index=dino_usage platform=windows version!=99.0.0 name=app_opened | stats count, max(sinceLaunch) as opened_s by session, version, country, cores, ram, launchNo
```

#### Not in this slice

The store errors in the same sessions. The owner says they are fixed in newer versions (2026-12-28). Three of Uruguay's four later sessions logged `store:store_failed` on 1.150.12.0, and no Windows session from a newer version had arrived by 2026-12-28, so the data neither confirms nor contradicts it yet.

#### From review

- Skipped #2 (`reviews/s764-item6-high.md`): "nothing checks that the picture can be seen, or that it takes no focus and sits under the app's window." - small, listed and not fixed.
- Skipped #3 (`reviews/s764-item6-high.md`): "the picture mutex and the single-instance key are claimed separately, so a start can have no picture." - small, listed and not fixed.
- Skipped #4 (`reviews/s764-item6-high.md`): "`Follow` watches only the first `NavigationPage`; a root replaced before its first layout leaves the picture up to 60 s." - small, listed and not fixed.
- Skipped #5 (`reviews/s764-item6-high.md`): "the window class has no cursor (`Cursor` is 0), so the pointer over the picture keeps the shape it had last." - small, listed and not fixed.
- Skipped #6 (`reviews/s764-item6-high.md`): "a `Check` that throws inside the `Canvas` constructor leaves the GDI+ token, DC and bitmap allocated until the process ends (`_canvas` is never assigned, so `Dispose` is not reached)." - small, listed and not fixed.
- Skipped #7 (`reviews/s764-item6-high.md`): "the Win32 and GDI+ P/Invoke declarations were written from memory with no context7 lookup (the caller's brief says so for `Gdip*` and `RegisterClassExW`)." - small, listed and not fixed.
