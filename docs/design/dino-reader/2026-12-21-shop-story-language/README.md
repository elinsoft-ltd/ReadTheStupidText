# Dino Reader slice 698: shop in the story language (Claude Design canvas)

**Source:** https://claude.ai/artifact/1ZCx7jY23xKo7KRZUx7YL9 (uuid `047f2a4e-7d28-4b5d-9f40-a156a64bf8f2`, version `1797877333-e1d3`), copied on 2026-12-21, byte for byte, with the artifact tools.

**Covers:** Slice 698, `docs/plan/slices/698-dino-shop-story-language.md` (its `#### Design` section names each board).

## Boards

Row 1 is the phone (390 x 844), row 2 the Surface Duo unfolded (867 x 613). Titles are the ones in `project/canvas.json`.

| File (in `project/`) | Title | Size |
|---|---|---|
| `Main.dc.html` | 1 · Shop, stories in English | 390 x 844 |
| `Menu.dc.html` | 2 · Tap the flag: story language | 390 x 844 |
| `Home_fa.dc.html` | 3 · Shop in فارسی: titles change, app text stays English | 390 x 844 |
| `All_fa.dc.html` | 4 · All books in فارسی | 390 x 844 |
| `Book_fa.dc.html` | 5 · Book page in فارسی | 390 x 844 |
| `Preview_fa.dc.html` | 6 · Preview in فارسی | 390 x 844 |
| `Preview_en.dc.html` | 7 · Switch to English on the preview | 390 x 844 |
| `Home_en_back.dc.html` | 8 · Back in the shop: English titles | 390 x 844 |
| `Shelf_fa.dc.html` | 9 · Shelf follows the same choice | 390 x 844 |
| `duo_Main.dc.html` | 1 · Shop, stories in English | 867 x 613 |
| `duo_Menu.dc.html` | 2 · Tap the flag: story language | 867 x 613 |
| `duo_Home_fa.dc.html` | 3 · Shop in فارسی | 867 x 613 |
| `duo_All_fa.dc.html` | 4 · All books in فارسی | 867 x 613 |
| `duo_Book_fa.dc.html` | 5 · Book page in فارسی | 867 x 613 |
| `duo_Preview_fa.dc.html` | 6 · Preview in فارسی | 867 x 613 |
| `duo_Preview_en.dc.html` | 7 · Switch to English on the preview | 867 x 613 |
| `duo_Shelf_fa.dc.html` | 8 · Shelf follows the same choice | 867 x 613 |

## How to read it

Open a `.dc.html` file in a text editor. The sizes, colours and wording are in the inline styles. The page's support script (`support.js`) and the pictures are not copied, so the file does not render in a browser; read the markup. The Farsi about text, author line and preview sentence on the boards are placeholders, not strings to build. The 1 px line at x = 433 on the Duo boards only marks the hinge.

To refresh it, re-copy the canvas (`import-claude-design`), replace the files in `project/` and update the version above.

## The owner's import prompt (verbatim)

```
Implement Slice 698 — docs/plan/slices/698-dino-shop-story-language.md — using the design canvas:
https://claude.ai/artifact/1ZCx7jY23xKo7KRZUx7YL9
(Row 1 = phone, row 2 = Surface Duo unfolded. Each board is clickable. Read the slice doc and plan.md first. The canvas wins on layout and wording; the slice doc's decisions win on behaviour.)

Rule: one story language for the whole app. Book content follows the story language. Everything else stays in the app language.

Follows the STORY language (shop home, All books, book page, preview):
- Book titles on every card and row, and the title on the book page. Use the existing per-language titles (ShippedTitles.cs / the catalogue), not new strings.
- The author/credits line and the "About this book" text on the book page.
- Preview text and preview audio.
- Any text in the story language is set right-to-left with Vazirmatn (Andika stays for Latin story text). Cards keep the app's LTR layout. Only the title text, and the Free/£ pill under it, align right.

Stays in the APP language:
- Store/All books headers, section names (Free books, Just arrived, HIGHLIGHTS…), See all, filters, the "18 books" count.
- Free / New pills, £ prices, Buy, "Listen to 2 pages free", "Ages 3–5 · 16 pages · 7 min".
- The "Free preview · 1 of 2" chip, tab bar / rail, Settings, subscription screens.
- The book page's Languages line is flags only (FlagRing), with "+N more". Drop any language names there.

Language button:
- Reuse the shelf's StoryLanguageButton: a flag in a ring plus a chevron, top-right, shown only when the user has 2+ story languages.
- Add it to the shop home, All books and the book page. On Duo it sits top-right of the right-hand screen.
- Tapping it opens the same menu as on the shelf: flag + name rows, with a tick on the current one.
- Picking a language goes through StoryLanguages.SetPick. Every open shop page redraws at once, the choice is remembered, and the shelf and owned books use it too (screen 9 = shelf with Farsi titles).

Preview:
- Keep its English/فارسی switch. Phone: on the picture, top-right. Duo: on the right-hand screen under the title.
- The switch calls the same StoryLanguages.SetPick. Closing the preview returns to a shop already in that language (phone screens 7→8).

Duo (unfolded) layout, full width like landscape. Nothing may sit on the hinge.
- Shop home: two rows per screen. Left: Free books and Just arrived. Right: Kids' favourites and Popular, 4 across.
- All books: filters, count and the first row on the left; a 4-across grid on the right.
- Book page: cover, title, author, meta, Listen and Buy on the left. About, the Languages flags and "If you like this one" (story-language titles) on the right.
- Preview: picture fills the left screen. Title + chip, language switch, story text and controls on the right.

Data / caching:
- Key the shop's title/catalogue cache on the story language (slice item 1), so switching never shows stale titles.
- A missing string quietly falls back to English, with no label.

Not in this slice: no fallback/"not available in" UI (every book ships in all languages). Don't change the app language.

Do NOT copy the Farsi about text, author line or preview sentence from the canvas; they are placeholders. Use each book's real Farsi data.

Tests:
- Switching from shop home, All books, book page and preview each updates all of them plus the shelf.
- The choice persists across restart.
- The cache is keyed per language.
- App-language strings never change when the story language changes.
- RTL title alignment for Farsi.
- The button is hidden with only 1 story language.

Update the slice doc and plan.md status as usual.
```
