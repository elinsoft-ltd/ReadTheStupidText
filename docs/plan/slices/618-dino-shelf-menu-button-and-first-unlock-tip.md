### Slice 618 — Dino: a clearer ⋮ button on each book of the unlocked shelf, and a one-time tip that points at it
**Product:** Dino

*Planned 2026-12-11 from the owner's brief (canvas "Dino Reader playlists", row "2026-12-11", screens 11 and 12), settled in RefineScope the same day; not started.*

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/TileOverlay.xaml`, `src/Dino/DinoReader.App/TileOverlay.xaml.cs`, `src/Dino/DinoReader.App/IconView.cs`, `src/Dino/DinoReader.App/ShelfMenuTip.cs` (new), `src/Dino/DinoReader.Core/ShelfMenuTipRule.cs` (new), `src/Dino/DinoReader.App/Platforms/Windows/GalleryPage.Desktop.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs`, `tests/Dino/DinoReader.Tests/**`

split-ok: one owner brief, three slices. This one can be built today; Slice 619 (own music) starts after Slice 598 and Slice 620 (onboarding Music step) starts after Slices 596 and 598. Each is over half a day and useful alone.

## Why

Owner: the menu button on a book is hard to see, and grown-ups do not find what they can do on a story.

## Code facts (read from origin/main 8a6e6ddea, 2026-12-11)

- The button is `MoreButton` in `TileOverlay.xaml:37-49`: a white dot sized by the `TileMoreSize`, `TileMoreRadius` and `TileMoreInset` resources (`GalleryPage.xaml:41-43`, set per width class in `GalleryPage.xaml.cs:1236-1247`; 30/32/36 across, 4/5/6 in), glyph `IconKind.MoreDots`, Ink, size 18, inside a 48 dp tap area.
- It shows only when the shelf is unlocked: `TileMenuRule.ShowMore(unlocked, lapsed)` (`src/Dino/DinoReader.Core/TileMenuRule.cs:6`).
- The menu it opens is the sheet `BookSheet.cs`. Its rows: Read now, Edit pages, Record your voice, Export story, Reorder, Remove from the shelf (`BookSheet.cs:327-331`, `:657`). Which rows show for which kind of book was not mapped.
- No one-time tip or coach mark exists. "Shown once" flags are plain Preferences keys. `IPageOverlay` (`BookSheet.cs:16`) is the overlay interface; `StoryLanguageMenu.PickAsync` (`StoryLanguageButton.cs:447`) is a pop-up anchored to a button.

## Decisions

1. Owner: "When the shelf is unlocked, each book's menu button is a vertical ⋮ in a 34 px white circle (top-right of the cover, 8 px in) with dark dots and a soft shadow, so it's easier to see."
2. Owner: "The first time a grown-up unlocks the shelf, dim the shelf, ring the first book's ⋮ in amber, and show a pop-up pointing at it: "See what you can do on a story", with "Tap the ⋮ button on any book to record voices, move it on the shelf or remove it." (match the app's real ⋮ menu options), and "Got it". Show it only once."
3. Tip body, matched to the real menu (proposed by this session, owner: "ok with all", 2026-12-11): "Tap the ⋮ button on any book to record your voice, edit its pages, move it on the shelf or remove it."
4. Everyone sees the tip once at their next unlock, people who already use the app included (proposed by this session, owner: "ok with all", 2026-12-11).
5. Decided by this session: the circle is 34 across and 8 in at every width class (the three sizes go); the tap area stays 48 dp. "Got it", a tap on the dimmed shelf, Back and Escape all close the tip and all count as shown. The tip is not shown while the shelf is empty; it waits for the first unlock with a book on it. The 30-second lock clock is held while the tip is open.
6. Never mirrored for Farsi and Arabic: the button stays top-right (the app's "never mirror" rule).

## Design

The mock (screens 11 and 12) is **not in the repo**: `docs/design/dino-reader/2026-12-10-playlists/project/` ends at screen 7, and this session could not open the canvas (https://claude.ai/artifact/DJDocwg3bVaHdXZFWtJUaj answered "not found" to the artifact tools and 403 to a plain fetch, 2026-12-11). The values above are the owner's words. Work item 1 copies the mock in; where it differs from this text, the mock wins.

## Work

- [ ] 1. Copy screens 11 and 12 of the canvas row "2026-12-11" into `docs/design/dino-reader/` (`import-claude-design`) and correct this slice to the mock: sizes, colours, the amber ring, the pop-up's shape and place.
- [ ] 2. The button, smallest end-to-end thing: 34 white circle, 8 in from the cover's top-right, vertical three dots in Ink, soft shadow, on Android, iOS and Windows. If `IconKind.MoreDots` draws the dots side by side, add the upright glyph in `IconView.cs`.
- [ ] 3. `ShelfMenuTipRule` (Core, pure, tested): show when the shelf has just been unlocked, it has at least one book, and the key `dino.shelf.menu-tip.shown.v1` is not set.
- [ ] 4. `ShelfMenuTip` (an `IPageOverlay`): a scrim over the shelf, an amber ring round the first book's ⋮, the pop-up with its pointer, the title, the body of decision 3 and "Got it". It follows the first tile's real position at every width, on the phone, the tablet rail layout and Windows. Closing it sets the key.
- [ ] 5. Strings in all 15 languages: the title, the body, "Got it". Screen-reader: the pop-up is announced and "Got it" has focus; on Windows Enter and Escape close it.
- [ ] 6. Android task and iOS task: the ring and pointer sit on the button with the notch, the status bar and the tablet rail; Windows: keyboard focus returns to the first book after closing.

## Verification

- Unit tests: `ShelfMenuTipRuleTests` (first unlock shows, second does not, empty shelf waits, an existing user with no key sees it once).
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`.
- Device checks (Android, iOS, Windows): unlock for the first time, the shelf dims, the ring is on the first book's ⋮, the pop-up reads as written; "Got it" closes it; lock and unlock again, no tip; the ⋮ on every book is the 34 circle and opens the menu; Farsi: the button is still top-right.

#### Not yet verified

_(none yet)_
