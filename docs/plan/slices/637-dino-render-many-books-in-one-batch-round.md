### Slice 637 — Dino: render many books' spoken clips in one Gemini batch round
**Product:** Dino

*Built 2026-12-13 (cloud run `cse_012UYzYUKMe2fscAzTPPCJzL`, commit 9e1f99f; review fixes applied locally), not yet verified on a real run; not merged.*

*Changed while building:* the submit phase sends inline jobs of at most 15 MB only (no Files API route); `--max-jobs` is the cap, the account's enqueued-token cap is not read.

*Checks:* 180 premade-audio python tests green; dotnet `DinoReader.Tests` audio/premade filter green (309 total, 0 failed).

**Touches:** `tools/dino/premade-audio/generate.py`, `tools/dino/premade-audio/batch.py`, `tools/dino/premade-audio/run_common.py`, a new `tools/dino/premade-audio/render_all.py` (the command), `tools/dino/premade-audio/test_premade_audio.py`, `tools/dino/premade-audio/README.md`, `.claude/skills/create-dino-story/SKILL.md`, `tools/dino/DinoReader.BookBuilder` (only if a dump-all verb is needed)

## Why
Owner, 2026-12-13: rendering Slice 485's spoken clips for 18 books took about 21 hours (2026-12-12 06:13 to 2026-12-13 03:42), "a few books at a time", though the owner has the Google Gemini Batch API.

Read from `origin/main`: `tools/dino/premade-audio/generate.py` renders one book and one language per run (`--sentences` is one BookBuilder `dump-sentences` file). `--batch` submits that run's misses as Gemini Batch API jobs and then waits for them (`--wait-minutes`, `--poll-seconds`; `batch.py` `BatchRunner`, resumable through `batch-state.json` per output folder). The README (*Batch mode*) runs at most three languages of one book at once, measured 2026-11-18 (about 1:43 a language against 3:45 one by one).

