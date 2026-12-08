# Slice 543 — Dino: YouTube tooling nits from the Slice 435 PR #1534 check2 review
**Product:** Dino

*Planned 2026-12-08 (plan-cleanup, moved out of Slice 435's Outstanding work line). Not started.*

**Touches:** `tools/dino/promo/youtube/batch_voice.py`, `tools/dino/promo/youtube/upload.mjs`, their tests.

## Why

Four low review findings (reviews/s435-check2.md) were never built: Slice 473 closed without them. All still in the code on origin/main 2026-12-08.

## Work

- [ ] 1. `batch_voice.py` `forget_made` (~line 160) wipes attempt counters of lines whose clip exists: keep the counters that still matter, test added.
- [ ] 2. `batch_voice.py` `main` (~line 350) requires ffmpeg even when no line is missing: only require it when there is work.
- [ ] 3. `upload.mjs` `publishIfNeeded` (~line 221) has no playlist membership check before inserting: read back first, skip if already a member.
- [ ] 4. `upload.mjs`: a thumbnail error aborts a multi-language run (`thumbnailStep`, ~line 186): record it and carry on with the next language, exit non-zero at the end.

Tests offline (`node --test`, `python -m unittest`); no live YouTube call.
