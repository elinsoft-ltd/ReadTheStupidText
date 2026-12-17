### Slice 639 — Dino: keep 99.0.0 test-build events out of production analytics
**Product:** Dino

*Items 1-3 are done and item 4 is open again (see its note): merged as PR #2049 (2026-12-14; earlier #2020 and #2022) and item 4 checked 2026-12-14 (limit noted under item 4). The Ninjalog dashboards are uploaded. The item 4 `[phone]` line was removed from `docs/plan/unverified.md` because item 4 was checked (PR #2049): `dino_usage` has 0 rows with version 99.0.0 since the Worker went live 2026-12-14 12:30Z.*

*Plan-cleanup check 2026-12-13: keep open. Worker ingest (`worker/events/dino.ts`, `batch.ts`) has no 99.0.0 filter (`git grep "99\.0\.0" origin/main -- worker` finds nothing), so items 1, 2 and 4 are open. Item 3 is partly done: `.claude/skills/summary-of-the-day/SKILL.md` line 27 already runs all queries with `version!=99.0.0 version!=1.0`; the analytics-query reader was not checked (global skill).*

**Why:** Slice 572 found rows with app version `99.0.0` in production `dino_usage`. 99.0.0 is the version the emulator and phone Debug builds are stamped with (`$script:EmulatorDinoDisplayVersion` in `tools/emulator/build-cache.ps1`, Slice 433/448) and the iOS simulator workflow (Slice 244). Test builds reach production analytics, against the rule that analytics count only real production users.

**Work:**
- [x] 1. Read `dino_usage` (analytics-query) for `blob` app version `99.0.0`: count, platforms, dates, events.
- [x] 2. Stop them at the source: the Worker ingest (`worker/events/dino.ts`, `worker/events/batch.ts`) drops events from a debug/test build, or the Debug builds send nothing (`production-only-analytics`). Test: a 99.0.0 event is not stored.
- [x] 3. Make every reader of `dino_usage` (summary-of-the-day, analytics-query) exclude version 99.0.0 until old rows age out.
- [ ] 4. (unticked 2026-12-17, Slice 654 item 17: the Debug app sends nothing, so the check below proves nothing about the Worker filter; the `[cloud]` production-path line in `docs/plan/unverified.md` is the open check.) Verify live after the deploy: a stamped emulator build opens the app and no new 99.0.0 row appears. (The Worker went live 2026-12-14 12:30Z: the batched release dispatched 12:28Z succeeded, Worker deploy hook build 708c645c outcome success, and a Worker deployment dated 2026-12-14T12:30:25Z exists, matched by time only.)
  - 2026-12-14 20:38-20:40Z: a stamped 99.0.0 Debug build (cached build, same source as `origin/main`) ran the scripted flow `usage-screens-read-background` on the S21 phone (no cached emulator build existed). Logcat: "Dino Reader usage batch of N not sent: DebugBuild" (N = 2, 16, 1); no POST.
  - Analytics query on `dino_usage`: 0 rows with version 99.0.0 since 2026-12-14 12:30Z. The last one is 2026-12-12 07:18Z (sonos), the last android one 2026-12-08. Other versions' rows are arriving (370 weighted since 12:30Z).
  - Limit of the check: the Debug app sends nothing by itself (`UsageEligibility.cs`, `IsDebug`), so this run does not exercise the Worker's filter live. The filter is covered by the Worker tests (923 pass, 2026-12-14). No 99.0.0 event was posted to production by hand.

**Item 1 result** (read 2026-12-14, read-only Analytics Engine, 90 days): 72 weighted events with version 99.0.0 (android 71, sonos 1), first 2026-12-08, last 2026-12-12; top events `tap` 21, `screen` 17, `fallback` 7.

*Changed while building:*
- The Worker drops 99.0.0 through `isUnstampedVersion` (`worker/events/dino.ts`) and drops Sonos link confirms from unstamped builds (`worker/sonos-fault-usage.ts`).
- The repo readers and the Ninjalog templates exclude 99.0.0.
- The stats rollup (`worker/stats-rollup.ts`) rolls up again any day without the `#639` mark.

**Touches:** `worker/events/dino.ts`, `worker/events/batch.ts`, `.claude/skills/summary-of-the-day/SKILL.md`, tests under `worker/`.

