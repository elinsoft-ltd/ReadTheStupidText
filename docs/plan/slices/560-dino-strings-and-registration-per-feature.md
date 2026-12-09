### Slice 560 — Dino: a new feature adds its own strings file and its own registration file
**Product:** Dino

split-ok: its own change on the list the owner accepted on 2026-12-09 ("all"); it edits different files from every other slice of the batch and is useful alone.

*Planned 2026-12-09. Priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs`, `src/Dino/DinoReader.App/Resources/Strings/Features/**` (new), `src/Dino/DinoReader.App/MauiProgram.cs`, `src/Dino/DinoReader.App/Registration/**` (new), `src/Dino/DinoReader.App/DinoReader.App.csproj`, `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`, `tests/Dino/DinoReader.Tests/LocalizedUiTests.cs`, `tests/Dino/DinoReader.Tests/NoHardCodedUiTextTests.cs`, `tests/Dino/DinoReader.Tests/LocalizedUiClickTests.cs`

**Why.** Every UI slice edits the same files: `AppResources.resx` (444 keys, 103 commits since 2026-10-15), its 14 language files, the hand-written `AppResources.cs` (519 lines, 97 commits) and `MauiProgram.cs` (51 commits, one flat run of registrations, no extension methods). Six open slices list the strings files in Touches (461, 477, 486, 487, 488, 504), so their merges conflict even when the features are unrelated.

**Design.**
- A feature's strings live in their own set `Resources/Strings/Features/<Feature>.resx` plus the 14 language files, read by a partial `AppResources.<Feature>.cs` with its own `ResourceManager`. `AppResources` becomes `partial`; `Get`, `UseCulture` and the Windows "...Click"/"...Windows" twin lookup work the same for every set.
- The 444 existing keys stay where they are. A set moves out only when a slice already rewrites that feature's strings, never as a mass move.
- Registrations move into `Registration/<Area>Registration.cs` files, each one `Add<Area>(this IServiceCollection)`; `MauiProgram.cs` calls them. A new feature adds a file and one call.

**Work.**
- [ ] 1. One feature set end to end: `AppResources` partial, the lookup shared by sets, and one small existing group of keys moved into `Features/` as the proof (pick the rate-reminder keys). The csproj of the app and of the tests pick up every set by glob, so a new set needs no csproj edit.
- [ ] 2. `LocalizedUiTests` (every language file has exactly the neutral keys and placeholders), `NoHardCodedUiTextTests` and `LocalizedUiClickTests` cover every set; a new test fails when a set lacks one of the 14 languages.
- [ ] 3. `MauiProgram.cs` registrations split into `Registration/` files by area (reading, shelf, store, recording, packs, purchases, pages), same order of side effects.
- [ ] 4. Write into this slice file the lines the index pass lifts into `src/Dino/DinoReader.App/CLAUDE.md`: a new feature's keys go in its own set; its services in its own registration file.

**Verification.** `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; a Release build of the Android, iOS and Windows heads; the language-switch flow on the Android emulator and the iOS simulator shows the moved keys in English, Farsi and Japanese; context7 is queried for the .NET resource build items before the csproj glob is written.
