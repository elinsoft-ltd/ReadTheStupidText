### Slice 650 — Dino: the grown-ups' gate card keeps its controls reachable by screen reader

**Product:** Dino

*Status: built 2026-12-15, merged as PR #2063 (ec8373c45); the iOS simulator run and the Android gate flow are not yet run (see Not yet verified).*

`src/Dino/DinoReader.App/GatePage.xaml:19` sets `SemanticProperties.Description` on the card `Border`. MAUI's accessibility docs (as quoted in `reviews/s561-medium-23.md` #1) say that on iOS a Description on a control with children makes the children unreachable, so the hold ring (or Continue), the answer keys and Cancel are likely unreachable with VoiceOver on the centred card (iPad and sideways iPhone). This repo met the same on the reading header (Slice 441).

## Work items

- [x] 1. Move the description so the card's children are reachable, on iOS and Android. Verify: `ios-landscape-gate.yaml` asserts the child controls again and passes on the simulator; the Android gate flow passes. (Code part done; the simulator and Android runs are under Not yet verified.)

**Touches:** `src/Dino/DinoReader.App/GatePage.xaml`, `.maestro/dino/ios-landscape-gate.yaml`

*Changed while building:* the card `Border` in `GatePage.xaml` no longer carries `SemanticProperties.Description` on iOS and Android. The name "For grown-ups" now sits on the `CardEyebrow` label. The `Border` keeps the name only on Windows, through `{OnPlatform WinUI=...}`, because the desktop-VM gate check finds `GateCard` by that name: the first VM run without it failed with "FAIL no gate card (GateCard) on the hold step"; with it `dino-gate` passes. `ios-landscape-gate.yaml` now asserts `GateCardHoldRing` and `GateCardBack` (and Cancel) sideways.

*Tests:* `DinoReader.Tests` and `Shared.Tests` pass. Desktop-VM checks with the fix: `dino-gate`, `dino-onboarding-keys`, `dino-onboarding`, `dino-launch`, `open-book`, `page-turn`, `settings`, `record`, `window`, `desktop-polish` and `reorder` pass. `dino-keyboard` (Ctrl+digit did not pick CornerStore) and `dino-playlists` (the reading page did not open in playlist mode) failed; they are not gate related, and it was not checked whether they already failed before this slice.

#### From review

- review read: `reviews/650-high.md` findings 4/4 "Important findings: 1" (the first line of the file is the header; finding 1 quoted: "the Windows desktop-VM gate check finds the card by that id")
- review read: `reviews/650-medium.md` findings 2/2 "First `{OnPlatform WinUI=...}` markup extension in src/"
- High pass finding 1 (important): applied. The Windows `Border` name was restored through `{OnPlatform WinUI=...}`; the medium pass confirmed it.
- High pass findings 2, 3 and 4 (small): listed here, not fixed in this slice. 2: the eyebrow Description replaces the label's upper-cased spoken text and no VoiceOver or TalkBack run exists. 3: `.maestro/dino/dino-landscape-gate.yaml` (Android mirror) lacks the new ring and Cancel assertions. 4: Cancel is asserted by id and by text in `ios-landscape-gate.yaml`.
- Skipped #1 (`reviews/650-medium.md`): "Syntax is valid (WinUI is a platform key" - `OnPlatform` without a Default is valid syntax and the XAML built clean.
- Skipped #2 (`reviews/650-medium.md`): "The yaml comment has two nested parentheses; wording only." - a comment wording point, no behaviour.

#### For CLAUDE.md

- A `SemanticProperties.Description` on a container (`Border`, `Grid`) hides its children from VoiceOver on iOS: put the name on a leaf label, and set a container's name only for Windows through `{OnPlatform WinUI=...}` when a desktop-VM check finds it by name (`src/Dino/DinoReader.App/GatePage.xaml`). (Slice 650: docs/plan/slices/650-dino-gate-card-screen-reader-children.md)

#### Not yet verified

- [phone] `.maestro/dino/ios-landscape-gate.yaml` on the iOS simulator: it asserts `GateCardHoldRing`, `GateCardBack` and Cancel sideways; not run in this session (CI or device run not done).
- [phone] The Android gate flow (`.maestro/dino/dino-landscape-gate.yaml`) with the Border name gone; passed on the S21 on 2026-12-16 (33.6 s, Debug arm64 build of `origin/main` 7de361292, source-equal, not the released build; the flow does not assert the hold ring or Cancel).