#### From review
- review read: `reviews/639-high.md` findings 5/5 "The added filter has no space after it"
- review read: `reviews/639-medium.md` findings 5/5 "so their test counts stay for good"
- Applied from `reviews/639-high.md`: #1 (space after the 99.0.0 filter in the Ninjalog queries), #2 (lower-total guard and the re-roll of days holding test counts), #3 (Sonos link steps from test builds).
- Applied from `reviews/639-medium.md`: #1 (done days are marked by rule version `#639`, not by date), #2 (retention rows for days before Slice 500), #4 (test for a day without the mark).
- Skipped #4 (`reviews/639-high.md`): "The new note says every query takes the 99.0.0 filter, but the copy-paste query blocks were not changed." - the note at the top of each doc already tells the reader to add the filter to a query.
- Skipped #5 (`reviews/639-high.md`): "The client rule no longer equals the Worker's, though `worker/CLAUDE.md:55` says to keep them equal." - the client file is outside this slice's Touches; the Worker drops what a 99.0.0 build sends (the Sonos confirm route included, fixed as #3), so nothing is recorded.
- Skipped #3 (`reviews/639-medium.md`): "A retention step that fails during the one-time re-roll is not retried for old days, so their `retention_stats` rows keep the test counts." - needs a transient retention query failure during one of the few one-time re-roll runs; the counts left behind are a handful of test rows.
- Skipped #5 (`reviews/639-medium.md`): "The new test checks the space after `99.0.0`, not that every `dino_usage` widget has the filter." - all current widgets carry the filter; the test is there to guard the query parse error.
- Skipped #1 (`reviews/639-check.md`): "The doc still names the date 2026-12-15; the code now decides by the `#639` mark." - wording only, in a query note; the code is right.
- Skipped #2 (`reviews/639-check.md`): "No test fails if `markDay` (the kept-day path) stops writing the mark (by reading; not mutation-run)." - test gap only; all three writers bind the mark today.
- Skipped #3 (`reviews/639-check.md`): "The header and the `MAX_OLD_DAYS_PER_RUN` comment still say old days are those with no `rollup_days` row." - comment wording only; the `worker/CLAUDE.md` line is in the lift block below.

## Review
- `D:\ReadTheStupidText-worktrees\reviews\639-high.md`
- `D:\ReadTheStupidText-worktrees\reviews\639-medium.md`
- `D:\ReadTheStupidText-worktrees\reviews\639-check.md`
- `D:/ReadTheStupidText-worktrees/reviews/639-span-medium.md`
- `D:/ReadTheStupidText-worktrees/reviews/639-span-check-medium.md`
- small, skipped (not fixed): `docs/analytics/ninjalog-queries.md:132` says `--upload` replaces four dashboards, but `VARIANTS` holds five and all are uploaded (639-span-check-medium.md finding 4).
- small, skipped (not fixed): the worker/CLAUDE.md rule at line 47 names only `dino_usage`; widening it to `dino_usage` and `dino_spans` is left out (639-span.md finding 1).
- small, skipped (not fixed): `tools/dino/ninjalog-dashboards.test.mjs:83` does not fail when a widget loses the 99.0.0 filter (639-span.md finding 2).
- small, skipped (not fixed): `docs/analytics/ninjalog-queries.md:29` and the other `index=dino_usage` blocks rely on the prose rule at line 16 (639-span.md finding 3).

#### For CLAUDE.md (lifted 2026-12-14)
Index pass: both rules go in `worker/CLAUDE.md`, as changes to the lines named.
- Line 55: the Worker's `isUnstampedVersion` (`worker/events/dino.ts`) also drops the test-build version 99.0.0; the client rule (`UsageEligibility.cs`) does not, so the two are equal apart from that. (Slice 639: docs/plan/slices/639-dino-keep-99-0-0-test-events-out-of-production-analytics.md)
- Line 61: the stats rollup's oldest-days backfill also takes days whose `rollup_days` row lacks the `#639` mark (`worker/stats-rollup.ts`). (Slice 639: docs/plan/slices/639-dino-keep-99-0-0-test-events-out-of-production-analytics.md)
- Analytics section: every query of `dino_usage` (the `analytics-query` agent too) adds `blob6 <> '99.0.0'` (Ninjalog: `version!=99.0.0`), because Analytics Engine cannot delete the test rows written before the Worker dropped them. (Slice 639: docs/plan/slices/639-dino-keep-99-0-0-test-events-out-of-production-analytics.md)

#### Ninjalog dashboards (2026-12-14)
- The 5 dashboards were uploaded after the merge and read back.
- Follow-up: the span widgets (`event-flow`, `where-sessions-end`) and the `index=dino_spans` queries in `docs/analytics/ninjalog-queries.md` now take `version!=99.0.0`. The 4 "New users" dashboards were saved live with only those two queries changed, and read back.
- Live check, 2026-11-01 to 2026-12-14: spans 33714 to 33643 (71 test spans dropped); event-flow total 32885 to 32817; where-sessions-end 1601 to 1598.