The night sessions ran it one book at a time (about 25 minutes and 45 requests per book; `docs/plan/slices/485-dino-spoken-title-and-ending.md`, PRs #1930, #1940, #1949, #1976), six books per session, with hours between sessions, and no quota block was seen. So 18 books x 15 languages were submitted and waited for one book after another, not all at once. The batch API is built for that: the target turnaround is 24 hours for any job, and many finish in minutes (observed about 2 minutes for 20 requests), so the wait should be paid once, not per book.

Gemini Batch API limits (context7, `ai.google.dev/gemini-api/docs/rate-limits` and `/batch-api`, read 2026-12-13): 100 concurrent batch requests (jobs), 2 GB per input file, 20 GB file storage, a per-model cap on enqueued tokens across all active jobs (the table on the rate-limits page; the paid-tier value for the TTS model is not in the docs read and must be read from the account's page before sizing), 50 percent of the interactive price, a 24-hour target. Creating a job is not idempotent (the repo already guards that with an intent display name). The repo's chunking today is 200 requests or about 15 MB inline per job (`batch.py`, `DEFAULT_CHUNK_REQUESTS`, `MAX_CHUNK_BYTES`).

## Work
- [ ] 1. One command, `python tools/dino/premade-audio/render_all.py [--books a,b|all] [--langs all|fa,de,...]`, that for every chosen book and language dumps the sentences (BookBuilder `dump-sentences`, one call per book-language, or one dump-all verb if cheaper), finds the misses with the existing cache check, and prints one plan: the misses per book-language, the number of jobs and the biggest job. Verify: `--dry-run` over all 19 books lists exactly one submit phase and one wait phase (not one pair per book) and sends nothing.
- [x] 2. Submit phase: put every book-language's misses into Batch API jobs first, packed to the vendor's own limits (at most 100 concurrent jobs, under the enqueued-token cap read from the account's rate-limits page, 2 GB file or the existing 15 MB inline size; use the file input route when the total is large, per the vendor's best-practice note), each job carrying a display name that says its book and language (`rtst-<book>-<lang>-<n>-<id>`, as today) and recorded in one run-level state file before any polling, so a rerun polls instead of submitting twice. If the limits allow fewer concurrent jobs than the plan needs, submit the first wave and the next as jobs finish, still in one run. (Built: inline jobs of at most 15 MB only; the Files API input route is not built, and the account's enqueued-token cap is not read, `--max-jobs` is the knob.) Verify: a unit test with a fake batch client shows 19 books x 15 languages submitted in one pass with every job count under the limit, and a rerun after a kill submits nothing new.
- [x] 3. Wait phase: poll all jobs together (one list or one GET per job per round, not per book), and as each job finishes write that book-language's clips, encode, record the manifest entries (`set_spoken`, `drop_stale`) and run the existing clip checks for it, without waiting for the other books. Keep the failure rules of `BatchRunner` (a failed or silent key stays a miss, 400/401/403 stops with exit 4, 404/410 drops the job, `--wait-minutes` ends with exit 8 and the state kept). Verify: the fake-client test finishes jobs out of order and shows each book-language's clips and manifest written when its own jobs finish.
- [ ] 4. Book-update steps in one pass after the wait: `build-listen-all` for every book that changed, `check-audio`, a `book.json` version bump of 1 per changed book, and the rebuild of the starter `.dino` files (`testbooks/<stem>.dino`, `build` then `check`), then one PR for all the books. Verify: a run that changed 3 books ends with exactly those 3 bumped, `check` green ("All 19 books are current"), and one branch ready for one PR.
- [x] 5. Docs: the premade-audio README (*Batch mode*: the new command first, the three-languages-at-a-time recipe kept only for one book) and the create-dino-story skill line (`.claude/skills/create-dino-story/SKILL.md`, the sentence about rendering "a whole book three languages at a time") point at `render_all.py`; any slice or tool doc that says to render one book at a time for audio points at it too (`grep -rn "one book at a time"` over `docs/` and `tools/`, leaving the picture and Farsi-review uses, which are different work). Verify: the grep lists no audio instruction that still says one book at a time.
- [ ] 6. Real run: a small new clip set (one new sentence added to a test dump) over at least 3 books and a few languages finishes in about one batch round trip (roughly the 2 to 25 minutes one job takes), not one per book. Record the start, end and request counts in this slice. Verify: the recorded wall time is within about 1.5x of the slowest single job, against the sum of all of them.

## Open point
The enqueued-token cap for the paid TTS model is not in the docs read; item 2 reads it from the account before choosing how many jobs to hold at once. If the cap is small, the plan is still submit-all-then-poll-all, only in waves.

## Review
*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/637-high.md findings 8/8 "real run recurses forever on first poll" (5 important and 3 nits, all fixed).
- review read: D:/ReadTheStupidText-worktrees/reviews/637-medium.md findings 6/6 "Held-clip completeness check only covers the units in this run." (3 important and nits 5 and 6 fixed).
- Skipped #4 (`reviews/637-medium.md`): "`unit.changed` is set at plan time, not when a clip is written." - skipped: the flag is set at plan time and persisted in the state, so moving it to clip-write time is a larger change, and it is not a correctness or loading-state issue.

## Not yet verified
- Item 1: `render_all.py --dry-run` over the real 19 books returned "285 book-language(s), 0 requests" because this checkout holds Git LFS pointer files (130 bytes) for every clip and manifest (`.gitattributes` `content/dino/*/audio/** filter=lfs`), so every clip counts as cached. It needs `git lfs pull`, or a run against an empty `--out` folder, to show a real plan. The unit test `test_the_plan_has_one_submit_phase_and_one_wait_phase_and_writes_nothing` covers the plan text on fake units.
- Item 4: the book steps (`build-listen-all`, `check-audio`, `stamp`, `build`, `check`) are tested with a fake command runner only; no real run changed 3 books and ended on "All 19 books are current".
- Item 2: the Files API input route and the account's enqueued-token cap are not built or read (`--max-jobs` is the knob).
- Item 6: the real Gemini run is not done.
- Small: the readonly-manifest warning prints once per book-language (about 285 lines) and could collapse to one line.
