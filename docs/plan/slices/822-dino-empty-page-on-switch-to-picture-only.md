### Slice 822 — Dino: the page is empty for a moment when switching to picture only
**Product:** Dino

*In progress (claimed).*

**Type:** bug

**Untried:** none

**Analytics:** none: a drawing fix on an existing screen.

**Touches:** `src/Dino/DinoReader.Core/PageSwap.cs` (over 20 lines), `src/Dino/DinoReader.App/ReadingSurface.cs` (over 20 lines), `src/Dino/DinoReader.App/PagePictureSwap.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/PageSwapTests.cs` (over 20 lines)

**Kind:** bug

#### Where it was found

Slice 755, S21, build dc2aba768fa6, 2026-12-29. Board card `readthestupidtext/slice-755/bug-mode-switch-blank`.

#### Evidence

- Recording `c3.mp4` of that run: frames 3 and 4 (2.069 s to 2.111 s, 42 ms) show an empty page after the tap on picture only. The log says the picture was swapped `by=at-once`, so the app did not wait for the new picture.
- Likely cause (read from the code): `ReadingSurface.SetMode` drops the old layout and lays the page out again, and `PageSwap.cs:76` treats the same page in another card size as a change that needs no wait.

#### How to see it

On the S21 open a book with words and picture, switch to picture only, and record the screen: one or two frames are empty.

#### Work

- [x] **1.** A change of reading mode is a page swap like any other: the old view stays until the new picture is loaded, also when the picture's card has another size. The rule goes in `PageSwap` with a unit test.
- [x] **2.** The same for the way back, from picture only to words and picture.

**Verification:** the unit test; an S21 recording of both switches read frame by frame: no empty frame, and the log says `by=loaded`.
