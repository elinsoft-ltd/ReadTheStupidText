### Slice 651 — Dino iOS: the Record intro does not leave after the tap, sideways

**Product:** Dino

*Status: planned (Slice 561 batch 12, item 9 of its new-slices list; likely an app bug, unconfirmed).*

After the tap on `RecordIntroStart` the intro did not leave: `ios-landscape-record` failed on `RecordPageWords` not visible in runs 49440974697 and 49450801677 (205 s). Screenshots: draft release `ios-sim-shots-dino-49450801677-1`. The flow also still opens its hooks by `openLink`; use launch arguments.

## Work items

- [ ] 1. Find the cause (app or flow) from the run's log and shots, then fix it. Verify: `ios-landscape-record` passes on the simulator and logs `[Record] open mode=PerCharacter`.
- [ ] 2. Android shows the same: the Record page opens sideways from the intro. Verify: an emulator run.

**Touches:** `src/Dino/DinoReader.App/` (Record pages), `.maestro/dino/ios-landscape-record.yaml`
