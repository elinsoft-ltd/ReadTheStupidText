### Slice 736 — Dino: store phone pictures with captions that fit, saying 22 languages, Hindi included
**Product:** Dino

*Plan-cleanup check 2026-12-26 (21:34 run): verdict **close**, all five work items and three checks done. Read: PR #2628 and dino-marketing PR 27 MERGED; marketing `main` holds 22 `phone-captioned` folders (`hi` among them) with 7 pictures each; shot 4 opened in `phone-captioned/hi` and in English `iphone-6.9-captioned` and `ipad-13-captioned` says 22; PR 8 is still OPEN and CONFLICTING (re-render is recorded in Slice 504); the two iPhone Duo captioned sets hold 21 languages, no `hi` (listed for Slice 732).*

*Built 2026-12-26 (PR #2628; pictures in `elinsoft-ltd/dino-marketing`, [PR 27](https://github.com/elinsoft-ltd/dino-marketing/pull/27)); not uploaded to any store.*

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

- [x] 1. A caption may take two lines in every font: decide by the number of drawn lines, not by a height ratio. Self-test: long captions in Andika and in Vazirmatn draw on two lines at the size English gets, and a caption shrunk below it fails the test.
- [x] 2. Korean wraps only between words; no line of one character in Chinese (an explicit break in `captions.json` is allowed). Self-test for both.
- [x] 3. Fix the script's stale help text and band comment (`reviews/s714-check2.md`).
- [x] 4. Re-render all phone sets in the 22 languages of `captions.json`, run the size check, look at a contact sheet of every language, and merge them in `elinsoft-ltd/dino-marketing`. Read that repo's open PRs first (PR 8 changes screenshots too). All 22 phone languages were rendered again (`hi` is new), 7 pictures each; the size check printed 0 failures; the caption bands of every language were read by eye on 2026-12-26; shot 4 says 22 everywhere. [PR 27](https://github.com/elinsoft-ltd/dino-marketing/pull/27) (branch `chore/s736`).
- [x] 5. Look at shot 4 of the other captioned sets there (`iphone-6.9-captioned`, `ipad-13-captioned`, tablet); re-render any that still says 15, and write here which did. Re-rendered: `iphone-6.9-captioned/en` and `ipad-13-captioned/en`; both now say 22 on both shot 4 variants. `iphone-duo-outer-captioned` and `iphone-duo-inner-captioned` already said 22 (2026-12-25); `tablet-framed` has no caption.

**Built** (`tools/emulator/store-captions.ps1`): a caption breaks into at most two counted lines, sized by the font's own line spacing. The line break is the most even pair; a break after a sentence end comes first when it fits (Japanese and Chinese also after other closing punctuation). The first render showed Japanese shot 3 broken inside a word and "wolf." alone on the English iPhone shot 3; both were fixed and drawn again.

- Known, accepted: shot 6 still breaks inside the sentence in `it`, `pt`, `ro`, `ru`, `uk` and `nl`, because the first sentence alone is wider than the line.
- `dino-marketing` PR 8 (Slice 504, open, conflicting) changes the same `iphone-6.9-captioned` and `ipad-13-captioned` pictures; its English iPhone shot 4 still says 15, so its captioned pictures must be rendered again with this script before it merges.
- The pictures had their own two reviews in `dino-marketing` (medium and high, 0 important; the high one read all 168 caption bands). Small, not fixed: Russian shot 1 leaves the one-letter word "с" at the end of its first line; the iPhone and iPad sets show older app screens and icon under the new captions; the three contact sheets are larger files than before; the two iPhone Duo sets have no `hi` folder.
- Tooling only: the merge changes no app and ships nothing.
- Commit `36f576deb` carries a session link in its message (cloud run); history is not rewritten.

## Verification

- [x] `tools/emulator/test-store-captions.ps1` passes under pwsh and Windows PowerShell 5.1 (at `f6de921af`).
- [x] `store-size-check.ps1` prints 0 failures for the phone sets.
- [x] `phone-captioned` has 22 language folders (all 22 rendered; [PR 27](https://github.com/elinsoft-ltd/dino-marketing/pull/27)).

Uploading stays with [Slice 732](732-dino-stores-22-languages.md) and needs the owner's own ask. No picture saying 22 goes to a store before a public release carries Hindi with its sound.

## Review

#### From review

review read: D:/ReadTheStupidText-worktrees/reviews/s736-high.md findings 6/6 "cannot keep English's size 81"

High review on `42b2c0366`: 1 important, 5 small. #1 (Arabic and Farsi could not keep English's size) applied in `5fb5e83`; #5 (greedy first line) applied in `36f576deb` (the most even pair).

- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s736-high.md`): "may be broken between two Latin letters or digits" - marked small and not promoted.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s736-high.md`): "The break loop works on UTF-16 code units" - marked small and not promoted.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s736-high.md`): "MeasureString with the default padding overstates each line" - marked small and not promoted.
- Skipped #6 (`D:/ReadTheStupidText-worktrees/reviews/s736-high.md`): "An explicit line break in a caption skips the CJK line rules" - marked small and not promoted.

review read: D:/ReadTheStupidText-worktrees/reviews/s736-medium.md findings 3/3 "the block is centred by the box while DrawString lays out the cell from the rect top"

Check pass on `5fb5e83`: 0 important, 3 small.

- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s736-medium.md`): "the block sits about 6 px lower than centred" - marked small and not promoted.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s736-medium.md`): "The comment above Get-CaptionFit still says" - marked small and not promoted.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s736-medium.md`): "Lowering the floor from 1.2 to 1.15 applies to every font" - marked small and not promoted.

