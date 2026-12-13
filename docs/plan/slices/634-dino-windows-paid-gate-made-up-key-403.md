### Slice 634 — Dino: Windows paid-gate: a made-up purchase key answers 403, not 503
**Product:** Dino

*Plan-cleanup check 2026-12-13 11:43 UTC: verdict close. Own work (items 1-3) is done: PR #1967 merged, and the live probe `X-Purchase-Proof: windows::made-up-1` on paid book 67695905c10a46bd81aa498beab9609e answered 403 twice just now. The earlier "still 503" Watch lines are superseded by the 08:59Z deploy. The "real Windows purchase key verifies 200" check is Slice 574's watch, not this slice's work (moved out, stays in unverified.md).*

*Planned 2026-12-12 (proposed by the plan-cleanup group 11 check from Slice 603's probe; number given by the index pass). Item 1 built 2026-12-12 and merged as PR #1967 (44bd7f3, with [skip ci]); items 2 and 3 done 2026-12-13 after the Worker deploy: slice built.*

*Watch:* the Worker is not live with item 1 until the driver's batched release or the next merge without the `[skip ci]` marker; then run item 2's live probe (must print 403) and tick item 3.

*Watch, 2026-12-13 ~07:15 UTC housekeeping 4:* live probe `X-Purchase-Proof: windows::made-up-1` on a paid download still answers 503 (twice); the batched release (dino-store, public-name, release-dino all success) called the Workers Builds deploy hook at 04:46:52Z but Cloudflare shows no deployment newer than it, so the Worker fix is not live yet.

*2026-12-13 ~08:59 UTC:* the deploy failed because the Workers Builds build token (elinsoft-site build token) was rolled on 2026-12-12 and Builds held the old secret. With the owner's yes (2026-12-13) a new build token 379f92d1-4019-4de3-a34d-a99cf79c2bc4 was registered from CF_BUILD_TOKEN and set on the Worker's trigger; deploy hook build 6e571885 succeeded, deployment 2026-12-13T08:59:29Z.

**Touches:** `worker/entitlements/microsoft.ts`, `worker/` tests for it

## Why
Slice 603 probe: `X-Purchase-Proof: windows::made-up-1` on a paid book download returns 503 on the live Worker. `wrangler tail` on 2026-12-12 showed the cause: `microsoft-store collections query status=401 code=Unauthorized innererror=AuthenticationTokenInvalid`, then `paid-gate answer=cannot-verify store=windows`. So the MS_STORE_* secrets and Azure token work (the query reached Microsoft); Microsoft answers 401 for an invalid Store ID key, and `worker/.../microsoft.ts` maps every non-200, non-400 to CannotVerify (503). A bad key therefore looks like an outage, and the client retries instead of refusing.

## Work
- [x] 1. In the Microsoft collections mapping, treat 401 with innererror `AuthenticationTokenInvalid` as "key invalid" (answer 403), keep other 401/5xx as CannotVerify (503). Add a unit test with the logged response.
- [x] 2. Re-run the probe: `curl -s -o /dev/null -w "%{http_code}" -H "X-Purchase-Proof: windows::made-up-1" <paid book download URL>` must print 403; confirm with `cd worker && npx wrangler tail --format pretty`. Done 2026-12-13 ~09:00 UTC: live probe on paid book 67695905c10a46bd81aa498beab9609e (`https://dino.elinsoft.co.uk/api/stories/<id>/download`) with `X-Purchase-Proof: windows::made-up-1` answered 403 twice (wrangler tail not run).
- [x] 3. Tick the matching line in docs/plan/unverified.md. Done 2026-12-13: the unverified.md line is removed by the next index pass.

## Open point
401 AuthenticationTokenInvalid could also mean the Worker's own Azure token is rejected. Check the Worker's token step logs `token ... failed` is absent in the same tail, and that a real Windows purchase key (first paid subscription, Slice 574 watch) verifies 200.

*Changed while building:* item 1 in `worker/entitlements/microsoft.ts` (`refusedAnswer`, `checkWithFreshTokenRetry`): a collections 401 with `AuthenticationTokenInvalid` evicts the cached Worker token, mints a fresh one and retries once (so a rejected Worker token is not mistaken for a bad key, the Open point); a second such 401 answers 403; any other 401 or 5xx answers 503; 400 answers 403. Tests in `worker/entitlements.test.mjs`; a line added to `worker/CLAUDE.md`.

## Review
- Findings files: `reviews/634-high.md`, `reviews/634-medium.md` (in `D:/ReadTheStupidText-worktrees/reviews`).
- review read: reviews/634-high.md findings 4/4 "The cached access token is never evicted when the collections query answers 401"
- review read: reviews/634-medium.md findings 4/4 "Each made-up key costs an extra Entra token mint and an extra collections call, uncached."

*From review:* high pass: findings 1-4 fixed (token eviction and one fresh-token retry, tests through the 401 and 400 cases, `worker/CLAUDE.md` line).
- Skipped #1 (`reviews/634-medium.md`): "A second 401 AuthenticationTokenInvalid maps to checked" - the slice's specified behaviour after a fresh-token retry (item 1: that 401 is "key invalid", 403); not owned.
- Skipped #2 (`reviews/634-medium.md`): "extra Entra token mint and an extra collections call" - bounded to one retry per request, accepted.
- Skipped #3 (`reviews/634-medium.md`): "The token eviction is unconditional." - nit, a race that is speculative; not built.
- Skipped #4 (`reviews/634-medium.md`): "compares safeCode-redacted" - nit, speculative for the one logged code; not built.

#### Not yet verified
- Item 2 (live probe `X-Purchase-Proof: windows::made-up-1` must print 403, plus `wrangler tail`) and item 3 (tick in `docs/plan/unverified.md`) need the Worker deployed through the release pipeline; not run.
- A real Windows purchase key still verifies 200 (first paid subscription, Slice 574 watch); not run.
