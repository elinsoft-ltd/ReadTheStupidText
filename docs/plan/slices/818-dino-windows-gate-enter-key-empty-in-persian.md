### Slice 818 — Dino: on Windows the grown-up gate draws the Enter key empty in Persian
**Product:** Dino

*Planned 2027-01-01.*

**Type:** bug

**Untried:** none

**Analytics:** none: a drawing fix on an existing screen.

**Touches:** `src/Dino/DinoReader.App/GatePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/GatePage.xaml` (under 20 lines)

**Kind:** bug

#### Where it was found

Slice 803, Windows test VM, app in Persian, 2027-01-01. Board card `readthestupidtext/bug-gate-keycap-rtl`.

#### Evidence

- Picture `D:/ReadTheStupidText-worktrees/_shots/s803/windows-fa.png`: the filled key cap is drawn empty at the left of the sentence, and the word Enter is not inside it.
- Likely cause (read from the code, not proved): `KeyCapCaption` in `GatePage.xaml.cs` draws the cap as a text `Span` with a `BackgroundColor` inside a right-to-left sentence. The Space hint (`CardHoldHint`) and the Enter hint (`CardTypeHint`) both use it.

#### How to see it

Dino on Windows in Persian, open the grown-up gate from the shelf, look at the line that names the Enter key.

#### Work

- [ ] **1.** Draw the key cap as its own bordered element that holds the key's name, placed in the sentence where the translation puts it, for both hints, in left-to-right and right-to-left languages.
- [ ] **2.** Look at the other right-to-left languages (Arabic) and at English on the same build.

**Verification:** `tools/desktop-vm/checks/dino-gate.ps1` in the Windows VM in Persian (pictures of the hold step and the question step) and once in English: each cap holds its key's name and stands at its place in the sentence.
