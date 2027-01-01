### Slice 803 — Dino: the grown-up lock asks an addition written in digits

**Product:** Dino

*Built 2027-01-01, merged as PR #2970 (db60f4141); not yet in a release; open checks are under Not yet verified.*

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

- [x] 1. The question maker asks the addition (tests first). The probe for *Untried* is the smallest run that shows it: the built sheet in Persian on the Android emulator (order of the sum, the spoken text in the accessibility tree).
- [x] 2. The gate shows the sum in digits and reads out the sentence.
- [x] 3. The 22 language files.
- [x] 4. Tests, the iOS flow helper, the Windows VM check, the review notes.

## Found while checking (not fixed here)

- `.maestro/dino/ios-onboarding-tour.yaml:118-121` waits for the "Unlocked" chip to go away by itself within 60 s; since Slice 774 part A nothing counts down, so the flow fails there (run 53142955219), after its three gate passes succeeded.
- `.maestro/dino/helpers/hold-grown-up-gate.yaml:15-16`: on the tablet emulator the fixed swipe at 50%, 74% misses the hold ring, so `close-after-gate-no-crash` failed there.

## Verification

Android emulator, Windows VM and iOS simulator, in English and one right-to-left language: the question on the sheet or card, the pad's digits, a wrong answer, a right answer. No release and no store submission from this slice.

## What was run

- Android emulator (tablet, x86_64 Debug), English and Persian: the sum reads left to right on one line, the pad's digits match, the accessibility text is the sentence, a wrong answer gives "Not quite" and new numbers, and the typed sum unlocks. `close-after-gate-no-crash` (the `gate-solve` hook) failed on the tablet layout (see Found while checking).
- iOS simulator, run 53142955219: the iOS helper read the sum, typed the answer and unlocked three times in `ios-onboarding-tour.yaml`, which then failed on a stale timed-lock step (see Found while checking). A probe flow saw the English and Persian sentences, and its pictures show the sum left to right with Persian digits.
- Windows VM: `dino-gate.ps1` passed in English; in Persian the sum reads left to right on one line, the pad's digits match and the UIA name is the spoken sentence (`_shots/s803/windows-en.png`, `windows-fa.png`). Seen there, older than this slice: in Persian the "Enter" key cap of the hint is drawn empty, beside the word (`GatePage.xaml.cs:121`, `KeyCapCaption`; board card `readthestupidtext/bug-gate-keycap-rtl`).
- The "plus" words in the language files had no native check (Persian, Hindi and Japanese included).
- Narrator, checked 2027-01-01 about 15:10Z (Hyper-V test VM, main 733901bd8, Windows test package key 649b6eb5e33e), English only: with Narrator running on the question step, "copy last spoken phrase" (Narrator+Ctrl+X) returned "For grown-ups pane, What is 87 plus 88?, heading level 1," on heading navigation and "What is 87 plus 88?, heading level 1," for the current item. The UIA name was "What is 87 plus 88?". No symbols were spoken. This is Narrator's speech text; the VM has no sound device, so nothing was listened to. Persian and other languages were not tried.
- VoiceOver: not tried by a tool (the iOS Simulator has no VoiceOver, and no agent here can turn on or read a real iPhone's). The Apple help link returned HTTP 429 when fetched, so the page was not read.
- Seen during the Narrator check, not part of it: in one of three probe runs Dino Reader crashed with "System.InvalidOperationException: Window was already deactivated" (MAUI `Window.Deactivated`) while Narrator was running; cause not known, no slice; board card `readthestupidtext/bug-dino-win-window-deactivated`; evidence `D:/ReadTheStupidText-worktrees/_desktop-vm/crash-evidence/dino-20270101-150725` (events.txt, window trace).

#### From review

review read: reviews/s803-high.md findings 1/1 "the system font fills in unbolded"

0 important findings.

- Skipped #1 (`reviews/s803-high.md`): "drawn in regular weight, not bold" - small findings are listed in this slice and not fixed in this PR.

#### Not yet verified

- [phone] Android phone layout of the lock, and the `gate-solve` helper on it.
- [phone] What TalkBack actually says aloud for the sum.
- [owner] What VoiceOver says aloud for the sum on a real iPhone.

#### Small review findings (not fixed)

- `src/Dino/DinoReader.Core/UiBoldRules.cs:48` the Persian and Arabic sum is drawn in regular weight, not bold; read from code (reviews/s803-high.md #1)
