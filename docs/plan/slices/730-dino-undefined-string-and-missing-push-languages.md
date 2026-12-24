# Slice 730: Dino: a string that reads `undefined`, and six languages that get no new-books notification

**Product:** Dino

*In progress (claimed).*

**Untried:** none

**Analytics:** none: no new screen, button or choice; only the words of two existing texts change (counting taps on the notification is Slice 712).

**Touches:** `src/Dino/DinoReader.App/Resources/Strings/AppResources.resx` (1 line), `src/Dino/DinoReader.App/Resources/Strings/AppResources.ro.resx` (1 line), `src/Dino/DinoReader.App/Resources/Strings/AppResources.tr.resx` (1 line), `tests/Dino/DinoReader.Tests/LocalizedUiTests.cs` (under 20 lines), `tools/dino/new-books-push/strings.mjs` (under 20 lines), `tools/dino/new-books-push/send.test.mjs` (under 20 lines)

## What is wrong (read on `origin/main` 6238e484a, 2026-12-24)

1. `Reading_AudioUnavailable` has the value `undefined` in `AppResources.resx` (English), `AppResources.ro.resx` and `AppResources.tr.resx`. The other 18 language files have a real sentence.
   - **No screen shows it.** The only code that names the key is its property, `AppResources.cs:162`; nothing in `src/`, `tests/` or `.maestro/` reads that property (`git grep AudioUnavailable`). So no user sees `undefined` today; the first screen to use the key would.
   - All 246 resx files (15,896 entries) were checked for an empty, `undefined` or `null` value: these three are the only ones.
2. `tools/dino/new-books-push/strings.mjs` has 15 languages. The app has 21 (`AppLanguage.cs`): **it, pl, uk, ko, ro and tr** are missing.
   - `dueTopics` in `send.mjs` loops over the languages of that file, and a phone joins the topic of its app language (`NewBooksPushRules.Topic`). So these families get **no notification at all**. The English fallback in `buildMessage` is only reached by a test send, so the "falls back to English" notes in Slice 664 are wrong.
   - Hindi (`hi`) arrives with Slice 664 part G. Its branch (`feat/s664g`, draft PR #2459, read 2026-12-24) does not change `strings.mjs`, so `hi` needs the text too.

## Work items

- [x] 1. `Reading_AudioUnavailable`: en "This book has no audio in this language yet.", ro "Această carte nu are încă audio în această limbă.", tr "Bu kitabın bu dilde henüz sesi yok." Use each file's own word for "sound" if it differs.
- [x] 2. A test in `LocalizedUiTests` that fails, naming file and key, when any value in any Dino resx (`AppResources*.resx` and every `Features/*.resx`) is empty, only spaces, `undefined` or `null` (any letter case), or a `data` entry has no `value`. See it fail on the three lines above before fixing them. RTST's resx files are not checked.
- [x] 3. `strings.mjs`: add the notification title and body for `it`, `pl`, `uk`, `ko`, `ro`, `tr`, and `hi` once 664 part G is on `main`, worded like the app's own strings in that language.
- [x] 4. `send.test.mjs`: replace the fixed count of 15 (and the 16 in the retry test) with the app's codes read from `AppLanguage.cs`, so a new app language without a notification text fails the test. If 664 part G merges after this slice, that test makes it add `hi`.

## Checks

- [ ] `node .github/scripts/test-map.mjs run` and `node --test tools/dino/new-books-push/send.test.mjs`.
- [ ] A dry run of `dino-new-books-push` (`dry_run`) lists a topic for every app language of a due zone. Nothing is sent.

## Not yet verified

- The dry run of `dino-new-books-push` (`dry_run`) listing a topic for every app language of a due zone: not run (it is a workflow run).
- `hi` is already in `strings.mjs` (664 part G is on `main`).
