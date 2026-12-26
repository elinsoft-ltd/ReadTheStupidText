### Slice 736 — Dino: store phone pictures with captions that fit, saying 22 languages, Hindi included
**Product:** Dino

*Plan cleanup, 2026-12-25: **keep open**, nothing built yet, no outside wait (the picker holds it only for queue order). Every claim below was read again on `origin/main` and `dino-marketing` `main` and holds: line 39 and `Get-FittingFont` (line spacing 1.61 Andika, 1.56 Vazirmatn); `phone-captioned` has 21 folders and no `hi`; `captions.json` has 22 languages for all six shots; `ko` shot 1 breaks inside a word, `zh` shot 3 leaves one character, `uk` shot 2 is one small line.*

*In progress (claimed).*

**Untried:** none

**Analytics:** none: store pictures and the script that draws them, nothing in the app changes.

**Touches:** `tools/emulator/store-captions.ps1` (over 20 lines), `tools/emulator/test-store-captions.ps1` (over 20 lines), `docs/store-listings/screenshots/captions.json` (under 20 lines)

## What is wrong (read 2026-12-25)

- `$MaxLineHeights = 3.0` in `tools/emulator/store-captions.ps1` rejects two lines in Andika (3.35 x the font size) and Vazirmatn (3.25 x), so `Get-FittingFont` shrinks captions in uk, ro, ru, pl, ar and fa to one small line (measured in `reviews/s714-dm-high.md`, not re-measured here).
- Korean captions of shots 1 to 3 break inside a word, and Chinese shot 3 leaves one character alone (same review; the script leaves wrapping to `DrawString`, so likely the cause).
- The merged phone pictures say 15 languages (opened: `phone-captioned/en` shot 4 in `elinsoft-ltd/dino-marketing`), while `captions.json` says 22.
- `phone-captioned` has no `hi` folder. `captions.json` has Hindi and the script names a Hindi font; the raw phone shots are one shared set, so no Hindi capture is needed.
- A caption that shrinks is printed but does not fail the test (`reviews/s714-check.md`).

## Work items

- [ ] 1. A caption may take two lines in every font: decide by the number of drawn lines, not by a height ratio. Self-test: long captions in Andika and in Vazirmatn draw on two lines at the size English gets, and a caption shrunk below it fails the test. *Code written (`Get-CaptionLines`, `Get-CaptionFit`, `Add-CaptionText`; self-tests in `test-store-captions.ps1`); self-test still to run on Windows.*
- [ ] 2. Korean wraps only between words; no line of one character in Chinese (an explicit break in `captions.json` is allowed). Self-test for both. *Code written (the same functions; Chinese and Japanese break by the rule, `captions.json` unchanged); self-test still to run on Windows.*
- [ ] 3. Fix the script's stale help text and band comment (`reviews/s714-check2.md`). *Help text and band comment rewritten; self-test still to run on Windows (the test file parses and runs with the script).*
- [ ] 4. Re-render all phone sets in the 22 languages of `captions.json`, run the size check, look at a contact sheet of every language, and merge them in `elinsoft-ltd/dino-marketing`. Read that repo's open PRs first (PR 8 changes screenshots too).
- [ ] 5. Look at shot 4 of the other captioned sets there (`iphone-6.9-captioned`, `ipad-13-captioned`, tablet); re-render any that still says 15, and write here which did. Looked 2026-12-25 (English shot 4): `iphone-6.9-captioned` and `ipad-13-captioned` (both hold only `en`) still say 15 and are to be re-rendered; `iphone-duo-outer-captioned` and `iphone-duo-inner-captioned` say 22; `tablet-framed` has no caption. PR 8 is open, conflicts with `main` and changes `iphone-6.9-captioned`.

## Verification

`tools/emulator/test-store-captions.ps1` passes under pwsh and Windows PowerShell; `store-size-check.ps1` prints 0 failures for the phone sets; `phone-captioned` has 22 language folders. Uploading stays with [Slice 732](732-dino-stores-22-languages.md) and needs the owner's own ask. No picture saying 22 goes to a store before a public release carries Hindi with its sound.
