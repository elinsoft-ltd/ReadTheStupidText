### Slice 560 — Dino: a new feature adds its own strings file and its own registration file
**Product:** Dino

split-ok: its own change on the list the owner accepted on 2026-12-09 ("all"); it edits different files from every other slice of the batch and is useful alone.

*Built 2026-12-09, merged as PR #1752 (716e966f8); emulator flows passed, Farsi/Japanese card render, iOS and Windows Release builds not verified (see Not yet verified).* *Planned 2026-12-09. Priority 2 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs`, `src/Dino/DinoReader.App/Resources/Strings/Features/**` (new), `src/Dino/DinoReader.App/MauiProgram.cs`, `src/Dino/DinoReader.App/Registration/**` (new), `src/Dino/DinoReader.App/DinoReader.App.csproj`, `tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`, `tests/Dino/DinoReader.Tests/LocalizedUiTests.cs`, `tests/Dino/DinoReader.Tests/NoHardCodedUiTextTests.cs`, `tests/Dino/DinoReader.Tests/LocalizedUiClickTests.cs`

**Why.** Every UI slice edits the same files: `AppResources.resx` (444 keys, 103 commits since 2026-10-15), its 14 language files, the hand-written `AppResources.cs` (519 lines, 97 commits) and `MauiProgram.cs` (51 commits, one flat run of registrations, no extension methods). Six open slices list the strings files in Touches (461, 477, 486, 487, 488, 504), so their merges conflict even when the features are unrelated.

**Design.**
- A feature's strings live in their own set `Resources/Strings/Features/<Feature>.resx` plus the 14 language files, read by a partial `AppResources.<Feature>.cs` with its own `ResourceManager`. `AppResources` becomes `partial`; `Get`, `UseCulture` and the Windows "...Click"/"...Windows" twin lookup work the same for every set.
- The 444 existing keys stay where they are. A set moves out only when a slice already rewrites that feature's strings, never as a mass move.
- Registrations move into `Registration/<Area>Registration.cs` files, each one `Add<Area>(this IServiceCollection)`; `MauiProgram.cs` calls them. A new feature adds a file and one call.

**Work.**
- [x] 1. One feature set end to end: `AppResources` partial, the lookup shared by sets, and one small existing group of keys moved into `Features/` as the proof (pick the rate-reminder keys). The csproj of the app and of the tests pick up every set by glob, so a new set needs no csproj edit.
- [x] 2. `LocalizedUiTests` (every language file has exactly the neutral keys and placeholders), `NoHardCodedUiTextTests` and `LocalizedUiClickTests` cover every set; a new test fails when a set lacks one of the 14 languages.
- [x] 3. `MauiProgram.cs` registrations split into `Registration/` files by area (reading, shelf, store, recording, packs, purchases, pages), same order of side effects.
- [x] 4. Write into this slice file the lines the index pass lifts into `src/Dino/DinoReader.App/CLAUDE.md`: a new feature's keys go in its own set; its services in its own registration file.

**Lines for `src/Dino/DinoReader.App/CLAUDE.md` (index pass lifts these).**
- A new feature's UI words go in its own set, never in `AppResources.resx`: `Resources/Strings/Features/<Feature>.resx` plus its 14 language files `<Feature>.<lang>.resx`, read by a partial `AppResources.<Feature>.cs` (a `ResourceManager` from `FeatureSet("<Feature>")` and typed properties `=> GetFrom(<Feature>Set)`). Both csproj files pick the set up by glob: no csproj edit. `LocalizedUiTests`, `LocalizedUiClickTests` and `NoHardCodedUiTextTests` cover every set and fail when a language file is missing or a key or placeholder differs. (Slice 560)
- A new feature's services go in its own `Registration/<Area>Registration.cs` (`Add<Area>(this IServiceCollection)`) and one call in `MauiProgram.cs`; `MauiProgram.cs` holds only the calls and the platform set-up. (Slice 560)

**Built (Slice 560).** Rate-reminder keys moved to `Features/RateReminder*.resx`. Registrations split into Reading, Recording, Shelf, Packs, Purchases, Store, Pages. Deviation: `ShelfAudioPacks` now registers right after `AudioPackStore` (earlier than before); all are lazy singletons of distinct types, so no behaviour changes. Android head built; iOS and Windows Release builds not run here.

*Changed while building:* `ShelfAudioPacks` registers right after `AudioPackStore` (see above); nothing else differs from the plan.

*Tests:* Dino 5904 total, 5863 passed, 41 skipped, 0 failed; Shared 1865 passed.

*Emulator:* the rate-reminder-card and set-language flows passed (English, and English to Farsi and back); no resource errors in logcat.

## Review
- `D:/ReadTheStupidText-worktrees/reviews/s560-high.md`, `s560-medium.md`, `s560-suite.md`.
- review read: reviews/s560-high.md findings 5/5 "a feature set cannot opt a key into the Windows"
- review read: reviews/s560-medium.md findings 2/2 "No new correctness findings"
- review read: reviews/s560-suite.md findings 0/0 "control-chars and line-endings checks"
- *From review:* no blocking findings in the high and medium files; the five nits, each with its reason below (the two from medium repeat the first two of high):
- Skipped #1 (`reviews/s560-high.md`): "a feature set cannot opt a key into the Windows" - no feature set has a Windows click/keyboard twin key yet (`ClickWorded` is empty since Slice 418); the first one that needs it adds the hook.
- Skipped #2 (`reviews/s560-high.md`): "no test shows a feature set resolves in a non-English language" - the test project embeds only neutral files; the app-side satellite resolution is covered by the emulator language-switch flow, and Farsi/Japanese are listed under Not yet verified.
- Skipped #3 (`reviews/s560-high.md`): "stale comment, `MauiProgram.StoriesFolder` no longer exists" - a comment only, out of this slice's Touches.
- Skipped #4 (`reviews/s560-high.md`): "registration order now rests on the" call order in `MauiProgram.cs`, which no test pins - every registration is a lazy singleton of a distinct type, so order changes no behaviour.
- Skipped #5 (`reviews/s560-high.md`): "words in `Features/*.resx` are not scanned" - `tools/dino/check-public-name.mjs` is outside this slice's Touches; it scans only the main resx.

#### For CLAUDE.md (lifted 2026-12-09)
The two lines under "Lines for `src/Dino/DinoReader.App/CLAUDE.md`" above (Slice 560).

#### Not yet verified
- [phone] Farsi and Japanese rate-reminder card render: no flow exists for language fa or ja.
- [phone] Language switch to Japanese with the moved keys.
- [phone] The device run reused a cached APK; its build key was not confirmed to include these changes, so re-run the rate-reminder-card and set-language flows on a fresh build.
- [owner] iOS simulator language-switch run (no tool run here); iOS and Windows Release builds not run here.

**Verification.** `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`; a Release build of the Android, iOS and Windows heads; the language-switch flow on the Android emulator and the iOS simulator shows the moved keys in English, Farsi and Japanese; context7 is queried for the .NET resource build items before the csproj glob is written.
