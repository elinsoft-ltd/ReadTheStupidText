### Slice 523 — Dino: keep an Android buy's count when the app is killed inside the test check
**Product:** Dino

*Parked 2026-12-07, not started: outside: the Worker has no store for seen event ids (Analytics Engine is write-only), so deduping a re-sent buy needs the owner to choose a KV or D1 binding (it goes in `worker/wrangler.jsonc` and deploys by the pipeline).*

*Planned 2026-12-06 (split out of Slice 502, which went through four review passes on a device-side ledger and cut it back).*

**Touches:** `src/Dino/DinoReader.App/Purchases/BookPurchases.cs`, `src/Dino/DinoReader.App/Purchases/PurchaseUsage.cs`, `src/Dino/DinoReader.App/UsageCounter.cs`, `src/Shared/Sirous.Reading.Mobile.Shared/Usage/UsageQueueSender.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `worker/events.ts`, `worker/events.test.mjs`, `tests/Dino/DinoReader.Tests/**`

**Why.** Slice 502 counts an Android `bought` only after the Worker's test check answers (up to about 32 s: two 15 s asks and a 2 s pause), in the background after the unlock. If the app is killed inside that wait, the buy is never counted: a sales undercount (never an inflated one). The owner reads `dino_usage` for sales, so a lost real buy matters a little; it is rare.

**Design to build (the one atomic step Slice 502's review asked for).** No separate ledger. On a buy, write the count into the usage queue first as `Unverified`, with a stable event id (a new `Id` on the purchase `UsageEvent`, sent in the batch body; the Worker ignores an id it has already seen, so a resend never double counts). The check's answer then replaces that queued event in place (same id: `Test`, or no mark for a real sale) in ONE queue save, never remove-then-add. States and interrupts: killed before the first write = nothing counted, no unlock lost; killed after it = the queued `Unverified` event flushes on the next run (beta dataset, never a sale); killed during the replace = the old queued event stays (the save is one write); offline = the queue holds it; retried = same id, so one row; a failed queue Save = the in-memory queue is rolled back before the throw, so the event is neither queued nor counted twice (Slice 502 check 4 finding 1). The mark lives on the event, so nothing is dropped on a re-add (finding 3).

**Work.**
1. `UsageQueueSender`: replace-by-id, and roll back the in-memory queue on a failed Save; unit tests.
2. `UsageEvent` purchase `Id`; Worker dedupe by id in `worker/events.ts`.
3. `BookPurchases.ReadThenCountAfterTestCheckAsync`: queue `Unverified` first, replace with the answer.
4. Tests: kill between steps (simulated), failed Save, retry, offline.

**Done when.** A buy killed inside the check still shows one `bought` row (beta if unanswered, sales only when the check said real), and a failed queue save counts nothing twice.
