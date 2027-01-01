### Slice 797: Dino on Windows: the shelf's list of installed audio never outgrows one 8 KB setting

**Product:** Dino

*In progress (claimed).*

**Untried:** a save of this list failing on a real Windows package (never watched; the limit is Microsoft's documented one and the pair count is an estimate from code)

**Analytics:** none: nothing a user sees is added or changed; a failed scan or save already reports the existing pack fallback (`FallbackReason.PackSyncFailed`).

**Touches:** `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (under 40 lines), `src/Dino/DinoReader.Core/InstalledShelfAudioFile.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/InstalledShelfAudioFileTests.cs` (new) (over 20 lines), `.claude/test-map.json` (under 10 lines)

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

1. [ ] Probe (the smallest run that shows it): on the Windows VM, a test package saves a list built for 29 books in 4 languages, with ids of the real shape, to the preference. Write here its serialised length against 4,096 characters and whether the save threw.
2. [x] On Windows, keep the list in a file in `FileSystem.AppDataDirectory` (written to a `.tmp` beside it, then moved over it). With no file yet, the old preference value is read once and deleted after the first save. Tests: a list of 200 pairs comes back the same; the old value is taken over once; an empty saved list beats the old value; an unreadable file does not become an empty list.
3. [x] A save that fails still tells the pages the list changed, and still reports the fallback. Test: a save that throws raises the change.

## Verification

- `node .github/scripts/test-map.mjs run`.
- The Dino Windows head builds; on the Windows VM the shelf offers the installed story languages after a restart.

## Built

- `InstalledShelfAudioFile` (Core, new): the list in a file, written to `.tmp` then moved over, old preference value read once and dropped after the first save (same pattern as `UsageQueueFile`).
- `InstalledShelfAudioKeeper` (same file): holds the snapshot and the order take, save, raise. A save that throws still raises the change, is rethrown so `ScanGuardedAsync` reports `PackSyncFailed` once, and the next scan saves again even when it finds the same packs. A list unreadable at start is unknown (not empty): reported, nothing written, the first scan saves it and tells the pages.
- `ShelfAudioPacks.cs`: Windows uses `dino.shelfaudio.installed.txt` in `FileSystem.AppDataDirectory`; Android and iOS keep the preference. Not built here (MAUI).
- Tests: `InstalledShelfAudioFileTests` (6). No `.claude/test-map.json` entry: `src/Dino/**` lines already pick them.

### To check on the PC

- Item 1 (probe on the Windows VM) is still open.
- Build the Windows head; after a restart the shelf offers the installed story languages.
- Release Windows build: `tools/desktop-vm/Build-TestPackage.ps1 -App dino`.
