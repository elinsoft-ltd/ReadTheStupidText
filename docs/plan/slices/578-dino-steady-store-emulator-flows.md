# Slice 578 — Dino: steady the store-server-errors and store-payment-required emulator flows
**Product:** Dino

*Built 2026-12-10 (not merged), checked on the Android emulator (AVD RTST_Test): both flows 3/3 green.*

*Planned 2026-12-09 by the plan cleanup (follow-up of Slice 555).*

**Claimed** 2026-12-10 (draft PR on `feat/s578`).

From Slice 555: `store-server-errors` has four `scrollUntilVisible` steps using `centerElement` with a 30 s timeout on cards at the list end and sometimes exceeds it (failed twice, passed 2 of 3 reruns); `store-payment-required` fails the same step on unchanged `origin/main`. Lengthen or replace those scrolls and rerun each three times on the Android emulator.

**Touches:** `.maestro/dino/store-server-errors.yaml`, `.maestro/dino/store-payment-required.yaml`

#### Work items

- [x] `store-server-errors.yaml`: the four end-of-list `scrollUntilVisible` steps (to "Too many tries.*", "Try again" twice, "Something went wrong on the server.*") use `speed: 90` and `timeout: 60000`, the values the Slice 461 scroll already used.
- [x] `store-payment-required.yaml`: the scroll to "Get" uses `speed: 90` and `timeout: 60000`.
- [x] Rerun each flow three times on the Android emulator (`tools/emulator/run-flows.ps1 -App dino`).

*Changed while building:* device runs of `store-payment-required` showed two more causes besides the Get scroll. After the 402 and after the 404 the strip is drawn below the row, clipped by the footer, so each assertion waited in a static view. Added `scrollUntilVisible` (`centerElement`, `speed: 90`, `timeout: 60000`) to "You need to buy this book first.*" and to "This book isn.t in the Store any more.*" (with an optional UP scroll first for the 404).

*Emulator results (AVD RTST_Test, `tools/emulator/run-flows.ps1 -App dino`):* `store-server-errors` PASS 3/3 (about 220 s each). `store-payment-required` FAIL 3/3 with only the 30 s scroll change (stuck at the 402 strip), FAIL 3/3 after the 402 scroll (stuck at the 404 strip), then PASS 3/3 with both (about 133-160 s each). Checks: `lint-flows -CheckSource` 202 flows 0 findings, test-contact-sheet pass, control-chars and line-endings pass.

## Review

Findings files: `reviews/s578-high.md`, `reviews/s578-medium.md`, `reviews/s578-medium-final.md` (in `D:\ReadTheStupidText-worktrees\reviews\`).

*From review:*
- review read: `reviews/s578-high.md` findings 5/5 "Only timeout and speed raised; root cause of the failing step never shown"
- review read: `reviews/s578-medium.md` findings 3/3 "Speed-90 plus centerElement may overshoot; the fix is unproven until the reruns."
- review read: `reviews/s578-medium-final.md` findings 4/4 "The new unconditional scrollUntilVisible for the 402 strip"
- Resolved: high #1 (root cause not shown) and #2 (no rerun result) by the device runs, which found the 402 and 404 strip causes, and by the results above; medium #3 and medium-final #3 (no results in the slice file) by this record.
- Skipped #3 (`reviews/s578-high.md`): "could be passed between checks" - accepted: every target scrolled to here sits at the end of the list, and the nine green emulator runs never overshot one.
- Skipped #4 (`reviews/s578-high.md`): "a real regression burns a minute per failing step" - accepted; a regression fails later but still fails, and the same 60 s value is already used by the Slice 461 scroll.
- Skipped #5 (`reviews/s578-high.md`): "the scrolls at 100, 108 and 129 change speed and timeout with no comment" - nit, accepted; the comment on the first scroll names the reason.
- Skipped #1 (`reviews/s578-medium.md`): "Speed-90 plus centerElement may overshoot" - proven fine by the 3/3 emulator runs.
- Skipped #2 (`reviews/s578-medium.md`): "scroll has speed 90 but no centerElement" - proven fine by the 3/3 emulator runs, the next tap hit the row each time.
- Skipped #1 (`reviews/s578-medium-final.md`): "scrolls UP for up to 10 s first" - nit, accepted; the guard is optional and the flow passed 3/3.
- Skipped #2 (`reviews/s578-medium-final.md`): "can overshoot if the strip is drawn late" - nit, accepted: the test store answers 402 at once, so a late strip never happens in these flows.
- Skipped #4 (`reviews/s578-medium-final.md`): "fails only after 60 s per step" - nit, accepted; 60 s matches the Slice 461 scroll.

#### For CLAUDE.md

None.

#### Not yet verified

None: both flows were run three times each on the emulator in the failing form (see above).

resume: code and reviews are done (PR #1796, head 9e7663d). Merge blocked only by CI: the `selftests (powershell)` job of tools-selftests.yml (`timeout-minutes: 10`) was cancelled at the 10-minute cap three times (the original run and two reruns of run 48485263900); its cancelled step is the PSScriptAnalyzer loop over `tools/**/*.ps1`, which never opens a flow file. The same cap cancelled runs on feat/s477 and feat/s561-3. `all-checks` (run 48485263878) shows the stale failure. The coordinator's third rerun was denied by the auto-mode classifier. Next: rerun `gh run rerun 48485263900 --repo elinsoft-ltd/ReadTheStupidText --failed`; when `selftests (powershell)` is green, run `gh pr checks 1796 --watch --fail-fast && gh pr merge 1796 --merge --subject "Merge pull request #1796 from elinsoft-ltd/feat/s578 [skip ci]"` (batch release: yes). If it cancels again, the cap needs raising in its own slice (not this one). Delete this note before the merge.
