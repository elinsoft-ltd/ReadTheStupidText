### Slice 819 — Dino: on Windows the app can crash with "Window was already deactivated"
**Product:** Dino

*In progress (claimed).*

**Type:** bug

**Untried:** whether two deactivations in a row reproduce the crash (probe, item 1)

**Analytics:** none: no screen changes; the crash already goes to the crash count.

**Touches:** `src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/App.xaml.cs` (under 20 lines), `tools/desktop-vm/checks/dino-gate.ps1` (over 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.Core/AfterActivation.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/AfterActivationTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/LockVisitTests.cs` (10 lines), `tools/desktop-vm/checks/dino-gate-focus.ps1` (over 20 lines)

**Kind:** bug

#### Where it was found

Slice 803, Windows test VM, main 733901bd8, 2027-01-01 15:07:21, once in three probe runs, with Narrator on, on the grown-up gate just after the hold. Board card `readthestupidtext/bug-dino-win-window-deactivated`.

#### Evidence

- `D:/ReadTheStupidText-worktrees/_desktop-vm/crash-evidence/dino-20270101-150725` (`events.txt`, `trace-tail-window-trace.log.txt`): an unhandled `InvalidOperationException: Window was already deactivated` from MAUI's `Window.IWindow.Deactivated`.
- Likely cause (not reproduced, MAUI's source not read): Windows reports a second deactivation with no activation between, and MAUI throws on it. The app's own listener is at `Platforms/Windows/DinoKeyboard.cs:56`.
- Read 2027-01-01 from MAUI's source and issues (the app pins MAUI 11.0.20, `Directory.Build.props:7`): `IWindow.Deactivated()` throws when `Window.IsActivated` is already false. `MauiWinUIWindow` has its own `_isActivated` flag that drops a plain repeat, so two deactivations in a row alone do **not** throw. The known bug is [dotnet/maui#39428](https://github.com/dotnet/maui/issues/39428): on activation `_isActivated` is set, then `Resumed` runs, and only after that is `IWindow.Activated()` called; when a `Resumed` handler lets Windows deliver a message (the issue names a network check, `Connectivity.NetworkAccess`), a deactivation arriving there reaches `IWindow.Deactivated()` too early and throws (and the next activation would throw "already activated"). Fixed by MAUI PR #41870 (commit 5ae228a), merged 2026-12-18 and not in 11.0.20; the first release with it was not found.
- That fits this app, still likely until the VM shows it: `App.xaml.cs:131-157` runs its `Resumed` handlers inside the activation, and the code they start reads `Connectivity.Current.NetworkAccess` (`Purchases/BookPurchases.cs:1649`, `PictureSizeSource.cs:121`).

#### MAUI source read (cloud batch 1, 2027-01-01)

Read at tag `11.0.20` of dotnet/maui (raw files of that tag; all three fetched): `src/Core/src/Platform/Windows/MauiWinUIWindow.cs`, `src/Controls/src/Core/Window/Window.cs`, `src/Core/src/Hosting/LifecycleEvents/AppHostBuilderExtensions.Windows.cs`.

- The call order that throws: `MauiWinUIWindow.OnActivated` (lines 61-98) on a non-deactivated state sets `_isActivated = true` (line 73), then, when `_enableResumeEvent` is set (every activation after the first), raises `WindowsLifecycle.OnResumed` (line 77), whose registration calls `window.GetWindow()?.Resumed()` (`AppHostBuilderExtensions.Windows.cs:22-25`), which raises the app's `Window.Resumed` handlers (`Window.cs:596-599`). Only after that does line 97 raise `OnActivated`, whose registration calls `IWindow.Activated()` (`AppHostBuilderExtensions.Windows.cs:26-33`), which is the only place `Window.IsActivated` becomes true (`Window.cs:545-552`).
- If Windows delivers a deactivation while a Resumed handler runs (a handler that pumps messages), the nested `OnActivated` sees `_isActivated == true`, sets it false (line 94) and calls `IWindow.Deactivated()` (line 97 -> registration `:34-36`), which throws "Window was already deactivated" because `IsActivated` is still false (`Window.cs:555-558`). The slice's reading holds: two deactivations in a row alone do not throw (line 84-91 drops a repeat). After the throw the outer call goes on to `IWindow.Activated()`, so the window's and MAUI's flags disagree and the next activation would throw "already activated".
- Not read: the first MAUI release with the fix (PR #41870) and whether the throw really starts from a Resumed handler in this app; the source shows it can, the VM has not shown it (item 1 stays open).
- Subscribing to `Window.Deactivated` cannot help: the throw is inside `IWindow.Deactivated()` before `Deactivated?.Invoke` (`Window.cs:557-561`). A window subclass cannot help either: `Window.Resumed`/`Deactivated` are raised from explicit `IWindow` implementations that a subclass cannot call. `MauiWinUIWindow.OnActivated` is `protected virtual` (line 61) but the app does not create that window class, so overriding it would need a custom window factory: a bigger change than the guard below.

#### Guard chosen (item 2, candidate a)

The app's own `Window.Resumed` subscribers in `App.xaml.cs` (`ResumedWork`) run, on Windows only, after the activation: posted with the window's dispatcher (`AfterActivation.Run`, `src/Dino/DinoReader.Core/AfterActivation.cs`), so nothing of the app's runs inside `MauiWinUIWindow.OnActivated`. They keep their order and their `Spanned` spans, and are skipped when the window has no handler any more (closed meanwhile). Android and iOS call them at once, as before. Why this one: it is the smallest change the source supports, it removes the only app-controlled way into the nested message delivery the source shows, and it hides no exception. Not changed (not checked for message pumping; a small finding if the VM still shows the crash): the subscribers of `CrashReporter`, `AppTrace`, `ScreenAwakeAndWindow`, `OnboardingListenPage` and `NewBooksPushCard`. Candidate (c): a newer MAUI with PR #41870 is not named (first release not found); the app is not bumped here.

#### How to see it

No sure way yet. Narrator on, open the gate, finish the hold, and take the focus away from the window several times.

#### Work

- [ ] **1.** (source reading done, see above; the VM run is open) Probe: read `Window.Deactivated` in the MAUI version the app uses, then make the crash happen in the VM by taking the focus away repeatedly on the gate with Narrator on. Write what was seen here.
- [x] **2.** (code written, its pure part unit-tested on Linux; the Windows head is not built here; the VM run is open) Guard it in the Windows head, so a second deactivation in a row is ignored and the app keeps running. If item 1 shows another cause, fix that one.
- [x] **3.** (script `tools/desktop-vm/checks/dino-gate-focus.ps1` written, parses, dry run clean; the VM run and the proof that it fails before and passes after the guard are open, done on the PC) A VM check that repeats item 1's steps and fails on a crash in the event log.

## Review

Review 1 (cloud, high, findings file `s819-high.md`, code at 55c802b4): Important findings: 0. Small findings, not fixed:

- `dino-gate-focus.ps1:60`: the result of `SetForegroundWindow` is ignored, so the check could pass with no focus change if Windows refuses it; watch it on the first VM run.
- `App.xaml.cs:707`: a deferred Resumed subscriber could run after a Stopped that came in between (no path reaches it); `window.Handler is not null` stays true after Stopped.
- `App.xaml.cs:150`: the subscribers of `CrashReporter`, `AppTrace`, `ScreenAwakeAndWindow`, `OnboardingListenPage` and `NewBooksPushCard` still run inside the activation; the reviewer read each and found no path to the network check, so the VM run (item 1) shows whether the crash is gone.
- `App.xaml.cs:707`: the return value of `Dispatcher.Dispatch` is dropped (false only when the window is closing).
- `AfterActivationTests.cs`: no test that every `window.Resumed +=` in `App.xaml.cs` goes through `ResumedWork`.
- This file: items 2 and 3 are ticked for the code and script only; the VM run is open, and the Touches line lists the files added in this batch.

**Verification:** the check of item 3 fails on the code before the fix (or item 1 says why it could not be made to) and passes after it, with no Dino crash in the VM's event log.
