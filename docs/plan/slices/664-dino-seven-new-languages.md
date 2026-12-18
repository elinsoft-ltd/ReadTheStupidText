# Slice 664 — Dino: seven new languages (Italian, Polish, Ukrainian, Korean, Turkish, Romanian, Hindi) in the app, every book with Gemini audio, the stores and the sites
**Product:** Dino

*Planned.*

*Plan-cleanup check 2026-12-18: keep open, nothing built. On `origin/main` there are 15 `AppResources.<xx>.resx` files (base en plus ar da de es fa fi fr ja nb nl pt ru sv zh), no `it/pl/uk/ko/tr/ro/hi` resx and no listing files for them in `docs/store-listings/dino/` (15 language files incl. de): every part A-H item is still open and the claims in Why still hold. Slice 663 (the "waits for" below) is in progress on `origin/main` with parts A and B built and only the voice-pick frontmatter reword left, so it no longer blocks the counts and dead text this slice would copy; it is a start condition, not a wait inside the work. The "Waits for: A/D/..." lines are build order between this slice's own parts and stay.*

**Touches:** `src/Shared/Sirous.Reading.Application/Reading/AppLanguage.cs`, `src/Dino/DinoReader.Core/**`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.*.resx`, `src/Dino/DinoReader.App/Resources/Fonts/**`, `src/Dino/DinoReader.App/MauiProgram.cs`, `src/Dino/DinoReader.App/DinoReader.App.csproj`, `src/Dino/DinoReader.App/Platforms/iOS/Resources/*.lproj/**`, `src/Dino/DinoReader.App/Platforms/Android/**`, `src/Dino/DinoReader.App/Platforms/Windows/Package.appxmanifest`, `src/Dino/DinoReader.App/**/LanguagePage*`, `src/Dino/DinoReader.App/**/LanguageChooser*`, `tests/Dino/**`, `content/dino/*/translations/*.json`, `content/dino/*/audio/**`, `content/dino/*/titles.json`, `content/dino/*/book.json`, `tools/dino/premade-audio/audio_cast.py`, `worker/**`, `docs/store-listings/dino/**`, `STORE.md`, `.claude/skills/create-dino-story/SKILL.md`

**Why.** Owner, 2026-12-16: "I want to add polish, ukrainian, Korean, Turkish as well as Romanian and Hindi to the app and the stories", with: translate the app, translate the books and do the audio, update the notes, update sirous.uk and elinsoft.co.uk, and update the stores with the number and list of languages and a proper listing and notes in each new market (Google Play, App Store, Microsoft Store). Checked on `origin/main` 2026-12-16: Dino ships 15 languages (en fa fr es pt zh ar ru ja da fi sv nb nl de); German is fully there (app, 20 books with audio, listing `de.md`); Italian is in none of them.

**Decisions (owner, 2026-12-16):**
1. Italian is added too: 7 new languages, 22 in all. ("1- ok")
2. Book audio for the new languages is made exactly as today: Gemini TTS through `tools/dino/premade-audio` and the `create-dino-story` routine, the same cast (`audio-cast.json`) per book. Ukrainian included. (owner: "gemini should definitly support ukraininan! ... I created a new book today, so it works as it should!")
3. One part per language, each doing app text, every book (text and audio) and the store listing text for that language; a first part fixes wrong counts and dead text (Slice 663); a last part sets the 22 count and list everywhere. ("3- good")
4. The app bundles free Noto fonts for Korean and Hindi so the text looks right on every phone and on Windows. ("4- good")
5. Android and iOS (and the Windows head) get every language in the same part.
6. Store pushes (listings, the count in the store name and description, what's new) are prepared in the repo; each goes to a store only when the owner asks in that turn (`home/rules/store-publishing.md`).

**Waits for Slice 663** (wrong counts and dead voice-pack text go first, so no part copies them).

Per-language part template (parts A-G): each part, for its language `<xx>`:
- add `<xx>` to `AppLanguage` + its code map, `RuleSets` (FlavourWords, AnimalSounds and the other word lists), `LanguageNames` (endonym), `ShippedTitles.cs`, `StoryEndingLine.cs`; `AppResources.<xx>.resx` (every string); iOS `<xx>.lproj/InfoPlist.strings` and `CFBundleLocalizations` + microphone string (`DinoReader.App.csproj:96`); Android locale config; Windows `<Resource Language>` in `Package.appxmanifest`; tests (`BundledTranslationsTests`, `FlavourTests`, the coverage test) updated;
- every book in `content/dino/` (20 on 2026-12-16, plus any shipped since): `translations/<xx>.json` and `titles.json` written by the `dino-story-writer` agent the way `create-dino-story` translates; audio rendered with `render_all.py --langs <xx>` (Gemini batch), then `check-audio`, `stamp`, `build`, `check`; `book.json` version raised;
- the worker's language allow-lists (story store, Sonos subscribe clip: `tools/dino/sonos-subscribe` text in `worker/sonos-labels.ts`) take `<xx>`;
- the store listing `docs/store-listings/dino/<xx>.md` for Play, App Store and Microsoft (title, short and full description, keywords, what's new, subscription listing text), written for that market by the `store-listing` agent, not a word-for-word copy of English.

**A. Italian (`it`)**
**Touches, part A:** as the slice Touches, for `it`
**Waits for:** none
- [ ] **A1.** App: everything in the template for `it`.
- [ ] **A2.** Books: every book's `it` translation and Gemini audio, checked and built.
- [ ] **A3.** Store listing `it.md` (Play `it-IT`, App Store `it`, Microsoft `it-it`), and the worker allow-lists.

**B. Polish (`pl`)**
**Touches, part B:** as the slice Touches, for `pl`
**Waits for:** A
- [ ] **B1.** App: the template for `pl`.
- [ ] **B2.** Books: every book's `pl` translation and Gemini audio.
- [ ] **B3.** Store listing `pl.md` (Play `pl-PL`, App Store `pl`, Microsoft `pl-pl`), worker allow-lists.

**C. Ukrainian (`uk`)**
**Touches, part C:** as the slice Touches, for `uk`
**Waits for:** A
- [ ] **C1.** App: the template for `uk`.
- [ ] **C2.** Books: every book's `uk` translation and Gemini audio.
- [ ] **C3.** Store listing `uk.md` (Play `uk`, App Store `uk`, Microsoft `uk-ua`), worker allow-lists.

**D. Korean (`ko`) with its font**
**Touches, part D:** as the slice Touches, for `ko`, plus `src/Dino/DinoReader.App/Resources/Fonts/**`, `src/Dino/DinoReader.App/MauiProgram.cs`
**Waits for:** A
- [ ] **D1.** Bundle Noto Sans KR (OFL) and register it in `MauiProgram.cs` next to Fredoka, Andika and Vazirmatn; the reader, store pages and covers pick it for Korean text on Android, iOS and Windows (context7 for MAUI font registration first).
- [ ] **D2.** App: the template for `ko`.
- [ ] **D3.** Books: every book's `ko` translation and Gemini audio.
- [ ] **D4.** Store listing `ko.md` (Play `ko-KR`, App Store `ko`, Microsoft `ko-kr`), worker allow-lists.

**E. Turkish (`tr`)**
**Touches, part E:** as the slice Touches, for `tr`
**Waits for:** A
- [ ] **E1.** App: the template for `tr` (watch the dotted/dotless i in any upper/lower-case code: culture-invariant casing).
- [ ] **E2.** Books: every book's `tr` translation and Gemini audio.
- [ ] **E3.** Store listing `tr.md` (Play `tr-TR`, App Store `tr`, Microsoft `tr-tr`), worker allow-lists.

**F. Romanian (`ro`)**
**Touches, part F:** as the slice Touches, for `ro`
**Waits for:** A
- [ ] **F1.** App: the template for `ro`.
- [ ] **F2.** Books: every book's `ro` translation and Gemini audio.
- [ ] **F3.** Store listing `ro.md` (Play `ro`, App Store `ro`, Microsoft `ro-ro`), worker allow-lists.

**G. Hindi (`hi`) with its font**
**Touches, part G:** as the slice Touches, for `hi`, plus `src/Dino/DinoReader.App/Resources/Fonts/**`, `src/Dino/DinoReader.App/MauiProgram.cs`
**Waits for:** A, D
- [ ] **G1.** Bundle Noto Sans Devanagari (OFL) the same way as D1; check line breaking and the reading highlight on Devanagari conjuncts.
- [ ] **G2.** App: the template for `hi`.
- [ ] **G3.** Books: every book's `hi` translation and Gemini audio.
- [ ] **G4.** Store listing `hi.md` (Play `hi-IN`, App Store `hi`, Microsoft `hi-in`), worker allow-lists.

**H. 22 languages everywhere: notes, skills, stores, sites**
**Touches, part H:** `docs/store-listings/dino/**`, `STORE.md`, `.claude/skills/create-dino-story/SKILL.md`, `README.md`
**Waits for:** A, B, C, D, E, F, G
- [ ] **H1.** Every Dino store text in all 22 languages (Play, App Store, Microsoft, subscription listings): the language count becomes 22 and the language list names all 22 (store name too, where it carries a count — Slice 413); what's new for the new-languages release in every locale.
- [ ] **H2.** Read the live listings in every store and locale (read-only) and write in the slice which locales still lack their own listing or notes; fill each gap in the repo.
- [ ] **H3.** Prepare the store pushes and ask the owner, one line per store (what would be sent, what is in review there now, the console deep link). Nothing is pushed without that ask.
- [ ] **H4.** sirous.uk (`D:/sirous.uk`, `src/data/products.ts:168-169, 375, 398`): 22 languages, the full list (today it says "Fourteen" and leaves out German), its own branch and PR in that repo.
- [ ] **H5.** elinsoft.co.uk (`D:/elinsoft-site`): add the Dino language count and list where the products are described (today only `privacy.astro:61, 90` mention story languages), its own branch and PR in that repo.

split-ok: one request; parts are per language so each ships alone, and the two sites are only text lines in H.

**Verification:** per part: `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` and `tests/Shared/Shared.Tests` green (the coverage test fails on a book missing the new language); BookBuilder `check-audio` and `check` pass for every book; device: the language picked in onboarding on Android (S21) and the iOS simulator, one book read with its audio and highlight, the Windows head showing the UI in that language; D and G also a screenshot of Korean and Hindi text on all three heads with the bundled font. H: the live store listings read back in each locale after the owner's go; sirous.uk and elinsoft.co.uk pages read live after their deploys.
