### Slice 807 — Dino: the grown-up lock asks a simpler sum, with an answer of 50 at most
**Product:** Dino

*Built 2027-01-01, urgent (owner); checked on an Android emulator and the Windows test VM, not on a real phone or iOS.*

**Placement:** local

**Analytics:** none: the same screen, buttons and events (`screen` `gate`, `gate_passed`, `gate_wrong_answer`, `gate_left`); only the numbers asked change

**Touches:** `src/Dino/DinoReader.Core/GateChallenge.cs` (under 20 lines), `src/Dino/DinoReader.Core/GateKeypad.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/Gate.resx` (under 20 lines), `tests/Dino/DinoReader.Tests/GateQuestionTests.cs`, `tests/Dino/DinoReader.Tests/GateKeypadTests.cs`, `tests/Dino/DinoReader.Tests/GalleryTests.cs`, `.maestro/dino/helpers/hold-grown-up-gate-ios.yaml` (under 20 lines), `tools/desktop-vm/checks/dino-gate.ps1` (check), `docs/store-listings/dino/app-review-notes.md`, `docs/store-listings/dino/appstore.md`, `docs/design/dino-reader/2026-12-30-store-plus-lock/README.md`, `docs/design/dino-reader/2026-12-30-store-plus-lock/project/Lock.dc.html`, `docs/design/dino-reader/2026-12-30-store-plus-lock/project/Question.dc.html`, `docs/design/dino-reader/2026-12-30-store-plus-lock/project/canvas.json`

**Untried:** none

Follows up [Slice 803](803-dino-lock-addition-in-digits.md) (merged, PR #2970), which asks numbers from 12 to 89 and answers up to 178. Built on the PC because it is urgent.

## Decisions (the owner's order, 2027-01-01, word for word)

Me, on the canvas today: "parental lock should be simple. add of 2 number where the result should be max 50"
Design: screen 4b (Question.dc.html) of https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe
It follows up Slice 803 (merged, PR #2970), which asks numbers from 12 to 89 and answers up to 178.

THE RULE
- Two numbers added, and the answer is never more than 50.
- Each number is 9 to 41, and the larger one is at least 12.
- Keep the carry rule from 803 (last digits add to 10 or more), so a small child can't guess it. This gives 111 pairs, with answers from 21 to 50.
- Examples from the canvas: 17 + 26, 29 + 18, 36 + 9, 15 + 27.

CHANGE
- GateChallenge.cs: the new range and the limit of 50, as named constants. Update the comments.
- GateKeypad.cs: MaxAnswerDigits goes from 3 to 2. Update its comment.
- The comment in Gate.resx that says "12 to 89".
- app-review-notes.md says "add two two-digit numbers", which is no longer always true (36 + 9). Change it to "add two numbers", in the repo only.
- Check that the gate helpers in .maestro/dino and tools/desktop-vm/checks/dino-gate.ps1 still work with a one-digit number and a two-digit answer.
- Refresh Question.dc.html, Lock.dc.html and canvas.json in docs/design/dino-reader/2026-12-30-store-plus-lock/ from the canvas. The copies there still show the multiplication.

KEEP AS IT IS
- The sum as 803 shows it ("17 + 26 = ?"), each language's own digits, left to right in Persian and Arabic, and the sentence a screen reader says. No new translations.
- The 1 second hold, one unlock per visit, the number pad and keyboard, "Not quite. Try this one." with a new sum, "Back to my books", and the usage events.

TESTS (write them first)
- Every possible pair: answer 50 or less, both numbers in range, last digits carry.
- The 4 canvas examples are possible. 87 + 88 and 27 + 48 are not.
- The same pair never comes twice in a row, in either order.
- The pad takes 2 digits and ignores a third.
- Check the lock once on Android and once on Windows, in English and Persian: a wrong answer, then a right one.

RELEASE
Slice 803 was not in a release yet when it was written up. Check that, and get this change into the same release so nobody gets the harder sums. Don't send anything to a store until I say so. Tell me when it's ready.

## Release

Checked 2027-01-01 about 16:37Z: Slice 803 is already in release `dino-v1.152.7` (15:57Z), so this change cannot be in the same release; it ships in a later one. This slice starts no release and sends nothing to a store.

## Design

Screen 4b in [the canvas copy](../../design/dino-reader/2026-12-30-store-plus-lock/README.md) (`Question.dc.html`, version `1798820917-0020`): the example sums and the board's note changed. The mock's own script still lets three digits be typed; the order's two digits are what is built.

## Work items

- [x] 1. The question maker and the pad (tests first).
- [x] 2. The Gate.resx comment, the review notes, the iOS helper's comment; the gate helpers and the Windows check read through.
- [x] 3. The lock once on Android and once on Windows, English and Persian.

*Changed while building:* `docs/store-listings/dino/appstore.md` had the same false sentence ("add two two-digit numbers") as the review notes, so it says "add two numbers" too, in the repo only. The design folder's `README.md` records the second copy of the three boards.

## Verification

Android and Windows, in English and Persian: the sum on the question step, a wrong answer, then a right one. No release and no store submission from this slice.

## What was run

Pictures are in `D:/ReadTheStupidText-worktrees/_shots/s807/`.

- Gate test classes on the PC: 145 passed, 0 failed.
- Android emulator (Debug), English and Persian, passed: the sum on one line, left to right; the accessibility sentence matches; a wrong answer showed the "Not quite" line (`android-en.png`, `android-fa.png`); a third digit was ignored; the right answer unlocked.
- Windows test VM, English and Persian, passed: the sum shown and spoken, a third digit ignored, "Not quite" with a new sum, the right answer unlocked.
- The repo's `dino-gate.ps1` check passed; it is English only.
- Seen again, older than this slice: on Windows in Persian the "Enter" key cap of the hint is drawn empty (board card `bug-gate-keycap-rtl`).

## Review

#### From review

review read: reviews/s807-medium.md findings 1/1 "a reader could think answers above 50 are still possible"

0 important findings.

- Skipped #1 (`reviews/s807-medium.md`): "as the gate's example, a sum the lock can no longer ask" - small findings are listed in this slice and not fixed in this PR.

#### Small review findings (not fixed)

- `tools/desktop-vm/checks/_lib.ps1:458` comments still use "27 + 48" as the gate's example, a sum the lock can no longer ask; also `tools/desktop-vm/checks/dino-gate.ps1:3`, both `hold-grown-up-gate` helpers (line 2), `AppResources.Gate.cs:16` and `:19`, `src/Dino/DinoReader.App/Testing/CLAUDE.md:28` (reviews/s807-medium.md #1)

#### Not yet verified

- [phone] The lock on a real Android phone.
- [phone] What TalkBack says aloud for the sum.
- [session] What Narrator says for the sum: the spoken text was read from the accessibility tree only.
- [session] The lock on iOS (simulator).
- [owner] What VoiceOver says aloud for the sum on a real iPhone.
