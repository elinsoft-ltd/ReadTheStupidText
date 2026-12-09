# Slice 543 — Dino: YouTube tooling nits from the Slice 435 PR #1534 check2 review
**Product:** Dino

*Built 2026-12-08, merged as PR #1713 (3b5cf095a). Offline tests only; no device or live YouTube run (CLI tooling).*

**Touches:** `tools/dino/promo/youtube/batch_voice.py`, `tools/dino/promo/youtube/upload.mjs`, their tests.

## Why

Four low review findings (reviews/s435-check2.md) were never built: Slice 473 closed without them. All still in the code on origin/main 2026-12-08.

## Work

- [x] 1. `batch_voice.py` `forget_made` (~line 160) wipes attempt counters of lines whose clip exists: keep the counters that still matter, test added.
- [x] 2. `batch_voice.py` `main` (~line 350) requires ffmpeg even when no line is missing: only require it when there is work.
- [x] 3. `upload.mjs` `publishIfNeeded` (~line 221) has no playlist membership check before inserting: read back first, skip if already a member.
- [x] 4. `upload.mjs`: a thumbnail error aborts a multi-language run (`thumbnailStep`, ~line 186): record it and carry on with the next language, exit non-zero at the end.

Tests offline (`node --test`, `python -m unittest`); no live YouTube call.

*Changed while building:*

- Item 4: thumbnail failures are kept in their own `thumbnailFailed` list in `uploadAll`, so the end-of-run error and the quota-stop message name them as thumbnail failures (`THUMBNAIL FAILED`), not as `UPDATE FAILED`.
- Item 2: `main` in `batch_voice.py` decides "work left" from the planned lines (`plan_lines`: not made and has a narrator), not from "any clip missing".
- The device step was skipped: CLI tooling, offline tests only.
- `.github/scripts/run-suite.mjs` does not exist, so the touched tools' own test commands ran (`reviews/s543-suite.md`): `node --test tools/dino/promo/youtube/youtube.test.mjs` exit 0 (69 pass, 0 fail); `python -m unittest test_batch_voice test_make_voice` exit 0; `control-chars.mjs` and `line-endings.mjs` exit 0.

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/s543-high.md findings 4/4 "A thumbnail failure is pushed into the shared `failed` list."
- review read: D:/ReadTheStupidText-worktrees/reviews/s543-medium.md findings 5/5 "A thumbnail failure is skipped only when the playlist step succeeds."
- Applied (high): #1 (thumbnail failures listed apart from update failures), #2 (test for thumbnail failure then quota stop), #3 (ffmpeg needed only when planned work exists). Applied (medium): #2.
- Skipped #1 (`reviews/s543-medium.md`): "The ffmpeg check ignores batches already pending in the state file." - nit: a rare resume path that still fails with a clear ffmpeg error; not in this slice's items.
- Skipped #3 (`reviews/s543-medium.md`): "`uploadAll` is about 55 lines (rule: 3-30)." - style nit, the refactor is beyond what the slice asks.
- Skipped #4 (`reviews/s543-medium.md`): "`publishIfNeeded` inlines the check-then-add logic of `playlistStep` but skips its `listedAfterAdd` verification." - speculative: the insert response is not known to lie, and the publish path is outside this slice.
- Skipped #5 (`reviews/s543-medium.md`): "`forget_made` keeps counters for lines absent from `made`, including lines dropped from the lines file for good." - speculative, same as the high-pass #4: harmless leftover counters.
- Skipped #4 (`reviews/s543-high.md`): "`forget_made` removes an attempt counter only when the line's clip exists in the current lines file." - speculative: counters for dropped keys are harmless and pruning them is out of scope.
- Applied (`reviews/s543-check.md`) #1-#3: a playlist failure after a thumbnail failure is logged as `PLAYLIST FAILED` with its own detail and listed apart in the summary; a quota stop in the playlist step lists the thumbnail failure. The video gets no `done` flag then (its playlist is not in), so a rerun retries only the playlist and thumbnail, never a second upload.
- Skipped #4 (`reviews/s543-check.md`): "`work_left` comes from `plan_lines(lines, None, ...)` and is evaluated before `run()` polls batches already pending in the state file, so a resume where every clip is made but a batch is pending runs with `ffmpeg=None` and fails mid-run." - repeat of skipped medium #1: rare resume path that fails with a clear ffmpeg error.
- Skipped #5 (`reviews/s543-check.md`): "`forget_made` drops a counter only when its clip exists, so counters for lines removed from the lines file stay in the state file forever." - repeat of skipped high #4: harmless leftover counters.
- Skipped #6 (`reviews/s543-check.md`): "`publishIfNeeded` checks membership with `playlistHasVideo` but has no `listedAfterAdd` read-back like `playlistStep`; a lagging list read after the add can leave `entry.playlist = true` unverified, or a lagging pre-check can insert twice." - repeat of skipped medium #4: speculative, publish path outside this slice.
- review read: D:/ReadTheStupidText-worktrees/reviews/s543-check.md findings 6/6 "`work_left` comes from `plan_lines(lines, None, ...)` and is evaluated before `run()` polls batches already pending in the state file"
- review read: D:/ReadTheStupidText-worktrees/reviews/s543-check2.md findings 6/6 "A playlist failure carries on with the next language only when a thumbnail failure came first"
- Check pass 1 (`reviews/s543-check.md`): findings 1-3 fixed (above), findings 4-6 left as repeats of earlier skips.
- Skipped #1 (`reviews/s543-check2.md`): "A playlist failure carries on with the next language only when a thumbnail failure came first" - a playlist-only failure aborting the later languages of a new upload is the existing behaviour and outside item 4, which covers thumbnail errors only.
- Skipped #2 (`reviews/s543-check2.md`): "The quota-stop summary omits playlist failures" - nit: the failure is still logged as PLAYLIST FAILED and the run still exits non-zero.
- Skipped #3 (`reviews/s543-check2.md`): "The existing UPDATE FAILED line prints `${apiErrorDetail(error)}`, which returns an object" - pre-existing line, not changed by this slice.
- Skipped #4 (`reviews/s543-check2.md`): "are not covered" - nit: a missing test for a path outside item 4.
- Skipped #5 (`reviews/s543-check2.md`): "`uploadAll` is about 55 lines with four failure branches" - length nit, the refactor is beyond what the slice asks.
- Skipped #6 (`reviews/s543-check2.md`): "mutates a possibly shared or frozen error object from the HTTP layer" - error-tagging nit, low risk today as the finding itself says.

## Review

- `D:\ReadTheStupidText-worktrees\reviews\s543-check.md`
- `D:\ReadTheStupidText-worktrees\reviews\s543-check2.md`
- `D:\ReadTheStupidText-worktrees\reviews\s543-high.md`
- `D:\ReadTheStupidText-worktrees\reviews\s543-medium.md`
- `D:\ReadTheStupidText-worktrees\reviews\s543-suite.md` (test run)
