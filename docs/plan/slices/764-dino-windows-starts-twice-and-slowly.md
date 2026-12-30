### Slice 764 — Dino on Windows: one window however often it is started, and a start that is not slow

**Product:** Dino

*In progress (claimed).*

**Untried:** starting the released package twice on the Windows VM. The two processes are read from the usage counts and the code, not seen on a device.

**Analytics:** part B adds one count for how long a start took (item 4). Part A adds none: its effect shows in the start times of `app_opened`, by the query below.

**Touches:** `src/Dino/DinoReader.App/Platforms/Windows/**` (over 20 lines), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events.ts` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `docs/analytics/**` (under 20 lines), `tests/Dino/DinoReader.Tests/**` (over 20 lines), `tools/desktop-vm/checks/dino-start-twice.ps1` (new) (over 20 lines), `tools/desktop-vm/checks/dino-start-time.ps1` (new) (over 20 lines), `tools/desktop-vm/Invoke-DesktopTest.ps1` (under 20 lines), `tools/desktop-vm/_common.ps1` (under 20 lines), `.claude/test-map.json` (under 20 lines)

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
- [ ] 2. A second start brings the open window to the front (restored if minimised) and ends, before it builds the MAUI app, reads or saves a preference, or sends a count. If the first process has no window yet, the second still ends and the window shows when ready. The usual way is `AppInstance.FindOrRegisterForKey` with a redirect in a `Main` of our own; confirm the API through context7 first.
- [ ] 3. New VM check `dino-start-twice.ps1`: two starts 1 second apart leave one process and one window; a start while the window is minimised brings it back; after a normal close and after a kill, the next start opens a window.

**Part B: a faster start**

- [ ] 4. Count the start in Release, on Windows: whole seconds from the process start to the first page's first layout, once per launch. Add it to the Worker's closed list and to `docs/analytics/`.
- [ ] 5. Measure a Release start on the VM with 2 cores, cold and warm, one copy only, 3 runs each. Write the numbers and the largest steps here.
- [ ] 6. Fix what item 5 names. If it is the platform's own cost, record the numbers and make sure something of Dino's shows while it loads.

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
