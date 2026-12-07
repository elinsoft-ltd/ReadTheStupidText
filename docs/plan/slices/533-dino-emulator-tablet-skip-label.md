### Slice 533 — Dino: emulator flow summary labels a tablet-only skip as "skipped, no voice"
**Product:** Dino

*In progress (wave 2026-12-07), draft PR.*

**Touches:** `tools/emulator/common.ps1` (`Format-FlowsSummary`, line 222; `Format-NoVoiceSkipLine`, `Test-FlowSkipped`), `tools/emulator/run-flows.ps1` (`New-NoVoiceSkipResult`, `New-TabletSkipResult`, the `*no voice*` filter near line 767), `tools/emulator/test-no-voice-skip.ps1`, `tools/emulator/test-activity.ps1`.

**Why.** Slice 530 made `tools/emulator/run-flows.ps1` skip a `# needs: tablet` flow on any instance but the tablet. On the phone instance the summary prints that skip as "skipped, no voice", which is wrong: the flow needs a tablet, not a voice. The summary's probe line is also chosen by matching the skip's message text `*no voice*`, so any change of wording changes what is printed. Sources: `docs/plan/slices/530-dino-flow-high-res-and-lock-and-shelf-audio-fail.md` (*Follow-ups*, line 27); skipped finding #1 of `reviews/s530-check-2.md` (`tools/emulator/common.ps1:222`, `Format-FlowsSummary`); skipped finding #6 of `reviews/s530-medium-2.md` (the probe-line filter matches message text `*no voice*`; use a typed skip reason instead of text matching). The review files live outside the repo and may be deleted; the slice file 530 holds the same facts.

**Work.**
1. Give a skip a typed reason (`no voice`, `needs tablet`) instead of a free-text message.
2. Label each skip in the summary by its reason.
3. Filter the no-voice probe line by the reason, not by matching message text.

**Done when.** A phone-instance run of a `# needs: tablet` flow prints a tablet skip label, and the no-voice probe line still appears only for no-voice skips.
