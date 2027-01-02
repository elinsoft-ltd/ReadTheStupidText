### Slice 818 — Dino: on Windows the grown-up gate draws the Enter key empty in Persian
**Product:** Dino

*Built 2027-01-02, PR #3029; see Not yet verified.*

**Type:** bug

**Untried:** none

**Analytics:** none: a drawing fix on an existing screen.

**Touches:** `src/Dino/DinoReader.App/GatePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/GatePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/CaptionHint.cs` (new, over 20 lines), `src/Dino/DinoReader.Core/GateKeypad.cs` (under 50 lines), `tests/Dino/DinoReader.Tests/GateKeypadTests.cs` (under 50 lines), `tests/Dino/DinoReader.Tests/UiUsageGatePageTests.cs` (under 20 lines), `tools/desktop-vm/checks/dino-gate-languages.ps1` (new, over 20 lines), `tools/desktop-vm/README.md` (under 20 lines)

**Kind:** bug

#### Where it was found

Slice 803, Windows test VM, app in Persian, 2027-01-01. Board card `readthestupidtext/bug-gate-keycap-rtl`.

#### Evidence

- Picture `D:/ReadTheStupidText-worktrees/_shots/s803/windows-fa.png`: the filled key cap is drawn empty at the left of the sentence, and the word Enter is not inside it.
- Likely cause (read from the code, not proved): `KeyCapCaption` in `GatePage.xaml.cs` draws the cap as a text `Span` with a `BackgroundColor` inside a right-to-left sentence. The Space hint (`CardHoldHint`) and the Enter hint (`CardTypeHint`) both use it.

#### How to see it

Dino on Windows in Persian, open the grown-up gate from the shelf, look at the line that names the Enter key.

#### Work

- [x] **1.** Draw the key cap as its own bordered element that holds the key's name, placed in the sentence where the translation puts it, for both hints, in left-to-right and right-to-left languages.
- [x] **2.** Look at the other right-to-left languages (Arabic) and at English on the same build. (2027-01-02, Windows VM.)

**Verification:** `tools/desktop-vm/checks/dino-gate.ps1` in the Windows VM in Persian (pictures of the hold step and the question step) and once in English: each cap holds its key's name and stands at its place in the sentence.

#### Built, item 1 (batch 1, cloud)

