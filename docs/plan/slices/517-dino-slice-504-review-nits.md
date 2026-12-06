### Slice 517 — Dino: Slice 504 review nits
**Product:** Dino

*In progress (wave 2026-12-06), draft PR.*

Three small leftovers from Slice 504's medium review (`reviews/s504-medium.md`); no rule changes.

**Touches:** `src/Dino/DinoReader.App/Resources/Strings/`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs`, `.maestro/dino/store-age-chips.yaml`, `tests/Dino/DinoReader.Tests/**`

## Work
- [ ] 1. Rename resource key `Store_Age6To8` to `Store_Age6To9` in `AppResources.cs`, the 15 resx files and `StorePage.xaml.cs:312` (it holds "6–9").
- [ ] 2. `SonosLinkPage.xaml.cs` (`Load` clears it at line 66, `OnConnectClicked` uses it at line 83, the gate path is `OpenSonosAsync` at lines 224-230; premise check 2026-12-06): a new link code arriving while the grown-up gate is open clears `_pendingCallback`; keep the callback in a local until the gate result is known.
- [ ] 3. `.maestro/dino/store-age-chips.yaml:37-38`: drop `assertNotVisible` "9–12" and "5 & under" (can never fail now); the `bands=2` expect-log covers it.
