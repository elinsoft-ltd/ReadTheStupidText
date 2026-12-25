### Slice 745 — Dino: animal sounds play on Windows
**Product:** Dino

*Planned (2026-12-25, found by Slice 701 part B, moved out by the plan cleanup). No outside waits.*

**Untried:** that the Windows package holds the animal clips under their old names (nobody has listed the built package for them)

**Touches:** `src/Dino/DinoReader.App/Resources/Raw/animal-sounds/**` (renames), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `tests/Dino/DinoReader.Tests/AnimalSoundClipTests.cs` (under 20 lines), `STORE.md` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/CLAUDE.md` (under 20 lines)

## Why

The Windows package does not honour a `MauiAsset` `LogicalName` that renames a file (seen with the onboarding sample, Slice 701 part B). `DinoReader.App.csproj` renames `animal-sounds/pig.m4a` to `animal-pig.m4a`, so the Windows package likely holds `pig.m4a` while `ReadingClips.cs` opens `animal-pig.m4a` (`AnimalSoundClips.AssetNameOf`), and the animal's slot stays silent. Read from the package and the code on 2026-12-25; not heard on a device (the VM has no sound). Android and iOS are not known to be affected.

## Work

- [ ] 1. (probe) Build the Windows package and list its contents: does it hold `pig.m4a` or `animal-pig.m4a`?
- [ ] 2. Name the files on disk `animal-<kind>.m4a` and stop renaming them in the csproj (`LogicalName="%(Filename)%(Extension)"`), as the onboarding sample does.
- [ ] 3. Update `AnimalSoundClipTests` (folder names are the asset names; the csproj line) and the credits in `STORE.md` if they name the files.

**Analytics:** none: no new screen, button or choice; the existing `AnimalClipCopyFailed` fallback already reports a clip that could not be prepared.

## Verification

- Unit tests green.
- The Windows package lists `animal-pig.m4a`; on Windows the clip is copied into the cache with no `animal_clip` fallback logged.
- Android and iOS: the package still holds `animal-pig.m4a`.
