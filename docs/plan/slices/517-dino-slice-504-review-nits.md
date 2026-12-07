### Slice 517 — Dino: Slice 504 review nits
**Product:** Dino

*Built 2026-12-06, merged as PR #1571 (eae6833ab, `[skip ci]` batch merge, not yet released). Suite PASS: DinoReader.Tests 5718, Shared.Tests 1812, 0 failed. Not yet verified on the S21.*

Three small leftovers from Slice 504's medium review (`reviews/s504-medium.md`); no rule changes.

**Touches:** `src/Dino/DinoReader.App/Resources/Strings/`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs`, `.maestro/dino/store-age-chips.yaml`, `tests/Dino/DinoReader.Tests/**`

## Work
- [x] 1. Rename resource key `Store_Age6To8` to `Store_Age6To9` in `AppResources.cs`, the 15 resx files and `StorePage.xaml.cs:312` (it holds "6–9").
- [x] 2. `SonosLinkPage.xaml.cs` (`Load` clears it at line 66, `OnConnectClicked` uses it at line 83, the gate path is `OpenSonosAsync` at lines 224-230; premise check 2026-12-06): a new link code arriving while the grown-up gate is open clears `_pendingCallback`; keep the callback in a local until the gate result is known.
- [x] 3. `.maestro/dino/store-age-chips.yaml:37-38`: drop `assertNotVisible` "9–12" and "5 & under" (can never fail now); the `bands=2` expect-log covers it.

*Changed while building:* item 2 needed no change for the case as worded: `Load` returns early while `_connecting` is true (the gate is open inside `OnConnectClicked`), so a code arriving while the gate is open cannot clear `_pendingCallback`. The review found the real hole next to it: after a refused gate, a same-code `Load` cleared the parked callback, so the next Connect re-posted the used-up code and got "expired". Fixed by clearing `_pendingCallback` only inside the `_code != code` branch (`SonosLinkPage.xaml.cs` ~58-67). No unit test: the page needs MAUI UI types and no test project references it.

*From review:*
- review read: reviews/s517-high.md findings 4/4 "Fix: clear _pendingCallback only inside the `_code != code` branch (line 58-62)."
- review read: reviews/s517-medium.md findings 4/4 "Fix: leave _done alone when code unchanged and _done true."
- High #1 applied (same-code `Load` cleared the parked callback; see above).
- Skipped #2 (`reviews/s517-high.md`): "a different link arriving while connecting is dropped silently" - low, pre-existing, not this slice's work (three nits from Slice 504's medium review).
- Skipped #3 (`reviews/s517-high.md`): "work items still unticked" - ticking the items is done in this docs pass.
- Skipped #4 (`reviews/s517-high.md`): "history note names the removed key" - a dated history note keeps the key name it had that day.
- Skipped #1 (`reviews/s517-medium.md`): "a new code arriving during the gate is dropped, not queued" - the early return while `_connecting` is the designed guard.
- Skipped #2 (`reviews/s517-medium.md`): "Load sets _done = false even when the code is unchanged" - pre-existing behaviour, not this slice's work.
- Skipped #3 (`reviews/s517-medium.md`): "Work checkboxes 1 and 3 are still [ ]" - ticked in this docs pass.
- Skipped #4 (`reviews/s517-medium.md`): "no test added: nothing checks every resx defines Store_Age6To9" - the Sonos page needs MAUI UI types and no test project references it; the rename is checked by the build and the suite.

#### Not yet verified
- [phone] The Dino store page shows the age chip "6–9", and after a refused grown-up gate on the Sonos link page, Connect again keeps the Sonos callback (S21 not leased on 2026-12-06: no pre-flight).
- Live check 2026-12-07 (after wave 4, S21): the "6–9" chip passed (`store-age-chips`, `[AgeChips] visible=True bands=2`); the Connect-again part was not run: no flow covers it and `sonos-link-screen` fails before the gate (Slice 528 follow-up).
