### Slice 819 — Dino: on Windows the app can crash with "Window was already deactivated"
**Product:** Dino

*Built (PR #3035).*

**Built:** in PR #3035 (open when written; the index pass records the merge).

**Type:** bug

**Untried:** answered: two deactivations in a row alone do not throw (MAUI source); the crash reproduces when focus is given and taken away again within tens of ms (item 1)

**Analytics:** none: no screen changes; the crash already goes to the crash count.

**Touches:** `src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/App.xaml.cs` (under 20 lines), `tools/desktop-vm/checks/dino-gate.ps1` (over 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.Core/AfterActivation.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/AfterActivationTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/LockVisitTests.cs` (10 lines), `tools/desktop-vm/checks/dino-gate-focus.ps1` (over 20 lines)

**Kind:** bug

#### Where it was found

Slice 803, Windows test VM, main 733901bd8, 2027-01-01 15:07:21, once in three probe runs, with Narrator on, on the grown-up gate just after the hold. Board card `readthestupidtext/bug-dino-win-window-deactivated`.

#### Evidence

- `D:/ReadTheStupidText-worktrees/_desktop-vm/crash-evidence/dino-20270101-150725` (`events.txt`, `trace-tail-window-trace.log.txt`): an unhandled `InvalidOperationException: Window was already deactivated` from MAUI's `Window.IWindow.Deactivated`.
- First guess, made before MAUI's source was read and not borne out (next bullets): Windows reports a second deactivation with no activation between, and MAUI throws on it. The app's own listener is at `Platforms/Windows/DinoKeyboard.cs:56`.
- Read 2027-01-01 from MAUI's source and issues (the app pins MAUI 11.0.20, `Directory.Build.props:7`): `IWindow.Deactivated()` throws when `Window.IsActivated` is already false. `MauiWinUIWindow` has its own `_isActivated` flag that drops a plain repeat, so two deactivations in a row alone do **not** throw. The known bug is [dotnet/maui#39428](https://github.com/dotnet/maui/issues/39428): on activation `_isActivated` is set, then `Resumed` runs, and only after that is `IWindow.Activated()` called; when a `Resumed` handler lets Windows deliver a message (the issue names a network check, `Connectivity.NetworkAccess`), a deactivation arriving there reaches `IWindow.Deactivated()` too early and throws (and the next activation would throw "already activated"). Fixed by MAUI PR #41870 (commit 5ae228a), merged 2026-12-18 and not in 11.0.20; the first release with it was not found.
- That fits this app (the VM run shows the call that throws, item 1; that the nested delivery came from a `Resumed` handler is supported by the before/after result, not traced directly): before this change `App.xaml.cs:131-157` ran its `Resumed` handlers inside the activation, and the code they start reads `Connectivity.Current.NetworkAccess` (`Purchases/BookPurchases.cs:1649`, `PictureSizeSource.cs:121`).

#### MAUI source read (cloud batch 1, 2027-01-01)

Read at tag `11.0.20` of dotnet/maui (raw files of that tag; all three fetched): `src/Core/src/Platform/Windows/MauiWinUIWindow.cs`, `src/Controls/src/Core/Window/Window.cs`, `src/Core/src/Hosting/LifecycleEvents/AppHostBuilderExtensions.Windows.cs`.

- The call order that throws: `MauiWinUIWindow.OnActivated` (lines 61-98) on a non-deactivated state sets `_isActivated = true` (line 73), then, when `_enableResumeEvent` is set (every activation after the first), raises `WindowsLifecycle.OnResumed` (line 77), whose registration calls `window.GetWindow()?.Resumed()` (`AppHostBuilderExtensions.Windows.cs:22-25`), which raises the app's `Window.Resumed` handlers (`Window.cs:596-599`). Only after that does line 97 raise `OnActivated`, whose registration calls `IWindow.Activated()` (`AppHostBuilderExtensions.Windows.cs:26-33`), which is the only place `Window.IsActivated` becomes true (`Window.cs:545-552`).
- If Windows delivers a deactivation while a Resumed handler runs (a handler that pumps messages), the nested `OnActivated` sees `_isActivated == true`, sets it false (line 94) and calls `IWindow.Deactivated()` (line 97 -> registration `:34-36`), which throws "Window was already deactivated" because `IsActivated` is still false (`Window.cs:555-558`). The slice's reading holds: two deactivations in a row alone do not throw (line 84-91 drops a repeat). After the throw the outer call goes on to `IWindow.Activated()`, so the window's and MAUI's flags disagree and the next activation would throw "already activated".
- Not found: the first MAUI release with the fix (PR #41870). The VM reproduced the throw (item 1); that it starts from a Resumed handler in this app is supported by the before/after result, not traced directly.
- Subscribing to `Window.Deactivated` cannot help: the throw is inside `IWindow.Deactivated()` before `Deactivated?.Invoke` (`Window.cs:557-561`). A window subclass cannot help either: `Window.Resumed`/`Deactivated` are raised from explicit `IWindow` implementations that a subclass cannot call. `MauiWinUIWindow.OnActivated` is `protected virtual` (line 61) but the app does not create that window class, so overriding it would need a custom window factory: a bigger change than the guard below.

#### Guard chosen (item 2, candidate a)

The app's own `Window.Resumed` subscribers in `App.xaml.cs` (`ResumedWork`) run, on Windows only, after the activation: posted with the window's dispatcher (`AfterActivation.Run`, `src/Dino/DinoReader.Core/AfterActivation.cs`), so nothing of the app's runs inside `MauiWinUIWindow.OnActivated`. They keep their order and their `Spanned` spans, and are skipped when the window has no handler any more (closed meanwhile). Android and iOS call them at once, as before. Why this one: it is the smallest change the source supports, it removes the only app-controlled way into the nested message delivery the source shows, and it hides no exception. Not changed (not checked for message pumping; the VM run with the guard showed no crash): the subscribers of `CrashReporter`, `AppTrace`, `ScreenAwakeAndWindow`, `OnboardingListenPage` and `NewBooksPushCard`. Candidate (c): a newer MAUI with PR #41870 is not named (first release not found); the app is not bumped here.

#### How to see it

Run the `dino-gate-focus` VM check on a build without the guard: gate open, Narrator on, hold finished, then focus given and taken away again within tens of ms, many times.

#### Work

- [x] **1.** Probe: read `Window.Deactivated` in the MAUI version the app uses, then make the crash happen in the VM by taking the focus away repeatedly on the gate with Narrator on. Write what was seen here.
  - Seen 2027-01-02, Windows test VM, package `dino-windows-649b6eb5e33e` (the build that crashed on 2027-01-01): `dino-gate-focus` FAILED, crash reproduced in fast round 34 (focus kept 40 ms) at 01:00:03: `System.InvalidOperationException: Window was already deactivated` at `Microsoft.Maui.Controls.Window.Microsoft.Maui.IWindow.Deactivated()`, called from `LifecycleEventServiceExtensions.InvokeLifecycleEvents`; Application Error 1000, `Microsoft.UI.Xaml.dll`, 0xc000027b. Evidence `D:\ReadTheStupidText-worktrees\_desktop-vm\s819-before`.
  - So the call that throws is now seen in the VM. That the nested message delivery came from a Resumed handler is supported by the before/after result, not traced directly.
- [x] **2.** (the Windows Release build succeeded on the PC; the pure part is unit-tested) Guard it in the Windows head: the app's own Resumed work is posted to run after the activation on Windows (`ResumedWork` in `App.xaml.cs`). A repeated deactivation alone was not the cause.
- [x] **3.** A VM check that repeats item 1's steps and fails on a crash in the event log: `tools/desktop-vm/checks/dino-gate-focus.ps1`. It fails before the guard (item 1) and passes after it.
  - After, 2027-01-02, package `dino-windows-05ab124f1512` (this branch), same check script: PASSED, 10 slow rounds proved, 150 of 150 fast rounds, no crash in the process or the Application log. Evidence `D:\ReadTheStupidText-worktrees\_desktop-vm\s819-after`.
  - After, `dino-gate`: try 1 failed in setup, not in the gate (`dino-onboarding-keys`: "the voice step did not end setup in the Store (no All books button) (waited 60 s)"; no app error). Rerun once: PASSED. Evidence `D:\ReadTheStupidText-worktrees\_desktop-vm\s819-after-gate2`.

#### Finding, not this slice's

- The setup check `dino-onboarding-keys` fails now and then at the voice step: the trace shows Enter used on `OnboardingVoicePage` at 01:14:00 and nothing more during the 60 s wait (the next such line is an Escape at 01:15:59). Once in 2 runs on 2027-01-02, log `%TEMP%\s819-after-gate-try1.log`. The same intermittent failure was recorded before this change existed (Slices 767 and 774; 794 item A2 closed it as not reproduced in 5 runs), so this change did not bring it.

## Review

Review 1 (cloud, high, findings file `D:/ReadTheStupidText-worktrees/reviews/s819-high.md`, code at 55c802b4): Important findings: 0.

Check pass (medium, on the changed VM check script only, findings file `D:/ReadTheStupidText-worktrees/reviews/s819-medium.md`): Important findings: 0, seven small, listed below as not fixed.

*From review:* six findings, all small, none important. Finding 1 was changed on the PC after review 1, outside a fixer run (there is no fixer report); the others are listed below as not fixed.

review read: D:/ReadTheStupidText-worktrees/reviews/s819-high.md findings 6/6 "the check can pass without the window ever losing focus"

Small findings of review 1 (the first was fixed on the PC, the rest were not):

- `dino-gate-focus.ps1:60`: the result of `SetForegroundWindow` is ignored, so the check could pass with no focus change if Windows refuses it. Fixed on the PC after the review: the check now proves each slow switch, counts the fast ones, and fails when Windows refused them; it also takes the focus away 0 to 80 ms after giving it, the only timing that can reach the race.
- `App.xaml.cs:707`: a deferred Resumed subscriber could run after a Stopped that came in between (no path reaches it); `window.Handler is not null` stays true after Stopped.
- `App.xaml.cs:150`: the subscribers of `CrashReporter`, `AppTrace`, `ScreenAwakeAndWindow`, `OnboardingListenPage` and `NewBooksPushCard` still run inside the activation; the reviewer read each and found no path to the network check, so the VM run (item 1) shows whether the crash is gone.
- `App.xaml.cs:707`: the return value of `Dispatcher.Dispatch` is dropped (false only when the window is closing).
- `AfterActivationTests.cs`: no test that every `window.Resumed +=` in `App.xaml.cs` goes through `ResumedWork`.
- This file: item 2 is reworded and the VM run is done; the Touches line still lists `DinoKeyboard.cs`, `Platforms/Windows/App.xaml.cs` and `dino-gate.ps1`, none of which changed.
Check pass, small findings, not fixed (the script found the crash on the old build and passes on the new one):

- `dino-gate-focus.ps1:178`: no crash check after `Close-Gate`, and nothing at the end proves Dino still answers.
- `dino-gate-focus.ps1:176`: nothing looks for the gate question after the rounds.
- `dino-gate-focus.ps1:182`: Narrator is checked once at its start, not again.
- `dino-gate-focus.ps1:147`: a fast round counts from what `SetForegroundWindow` returns; the window in front is not read.
- `dino-gate-focus.ps1:179`: `Stop-Narrator` runs after `Close-Gate`, so a blocked app can leave Narrator on with `-KeepRunning`.
- `dino-gate-focus.ps1:174`: `Save-Shot` can throw and hide the real failure message.
- `dino-gate-focus.ps1:53` and `:151`: the fixed waits have no `# fixed-wait:` marker.

review read: D:/ReadTheStupidText-worktrees/reviews/s819-medium.md findings 7/7 "nothing proves Dino still answers"

**Verification:** the check of item 3 fails on the code before the fix (or item 1 says why it could not be made to) and passes after it, with no Dino crash in the VM's event log.
