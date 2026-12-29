### Slice 745 — Dino: animal sounds play on Windows
**Product:** Dino

*Built 2026-12-26 (commit 989025e42, in a cloud batch), merged as PR #2635 (a99a1b21d); not live yet: it ships with the next batched release.*

**Touches:** `src/Dino/DinoReader.App/Resources/Raw/animal-sounds/**` (renames), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `src/Dino/DinoReader.Core/AnimalSoundClips.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/AnimalSoundClipTests.cs` (under 20 lines), `STORE.md` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/CLAUDE.md` (under 20 lines)

## Why

The Windows package does not honour a `MauiAsset` `LogicalName` that renames a file (seen with the onboarding sample, Slice 701 part B). `DinoReader.App.csproj` renames `animal-sounds/pig.m4a` to `animal-pig.m4a`, so the Windows package holds `pig.m4a` (confirmed 2026-12-26, item 1) while `ReadingClips.cs` opens `animal-pig.m4a` (`AnimalSoundClips.AssetNameOf`), and the animal's slot stays silent. Read from the package and the code on 2026-12-25; not heard on a device (the VM has no sound). Android and iOS are not known to be affected.

## Work

1. [x] (probe) Build the Windows package and list its contents: does it hold `pig.m4a` or `animal-pig.m4a`? **`pig.m4a`** (2026-12-26: it holds `pig.m4a` and no `animal-pig.m4a`, all 15 clips unprefixed. Listed the released `DinoReader.App_1.150.9.0_x64.msix` of release `dino-v1.150.9` instead of building; the 26 Windows test packages already built between 2026-12-25 10:48 and 2026-12-26 18:41 were also listed; all hold `pig.m4a` and `cow.m4a`, none holds `animal-pig.m4a`).
2. [x] Name the files on disk `animal-<kind>.m4a` and stop renaming them in the csproj (`LogicalName="%(Filename)%(Extension)"`), as the onboarding sample does.
3. [x] Update `AnimalSoundClipTests` (folder names are the asset names; the csproj line) and the credits in `STORE.md` if they name the files.

**Analytics:** none: no new screen, button or choice; the existing `AnimalClipCopyFailed` fallback already reports a clip that could not be prepared.

## Verification

- Unit tests green.
- The Windows package lists `animal-pig.m4a`; on Windows the clip is copied into the cache with no `animal_clip` fallback logged.
- Android and iOS: the package still holds `animal-pig.m4a`.

*Verified 2026-12-26 on head 989025e42:*

- `AnimalSoundClipTests`: 24 of 24 in the cloud run.
- GitHub runs green: tests 52015887928 (shared, shared-windows), dinoreader 52015887841 (test, test-windows, suite), release-scripts 52015887881, dinoreader-windows 52015887854 (x64 and ARM64), dinoreader-android 52015887835.
- Windows test package `dino-windows-e7c54c66468f`: 15 `animal-<kind>.m4a` in the package root, no bare animal name.
- Android debug package `dino-android-dbg-e7c54c66468f`: 15 `assets/animal-<kind>.m4a`, no bare name.

**Untried:** on Windows, the app starting, a page turning and a voiced read copying an animal clip with this package; the iOS package's contents.

## Not yet verified

- [session] Windows VM: the app starts, a book opens and its page turns with this package. Not run on 2026-12-26, tried twice: first the PC had under 8 GB of free memory, which the VM start needs, then Slice 565 held the PC lock for a measurement. Command: `pwsh -NoProfile -File tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check dino-open-book -Package <msix>`; `dino-page-turn` runs only in the full default list.
- [session] Windows VM: a voiced read of a page with an animal copies the clip into the cache folder `animal-sounds-<version>` with no `animal_clip` fallback logged. No scripted check starts a voiced read of such a page and looks in that folder, so this needs one; not run.
- [cloud] iOS: the package holds `animal-pig.m4a`; pull requests build no iOS package, so list the next iOS build's contents.

## Review

`D:/ReadTheStupidText-worktrees/reviews/s745-medium.md` (medium, head 989025e42, Important findings: 0, no small findings).

`D:/ReadTheStupidText-worktrees/reviews/s745-high.md` (high, head 1d54d992d, Important findings: 0, 2 small). The merge gate asks for the high pass when files are only renamed, because their size reads as unknown.

*From review:* two small findings, left as they are:

- small: the new rule in `src/Dino/DinoReader.App/Platforms/Windows/CLAUDE.md` repeats the `MauiAsset` rule in `src/Dino/DinoReader.App/CLAUDE.md`; the index pass keeps one copy, the one in the app file (done 2026-12-27).
- small: this feature branch edits a `CLAUDE.md`; the file is in this slice's Touches.

review read: D:/ReadTheStupidText-worktrees/reviews/s745-medium.md findings 0/0 "all 15 clips are renamed to animal-<kind>.m4a on disk"
review read: D:/ReadTheStupidText-worktrees/reviews/s745-high.md findings 2/2 "the two copies drift, and this one is not loaded when someone edits the csproj or the clips"
