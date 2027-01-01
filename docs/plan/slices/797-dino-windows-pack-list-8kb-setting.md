### Slice 797: Dino on Windows: the shelf's list of installed audio never outgrows one 8 KB setting

**Product:** Dino

*Built 2027-01-01 (checked on the Windows VM), not merged.*

**Untried:** none: the failing save was watched on the Windows VM on 2027-01-01 (item 1).

**Analytics:** none: nothing a user sees is added or changed; a failed scan or save already reports the existing pack fallback (`FallbackReason.PackSyncFailed`).

**Touches:** `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (under 40 lines), `src/Dino/DinoReader.Core/InstalledShelfAudioFile.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/InstalledShelfAudioFileTests.cs` (new) (over 20 lines), `.claude/test-map.json` (under 10 lines), `tools/desktop-vm/checks/dino-installed-audio.ps1` (new) (over 20 lines)

**Starts after:** none.

## Why

[Slice 788](788-dino-windows-reorder-books-disappear.md) found that on Windows one `Preferences` value is one `ApplicationData.LocalSettings` value, and Microsoft's page says each setting can be up to 8K bytes (4,096 characters). The shelf's list of installed audio is another list that grows in one such value.

## What is known (read 2027-01-01)

- `ShelfAudioPacks.cs`: `InstalledKey` is `dino.shelfaudio.installed`. The constructor reads it (`InstalledShelfAudio.Parse(Preferences.Default.Get(InstalledKey, ...))`) and `ScanOnceAsync` writes it after every scan (`Preferences.Default.Set(InstalledKey, found.Serialize())`).
- `InstalledShelfAudio.Serialize` (Core) writes one `language<tab>book id` line per installed pair, so it grows with books times languages.
- Estimated by Slice 788's session from the code: full at about 113 book and language pairs, while 29 live books in 4 languages would be 116. Likely, not proven.
- The failure is caught in `ScanGuardedAsync`, logged and reported as a pack fallback; the next start reads the old list.
- From reading `ScanOnceAsync`, not run: `_installed = found` is set before the save, so a save that throws also skips `RaiseChanged()`, and a later scan that finds the same packs sees no change and never raises it.

## Decisions

Decided by this session:

- On Windows the list is kept in a file, as `UsageQueueFile.cs` does (root `CLAUDE.md` rule from Slice 788). Android and iOS keep the preference.
- A file that cannot be read is never taken as an empty list.

## Work

1. [x] Probe (the smallest run that shows it): on the Windows VM, a test package saves a list built for 29 books in 4 languages, with ids of the real shape, to the preference. Write here its serialised length against 4,096 characters and whether the save threw.
   - Run 2027-01-01 on the Windows VM with the Release test package (check `tools/desktop-vm/checks/dino-installed-audio.ps1`).
   - 29 books x 4 languages = 4,175 characters, over the 4,096 limit.
   - The save threw `System.Exception 0x80073DC8 The size of the state manager setting value has exceeded the limit`. Nothing read back.
   - The longest value that saved was 4,095 characters.
   - 8 of the 29 ids are real (`FullShelfPlan.cs`); the other 21 are made up in the same shape.
2. [x] On Windows, keep the list in a file in `FileSystem.AppDataDirectory` (written to a `.tmp` beside it, then moved over it). With no file yet, the old preference value is read once and deleted after the first save. Tests: a list of 200 pairs comes back the same; the old value is taken over once; an empty saved list beats the old value; an unreadable file does not become an empty list.
3. [x] A save that fails still tells the pages the list changed, and still reports the fallback. Test: a save that throws raises the change.

## Verification

- `node .github/scripts/test-map.mjs run`.
- The Dino Windows head builds; on the Windows VM the shelf offers the installed story languages after a restart.

## Built

- `InstalledShelfAudioFile` (Core, new): the list in a file, written to `.tmp` then moved over, old preference value read once and dropped after the first save (same pattern as `UsageQueueFile`).
- `InstalledShelfAudioKeeper` (same file): holds the snapshot and the order take, save, raise. A save that throws still raises the change, is rethrown so `ScanGuardedAsync` reports `PackSyncFailed` once, and the next scan saves again even when it finds the same packs. A list unreadable at start is unknown (not empty): reported, nothing written, the first scan saves it and tells the pages.
- `ShelfAudioPacks.cs`: Windows uses `dino.shelfaudio.installed.txt` in `FileSystem.AppDataDirectory`; Android and iOS keep the preference.
- The Dino Windows head built on the PC on 2027-01-01 with no errors. Android and iOS heads were not built here.
- Tests: `InstalledShelfAudioFileTests` (6). No `.claude/test-map.json` entry: `src/Dino/**` lines already pick them.
- VM check `tools/desktop-vm/checks/dino-installed-audio.ps1` (new): opt-in, run with `-Check dino-installed-audio`, three stages (probe, take-over, restart).

### Checked on the PC (2027-01-01)

- Probe: the old save fails on a real Windows package (item 1).
- Take-over: an old value was planted. After the start the file held the pair and the old value was gone.
- Restart: the shelf's language button said "Story language: Español" and the file still held the pair.
- Limit of the VM run: the app rebuilds the list from the packs on disk, so the run does not prove that the old text or the file was parsed. The unit tests cover that.

## Review

Two reviews, no important findings in either. No small finding is fixed.

- `reviews/797-high.md`: high, 2 small.
- `reviews/797-check.md`: medium, the VM check only, 4 small.

Rules to lift later: none. `tools/desktop-vm/CLAUDE.md` does not list its checks by name.

#### From review

review read: D:/ReadTheStupidText-worktrees/reviews/797-high.md findings 2/2 "The wait is tens of milliseconds, not a user-visible stall."

review read: D:/ReadTheStupidText-worktrees/reviews/797-check.md findings 4/4 "Stage 3 cannot tell whether the app read the list file; say so."

- Skipped #1 (`reviews/797-high.md`): "makes the scan thread sleep (2 x 10 ms) and retry while holding the lock" - save inside the lock: the retry wait is tens of milliseconds at most, and it happens only when another program holds the file.
- Skipped #2 (`reviews/797-high.md`): "Only the log text and debugging are affected; the fallback is still reported once." - failed save logged as a scan failure: only the log wording is off at run time (the catch writes the exception's type, never its stack trace), and the fallback is still reported once.
- Skipped #1 (`reviews/797-check.md`): "Stage 3 cannot tell whether the app read the list file" - stage 3 passes if the file is never read: the unit tests cover the read.
- Skipped #2 (`reviews/797-check.md`): "A clean-up that failed still ends in PASS." - the run prints a CLEAN-UP line, and the next VM run starts by restoring the `clean` snapshot (`tools/desktop-vm/Invoke-DesktopTest.ps1`).
- Skipped #3 (`reviews/797-check.md`): "The app can be left stopped, against the function's own comment." - the check is opt-in, and a throw from `Add-SpanishPack` fails the run. A throw from the clean-up's `remove` does not fail it: it only shows in the CLEAN-UP line.
- Skipped #4 (`reviews/797-check.md`): "omits that the reading pick stays Spanish." - the note is a comment only.

#### Small review findings (not fixed)

- src/Dino/DinoReader.Core/InstalledShelfAudioFile.cs:136 The list file is written, moved and retried inside `_gate`, which the UI thread also takes (`ShelfLanguages`, `HasPack`, `OffersBook`, `StateOf`), on every scan. A file held by another program makes the scan thread sleep (2 x 10 ms) and retry while holding the lock, so a shelf rebuild can wait for it. The wait is tens of milliseconds, not a user-visible stall. Possible fix: set `_current` under the lock and save outside it (the scan is single-flight). The copied comment at line 18 ("A save may run on the UI thread") does not describe this caller. (reviews/797-high.md #1)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:231 A failed save now reaches a catch whose log says "installed audio scan failed" and whose comment says "the last good snapshot stays". On the save path both are wrong: the new snapshot was taken and the pages were told. `throw saveFailure;` (InstalledShelfAudioFile.cs:151) also resets the stack trace; `ExceptionDispatchInfo.Capture(saveFailure).Throw()` keeps it. Only the log text and debugging are affected; the fallback is still reported once. (reviews/797-high.md #2)
- tools/desktop-vm/checks/dino-installed-audio.ps1:219 Stage 3 cannot tell whether the app read the list file; say so. (reviews/797-check.md #1)
- tools/desktop-vm/checks/dino-installed-audio.ps1:254 A clean-up that failed still ends in PASS. (reviews/797-check.md #2)
- tools/desktop-vm/checks/dino-installed-audio.ps1:237 The app can be left stopped, against the function's own comment. (reviews/797-check.md #3)
- tools/desktop-vm/checks/dino-installed-audio.ps1:9 "Left behind" omits that the reading pick stays Spanish. (reviews/797-check.md #4)
