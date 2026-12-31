---
name: add-dino-language
description: Add a new language to Dino Reader - app text, every book's translation and audio, fonts, store listing, worker lists and tests. Use on "add <language>", "new language", "translate the books into <language>", or a slice that adds an AppLanguage.
---

# Add a Dino Reader language

## The one design rule

A line's **speaker and its text are separate**. Every book is written in English (`StoreBuilder.StoreLanguage`,
`StarterBuilder.StoryLanguage`). Speakers, cast, animals and voices are worked out from the **English** text with the
English rules, and each translated piece keeps its source piece's speaker. A translation may move the "said" part
("X گفت:" comes first in Farsi) without changing who speaks. The app takes no own books.

So a new language is a **translation language**. It needs no code that finds speakers.

## Not needed

- No `<Xx>Rules.cs`, name list, name or speech-tag parser, speech verbs, titles, pronouns, gendered verbs, name
  endings, `NonNameWords` or `FlavourWords` (nothing reads `FlavourWords`). `RuleSets` falls back to English and
  nothing runs those rules on a translation. `TranslationOnlyLanguageTests` fails a new parser.
- No `AnimalGuessWords` or `AnimalGuessAge` lists: they guess animals in the story's own (English) text.
- No `ScriptLanguageGuesser` or `FlavourGuess` (both deleted).
- No speaker tests on made-up sentences in the language. **A review finding about guessing speakers, names or gender
  in text no book contains is small: list it, do not fix it.**
- No native-speaker read step for the owner (Slice 686: he reads only Farsi and English; a machine check stands in).

A book **written** in the language is a different job (the parsers, the two guess lists, a cast): only when the owner
asks for one.

## What may be needed in Core (check each against the language)

| The language | Then |
|---|---|
| always | `AppLanguage` + code map (appended **last**: old apps show the first twenty), `LanguageNames`, `StoryEndingLine` (both lines must take any title unchanged: a colon when the grammar would bend it; read them aloud with three real titles before the language ships, Slice 795), an `AnimalSoundTables` table (sound word and its spellings are used on translated lines; the tests also want one name per animal, nothing more) |
| puts the speaker before the quote | add it to `SpeakerFirst` (with its quote marks, if not “ ”, the only rules it needs) and write whole lines as `fa.json` does (`BookBuilder speaker-first-lines`, `check-speaker-first`; rule in `DinoReader.Core/CLAUDE.md`) |
| runs right to left | `UiLanguage.IsRightToLeft` / `ScriptDetector` |
| has no spaces between words | a rules entry that is `LanguageRules.English with { Script = ScriptStyle.Unspaced }` |
| has its own sentence or clause marks (Hindi `।`, CJK `。`) | the mark lists in `StoryTranslation`, `EarlyStartPlan`, `LineClass`, `PhraseSplitter`, `SpeechTextChunker`; `StoryEndingLine`; search the code for `。` |
| has combining marks (vowel signs, virama) | `WordCounter`, every cut of a string (`StoryTitles`, playlist names, spoken-length split), sound-word matching in `AnimalSounds` |
| is not covered by Fredoka, Andika or Vazirmatn | a bundled Noto font (OFL licence in `Licenses/`), `MauiProgram.cs`, `DinoFonts.cs`, store captions and preview video font; screenshot it on all three heads, check line breaks and the highlight |
| has casing traps (Turkish `İ`/`ı`) | culture-invariant casing in any upper/lower-case code, and listed capitals |

Longer text also breaks fixed limits: the store title-language cap (`StoreCatalog.cs`, `worker/stories.ts`) and
plural forms in `worker/sonos-labels.ts`.

## The checklist

1. **App:** `AppResources.<xx>.resx` and every `Resources/Strings/Features/<Feature>.<xx>.resx` (`DinoReader.App/CLAUDE.md`);
   `ShippedTitles.cs`; flag in `StoryLanguageButton.cs`; iOS `<xx>.lproj/InfoPlist.strings`, `Info.plist`,
   `CFBundleLocalizations` in the csproj; Android locale config; Windows `<Resource Language>` in
   `Package.appxmanifest`. `PackConstants.NaturallyReadable` excludes a language with no voice pack.
2. **Worker and site:** `worker/events/lists.ts`, `sonos-labels.ts`, `sonos-link.ts`, `sonos-art.ts`,
   `sonos-search.ts`, `sonos/catalogue.ts`, `site/dino/books.html`, `site/dino/sonos-art/lang-<xx>.png`, the Sonos
   subscribe clip (`tools/dino/sonos-subscribe`, render **and upload** it; a session can).
   New-books notification: its entry in `tools/dino/new-books-push/strings.mjs` is `title`, `one`, `several`; `title`
   and `one` are word for word the app's `AskApp` and `AskCard`, and `OfferBody` names Saturday as
   `NewBooksPushTextTests` can find it (the culture's day name, or add the code to `InflectedLastLetter`).
   `send.test.mjs` reads the codes from `AppLanguage.cs` and fails without the entry.
   (Slice 701: docs/plan/slices/701-dino-onboarding-redesign.md)
3. **Books** (every book in the content store, `tools/dino/content`): `translations/<xx>.json` and `titles.json` by
   the `dino-story-writer` agent (skill `create-dino-story`, "Text": by meaning), `namesByLanguage` for the back
   cover. Then `python tools/dino/premade-audio/render_all.py --langs <xx>` (README there: always batch; it also runs
   the listening track, `check-audio`, `stamp`, `build`, `check`), push with `content.mjs push`, move `content.lock`,
   rebuild the bundled test books.
4. **Store listing:** `docs/store-listings/dino/<xx>.md` by the `store-listing` agent, written for that market; the
   captions (`tools/emulator/store-captions.ps1`, `docs/store-listings/screenshots/captions.json`). Draft only:
   nothing goes to a store unless the owner asks that turn. Update the language count in `STORE.md`.
5. **Tests and guards:** the language-count tests in `tests/Dino` and `tests/Shared`; Maestro flows
   `.maestro/dino/<xx>-language-onboarding-read.yaml` and `<xx>-read-book.yaml` (assert only what the header says).
   - `check-reader-schema.mjs`: a commit that only adds the language carries
     `reader-schema-ok: adds <Language> only, no existing language's reading changes` (`reader-schema-bump` skill
     otherwise).
   - A language the frozen old reader does not know must be left out of its probe (`FrozenReader.cs`).
6. **Proof the speakers are right:** `TranslationOnlyLanguageTests.EveryTranslationSpeaksEachLineInTheEnglishVoice`
   (`dotnet test tests/Dino/DinoReader.Tests`, after pulling the manifests) compares each line's voice with English's
   in every book. That is the whole speaker check.
7. **Device:** pick the language in onboarding (Android, iOS simulator), read one book with sound and highlight,
   Windows head shows the UI. Sound exists only after the merge publishes the audio packs: run the read flow then.

## Lessons from the last seven (Slice 664)

- One part and one PR per language, app, books and listing together. A PR over 100 files can stop the merge gate
  from matching a check pass to its files: keep book content in the content store.
- Add only the language: a render run can rebuild other languages' audio; check `git status` and the content diff and
  restore what was not asked for.
- Copy each title exactly from `titles.json` into `ShippedTitles.cs` and the listing (spoken title clips use it).
