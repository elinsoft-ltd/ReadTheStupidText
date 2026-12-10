### Slice 523 — Dino: keep an Android buy's count when the app is killed inside the test check
**Product:** Dino
**Starts after:** Slice 458's `[session]` step that creates the `STORE_DEDUP` KV namespace and binds it in both wrangler files (a start condition, not a wait inside the work).

*Plan cleanup check 2026-12-09: keep open, not started (unchanged). Read live on origin/main: the Slice 458 `STORE_DEDUP` KV namespace is bound in both root wrangler files (`wrangler.jsonc` line 88 and `wrangler.workers-dev.jsonc` line 63, id 3834f1ec..., commit 3f00998da), so the start condition is met (the `worker/` folder holds no wrangler file); `git grep ReplaceById|ReplaceBy origin/main -- src` finds nothing. All four Work items are open and are the slice's own work; no side items, no outside waits.*

*Plan cleanup check 2026-12-08: keep open, not started. Read live on origin/main: `git grep "kv_namespaces\|STORE_DEDUP" -- worker/wrangler.jsonc worker/wrangler.workers-dev.jsonc` finds nothing (the 458 namespace step is not merged, so the start condition is not met yet); `git grep ReplaceById|ReplaceBy -- src` finds nothing and `UsageEvent.cs` has no purchase `Id`; `BookPurchases.ReadThenCountAfterTestCheckAsync` still queues `Unverified` only inside the check path (line ~194). All four Work items are open and are the slice's own work. No outside waits or side items to move.*

- Park note (night 2026-12-07-2319, moved back to planned by the feedback loop so the next night retries): outside: the Worker has no store for seen event ids (Analytics Engine is write-only); dedupe needs an owner decision on a KV or D1 binding.
- Decision (feedback loop 2026-12-07-2319, an obvious choice already taken, not an owner question): use the `STORE_DEDUP` KV namespace that Slice 458 already plans (`docs/plan/slices/458-dino-store-server-notifications.md`, the `[session]` step creating it and binding it in both `wrangler.jsonc` and `wrangler.workers-dev.jsonc`). 523 starts after that 458 step merges and keys the seen purchase ids in the same namespace; no D1.

*Parked 2026-12-07, not started: outside: the Worker has no store for seen event ids (Analytics Engine is write-only), so deduping a re-sent buy needs the owner to choose a KV or D1 binding (it goes in `worker/wrangler.jsonc` and deploys by the pipeline).*

*Planned 2026-12-06 (split out of Slice 502, which went through four review passes on a device-side ledger and cut it back).*

