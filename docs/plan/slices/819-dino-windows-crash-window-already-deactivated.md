### Slice 819 — Dino: on Windows the app can crash with "Window was already deactivated"
**Product:** Dino

*Planned 2027-01-01.*

**Type:** bug

**Untried:** whether two deactivations in a row reproduce the crash (probe, item 1)

**Analytics:** none: no screen changes; the crash already goes to the crash count.

**Touches:** `src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/App.xaml.cs` (under 20 lines), `tools/desktop-vm/checks/dino-gate.ps1` (over 20 lines)

**Kind:** bug

#### Where it was found

Slice 803, Windows test VM, main 733901bd8, 2027-01-01 15:07:21, once in three probe runs, with Narrator on, on the grown-up gate just after the hold. Board card `readthestupidtext/bug-dino-win-window-deactivated`.

#### Evidence

- `D:/ReadTheStupidText-worktrees/_desktop-vm/crash-evidence/dino-20270101-150725` (`events.txt`, `trace-tail-window-trace.log.txt`): an unhandled `InvalidOperationException: Window was already deactivated` from MAUI's `Window.IWindow.Deactivated`.
- Likely cause (not reproduced, MAUI's source not read): Windows reports a second deactivation with no activation between, and MAUI throws on it. The app's own listener is at `Platforms/Windows/DinoKeyboard.cs:56`.

#### How to see it

No sure way yet. Narrator on, open the gate, finish the hold, and take the focus away from the window several times.

#### Work

- [ ] **1.** Probe: read `Window.Deactivated` in the MAUI version the app uses, then make the crash happen in the VM by taking the focus away repeatedly on the gate with Narrator on. Write what was seen here.
- [ ] **2.** Guard it in the Windows head, so a second deactivation in a row is ignored and the app keeps running. If item 1 shows another cause, fix that one.
- [ ] **3.** A VM check that repeats item 1's steps and fails on a crash in the event log.

**Verification:** the check of item 3 fails on the code before the fix (or item 1 says why it could not be made to) and passes after it, with no Dino crash in the VM's event log.