- New `CaptionHint` view (`src/Dino/DinoReader.App/CaptionHint.cs`) replaces the two Labels `CardHoldHint` and `CardTypeHint` in `GatePage.xaml`. It shows runs in wrapping, centred lines with its own `CaptionLinesLayout` (no `FlexLayout`); the line packing is `CaptionLines` in `src/Dino/DinoReader.Core/GateKeypad.cs`. The key is a `Border` (white fill, Ink bold 13, the page's `e2dacb` edge, radius 6) holding a `Label`, standing where the translation puts it. The line takes its direction from its own text (`UiFlow.ForText`, Slice 96), so a Persian or Arabic sentence runs right to left. Gaps are padding. `GatePage` gives the card grid the card's inner width on both steps and on the short card.
- `CaptionParts.Runs()` (Core, `GateKeypad.cs`) cuts the caption into runs between spaces: the key is one piece (its own space stays inside), text touching the key with no space (a full stop, a quote mark) stays in its run, and no space is ever added. A caption with no key is one plain label, as before.
- `LineHeight`, `Opacity`, `IsVisible` and `Place(...)` work as before (a `ContentView`); the touch hint is `ShowPlain(Gate_KeepHolding)` with no cap, shown only while holding. A screen reader gets the whole caption as one description; the pieces are out of the accessibility tree.
- Tests: `GateKeypadTests` (runs: order, glued punctuation, RTL, no-space languages, no key; line packing) and `UiUsageGatePageTests` (wiring). `dino-gate.ps1` and the other tests find the hints by neither text nor source pattern.
- Right to left: the layout stays left to right and does not rely on how a platform treats `FlowDirection`; `CaptionLines` places each line's runs from the right, and the pieces inside each run are reversed.
- Where the translation has no space (Japanese, Chinese, Korean) a line may break between the key and a touching Han, kana or Hangul letter (`CaptionPiece.Touching`), with no gap added; elsewhere text touching the key stays beside it.

#### Changed while building (2027-01-02)

- The hint row on the hold card was far too tall. Cause: the card's `ScrollView` (`Orientation` `Neither`) measures at endless width, which a wrapping `FlexLayout` takes as width 0, so it laid one line per word (158 px instead of 26 px).
- The first fix (945501b81, `AlignContent` `Center` to `Start`) failed: it only moved the hint, and the row stayed 132 px too tall. bb5970ae0 replaced the `FlexLayout` with `CaptionLinesLayout`.
- New opt-in VM check `tools/desktop-vm/checks/dino-gate-languages.ps1` (Persian, Arabic, English). It fails when a hint or the button is not found, or the button is more than 60 px below the hint.

#### Verified (2027-01-02)

- Windows VM, Release build of bb5970ae0 (key 32f82e3f566d): `dino-gate-languages` PASS 4/4. Hint and button y positions: en 371/416, fa 429/478, ar 385/434. The key caps show their words in all 6 pictures. The earlier build 7d00e45269a3 failed the new gap rule at 371/548.
- Same build: `dino-gate` (English, full flow) PASS with `dino-launch`, `dino-onboarding` and `dino-onboarding-keys`.
- The Persian hold headline wraps to two lines and its first letter is no longer clipped.
- GitHub jobs all green on bb5970ae0; test-map run exit 0 (`D:/ReadTheStupidText-worktrees/reviews/s818-tests.json`). Debug compiles for Android and iOS, 0 errors.
- Analytics: no event changed.

## Review

Findings files are in `D:/ReadTheStupidText-worktrees/reviews/`.

#### From review

- review read: `D:/ReadTheStupidText-worktrees/reviews/s818-high.md` findings 7/7 "A caption with no (or few) spaces cannot wrap and overflows its card". 3 important, fixed in b54189582; 4 small.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s818-medium.md` findings 4/4 "A run with one touching piece loses its gap on both sides". 0 important; 4 small.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s818-vmcheck-high.md` findings 2/2 "A failure part way leaves Dino Reader in Persian or Arabic". 0 important; 2 small, of which #2 (the check passed with no hint found) is fixed in bb5970ae0.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s818-fix2-medium.md` findings 0/0 "only changes where lines sit when the hint gets more height than they need". No findings.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s818-redesign-medium.md` findings 1/1 "The slice file still describes the replaced design". 0 important; the 1 small (stale slice lines) is corrected in this file.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/CaptionHint.cs:89 The screen-reader name is a `SemanticProperties.Description` on a plain `ContentView` with all children out of the tree; the VM's UIA lookup finds the sentence, Narrator is not checked (reviews/s818-high.md #4)
- src/Dino/DinoReader.App/CaptionHint.cs:33 `FontSize` and `TextColor` have no change handler; XAML sets them before the first caption (reviews/s818-high.md #5)
- src/Dino/DinoReader.App/CaptionHint.cs:129 The key cap's Label is rebuilt after `DinoFonts.ApplyBoldTree` ran once in the `GatePage` constructor, so it may miss the app's bold face (reviews/s818-high.md #6)
- src/Dino/DinoReader.App/CaptionHint.cs:67 `Rebuild` rebuilds its children on each call, also from the `LineHeight` setter before any caption is set (reviews/s818-high.md #7)
- src/Dino/DinoReader.App/CaptionHint.cs:95 A run with one touching piece loses its gap on both sides, so a real space before the key is halved; shows only in Korean (reviews/s818-medium.md #1)
- src/Dino/DinoReader.Core/GateKeypad.cs:86 Hangul counts as unspaced though Korean uses spaces, so a particle can wrap alone after the key (reviews/s818-medium.md #2)
- tests/Dino/DinoReader.Tests/GateKeypadTests.cs:106 No test for a space on one side of the key and a touching letter on the other, a Korean particle, or the right-to-left piece order inside a run (reviews/s818-medium.md #3)
- src/Dino/DinoReader.Core/GateKeypad.cs:86 The Han/kana range misses halfwidth katakana and the supplementary planes; no shipped string reaches it (reviews/s818-medium.md #4)
- tools/desktop-vm/checks/dino-gate-languages.ps1:274 A failing run leaves the app in Persian or Arabic (reviews/s818-vmcheck-high.md #1)

#### Not yet verified

- [session] A hint wrapping onto a second line on a real screen in Persian and Arabic.
- [session] Windows Narrator speaking the hint. UI Automation gives the whole sentence as one exact name in English, Persian and Arabic (`dino-gate-languages`); Narrator itself was not run.
- [session] A look at the gate on an iPad (compiled and covered by shared tests; the same code passed on an Android tablet).

#### Android tablet check (2027-01-02)

Emulator `RTST_Tablet`, code of bb5970ae0: the gate card passes on the hold step (English and Persian), the question step and the short landscape card; the touch hint is one centred line while holding.

#### Finding, older than this slice

On a tall window (portrait tablet, and the Windows window of the VM check) the gate card stretches to almost the full height, with a large empty area under "Back to my books". A build without this slice's gate changes does the same on the tablet.

#### For CLAUDE.md

For `src/Dino/DinoReader.App/CLAUDE.md`:

- A wrapping `FlexLayout` inside a `ScrollView` with `Orientation` `Neither` is measured at endless width, which it treats as width 0 (one line per item); give it a fixed width or use an own layout, as `CaptionHint.cs` does. (Slice 818: docs/plan/slices/818-dino-windows-gate-enter-key-empty-in-persian.md)
