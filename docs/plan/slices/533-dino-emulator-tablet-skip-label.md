### Slice 533 — Dino: emulator flow summary labels a tablet-only skip as "skipped, no voice"
**Product:** Dino

*Built and verified on the emulator (wave 2026-12-07); merged as PR #1636 (9bfcf2f7a) with the batch marker, not live until the batched release. The tools/CLAUDE.md line 67 wording was fixed in the index pass 2026-12-07.*

**Touches:** `tools/emulator/common.ps1` (`Format-FlowsSummary`, line 222; `Format-NoVoiceSkipLine`, `Test-FlowSkipped`), `tools/emulator/run-flows.ps1` (`New-NoVoiceSkipResult`, `New-TabletSkipResult`, the `*no voice*` filter near line 767), `tools/emulator/test-no-voice-skip.ps1`, `tools/emulator/test-activity.ps1`.

**Why.** Slice 530 made `tools/emulator/run-flows.ps1` skip a `# needs: tablet` flow on any instance but the tablet. On the phone instance the summary prints that skip as "skipped, no voice", which is wrong: the flow needs a tablet, not a voice. The summary's probe line is also chosen by matching the skip's message text `*no voice*`, so any change of wording changes what is printed. Sources: `docs/plan/slices/530-dino-flow-high-res-and-lock-and-shelf-audio-fail.md` (*Follow-ups*, line 27); skipped finding #1 of `reviews/s530-check-2.md` (`tools/emulator/common.ps1:222`, `Format-FlowsSummary`); skipped finding #6 of `reviews/s530-medium-2.md` (the probe-line filter matches message text `*no voice*`; use a typed skip reason instead of text matching). The review files live outside the repo and may be deleted; the slice file 530 holds the same facts.

**Work.**
1. Give a skip a typed reason (`no voice`, `needs tablet`) instead of a free-text message.
2. Label each skip in the summary by its reason.
3. Filter the no-voice probe line by the reason, not by matching message text.

**Done when.** A phone-instance run of a `# needs: tablet` flow prints a tablet skip label, and the no-voice probe line still appears only for no-voice skips.

*Built:* a skip result now carries a typed `SkipReason` (`no voice`, `needs tablet`) in `tools/emulator/common.ps1` and `tools/emulator/run-flows.ps1`. The summary labels "skipped, needs tablet", "skipped, no voice", or both ("no voice and needs tablet"). The probe line is chosen by reason (`Test-AnySkipReason`), not by the message text. Tests are in `tools/emulator/test-no-voice-skip.ps1` and `tools/emulator/test-activity.ps1`.

*Suite:* `reviews/s533-suite.md` PASS (lint-flows 186 flows 0 findings, test-lint-flows, test-no-voice-skip, test-activity, test-run-flows, ps-parse under pwsh and 5.1, control-chars, line-endings).

*From review:*
- review read: `reviews/s533-high.md` findings 6/6 "tools/emulator/common.ps1:644, nit: a skip with an unlisted reason prints an empty label"
- review read: `reviews/s533-medium.md` findings 3/3 "tools/emulator/common.ps1:635, nit: skip now needs SkipReason; a 'SKIP ...' NotRun without it counts as a failure."
- Skipped #1 (`reviews/s533-high.md`): "a skip with an unlisted reason prints an empty label" - nit; no producer of an unknown-reason skip exists today (only `New-NoVoiceSkipResult` and `New-TabletSkipResult`).
- Skipped #2 (`reviews/s533-high.md`): "mixed reasons lose the per-reason count" - cosmetic nit; the summary still names both reasons.
- Skipped #3 (`reviews/s533-high.md`): "`SKIP ` message text no longer makes a skip" - nit; no producer of a reason-less skip exists today, and the test pins this on purpose.
- Skipped #4 (`reviews/s533-high.md`): "the new checks are brittle" - nit; regex brittleness in the test only, the behavioural checks stay.
- Skipped #5 (`reviews/s533-high.md`): "stale rule text (for the update-docs index pass)" - `tools/CLAUDE.md` is outside this slice's Touches; handled by the follow-up below in the index pass.
- Skipped #6 (`reviews/s533-high.md`): "no built notes and no Not-yet-verified entry" - covered by the *Built* notes above and the *Not yet verified* line below.
- Skipped #1 (`reviews/s533-medium.md`): "skip now needs SkipReason; a 'SKIP ...' NotRun without it counts as a failure." - nit; no such producer exists in the repo today.
- Skipped #2 (`reviews/s533-medium.md`): "Format-SkipReasons drops any reason other than the two known." - nit; no producer of an unknown reason exists today.
- Skipped #3 (`reviews/s533-medium.md`): "regex function extraction fails silently if no match." - nit; regex brittleness in the test only.

*Follow-up (index pass, done 2026-12-07):* `tools/CLAUDE.md` line 67 said the summary prints `skipped, no voice` only for no-voice flows; it should say the summary labels by reason (`no voice`, `needs tablet`) and the probe line follows the reason.

*Changed while building:* the first device attempt failed on the 260-character path guard (the worktree folder name was 5 characters too long); the worktree was moved to `s533` and the run repeated.

*Verified (emulator, phone instance, cache key 2f0ba1fdb854; `reviews/s533-device.md`):* `run-flows.ps1 -App dino -Instance 1 -Flow high-res-choice-tablet,high-res-swap-on-wifi -NoBuild` exited 0 and printed `SKIP  high-res-choice-tablet`, `SKIP  high-res-swap-on-wifi` and `dino: 0 passed, 0 failed, 2 not run (skipped, needs tablet) in 44.2 s.` The text "no voice" appears 0 times in the log.
