### Slice 818 — Dino: on Windows the grown-up gate draws the Enter key empty in Persian
**Product:** Dino

*Planned 2027-01-01.*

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
- [ ] **2.** Look at the other right-to-left languages (Arabic) and at English on the same build.

**Verification:** `tools/desktop-vm/checks/dino-gate.ps1` in the Windows VM in Persian (pictures of the hold step and the question step) and once in English: each cap holds its key's name and stands at its place in the sentence.

#### Built, item 1 (batch 1, cloud)

- New `CaptionHint` view (`src/Dino/DinoReader.App/CaptionHint.cs`) replaces the two Labels `CardHoldHint` and `CardTypeHint` in `GatePage.xaml`. It is a wrapping, centred `FlexLayout` of runs; the key is a `Border` (white fill, Ink bold 13, the page's `e2dacb` edge, radius 6) holding a `Label`, standing where the translation puts it. The line takes its direction from its own text (`UiFlow.ForText`, Slice 96), so a Persian or Arabic sentence runs right to left. Gaps are padding, with `FlexLayout.Shrink 0`, as the app rule says.
- `CaptionParts.Runs()` (Core, `GateKeypad.cs`) cuts the caption into runs between spaces: the key is one piece (its own space stays inside), text touching the key with no space (a full stop, a quote mark) stays in its run, and no space is ever added (Japanese and Chinese give one run). A caption with no key is one plain label, as before.
- `LineHeight`, `Opacity`, `IsVisible` and `Place(...)` work as before (a `ContentView`); the touch hint is `ShowPlain(Gate_KeepHolding)` with no cap, shown only while holding. A screen reader gets the whole caption as one description; the pieces are out of the accessibility tree.
- Tests: `GateKeypadTests` (runs: order, glued punctuation, RTL, no-space languages, no key) and `UiUsageGatePageTests` (wiring). `dino-gate.ps1` and the other tests find the hints by neither text nor source pattern.
- Right to left: the docs lookup failed in the cloud session, so the layout does not rely on how a `FlexLayout` treats `FlowDirection`. It stays left to right; a right-to-left caption uses `FlexDirection.RowReverse` with the pieces inside each run reversed. Not seen on Windows: the VM check in Persian decides it (a caption whose runs wrap leftward and down).
- Where the translation has no space (Japanese, Chinese, Korean) a line may break between the key and a touching Han, kana or Hangul letter (`CaptionPiece.Touching`), with no gap added; elsewhere text touching the key stays beside it.
- Item 2 (looking at Arabic and English on Windows) is left for the PC.

## Review

Review 1 (high, `/root/reviews/s818-high.md`): 3 important findings, fixed in the next commit (using for `RoundRectangle`; a line may break beside the key in unspaced scripts; right to left no longer depends on `FlowDirection` of a `FlexLayout`). Small findings, not fixed:

- `CaptionHint`: the screen-reader name is a `SemanticProperties.Description` on a plain `ContentView` with all children out of the tree; check on Windows Narrator and the VM's UIA lookup that the whole sentence is found.
- `CaptionHint.FontSize` and `TextColor` have no change handler (XAML sets them before the first caption).
- `DinoFonts.ApplyBoldTree` runs once in the `GatePage` constructor; the key cap's Label is rebuilt at each `ShowCardStep`, so it may miss the app's bold face. Check in the VM pictures.
- `CaptionHint.Rebuild` rebuilds its children on each call, also from the `LineHeight` setter before any caption is set.

Review 2 (medium, `/root/reviews/s818-medium.md`): 0 important findings. Small, not fixed:

- A run with one touching piece loses its gap on both sides, so a real space before the key is halved (shows only in Korean, cosmetic).
- Hangul counts as unspaced, though Korean does use spaces, so a Korean particle can wrap alone after the key.
- No test for the mixed case (space on one side, touching letter on the other), a Korean particle, or the right-to-left piece order.
- The Han/kana range misses halfwidth katakana and the supplementary planes; no shipped string reaches it.
