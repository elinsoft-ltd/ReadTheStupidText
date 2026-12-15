### Slice 649 — Dino: an iPhone subscriber's purchase proof fits the Sonos link

**Product:** Dino

*Status: planned (from Slice 595's security review, finding C, `reviews/s595-security.md`; read from code, not confirmed by a run).*

`worker/sonos-link.ts:32` (`PROOF_PATTERN`) accepts a proof of 8 to 512 characters. The iPhone proof is Apple's signed transaction with a certificate chain (`IosPurchases.cs:8`, `worker/entitlements/apple.ts:12` area, `apple-jws.ts:12`). Likely result: an iPhone subscriber's confirm and renew get 400, so Sonos serves the free books only.

## Work items

- [ ] 1. Reproduce first: a test sends a proof of real Apple length to confirm and renew. Verify: it fails on the current code (400), or the finding is recorded as wrong and the slice closed.
- [ ] 2. Accept Apple's proof length with a bounded cap, keeping the other checks. Verify: the test from item 1 passes; an over-long proof is still refused.
- [ ] 3. Android parity: the Play proof still passes. Verify: the existing Worker tests stay green.

**Touches:** `worker/sonos-link.ts`, `worker/*.test.mjs`
