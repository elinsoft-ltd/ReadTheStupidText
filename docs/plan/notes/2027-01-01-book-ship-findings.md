# Two findings from shipping the Wolf and the Fisherman (2027-01-01)

Linked from *Outstanding work* in `plan.md`. The Alexa one was fixed by Slice 839 item A (PR #3119); the slow upload answer was fixed by Slice 837 (PR #3118).

- **Small words of a title start a book on Alexa** (found by the reviews of pull requests 2861 and 2862): "his" alone names The Fisherman and His Wife; "who" and "cried" name The Boy Who Cried Wolf. Fix: add them to `STOP_WORDS` in `tools/dino/alexa-book-names.mjs`, then run it with `--write`. **Fixed by Slice 839 item A (PR #3119, merged 2027-01-02).**
- **One slow answer stops a whole store upload:** `fetchLiveBody` in `.github/scripts/publish-store-books.mjs` reads the live store once, with a 30 s limit and no second try. [Run 53173501977](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53173501977) stopped there before publishing anything; its rerun put the book live. Fix: a few tries, as the remote config read in the same file has.

## Moved from `plan.md` for its size, verbatim (2027-01-01)

- **`play-alpha-catch-up.yml` ends red while Play has a submission in review, no slice yet (read 2026-12-31):** this is on purpose in the code (`FAILED_OUTCOMES`, built by [Slice 621](../slices/621-feedback-loop-2026-12-11-1425-leftovers.md) item 22), so changing it reverses that item. Six scheduled runs 2026-12-26 to 12-28 were red (last: 52313430382); the 12-29 and 12-30 runs were green. Check: `gh run list --workflow play-alpha-catch-up.yml -L 10`.