review read: D:/ReadTheStupidText-worktrees/reviews/s736-b3-medium.md findings 3/3 "every OtherPunctuation character counts as a sentence or clause end"

Medium review of `5fb5e83..36f576deb`: 0 important, 3 small.

- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s736-b3-medium.md`): "every OtherPunctuation character counts as a sentence or clause end" - marked small and not promoted.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s736-b3-medium.md`): "any punctuation-ending pair wins however uneven it is" - marked small and not promoted.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s736-b3-medium.md`): "three paths of the new branch have no test" - marked small and not promoted.

review read: D:/ReadTheStupidText-worktrees/reviews/s736-b4-medium.md findings 1/1 "A sentence-end break wins over the even split with no minimum first-line length"

Medium review of `36f576deb..f6de921af`: 0 important, 1 small.

- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s736-b4-medium.md`): "A sentence-end break wins over the even split" - marked small and not promoted.

#### Small review findings (not fixed)

- tools/emulator/store-captions.ps1:274 a Japanese or Chinese caption may be broken between two Latin letters or digits (reviews/s736-high.md #2)
- tools/emulator/store-captions.ps1:268 the break loop can cut a surrogate pair in Japanese or Chinese (reviews/s736-high.md #3)
- tools/emulator/store-captions.ps1:309 `MeasureString` padding makes lines break or shrink a little early (reviews/s736-high.md #4)
- tools/emulator/store-captions.ps1:259 an explicit break skips the Japanese and Chinese line rules, and a lone `\r` is not split (reviews/s736-high.md #6)
- tools/emulator/store-captions.ps1:303 a Vazirmatn caption block sits about 6 px lower than centred (reviews/s736-medium.md #1)
- tools/emulator/store-captions.ps1:297 the comment still says a line's height is ascent plus descent, and the line 41 comment has a leftover (reviews/s736-medium.md #2)
- tools/emulator/store-captions.ps1:41 the 1.15 line-pitch floor applies to every font, tall stacked marks included (reviews/s736-medium.md #3)
- tools/emulator/store-captions.ps1:278 any punctuation, a middle dot or a version dot included, counts as a clause end in Japanese and Chinese (reviews/s736-b3-medium.md #1)
- tools/emulator/store-captions.ps1:279 a punctuation-ending pair wins however uneven it is (reviews/s736-b3-medium.md #2)
- tools/emulator/test-store-captions.ps1:123 three paths of the Japanese and Chinese punctuation preference have no test (reviews/s736-b3-medium.md #3)
- tools/emulator/store-captions.ps1:281 a sentence-end break has no minimum first-line length, so a short opening word can stand alone (reviews/s736-b4-medium.md #1)
