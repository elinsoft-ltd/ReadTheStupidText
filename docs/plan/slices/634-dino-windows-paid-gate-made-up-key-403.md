### Slice 634 — Dino: Windows paid-gate: a made-up purchase key answers 403, not 503
**Product:** Dino

*Planned 2026-12-12 (proposed by the plan-cleanup group 11 check from Slice 603's probe; number given by the index pass). Not started.*

**Touches:** `worker/entitlements/microsoft.ts`, `worker/` tests for it

## Why
Slice 603 probe: `X-Purchase-Proof: windows::made-up-1` on a paid book download returns 503 on the live Worker. `wrangler tail` on 2026-12-12 showed the cause: `microsoft-store collections query status=401 code=Unauthorized innererror=AuthenticationTokenInvalid`, then `paid-gate answer=cannot-verify store=windows`. So the MS_STORE_* secrets and Azure token work (the query reached Microsoft); Microsoft answers 401 for an invalid Store ID key, and `worker/.../microsoft.ts` maps every non-200, non-400 to CannotVerify (503). A bad key therefore looks like an outage, and the client retries instead of refusing.

## Work
- [ ] 1. In the Microsoft collections mapping, treat 401 with innererror `AuthenticationTokenInvalid` as "key invalid" (answer 403), keep other 401/5xx as CannotVerify (503). Add a unit test with the logged response.
- [ ] 2. Re-run the probe: `curl -s -o /dev/null -w "%{http_code}" -H "X-Purchase-Proof: windows::made-up-1" <paid book download URL>` must print 403; confirm with `cd worker && npx wrangler tail --format pretty`.
- [ ] 3. Tick the matching line in docs/plan/unverified.md.

## Open point
401 AuthenticationTokenInvalid could also mean the Worker's own Azure token is rejected. Check the Worker's token step logs `token ... failed` is absent in the same tail, and that a real Windows purchase key (first paid subscription, Slice 574 watch) verifies 200.
