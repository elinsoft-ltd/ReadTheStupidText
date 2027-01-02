# Slice 835 — Dino: books still fall back from pre-made audio with no pack
**Product:** Dino

*Plan-cleanup check 2027-01-02: verdict close. Slice 801 already covers the 1.150.18 rows (items 1 and 2 below); the 7-day read of the rows moved to a Watch line in Outstanding work.*

*Planned 2027-01-02 from the night's live checks. The Watch line of Slice 572 closes only at zero `premade_audio` fallbacks, and it is not met.*

**Untried:** none

**Analytics:** none: the existing `fallback` rows are read; nothing a user sees is decided yet

**Touches:** `docs/plan/slices/835-dino-premade-audio-no-pack-rows.md` until the cause is known; the fix adds its files here before any code.

**Seen** (`dino_usage`, `name=fallback detail="premade_audio*"`, 2026-12-19 to 2027-01-02, event count, sessions):

- `premade_audio:no_pack`: 1.150.18 19 rows in 5 sessions (the newest version with rows); also 1.136.0, 1.140.5, 1.148.0, 1.149.1, 1.149.11, 1.149.13, one session each, and 1.140.4, two sessions (corrected 2027-01-02).
- `premade_audio:clip_missing` (1.140.5 to 1.150.6), `pack_failed` (1.149.1), `text_mismatch` (1.136.5): fewer rows.

## Work items

- [x] **1.** Find why the 1.150.18 reads had no pack, from the sessions' rows and the code. Check whether Slice 801 (a book stays closed until its sound is on the phone) is in 1.150.18 or a later release, and write the answer here.
  - Rows (`dino_usage`, read 2027-01-02): all 19 are `language=de`, 5 sessions, 2026-12-31 21:28 to 2027-01-01 00:01. Three of the sessions downloaded only the `en` pack; two have no download row; none downloaded `de`.
  - Cause (likely for these 5 sessions): Slice 801's *Reproduction* on tag 1.150.18: the live list's `de` packs were all offered only to a newer reader, so a German 1.150.18 phone had no German pack to fetch.
  - Slice 801 part B (the closed book) is not in 1.150.18; its first release is dino-v1.152.10 (`git tag --contains c4dcd5ca4`).
- [x] **2.** Fix what item 1 finds, with a test; if 801 already covers it, write that here and read the rows again on the first version that holds it.
  - Covered by Slice 801, nothing new to build: part A changed the live store list so older apps get the packs (A5: 1.150.18 on the emulator, German, plays German), part B keeps a book closed until its sound is on the phone. The read of the rows moved to a Watch line.

**Verification:** [moved 2027-01-02 to a Watch line in Outstanding work: it waits on 7 days of real use] the same query on the fixed version shows no `premade_audio:no_pack` row over 7 days.