**Touches:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/PurchaseUsage.cs`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageQueueSender.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `worker/events.ts`, `worker/events/batch.ts`, `worker/events/lists.ts`, `worker/events.test.mjs`, `src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageQueueEdit.cs`, `tests/Dino/DinoReader.Tests/**`

**Why.** Slice 502 counts an Android `bought` only after the Worker's test check answers (up to about 32 s: two 15 s asks and a 2 s pause), in the background after the unlock. If the app is killed inside that wait, the buy is never counted: a sales undercount (never an inflated one). The owner reads `dino_usage` for sales, so a lost real buy matters a little; it is rare.

**Design to build (the one atomic step Slice 502's review asked for).** No separate ledger. On a buy, write the count into the usage queue first as `Unverified`, with a stable event id (a new `Id` on the purchase `UsageEvent`, sent in the batch body; the Worker ignores an id it has already seen, so a resend never double counts). The check's answer then replaces that queued event in place (same id: `Test`, or no mark for a real sale) in ONE queue save, never remove-then-add. States and interrupts: killed before the first write = nothing counted, no unlock lost; killed after it = the queued `Unverified` event flushes on the next run (beta dataset, never a sale); killed during the replace = the old queued event stays (the save is one write); offline = the queue holds it; retried = same id, so one row; a failed queue Save = the in-memory queue is rolled back before the throw, so the event is neither queued nor counted twice (Slice 502 check 4 finding 1). The mark lives on the event, so nothing is dropped on a re-add (finding 3).

**Work.**
1. [x] `UsageQueueSender`: replace-by-id, and roll back the in-memory queue on a failed Save; unit tests (the pure edit lives in `UsageQueueEdit.cs`, tests in `UsageQueueEditTests.cs`).
2. [x] `UsageEvent` purchase `Id`; Worker dedupe by id (`worker/events/batch.ts`: KV `STORE_DEDUP`, key `purchase:<id>:<prod|beta>`, 7-day TTL, missing or failing binding counts as before; tests in `worker/events.test.mjs`).
3. [x] `BookPurchases.ReadThenCountAfterTestCheckAsync`: queue `Unverified` first, replace with the answer.
4. [x] Tests: kill between steps (simulated), failed Save, retry, offline.

**Not yet verified (device):** on a phone, kill the app inside the test check and see one `bought` row (beta) on the next run; a real sale answered in time shows one production row; the Worker's KV key appears with a TTL after a real batch.

**Done when.** A buy killed inside the check still shows one `bought` row (beta if unanswered, sales only when the check said real), and a failed queue save counts nothing twice.

#### Built (merged as PR #1835, 0e9db5fd6, 2026-12-10)

The buy is queued first as `Unverified` with a stable event id (`UsageEvent.Id`). The test-check answer replaces that row in place under the same id in one queue save: `UsageQueueSender.Replace` returns a tri-state `UsageReplace {Replaced, NotQueued, Failed}` through the new pure `UsageQueueEdit.cs`, and a failed Save rolls the in-memory queue back. When the first record succeeded but the replace missed or failed, `BookPurchases` queues the answer again under the same id (`TestCheckAsk.NeedsRequeue`). The Worker dedupes purchases by id in `STORE_DEDUP` (`worker/events/batch.ts`, `worker/events/lists.ts`; key `purchase:<id>:<prod|beta>`, 7-day TTL; a missing or broken binding counts as before). Tests: `UsageQueueEditTests`, `TestCheckAskTests`, `PurchaseUsageTests` (DinoReader.Tests) and `worker/events.test.mjs`.

Checks green: DinoReader.Tests 6316 passed, 0 failed, 42 skipped; Shared.Tests 1876; worker node tests 888; typecheck; control-chars; line-endings; Build-TestPackage dino.

The merge carries the batch marker, so the change is not live until a later merge without it.

## Review

- `reviews/s523-high.md` and `reviews/s523-medium.md` (under `D:\ReadTheStupidText-worktrees\reviews\`).
- High: 1 important, fixed, plus nits. Medium: 4 nits, all fixed.

## From review

- review read: `reviews/s523-high.md` findings 6/6 "the one count, replaced in place"
- review read: `reviews/s523-medium.md` findings 4/4 "The requeue's RecordBuy result is discarded."
- Skipped #3 (`reviews/s523-high.md`): "The id is remembered in KV before the data point is written." Fixer's reason: a failed KV write must not double count; the slice's Why accepts an undercount over an inflated sale count.
- Skipped #4 (`reviews/s523-high.md`): "The enqueue path now rolls back the in-memory queue when Save throws for every count of both apps, not only purchases." The slice design asks for it.
- Skipped #5 (`reviews/s523-high.md`): "so document it as best effort" The slice chose KV, and best effort is accepted.
- Skipped #6 (`reviews/s523-high.md`): "Nothing exercises the wiring" The `BookPurchases.cs` wiring has no unit harness (Windows build only), so it is listed under Not yet verified.

#### Not yet verified

- [phone] The Android buy flow with the app killed inside the test check: store purchase flows cannot be scripted, so one `bought` row (beta) on the next run is unchecked.
- [phone] The `BookPurchases.cs` wiring has no unit harness (Windows build only), so it is untested.
- [session] The `Failed` replace path (`UsageReplace.Failed`, requeue) is untested.
- [phone] iOS was not run.
