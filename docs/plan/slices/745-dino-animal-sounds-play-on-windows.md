### Slice 745 — Dino: animal sounds play on Windows
**Product:** Dino

*Planned (2026-12-25, found by Slice 701 part B, moved out by the plan cleanup). No outside waits.*

*Plan cleanup 2026-12-26: keep open. The fault is confirmed (item 1); items 2 and 3 are left. No open PR, no wait. `AnimalSoundClips.cs` added to Touches: its `FileNameOf` is documented as the name on disk, and the test and `ReadingClips.cs` use it.*

**Untried:** none since 2026-12-26 (was: that the Windows package holds the animal clips under their old names; confirmed, item 1)

**Touches:** `src/Dino/DinoReader.Core/AnimalSoundClips.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Raw/animal-sounds/**` (renames), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `tests/Dino/DinoReader.Tests/AnimalSoundClipTests.cs` (under 20 lines), `STORE.md` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/CLAUDE.md` (under 20 lines)

## Why

The Windows package does not honour a `MauiAsset` `LogicalName` that renames a file (seen with the onboarding sample, Slice 701 part B). `DinoReader.App.csproj` renames `animal-sounds/pig.m4a` to `animal-pig.m4a`, so the Windows package holds `pig.m4a` (confirmed 2026-12-26, item 1) while `ReadingClips.cs` opens `animal-pig.m4a` (`AnimalSoundClips.AssetNameOf`), and the animal's slot stays silent. Read from the package and the code on 2026-12-25; not heard on a device (the VM has no sound). Android and iOS are not known to be affected.

## Work

1. [x] (probe) Build the Windows package and list its contents: does it hold `pig.m4a` or `animal-pig.m4a`? (2026-12-26: it holds `pig.m4a` and no `animal-pig.m4a`, all 15 clips unprefixed. Listed the released `DinoReader.App_1.150.9.0_x64.msix` of release `dino-v1.150.9` instead of building.)
2. [ ] Name the files on disk `animal-<kind>.m4a` and stop renaming them in the csproj (`LogicalName="%(Filename)%(Extension)"`), as the onboarding sample does.
3. [ ] Update `AnimalSoundClipTests` (folder names are the asset names; the csproj line) and the credits in `STORE.md` if they name the files.

**Analytics:** none: no new screen, button or choice; the existing `AnimalClipCopyFailed` fallback already reports a clip that could not be prepared.

## Verification

- Unit tests green.
- The Windows package lists `animal-pig.m4a`; on Windows the clip is copied into the cache with no `animal_clip` fallback logged.
- Android and iOS: the package still holds `animal-pig.m4a`.
