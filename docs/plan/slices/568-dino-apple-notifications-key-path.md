# Slice 568 — Dino: apple-notifications.mjs finds the Apple key file the secrets store names
**Product:** Dino

*Built 2026-12-10, merged as PR #1803 (cd99d60f4); the libuv exit line is not yet checked on a live run (see Not yet verified).*

*Plan-cleanup check 2026-12-23: the live check is settled; this replaces the line above and **Not yet verified** below. Session transcript 2d4fa58f: on 2026-12-11 14:49 UTC, after the merge, `apple-notifications.mjs test --apply` and `test --sandbox --apply` ran from the primary checkout (main at c4c669cdb, which holds `process.exitCode` and `connection: close`), output captured with `2>&1`: both ended "send attempts: SUCCESS" with no libuv assertion line. Item 2's tick stands (also Slice 595 item 23).*

*Planned 2026-12-09 while running Slice 458's live steps.*

**Touches:** `tools/dino/store-notifications/apple-notifications.mjs`, `tools/dino/store-notifications/*.test.mjs`

**Why:** line 80 resolves `APPLE_IAP_KEY_P8_FILE` against `D:/secrets/dinoreader/`, but the stored value already starts with `dinoreader/` (`dinoreader/SubscriptionKey_...p8`), so the script says the key is missing. The 2026-12-09 run needed `APPLE_IAP_KEY_P8_FILE` set to the absolute path by hand. The script also printed a Node `Assertion failed: !(handle->flags & UV_HANDLE_CLOSING)` line after each run.

## Work items
1. [x] Resolve the key path relative to the secrets store root (`D:/secrets/`), and accept an absolute path; a test covers both forms.
2. [x] The script exits without the libuv assertion line (close open handles before exit). Built: `connection: close` on every Apple call, `process.exitCode` instead of `process.exit`. The assertion could not be reproduced without the network (a local http server exits cleanly either way), so the live check is under Not yet verified.

*Changed while building:* the key path is resolved with `resolve(root, value)` (the secrets root), so a stored `dinoreader/...` value and an absolute path both work; the missing-key message names the resolved path. Four tests added; the suite has 25 tests, 25 pass (`node --test "tools/dino/store-notifications/*.test.mjs"`, `reviews/s568-suite.md`).

## Review
- `D:/ReadTheStupidText-worktrees/reviews/s568-high.md`
- `D:/ReadTheStupidText-worktrees/reviews/s568-medium.md`
- `D:/ReadTheStupidText-worktrees/reviews/s568-suite.md`

*From review:*
- review read: `reviews/s568-high.md` findings 4/4 "The libuv `UV_HANDLE_CLOSING` fix probably does not touch the reported case."
- review read: `reviews/s568-medium.md` findings 3/3 "The `connection: close` header is tested only against a fake fetch"
- High #1, #2, #4 applied (`connection: close` on every Apple call plus `process.exitCode`; item 2's live check moved to Not yet verified; tests for the missing-file path and exit handling added). High #3 applied for the message part: the missing-key message names the resolved path.
- Skipped #3 (`reviews/s568-high.md`): "Old behaviour (value relative to `dinoreader/`, e.g. a bare `SubscriptionKey_X.p8`) was dropped with no fallback" - the stored values start with `dinoreader/`, so no real value is in the old bare form; a fallback would hide a wrong value (fixer's reason).
- Medium #1 applied as a note: item 2 stays ticked because it is built; the live check is tracked in Not yet verified.
- Skipped #2 (`reviews/s568-medium.md`): "A bare filename value (the old convention) no longer resolves." - nit, same as high #3: stored values start with `dinoreader/`.
- Skipped #3 (`reviews/s568-medium.md`): "the claim that it prevents the libuv assertion is unproven" - nit; the header is harmless and the live run is tracked in Not yet verified.

**Not yet verified:** the next live `node tools/dino/store-notifications/apple-notifications.mjs test --apply` run shows whether the libuv assertion line is gone; tick item 2 only then.
