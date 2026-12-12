### Slice 631 — Dino: the slow app start (`since=setup` stalls), Android and iOS
**Product:** Dino

*Planned 2026-12-12 (split out of Slice 606 item e by the plan-cleanup check; number given by the index pass). Not started.*

**Why.** The stall meter's first window, `since=setup`, holds 802 to 844 ms on the S21 and 1467 to 3153 ms on the iOS simulator (Slice 606 part 2 runs 48975203048, 48984648876, 48989165724, 48995373224; Debug builds). `CreateWindow` is only 103 to 153 ms of it; the rest is platform window, handler and first-layout work that no span of ours names. Split out of Slice 606 item e.

**Touches:** `src/Dino/DinoReader.App/App.xaml.cs`, `src/Dino/DinoReader.App/MauiProgram.cs`, `src/Dino/DinoReader.App/Testing/**`

**Work.**
- [ ] 1. Finer Debug-only spans: handler creation of the first page, Android activity creation, iOS scene connect, first layout. Start the meter before `CreateMauiApp` returns so the app object's build shows.
- [ ] 2. Measure on a Release build (S21 and an iOS device or simulator), since Debug on a CI simulator inflates it.
- [ ] 3. Fix what the spans name, or record that it is the platform's own cost, with the Release numbers.

**Verification.** `since=setup` before and after on both platforms.
