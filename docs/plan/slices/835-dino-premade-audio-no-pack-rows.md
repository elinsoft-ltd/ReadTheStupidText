# Slice 835 — Dino: books still fall back from pre-made audio with no pack
**Product:** Dino

*Planned 2027-01-02 from the night's live checks. The Watch line of Slice 572 closes only at zero `premade_audio` fallbacks, and it is not met.*

**Untried:** none

**Analytics:** none: the existing `fallback` rows are read; nothing a user sees is decided yet

**Touches:** `docs/plan/slices/835-dino-premade-audio-no-pack-rows.md` until the cause is known; the fix adds its files here before any code.

**Seen** (`dino_usage`, `name=fallback detail="premade_audio*"`, 2026-12-19 to 2027-01-02, event count, sessions):

- `premade_audio:no_pack`: 1.150.18 19 rows in 5 sessions (the newest version with rows); also 1.136.0, 1.140.4, 1.140.5, 1.148.0, 1.149.1, 1.149.11, 1.149.13, one session each.
- `premade_audio:clip_missing` (1.140.5 to 1.150.6), `pack_failed` (1.149.1), `text_mismatch` (1.136.5): fewer rows.

## Work items

- [ ] **1.** Find why the 1.150.18 reads had no pack, from the sessions' rows and the code. Check whether Slice 801 (a book stays closed until its sound is on the phone) is in 1.150.18 or a later release, and write the answer here.
- [ ] **2.** Fix what item 1 finds, with a test; if 801 already covers it, write that here and read the rows again on the first version that holds it.

**Verification:** the same query on the fixed version shows no `premade_audio:no_pack` row over 7 days.
