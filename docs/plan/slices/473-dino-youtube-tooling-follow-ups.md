# Slice 473: Dino YouTube tooling follow-ups (from Slice 435 reviews)

**Product:** Dino

*Plan-cleanup check 2026-12-05: own work done, merged PR #1543. The two skipped nits (negative `retry_after`, quota stop after an update failure) moved to a proposed new follow-up slice (item 2). Verdict: close.*

**Starts after:** Slice 498 (the new app icon everywhere, docs/plan/slices/498-dino-new-app-icon-everywhere.md).

*Built 2026-12-05, merged as PR #1543 (a163f3480; not yet released); the live YouTube calls are not yet verified (see Not yet verified).*

**Touches:** `tools/dino/promo/youtube/**`, `.github/workflows/tools-selftests.yml` (one test step)

Why: low follow-ups left over from Slice 435's reviews; not its own work.

- [x] 1. A CI step running `npm ci && node --test "*.test.mjs"` for `tools/dino/promo/youtube/**` (and the Python tests of `make_voice.py`).
- [x] 2. `make_voice.py`: a per-minute 429 with no retry hint waits a default (about 30 s) inside the same RATE_WAITS budget; a retry_after above MAX_WAIT_SECONDS returns the 429 at once; optionally reject a path separator or '..' in `check_lines`.
- [x] 3. `upload.mjs`: apply a changed title/description/tags/thumbnail to a live video (hash of meta.json and thumbnail.jpg, then videos.update / thumbnails.set); reset the retry counter on forward progress; `assertTokenOutsideRepo` refuses any path under a directory containing `.git`; detect page-text overflow; fix the quota-stop wording.

*Changed while building:* the CI step went into `.github/workflows/tools-selftests.yml` (`npm ci`, `node --test`, Python unittest). `assertTokenOutsideRepo` refuses every path under a folder holding `.git` except the secrets store's own git root. A failed update of an uploaded video is logged `UPDATE FAILED <lang>` and the other languages go on; the run ends with an error naming them. The page-text overflow probe runs once per page (first still) in headless Chrome, and its temp file is removed in `finally`. A non-numeric `retry_after` (an HTTP-date) counts as no hint, so the default wait applies.

#### From review

- review read: `reviews/s473-high.md` findings 8/8 "The width test is `t.scrollWidth>t.clientWidth+1` on an `overflow:visible` element."
- review read: `reviews/s473-medium.md` findings 5/5 "A failed update (UPDATE FAILED) is dropped when a quota stop happens later in the same run"
- review read: `reviews/s473-check.md` findings 2/2 "A negative retry_after waits 0 s three times (busy retry); NaN/inf skip waiting."
- Applied (high): #1 (secrets-root found by git root, case-insensitive), #2 (update errors no longer abort the loop), #3 (retry reset), #6 (probe cleanup in finally; probe result not cached), #8 (README). Applied (medium): #1 (log line for earlier failures before the quota stop), #5 (non-numeric retry_after).
- Skipped #4 (`reviews/s473-high.md`): "Three gaps in `handleItem` and the legacy-record path." - low: legacy records re-send once and the first-rerun behaviour is already a recorded known behaviour; no data loss on the default path.
- Skipped #5 (`reviews/s473-high.md`): "The width test is `t.scrollWidth>t.clientWidth+1` on an `overflow:visible` element." - unconfirmed RTL overflow miss, speculation.
- Skipped #7 (`reviews/s473-high.md`): "`assertTokenOutsideRepo` is called only from `authorize()`." - pre-existing, outside this slice's change.
- Skipped #2 (`reviews/s473-medium.md`): "`wasDone` also covers publishIfNeeded, so a failed move to public is logged as UPDATE FAILED (wrong step named)." - log wording only; the line carries the API error detail naming the failing call (upload.mjs:258-260 read).
- Skipped #3 (`reviews/s473-medium.md`): "The overflow probe lays out the page only with `scene.stills[0].pieceIndex` active; other stills are never probed." - the slice wording asks for a probe of the page once with the first still; render-video.mjs:152-153 read.
- Skipped #4 (`reviews/s473-medium.md`): "`..` substring check rejects legitimate keys like `intro..2` and misses drive-relative parts (`C:foo`) that os.path.join treats as a new root on Windows." - the stricter check only refuses more, so it is safe; keys come from our own lines file (make_voice.py:65-68 read).
- Skipped #1 (`reviews/s473-check.md`): "A negative retry_after waits 0 s three times (busy retry); NaN/inf skip waiting." - nit: the wait is bounded by RATE_WAITS (three tries), so no endless loop; NaN/inf and negative hints are not seen from this API.
- Skipped #2 (`reviews/s473-check.md`): "After a quota stop the exit code is still 2" - nit: the quota stop is the main event and a rerun after it is the same run; fix 1 only adds the log line naming the earlier failures (the coordinator brief calls this intended; no Decision recorded for it).

#### For CLAUDE.md (lifted 2026-12-05)

- `tools/dino/promo/youtube/upload.mjs` sends a changed meta.json or thumbnail.jpg to an uploaded video (videos.update / thumbnails.set, 50 quota units each) by hash; a legacy record with no stored hashes is updated once on the first rerun. `assertTokenOutsideRepo` refuses a token path under any folder holding `.git` except the secrets store's own root. (Slice 473: docs/plan/slices/473-dino-youtube-tooling-follow-ups.md)

#### For README.md

None; `tools/dino/promo/youtube/README.md` was updated by the builder.

#### Not yet verified

- [owner] Live `videos.update` and `thumbnails.set` on the real channel, and the first rerun update of the already-uploaded videos (they have no stored hashes, so all get one update).
