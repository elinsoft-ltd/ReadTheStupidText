### Slice 519 — "Needs you" shows only what the owner can do, grouped: triage the 155 `[owner] **You:**` lines

**Product:** Shared

*Plan-cleanup check 2026-12-08 (verdict: keep open), read from origin/main. Item 3 is still not built: `git grep -i parked origin/main -- plugin/scripts/sync-docs.mjs` in agent-progress-board shows only the status and park-note rules, no rule that drops owner lines under a parked `## ` product section (last sync-docs change is PR #306, Slice 515). RTST owner lines carry `**Parked (RTST, Slice 507):**`, not `**You:**`, so they make no card today; item 3 is hardening only. Item 4 could not be read by a tool in this run (board `list_open` not reachable) and waits on item 3 plus a sync: moved to a Watch line in the cleanup index. `unverified.md` has 16 `[owner] **You:**` lines (9 in `## For the owner`, 7 single lines added by later slices: extension reload, Partner Center association, Slice 523 store choice, Submission 2, Play key, submission 1152921505702585470, Sonos clips allow), so item 2's "at most 15" is 1 over: merge the two Partner Center submission lines.*

*Back to planned 2026-12-08 (feedback loop 2026-12-08-1903). Park reason, kept: "outside: item 3 is a PR in agent-progress-board (sync-docs.mjs); item 4 (live Needs-you count) waits on it". The next run opens item 3's PR in agent-progress-board (the owner's own repo, ashkansirous/*) from this slice, then reads the live count for item 4.*

*Claimed 2026-12-08 (run-all-waves slice session, branch feat/s519-3): item 3 is built as a PR in agent-progress-board (`sync-docs.mjs` parked-section rule); item 4 runs after that PR merges and the sync runs.*

*Items 1-2 merged as PR #1581 (344276d23, wave 2026-12-06); items 3-4 open. Tonight: the items in this repo (the unverified.md triage); item 3 is a PR in agent-progress-board, not tonight.*

*Planned 2026-12-06 (owner, on a screenshot of the board with "138 need you", cards such as "Slice 121: check the illustrated books on a phone" and "Slice 112: Read the new store age/author filter strings in English and Farsi": "why the fuck?!").*

**Cause (read 2026-12-06):** `docs/plan/unverified.md` has held about 150 `- [owner] **You:**` lines since at least 2026-12-02 (155 on `origin/main` cda7f0419). The board's sync skipped any line with a leading `[tag]` until ClaudeSkills Slice 67 (agent-progress-board PR #302, merged 2026-12-04) made it show them, one card each. Nobody counted them first. Rough split (keyword count, groups overlap): iOS/TestFlight 56, native reads of machine translations 55, real store purchases/restores 16, Echo/Sonos 15, Android/S21/emulator/Windows VM about 18, parked RTST 6.

**Touches:** `docs/plan/unverified.md`, `docs/plan/slices/519-owner-cards-triage.md`; agent-progress-board `plugin/scripts/sync-docs.mjs` and `plugin/scripts/sync-docs.test.mjs` (item 3, a PR in that repo)

**Migrations:** none

#### Work

- [x] 1. **Claude's checks leave the owner's list.** Every `[owner] **You:**` line that the S21 (by script), the Android emulator or tablet AVD, or the Windows test VM can reach is re-tagged `[phone] **Device:**` (e.g. Slice 121 "check the illustrated books on a phone", the English half of Slice 112). An English read of app strings is a Claude check on a device screenshot, not the owner's. Verify: no `[owner]` line names the S21, Android, the emulator or Windows unless it needs the owner's ear, account or hands (real purchase, listening choice).
- [x] 2. (done 2026-12-08: 15 `[owner] **You:**` lines after merging the two Partner Center lines; the card count is checked in item 4) **One card per thing the owner sits down to do.** The remaining owner lines are merged into grouped lines under one `## For the owner` block, each listing the slices it covers: one per language for native reads ("Farsi: read the machine-drafted strings of Slices ..."), one "TestFlight session" line, one "Echo session", one "Sonos portal" line, one "real store purchases and restores" line, plus single lines for real decisions. Duplicates ("the 14 non-English strings ... native read" repeated per slice) become one line. Verify: at most 15 `[owner] **You:**` lines in the file, and every removed line's slice is named in a grouped line.
- [x] 3. (built 2026-12-08 as agent-progress-board PR #307, branch `feat/s519`: `parseUnverified` in `plugin/scripts/sync-docs.mjs` flags a `## ` section whose lead line starts with Parked, with or without `*`/`_`; `ownerItems` returns nothing for it; a `# ` heading resets it; a done slice with only parked owner lines makes no empty Built item; tests in `sync-docs.test.mjs`; lint, typecheck, vitest 1285 and node tests 734 green; merge and the post-sync board read are still open, see item 4) **Parked products send no owner cards.** In agent-progress-board `sync-docs.mjs`, an owner line under a `## ` product section whose lead line says *Parked* (the RTST section, Slice 507) makes no Waiting-for-you item; its checks stay in the file. Test in `sync-docs.test.mjs`. Verify: after the sync, the readthestupidtext board shows no RTST owner card.
- [ ] 4. **Live check.** After items 1-3 merge and the sync runs, read `list_open` for readthestupidtext: "Needs you" count is at most 15 and no card names a check Claude can run. Record the count here.

#### Built (2026-12-06, wave 2026-12-06)

- Items 1 and 2: `**You:**` lines in `docs/plan/unverified.md` went from 159 to 12 under a new `## For the owner` block (Farsi, other 13 languages, TestFlight, Echo, Sonos, real store purchases, Partner Center, console and account steps, two decisions, quick-package pick, Windows PC, real hardware). The old lines stay under their slices as checks (no card) with the marker `**For the owner (<group>):**`, so each check's detail survives for the sitting; deviation from "duplicates become one line": they were re-marked, not deleted. 11 lines moved to `[phone] **Device (...)**` (S21 by script, tablet AVD, Windows VM, screenshot against the mock, English read of a screenshot), 15 to `[cloud]`/`[chrome]`/`[session]` (curl, Chrome, CI and store read APIs, board reads), 10 RTST lines to `**Parked (RTST, Slice 507):**`.
- Live checks: `https://dino.elinsoft.co.uk/privacy` and `https://dinoreader.sirous.uk/privacy` answer 200 with the security headers (Slice 74 line narrowed to the Play Console part). `appstore-submit.yml` has only its two 2026-10-30 failures (no success yet). `APPLE_PROVIDER_TOKEN` is still empty in `worker/campaign-links.ts`. Neither `wrangler.jsonc` nor `wrangler.workers-dev.jsonc` has the `IMAGES` binding (Slice 437 square crop): a Claude task, now tagged `[session]`, outside this slice's Touches.
- Item 3 (agent-progress-board `sync-docs.mjs` parked-section rule) is a PR in another repo: NOT built tonight, still outstanding. Until it ships, the RTST lines carry the `Parked` marker so they make no card.
- Item 4 (live `list_open` count after sync) waits for this PR to merge and the sync to run: outstanding.

#### Not yet verified

#### From review

Item 3 (agent-progress-board PR #307):

- review read: D:/ReadTheStupidText-worktrees/reviews/s519b-high.md findings 6/6 "The test covers only the happy path (parked section with a `*Parked...*` lead, then an open section)."
- review read: D:/ReadTheStupidText-worktrees/reviews/s519b-medium.md findings 4/4 "The parked skip returns before `withTitle` and the missing-row notice"
- Applied: high #1 (generic test names), high #3 (a `# ` heading resets the parked state), medium #1 (a done slice with only parked owner lines makes no empty Built item).
- Skipped #2 (`reviews/s519b-high.md`): "The block also sits between the `### Slice N` doc comment (lines 287-288) and `parseUnverified`, so that comment no longer sits above its function." - comment placement only (style).
- Skipped #4 (`reviews/s519b-high.md`): "A lead in a blockquote (`> *Parked ...*`), after an HTML comment, or `**Status:** Parked` is not recognised" - speculation about a reformat nobody has made; the accepted lead form is the one the RTST section uses.
- Skipped #5 (`reviews/s519b-high.md`): "A `**You:**` line under a parked section appears nowhere on the board and nothing says it was dropped." - dropping them silently is the item's purpose; a notice per parked block would be noise (style/speculation).
- Skipped #6 (`reviews/s519b-high.md`): "The test covers only the happy path" - the other cases are speculative; the cases that changed code (#1, #3, medium #1) got tests.
- Skipped #2 (`reviews/s519b-medium.md`): "A lead such as `> Parked ...`, `<!-- -->`, `**Status:** Parked` or plain prose is missed" - same as high #4.
- Skipped #3 (`reviews/s519b-medium.md`): "so owner steps vanish with no notice and the `no status row, not sent` diagnostic is lost for parked blocks" - same as high #5.
- Skipped #4 (`reviews/s519b-medium.md`): "The new test covers only the happy path" - same as high #6.

- Skipped #4 (`reviews/s519-high.md`): "New `[session] **Session (...)**` line is a config change (add the `IMAGES` binding to both wrangler files plus Cloudflare Images on the account), not a check, and no slice owns it." - writing a new slice is outside this slice's Touches and fix scope; the line stays tagged `[session]` as a found fact for the caller to plan as its own slice.
- Skipped #6 (`reviews/s519-high.md`): "All 12 owner cards sit under `### Slice 519`, so the board titles them "Slice 519: ..." and ties them to slice 519's row." - Slice 519 stays outstanding (items 3-4 are not done), so its block is not dropped by an index pass until it is closed; the caller should keep the 519 block when closing the slice.
- Skipped #3 (`reviews/s519-medium.md`): "A `For the owner (Farsi)` line sends the owner to "open any converted Farsi book in the Dino app on the S21 and play a page", a step Claude can run (line 857 mentions the emulator)." - the check is a listening check; Claude can play the page but cannot judge pronunciation, so the whole line stays the owner's ear check.
- Skipped #5 (`reviews/s519-medium.md`): "Some re-marked `For the owner` lines are bare fragments ("iOS on a device (iOS only compiled).") with little context; confirm each still sits under its slice heading." - each such line sits under its own slice heading as before (only the marker changed); the fragments were short before this slice and the TestFlight group line names the slices.
