### Slice 519 — "Needs you" shows only what the owner can do, grouped: triage the 155 `[owner] **You:**` lines

**Product:** Shared

*In progress (wave 2026-12-06), draft PR. Tonight: the items in this repo (the unverified.md triage); item 3 is a PR in agent-progress-board, not tonight.*

*Planned 2026-12-06 (owner, on a screenshot of the board with "138 need you", cards such as "Slice 121: check the illustrated books on a phone" and "Slice 112: Read the new store age/author filter strings in English and Farsi": "why the fuck?!").*

**Cause (read 2026-12-06):** `docs/plan/unverified.md` has held about 150 `- [owner] **You:**` lines since at least 2026-12-02 (155 on `origin/main` cda7f0419). The board's sync skipped any line with a leading `[tag]` until ClaudeSkills Slice 67 (agent-progress-board PR #302, merged 2026-12-04) made it show them, one card each. Nobody counted them first. Rough split (keyword count, groups overlap): iOS/TestFlight 56, native reads of machine translations 55, real store purchases/restores 16, Echo/Sonos 15, Android/S21/emulator/Windows VM about 18, parked RTST 6.

**Touches:** `docs/plan/unverified.md`, `docs/plan/slices/519-owner-cards-triage.md`; agent-progress-board `plugin/scripts/sync-docs.mjs` and `plugin/scripts/sync-docs.test.mjs` (item 3, a PR in that repo)

**Migrations:** none

#### Work

- [ ] 1. **Claude's checks leave the owner's list.** Every `[owner] **You:**` line that the S21 (by script), the Android emulator or tablet AVD, or the Windows test VM can reach is re-tagged `[phone] **Device:**` (e.g. Slice 121 "check the illustrated books on a phone", the English half of Slice 112). An English read of app strings is a Claude check on a device screenshot, not the owner's. Verify: no `[owner]` line names the S21, Android, the emulator or Windows unless it needs the owner's ear, account or hands (real purchase, listening choice).
- [ ] 2. **One card per thing the owner sits down to do.** The remaining owner lines are merged into grouped lines under one `## For the owner` block, each listing the slices it covers: one per language for native reads ("Farsi: read the machine-drafted strings of Slices ..."), one "TestFlight session" line, one "Echo session", one "Sonos portal" line, one "real store purchases and restores" line, plus single lines for real decisions. Duplicates ("the 14 non-English strings ... native read" repeated per slice) become one line. Verify: at most 15 `[owner] **You:**` lines in the file, and every removed line's slice is named in a grouped line.
- [ ] 3. **Parked products send no owner cards.** In agent-progress-board `sync-docs.mjs`, an owner line under a `## ` product section whose lead line says *Parked* (the RTST section, Slice 507) makes no Waiting-for-you item; its checks stay in the file. Test in `sync-docs.test.mjs`. Verify: after the sync, the readthestupidtext board shows no RTST owner card.
- [ ] 4. **Live check.** After items 1-3 merge and the sync runs, read `list_open` for readthestupidtext: "Needs you" count is at most 15 and no card names a check Claude can run. Record the count here.

#### Not yet verified
