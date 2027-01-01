### Slice 803 — Dino: the grown-up lock asks an addition written in digits

**Product:** Dino

*Planned and being built (2027-01-01).*

**Placement:** local

**Untried:** how TalkBack, VoiceOver and Narrator read the spoken sentence, and whether a forced left-to-right sum with Persian or Arabic digits draws in the right order on the three platforms

**Analytics:** none: the same screen, buttons and events (`screen` `gate`, `gate_passed`, `gate_wrong_answer`, `gate_left`); no event name or value names the kind of sum

**Touches:** `src/Dino/DinoReader.Core/GateChallenge.cs` (over 20 lines), `src/Dino/DinoReader.Core/GateWords.cs` (removed), `src/Dino/DinoReader.App/GatePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/Gate*.resx` (all 22), `src/Dino/DinoReader.App/Resources/Strings/AppResources.Gate.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/Gate*` (over 20 lines), `tests/Dino/DinoReader.Tests/UiUsageGatePageTests.cs`, `.claude/test-map.json`, `src/Dino/DinoReader.App/GatePage.xaml`, `src/Dino/DinoReader.App/Testing/CLAUDE.md`, `src/Dino/DinoReader.Core/GateKeypad.cs`, `src/Dino/DinoReader.Core/GateLayout.cs`, `src/Dino/DinoReader.App/GrownUpGate.cs`, `tests/Dino/DinoReader.Tests/GalleryTests.cs`, `.maestro/dino/helpers/hold-grown-up-gate.yaml`, `.maestro/dino/helpers/pass-grown-up-gate.yaml`, `.maestro/dino/helpers/hold-grown-up-gate-ios.yaml`, `tools/desktop-vm/checks/_lib.ps1`, `tools/desktop-vm/checks/dino-gate.ps1`, `docs/store-listings/dino/app-review-notes.md`, `docs/store-listings/dino/appstore.md`

## Why

Owner, 2027-01-01: "change the fucking lock to be addition instead of multiplyong. and with fucking numbers not text", then "its urgent".

Replaces one point of [Slice 774](774-dino-lock-once-per-visit.md): the multiplication in words of step 2. Urgency is why it is built on the PC (`Placement: local`).

## Decisions

- Step 2 shows an addition in digits, for example `27 + 48 = ?`.
- Two numbers, each 12 to 89, whose last digits add to 10 or more (a carry), so a young child cannot answer it; the lock is also Apple's parental gate. A wrong answer gives new numbers, never the same pair twice in a row.
- Digits are the ones the app already writes (`BackCover_Digits`): Persian and Arabic their own, every other language, Hindi included, 0-9. The number pad already follows the same setting.
- The sum reads left to right in right-to-left languages too, and stays on one line (a smaller size if it must).
- A screen reader hears a whole sentence in the app's language ("What is 27 plus 48?"), not the symbols. `Gate_Question` becomes that sentence; the number-word strings are removed from every language.
- Unchanged: the 1 second hold, one unlock per visit, the pad and the keyboard, "Not quite. Try this one.", "Back to my books", the events.
- Nothing is sent to any store; the App Store review notes change in the repo only.

## Work items

- [ ] 1. The question maker asks the addition (tests first). The probe for *Untried* is the smallest run that shows it: the built sheet in Persian on the Android emulator (order of the sum, the spoken text in the accessibility tree).
- [ ] 2. The gate shows the sum in digits and reads out the sentence.
- [ ] 3. The 22 language files.
- [ ] 4. Tests, the iOS flow helper, the Windows VM check, the review notes.

## Verification

Android emulator, Windows VM and iOS simulator, in English and one right-to-left language: the question on the sheet or card, the pad's digits, a wrong answer, a right answer. No release and no store submission from this slice.
