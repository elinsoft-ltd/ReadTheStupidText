### Slice 658 — BookBuilder: a failed store-book build hides its real error

**Product:** Dino

*Built 2026-12-15, PR #2082, merged 2026-12-15. No device check needed (BookBuilder dev tool only).*

**Why:** In `tools/dino/DinoReader.BookBuilder/BookCommands.cs`, `TryWriteStoreBookAsync` (and `TryWriteStarterPackageAsync`) catch a build failure and then call `File.Delete` on paths under `StoreBuilder.StoreFolder()/<spec.Id>`. `File.Delete` throws `DirectoryNotFoundException` when that folder was never created, so the cleanup hides the real build error (found in Slice 637; code read on origin/main 2026-12-15, 6 such `File.Delete(Path.Combine(folder, ...))` lines, no `Directory.Exists`).

**Work:**
- [x] 1. Make the cleanup tolerate a missing folder (check `Directory.Exists(folder)` first, or delete through a helper that ignores a missing folder) in both methods.
- [x] 2. Always return the original `e.Message` problem text.
- [x] 3. A test: a failing build into a missing store folder returns "<stem> did not build: <real message>", not `DirectoryNotFoundException`.

**Touches:** tools/dino/DinoReader.BookBuilder/BookCommands.cs, tests/Dino

#### Built

- `BookCommands.cs`: new `DeleteHalfWrittenPackages(spec)` helper, a no-op when the store folder is missing, used by both `TryWriteStoreBookAsync` and `TryWriteStarterPackageAsync`; both now always return "<stem> did not build: <e.Message>". `TryWriteStoreBookAsync` is now `internal` so the test can call it.
- Test `Slice658_AStoreBookThatFailsBeforeItsStoreFolderExistsReturnsTheRealMessage` in `tests/Dino/DinoReader.Tests/BookBuilderTests.cs`.
- Checks run: DinoReader.Tests 6796 total, 0 failed; Shared.Tests 1887 passed.

#### From review

- review read: `D:/ReadTheStupidText-worktrees/reviews/658-high.md` findings 5/5 "the three File.Delete calls after the Directory.Exists check can still throw"
- One high pass, 0 important, 5 small; no second review (no important finding).
- Skipped #1 (`reviews/658-high.md`): "can still throw" - the unguarded deletes are pre-existing and outside this slice (it fixes the missing folder); small, listed not fixed (reconstructed).
- Skipped #2 (`reviews/658-high.md`): "process-wide static StoreBuilder.OutputFolder" - the same race already exists between other users of that static; small, listed not fixed (reconstructed).
- Skipped #3 (`reviews/658-high.md`): "only TryWriteStoreBookAsync is tested" - both methods share `DeleteHalfWrittenPackages` and the starter path always creates the folder first; small, listed not fixed (reconstructed).
- Skipped #4 (`reviews/658-high.md`): "ties it to the Books.Folder wording" - small, listed not fixed (reconstructed).
- #5 (status line still "In progress") applied by this docs pass.

#### For CLAUDE.md

None.

#### Not yet verified

None; no device or live check applies (BookBuilder dev tool).
