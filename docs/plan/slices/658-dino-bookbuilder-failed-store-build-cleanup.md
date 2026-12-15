### Slice 658 — BookBuilder: a failed store-book build hides its real error

**Product:** Dino

*Planned 2026-12-15 (proposed by the plan-cleanup check of Slice 637's leftover line; not started).*

**Why:** In `tools/dino/DinoReader.BookBuilder/BookCommands.cs`, `TryWriteStoreBookAsync` (and `TryWriteStarterPackageAsync`) catch a build failure and then call `File.Delete` on paths under `StoreBuilder.StoreFolder()/<spec.Id>`. `File.Delete` throws `DirectoryNotFoundException` when that folder was never created, so the cleanup hides the real build error (found in Slice 637; code read on origin/main 2026-12-15, 6 such `File.Delete(Path.Combine(folder, ...))` lines, no `Directory.Exists`).

**Work:**
- [ ] 1. Make the cleanup tolerate a missing folder (check `Directory.Exists(folder)` first, or delete through a helper that ignores a missing folder) in both methods.
- [ ] 2. Always return the original `e.Message` problem text.
- [ ] 3. A test: a failing build into a missing store folder returns "<stem> did not build: <real message>", not `DirectoryNotFoundException`.

**Touches:** tools/dino/DinoReader.BookBuilder/BookCommands.cs, tests/Dino
