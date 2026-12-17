### Slice 657 — Dino: the plain store cover fits a title word of 11 letters ("DESTINATION")
**Product:** Dino

*Built, merged as PR #2129 (2026-12-16).*

*Plan-cleanup check 2026-12-16 (second, 03:03): keep open, not started, no waits. `git grep MaxCharsPerLine origin/main` still `= 10` at `StoreBuilder.cs:181`; `StoreBuilder.cs:84` shows the plain cover is drawn when `CoverStyle != Picture` or `CoverFile` is null; no `destination-seagull-island` on main; 19 `cover-thumb.jpg`. Nothing moved out.*

*Plan-cleanup check 2026-12-16: keep open, not started, no waits. origin/main: `StoreBuilder.cs:181` still `MaxCharsPerLine = 10`; no commit to it since Slice 463/422. `content/dino/` has 19 `cover-thumb.jpg` (a thumbnail exists only for a picture cover, since `CoverBytes` fails without one) and no `destination-seagull-island` folder yet. So Decision 3's claim is only partly read: story.json `CoverStyle` still not read per book; the builder must do that read in item 3. Item 2's "in the folder" pass needs the book on main (a start condition, not a wait: the new wrap case proves the limit alone).*

*Plan-cleanup check 2026-12-15: keep open, not started, no waits. Checked on origin/main: `StoreBuilder.cs:181` still `private const int MaxCharsPerLine = 10`; no slice code merged. Item 3's check (read-only): `content/dino/` holds 19 book folders and 19 `cover-thumb.jpg` files (every folder has one), so no book relies on the plain colour cover today; the CoverStyle of each story.json was not read, only the thumbnails. The `destination-seagull-island` folder is not on main yet; item 2's "in the folder" pass needs that book merged first, otherwise the new wrap case alone proves the limit.*

**Touches:** `tools/dino/DinoReader.BookBuilder/StoreBuilder.cs`, `tests/Dino/DinoReader.Tests/StoreStoryTests.cs`, this file.

**Migrations:** none.

**Why:** the owner's new book *Destination Seagull Island* (title approved by the owner, 2026-12-15) fails `StoreStoryTests.EveryStoreTitle_FitsTheCoverFont`. The plain colour cover that `StoreBuilder.cs:86` draws from the title (`StoreCover.Render`) wraps at `MaxCharsPerLine = 10` (`StoreBuilder.cs:181`), and "DESTINATION" is one word of 11 letters. The title is the owner's and stays; a store book may not change `tools/` or `tests/`, so the limit moves here.

**Found in code (origin/main 14edb3a34):** a letter is 5 cells × `Scale` 4 = 20 px with a 4 px gap, so 11 letters are 11 × 20 + 10 × 4 = 260 px, inside the 288 px `Width`. Two tests hold the old limit: `TheCoverTitle_WrapsOnWholeWords_AtTenLettersAtMost` (`StoreStoryTests.cs:388`) and `EveryStoreTitle_FitsTheCoverFont` (:397), both with a literal `10`.

**Decisions:**
1. Raise `MaxCharsPerLine` to 11 (the coordinator's call: it fits the width, and keeps every book's plain cover working; no skip for books with a drawn cover).
2. The two tests read the limit from one place (`StoreCover.MaxCharsPerLine` made `internal`) instead of a literal, and the wrap test gets a case `"Destination Seagull Island"` → 3 lines.
3. Existing books whose titles wrap differently at 11 get a new plain cover on their next upload only; no backfill is needed, since every store book in the folder ships its own drawn `cover.jpg` (check that claim before building and record it here).

**Work items:**
1. [x] `MaxCharsPerLine = 11`, `internal`: already on main (`StoreBuilder.cs:181`, no edit needed). Centring checked by arithmetic, not by a picture: an 11-letter line is 11 x 24 - 4 = 260 px, `left = (288 - 260) / 2 = 14`, so 14 px each side (ink ends at 274); `DrawLine` centres every line the same way. No rendered copy was looked at.
2. [x] Tests use the constant and have the `"Destination Seagull Island"` -> 3 lines case: already on main (`StoreStoryTests.cs:369-374`, no edit needed). `StoreStoryTests` 172/172 green here, with `destination-seagull-island` in the folder.
3. [x] Item 3's check: no book's `book.json` or folder holds a `CoverStyle`; all 20 `content/dino/*` folders (16 store, the rest starters) have both `cover.jpg` and `cover-thumb.jpg`, and `CoverBytes` draws the plain colour cover only when a story has no picture cover. So every shipped book uses its drawn cover and the 11-letter limit changes no existing store cover. The per-book `CoverStyle` value itself is set when the story is built, not stored in the folder, so it was not read per book.

*Not yet verified (added by Slice 668 item 17):* item 1's centring was ticked from arithmetic only (an 11-letter line is 260 px wide, 14 px each side); no rendered cover was looked at. A rendered "Destination Seagull Island" plain cover, the 11-letter line inside the 288 px edge and centred, still needs a look (`[session]` check in `docs/plan/unverified.md`).

## Test plan
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj --filter StoreStoryTests` green.
- A rendered "Destination Seagull Island" cover, the 11-letter line inside the 288 px edge.
