# Feedback loop, Slice 647 session, 2026-12-19

**Phase:** implementation (the user asked for Slice 647 to be built completely and finished).

**Read:** this one session only.

## Passes

| Pass | Auditors | Result |
| --- | --- | --- |
| 1 | 4 | TRACKED 40, WEAK 4, UNTRACKED 24, FALSE-CLAIM 3, SHOULD-HAVE-ACTED 1 |
| 2 | 4 | TRACKED 50, WEAK 14, UNTRACKED 7, FALSE-CLAIM 2, SHOULD-HAVE-ACTED 0 |

Not converged: no third pass, because of the 30-minute limit. Most pass 2 WEAK items are pass 1's own edits, which are in this PR and not merged yet. Slice 647's own PRs: #2260 (code) and #2267 (docs index).

## Findings and where they went

Product and test tooling, in this PR:
- iOS fresh-install flow guard, `flow` input text, hand-typed launch-argument list, VM check smalls of PRs 2264 and 2265 (both merged), dino-open-book header, draft screenshot releases, untested price code, greyish tint, lease -Status: Slice 633 items 8 to 16. `PriceReadRetry.RunAsync` over 30 lines: item 14. Draft releases: item 13. Items 8 and Slice 689 share two flow files and never run at the same time (written in item 8).
- dino-plus-page title wait, store-not-for-sale iPhone twin, read the whole flow against the rule: Slice 689 items 5, 6 and the rule line.
- Slice 647 file: stale Windows line, number of check passes, suite list: corrected in its slice file.
- Not yet verified checks of Slice 647: `docs/plan/unverified.md`, section 647.
- The iPhone subscription-end check failed, likely through its test hook: Slice 689 (PR #2267).

Tooling, in ClaudeSkills (with a separate side-request agent; not read as merged, so none is claimed merged here):
- Proof a program was stopped (device-test), ship-branch docs checks, ff-primary message after a history rewrite, review files read past the first Outcome heading, primary-checkout guard message.
- Suite-note name refusal, Outcome order in review files, ship-branch lost report, device-test wrong count: a ClaudeSkills backlog slice.

Accepted, nothing planned: the host screenshot helper (one-off); the 15 small review findings listed in the Slice 647 file (small, listed not fixed by the gate's rule).

Checked 2026-12-19: leftover build folders and the worktree of Slice 647 are gone.

## Mistakes and false claims (cause, cost, fix)

- I told the user a Windows build "can" go to Microsoft Store review by itself "if that setting is on". I did not read the setting before writing it. It is on (`DINOREADER_STORE_APP_ID`), and `release-dino.yml` run 50501466320 (job `store-submit-dino`, step submit) succeeded, the documented route. Cost: a wrong statement; the user was told the true state on 2026-12-19.
- I told the user "this slice did not cause" the iPhone subscription-end failure. That is only likely, from code and log, until Slice 689 passes. User told 2026-12-19.
- My first iPhone flip fix changed only the title wait; the second run failed too. Cost: one run of about 24 minutes, a check pass and a suite. Fix: Slice 689 rule line.
- PR #2267's body left two checks that had run unticked. Corrected in the body.
- Slice 647's record said built and merged with a stale Windows line, a wrong number of check passes and a wrong suite list. Corrected in its slice file.

## Waiting on the user

Nothing from this loop.

## Open (not audited)

Pass 3 not run. The ClaudeSkills items belong to a separate agent; their PRs are not read here.

released: nothing running; the loop worktree is left for the owner to remove.
