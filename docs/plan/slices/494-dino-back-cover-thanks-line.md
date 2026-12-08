# Slice 494 — Dino: a book's back cover can thank someone, in the reading language
**Product:** Dino

*Plan cleanup check 2026-12-05:* verdict keep open. Nothing is built on origin/main (no `thanksByLanguage`, no `Thanks` line kind in `src/Dino`, `tools/dino`, `tests/Dino`; `BackCover.cs` last changed by Slice 405). The only trace is the draft text in `content/dino/gol-baghali-cat/art.md` ("Back-cover thanks"). No outside wait; all items are own work and still open.

*Built (merged 2026-12-06, PR #1573, d9c3992b7; not live until the driver's batched release, since every merge that night used a [skip ci] subject); suite PASS (`reviews/s494-suite.md`); the back cover on a device and a native read of the translations are not yet verified (see below).* The owner asked for it on 2026-12-02 for the book «یه گربه بود گُل‌باقالی» (Golbaghali Kitten, `gol-baghali-cat`): "in the credits page, add a line for soudabeh salem for bringing this folk song to children's heart or something like that, basically thanking her." Then: "and do more than this. refer to her composing the song and say to listen to her album search "Ye Gorbe Bud" so something like that".

**Touches:** `src/Dino/DinoReader.Core/BackCover.cs`, `src/Dino/DinoReader.Core/StoryJson.cs`, `src/Dino/DinoReader.App/BackCoverText.cs`, `tools/dino/DinoReader.BookBuilder/Books.cs`, `tools/dino/DinoReader.BookBuilder/BookHash.cs`, `tests/Dino/DinoReader.Tests/BackCoverThanksTests.cs`, `content/dino/gol-baghali-cat/book.json`, this file.

## Why

The back cover (Slice 237) can show only six kinds of line: StoryBy, OriginalStoryBy, TraditionalTale, RetoldBy, Illustration and Date. `book.json` feeds them only through `storyBy`, `retold`, `illustration`, `added` and `namesByLanguage`. There is no way to thank someone who neither wrote nor drew the book. Putting Soudabeh Salem in `storyBy` would name her as the writer. The song is a traditional rhyme (Golpooneh: the album «برگرفته از ترانه‌های نوازش فرهنگ شفاهی کودکان است»).

## Work

- [x] `book.json` gets an optional `thanksByLanguage`: one whole sentence per language code (all 15 languages), written by the book's writer like any translation. When it's absent, nothing changes for any existing book.
- [x] `BackCover` carries it. A new line kind, `Thanks`, is shown last before the date, and only when the book has a sentence for the reading language. When a language is missing it falls back to English, never an empty line.
- [x] `BackCoverEnglish` (the credits-page text an older app reads as a last page) adds the English sentence, so an older app also shows it.
- [x] The app's back cover (`BackCoverText.cs`) draws the line in the reading language, right to left for fa and ar.
- [x] Tests: a book with thanks shows the line in en, fa and one more language; a book without it shows exactly the six lines as today; a missing language falls back to English; the hash and equality include the new field.
- [x] `gol-baghali-cat`'s `book.json` gets the thanks in all 15 languages. The owner, 2026-12-02, added: "refer to her composing the song and say to listen to her album search "Ye Gorbe Bud"". English: "With thanks to Soudabeh Salem, who composed the music for this old rhyme and brought it to children's hearts. Listen to her song: search for "Ye Gorbe Bud"." Farsi: «با سپاس از سودابه سالم که برای این ترانه‌ی قدیمی آهنگ ساخت و آن را به دل بچه‌ها رساند. آهنگش را گوش کنید: «یه گربه بود» را جستجو کنید.» The search words stay "Ye Gorbe Bud" (Latin) or «یه گربه بود» in every language, since that is what finds the song. It never says she wrote the words: the rhyme is traditional; she composed the music (Golpooneh, album «ترانه‌های مادر و کودک», Dey 1399).
- [x] The thanks may be two sentences: the back cover wraps the line rather than cutting it.

## Decisions

- One free sentence per language rather than "Thanks to {name}" with a template: the owner's wording ("for bringing this folk song to children's heart") does not fit a fixed template, and every book's writer already writes 15 translations.
- No print-app change (`D:\print-the-damn-book`, owner rule): the printed back cover comes from the English credits page in `story.json`, which this slice extends.

*Changed while building:* the `Touches` line was cut to the files the slice changed. `book check` now validates `thanksByLanguage` (language keys must be app languages, no blank sentence, `en` required as the fallback and the older-app text). `BookHash` leaves out an empty `thanksByLanguage: {}`. `BackCover.Lines()` adds the Thanks entry only when a sentence is non-blank, and its comment is updated. A test pins that existing books keep their hash.

#### From review

review read: `reviews/s494-back-cover-thanks-high.md` findings 7/7 "no validation of `thanksByLanguage`"
review read: `reviews/s494-back-cover-thanks-medium.md` findings 2/2 "equality compares untrimmed thanks but ThanksIn trims"

Fixed from the high file: 1, 2, 4, 6, 7. Left alone, with reasons below: high 3 and 5, medium 1 and 2.

- Skipped #3 (`reviews/s494-back-cover-thanks-high.md`): "When the thanks sentence falls back to English, it is drawn inside a label whose `FlowDirection` comes from the reading language (`BackCoverPages.cs` lines 251 and 318), not from the sentence's language." - the slice says fall back to English; drawing a fallback in the label's direction is existing behaviour for every fallback.
- Skipped #5 (`reviews/s494-back-cover-thanks-high.md`): "`BackCoverEnglish.PageText` reads only `ThanksIn("en")`." - `check` now requires an `en` sentence (finding 1), so the older-app credits line always exists.
- Skipped #1 (`reviews/s494-back-cover-thanks-medium.md`): "Lines() adds a Thanks line if any language holds a non-blank sentence" - `en` is mandatory through the `check` from high finding 1, so `ThanksIn` never returns null for a checked book.
- Skipped #2 (`reviews/s494-back-cover-thanks-medium.md`): "render the same but compare unequal" - `check` rejects blank values, and a whitespace-only difference has no effect a reader can see.

#### Not yet verified

- [x] English and Farsi thanks sentences read and accepted by the owner, 2026-12-06 ("Slice 494 is ok"). The other 13 are machine drafts that ship as they are (owner, 2026-12-06: the owner reviews only English and Farsi).
- [device] The back cover draws the thanks line wrapped, and right to left for fa and ar, on Android, iOS and Windows.
