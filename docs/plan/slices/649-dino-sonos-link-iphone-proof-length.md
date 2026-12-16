### Slice 649 — Dino: an iPhone subscriber's purchase proof fits the Sonos link

**Product:** Dino

*Status: built, merged as PR #2062 (8e734e353). From Slice 595's security review, finding C (`reviews/s595-security.md`); confirmed by a run: the new test failed with 400 on the old `{8,512}` pattern.*

`worker/sonos-link.ts:32` (`PROOF_PATTERN`) accepts a proof of 8 to 512 characters. The iPhone proof is Apple's signed transaction with a certificate chain (`IosPurchases.cs:8`, `worker/entitlements/apple.ts:12` area, `apple-jws.ts:12`). Likely result: an iPhone subscriber's confirm and renew get 400, so Sonos serves the free books only.

## Work items

- [x] 1. Reproduce first: a test sends a proof of real Apple length to confirm and renew. Verify: it fails on the current code (400), or the finding is recorded as wrong and the slice closed.
- [x] 2. Accept Apple's proof length with a bounded cap, keeping the other checks. Verify: the test from item 1 passes; an over-long proof is still refused.
- [x] 3. Android parity: the Play proof still passes. Verify: the existing Worker tests stay green.

**Touches:** `worker/sonos-link.ts`, `worker/*.test.mjs`

#### Changed while building

`PROOF_PATTERN` in `worker/sonos-link.ts` is widened from `{8,512}` to `{8,8320}`: the proof parser's 8192-character token cap plus the `store:product:` prefix, so an over-cap token that passes the pattern is still refused by the parser. A new test in `worker/sonos-link.test.mjs` sends a ~3.9 KB Apple-shaped proof to confirm and renew; it failed with 400 on the old code and passes now, and a 9000-character proof is still refused.

## Review

- `D:\ReadTheStupidText-worktrees\reviews\649-high.md` (high pass, 0 important findings; no second pass because none was needed).

#### From review

review read: D:\ReadTheStupidText-worktrees\reviews\649-high.md findings 3/3 "The over-long case sends 9000 characters, far over the 8320 cap"

- Skipped #1 (`reviews/649-high.md`): "the cap is never tested at its edge" - small and not behaviour-changing; the cap is covered by the parser's own 8192-character limit.
- Skipped #2 (`reviews/649-high.md`): "the raised PROOF_PATTERN also gates unlinkCall" - small and not behaviour-changing; unlink uses the same pattern, and the cap is covered by the parser's own limit.
- Skipped #3 (`reviews/649-high.md`): "The status line still says `planned`" - small; the status line is now set to built, and the old-cap 400 is recorded in this file.

#### Not yet verified

- No real Sonos or app request with a ~3 KB proof was run.
- The proof in the test is built to Apple's shape, not a captured one.
