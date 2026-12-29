### Slice 767 — Dino: the grown-up hold takes 1 second instead of 2

**Product:** Dino

*In progress (claimed).*

Owner, 2026-12-29 (asked 2026-12-28): "reduce the parent screen lock wait form 2 seconds to 1 second." Scope agreed in the same chat ("agree with them all"): every grown-up gate, every language, every test that names the time.

**Untried:** none

**Analytics:** none: the gate's existing events (`tap gate:gate_key`, the gate's shown and result events) already record it; only the hold length changes, nothing new is shown or chosen.

**Touches:** `src/Dino/DinoReader.Core/HoldTracker.cs` (under 20 lines), `src/Dino/DinoReader.App/GatePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx` (under 20 lines each, 22 files), `tests/Dino/DinoReader.Tests/GalleryTests.cs` (under 20 lines), `tools/desktop-vm/checks/dino-*.ps1` (under 20 lines each, the 13 files that name "hold for 2 seconds"), `tools/desktop-vm/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.App/ScreenReader.cs` (under 20 lines), `.maestro/dino/dino-landscape-gate.yaml` (under 20 lines), `.maestro/dino/dino-tablet-upright-cards-gate.yaml` (under 20 lines), `.maestro/dino/ios-landscape-gate.yaml` (under 20 lines), `.maestro/dino/ios-lock-gate-card.yaml` (under 20 lines), `.maestro/dino/ios-sonos-gate.yaml` (under 20 lines), `.maestro/dino/lock.yaml` (under 20 lines), `.maestro/dino/new-books-banner.yaml` (under 20 lines), `.maestro/dino/store-get-gate.yaml` (under 20 lines), `.maestro/dino/helpers/pass-grown-up-gate.yaml` (under 20 lines), `.maestro/dino/helpers/pass-grown-up-gate-ios.yaml` (under 20 lines)

## Why

The hold is the first half of the grown-up gate (hold, then a sum). Two seconds feels slow to the owner. Read 2026-12-28 from `origin/main`: the length is one constant, `HoldTracker.GateHold = TimeSpan.FromSeconds(2)` (`src/Dino/DinoReader.Core/HoldTracker.cs:9`), used by `GatePage.xaml.cs:47`; the words "2 seconds" are in `Gate_HoldBody` and `Gate_HoldDescription` in all 22 app languages.

## Decisions

- One length for every gate and every platform (Android, iOS, Windows): 1 second. (Owner.)
- The design mock `docs/design/dino-reader/Dino Reader 2026-11-19 One Shelf with a Lock.dc.html` says "hold 3 seconds"; the owner's newer word (1 second) wins. The mock file is not edited. (Decided by this planning session, by the "newer of two" rule.)
- Each language says it in its own correct singular ("1 second", "1 Sekunde", "۱ ثانیه", "1秒", ...), not the plural with the number swapped. (Decided by this planning session.)

## Work

- [x] 1. `HoldTracker.GateHold` becomes 1 second; the comments in `HoldTracker.cs:5`, `GatePage.xaml.cs:9` and `GalleryPage.xaml.cs:748` say 1 second. Works the same on Android, iOS and Windows (shared code).
- [x] 2. `Gate_HoldBody` and `Gate_HoldDescription` say 1 second in all 22 `.resx` files, each in that language's singular; Farsi keeps Persian digits (۱).
- [x] 3. `GalleryTests.cs:78-79`: 0.9 s is not complete, 1 s is complete.
- [x] 4. The desktop checks that find the hold ring by its English name (`$HoldRingName = 'Press and hold for 2 seconds'` in the 13 `tools/desktop-vm/checks/dino-*.ps1` files) and the quote in `tools/desktop-vm/CLAUDE.md:13` use the new text. `_lib.ps1`'s default hold of 3500 ms still passes and stays.
- [x] 5. (Found at the claim, 2026-12-28.) The same time is named or relied on in places items 1-4 miss: the "hold for 2 seconds" comment in `ScreenReader.cs:17-18`; the hold text in the ten `.maestro/dino` flows and helpers listed in Touches (the Japanese alternative in `helpers/pass-grown-up-gate.yaml` must equal the new Japanese string); and `$ShortHoldMs = 1200` in `dino-gate.ps1:19`, the "too short" Space hold, which would now complete the gate, so it becomes 500.

## Built (batch 1, 2026-12-29)

All five items edited. Texts: singular per language in `Gate_HoldBody` and `Gate_HoldDescription` of all 22 resx files (Arabic "ثانية واحدة", Farsi "۱ ثانیه", Polish "1 sekundę", Russian/Ukrainian "1 секунду", Finnish "1 sekunti", Japanese "1秒間", Korean "1초", Chinese "1 秒"). Also set `$ShortHoldMs = 500` in `dino-keyboard.ps1` (same 1200 ms Space hold as `dino-gate.ps1`, which would now complete the gate). Left alone on purpose: the 2 s amber pulse, `LockClock`, `Gate_HoldCaptionWindows`, `_lib.ps1`'s 3500 ms, the Maestro 3000 ms long press, the design mock. A search outside `docs/` and RTST finds no remaining text naming the old two-second hold. The app, the VM checks and the Maestro flows were not built or run here.

## Verification

- `node .github/scripts/test-map.mjs run` (Dino tests incl. `GalleryTests`).
- Device (S21, Android) and the Windows VM `dino-gate.ps1` check: the hold completes after about 1 second and the text says 1 second. iOS: the shared test covers the length; the text is checked in the iOS build's strings.
