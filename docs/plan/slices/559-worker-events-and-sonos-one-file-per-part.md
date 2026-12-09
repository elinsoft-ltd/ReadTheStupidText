### Slice 559 — Worker: events and Sonos code, one file per part
**Product:** Dino

split-ok: its own change on the list the owner accepted on 2026-12-09 ("all"); it edits different files from every other slice of the batch and is useful alone.

*Built 2026-12-09, merged as PR #1735 (149503087); the Worker deploy is batched, so nothing is live until the driver's release. Priority 3 of the improvement batch (owner, 2026-12-09, on the review's list of changes: "all"). The design below was decided by the planning session, not by the owner.*

**Touches:** `worker/events.ts`, `worker/events/**` (new), `worker/sonos.ts`, `worker/sonos/**` (new), `worker/CLAUDE.md`

**Why.** `worker/events.ts` (902 lines, 53 commits since 2026-10-15) is in the Touches of open Slices 458 and 523; `worker/sonos.ts` (769 lines) in 415, 437, 439 and 504. The folder-per-feature shape already exists (`worker/entitlements/`, `worker/store-notifications/`). No behaviour changes; the tests are not edited.

**Work.**
- [x] 1. `worker/events/`: `lists.ts` (constants and closed lists, lines 33-214), `device.ts` (`parseDevice`, `isRobotCount`), `dino.ts` (rules and `parseEvent`, 246-569), `batch.ts` (`toDataPoint`, `handleBatch`, `handleEvents`), `rtst.ts` (772-902). `worker/events.ts` stays as the file that re-exports them, so `worker/index.ts` and `worker/events.test.mjs` are untouched.
- [x] 2. `worker/sonos/`: `catalogue.ts` (`trackOf`, `loadTracks`, `findTrack`), `views.ts` (folder and shelf views, search), `smapi.ts` (`getMetadata`, `getMediaUri`, `getLastUpdate`), `media.ts` (`serveMedia`, `answerMedia`), `subscribe-clip.ts`, `gate.ts` (`unlockPaid`, `isSubscribed`). `worker/sonos.ts` keeps `isSonosPath` and `handleSonos` and re-exports the rest.
- [x] 3. `worker/CLAUDE.md`: one line, a new events rule or Sonos route goes in its part's file.

**Decisions.**
- Other readers read the TEXT of `worker/events.ts` and `worker/sonos.ts` (`tools/dino/check-public-name.mjs`, about 11 C# test files). Decision (from review `reviews/s559-high.md`, findings 1 and 2): code is NOT moved back; those readers now read the entry file plus its part folder, concatenated (`check-public-name.mjs` via `tsFilesIn`; C# via a small `WorkerEventsSource.Read` helper in `DinoReader.Tests` and `Shared.Tests`). `worker/*.test.mjs` stay unedited.

*Changed while building:*
- Built as planned: `worker/events/{lists,device,dino,batch,rtst}.ts` and `worker/sonos/{catalogue,views,smapi,media,subscribe-clip,gate}.ts`; `worker/events.ts` and `worker/sonos.ts` re-export their parts. `RTST_STAGES` and `RTST_OUTCOMES` stay in `events.ts` because `events.test.mjs` reads that file's text.
- The "tests not edited" line held for `worker/*.test.mjs` only. Readers of the entry files' text had to change (review finding 1 and 2): `tools/dino/check-public-name.mjs` now reads the entry file plus its part folders; `WorkerEventsSource.cs` (new, in `tests/Shared/Shared.Tests` and `tests/Dino/DinoReader.Tests`) concatenates `events.ts` and `events/*.ts`, with call sites in 11 C# test files (DinoReader.Tests: AudioPackUsage, BookTextCurrency, PurchaseUsage, UiUsage, UnreadableStoryFallback, UsageContext, UsageEvent, UsageFallback, UsagePlayback; Shared.Tests: UsageFallback, Usage); `.github/workflows/public-name.yml` path filters (pull_request and push) gained `worker/events/**` and `worker/sonos/**` (medium finding 1).

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s559-high.md`
- `D:/ReadTheStupidText-worktrees/reviews/s559-medium.md` (superseded by the final pass `s559-medium-2.md`)
- `D:/ReadTheStupidText-worktrees/reviews/s559-medium-2.md`
- Suite: `D:/ReadTheStupidText-worktrees/reviews/s559-suite-2.md` (typecheck, 814 worker tests, public-name check 18/18, Shared.Tests Usage 152, DinoReader.Tests usage groups 373, actionlint: all pass; Linux subset not run)

**From review.**
- review read: D:/ReadTheStupidText-worktrees/reviews/s559-high.md findings 4/4 "tools/dino/check-public-name.mjs:31 (SONOS_FILE), important."
- review read: D:/ReadTheStupidText-worktrees/reviews/s559-medium.md findings 3/3 "worker/events/rtst.ts:13, nit. Import cycle: rtst.ts imports RTST_OUTCOMES/RTST_STAGES from ../events.ts, which re-exports rtst.ts."
- review read: D:/ReadTheStupidText-worktrees/reviews/s559-medium-2.md findings 3/3 "tests/Shared/Shared.Tests/WorkerEventsSource.cs:1, nit. Same helper copied into Shared.Tests and DinoReader.Tests."
- Applied: high #1 (public-name check reads the part folders), #2 (C# readers via `WorkerEventsSource`), #4 (Slice 439 comments restored); medium #1 (workflow path filters).
- Skipped #3 (`reviews/s559-high.md`): "worker/events/rtst.ts:13, nit. Import cycle: events/rtst.ts imports RTST_OUTCOMES/RTST_STAGES from ../events.ts, which" - not applied: the lists are read only inside validator functions, never at module load, so no TDZ read happens.
- Skipped #2 (`reviews/s559-medium.md`): "Fix: define the two lists in events/lists.ts, re-export from events.ts." - not applied, same reason as high #3 (the cycle is harmless, and `events.test.mjs` reads the lists from `events.ts` text, which the slice forbids editing).
- Skipped #3 (`reviews/s559-medium.md`): "Fix: import the lists instead of regex over source." - not applied: `worker/events.test.mjs` is not edited by this slice (pre-existing test, unchanged).
- Skipped #1 (`reviews/s559-medium-2.md`): "Same helper copied into Shared.Tests and DinoReader.Tests." - not applied (reconstructed: nit; the two test projects cannot share a source file without a project reference, and both copies are identical).
- Skipped #2 (`reviews/s559-medium-2.md`): "`SONOS_PARTS_FOLDER` repeats the path already in `WORKER_PART_FOLDERS`." - not applied (reconstructed: nit, no behaviour effect today).
- Skipped #3 (`reviews/s559-medium-2.md`): "`missingNameProblems` joins entry file plus all parts and takes the first regex match." - not applied (reconstructed: nit, only matters if a stale duplicate constant exists).

**Not yet verified.**
- [chrome] After the pipeline deploys (batched, so not live until the driver's release): `https://dino.elinsoft.co.uk/api/stories` answers 200 with the same `schemaVersion`, and the Sonos and events routes answer as before.

**Verification.** `npm run typecheck`; `node --test worker/*.test.mjs` with no test file edited; after the pipeline deploys, `https://dino.elinsoft.co.uk/api/stories` answers 200 with the same `schemaVersion`, and the Sonos and events routes answer as before (the same reads Slice 458's row uses).
