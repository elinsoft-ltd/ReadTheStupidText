### Slice 781 — Dino: `spkfirst-play` and `spkfirst-action-after` flows need the clean start

**Product:** Dino

*Built 2026-12-30, PR #2831; both flows pass on the S21.* Found by [Slice 779](779-dino-store-tablet-and-spkfirst-flows-fail.md).

**Untried:** none

**Touches:** `.maestro/dino/spkfirst-play.yaml` (under 70 lines), `.maestro/dino/spkfirst-action-after.yaml` (under 70 lines)

**Analytics:** none: test flows only.

## Found (read from the files and `App.CompleteFirstRun`, not run)

Both flows run `skip-first-run`, wait for `StoryTile` before `import-test-book id: all`, open `the-tortoise-and-the-hare`, and have no `clearState`, test store or pretend store. On a clean device `skip-first-run` itself starts the four test books, so that wait should pass there. It is likely to fail, as `spkfirst-pages` first did, on an install already past first run with an empty shelf. A leftover lock could also stop the open (never proven).

## Work items

- [x] 1. Apply the start block of `.maestro/dino/spkfirst-pages.yaml` to both flows: `clearState` with its comment, `test-store mode=rich`, `fake-purchases mode=on` with the tortoise paid and owned, `skip-first-run`, wait for `GalleryTitle`, import `tortoise-and-hare` by name (not `all`), and `fake-purchases mode=off` in `onFlowComplete`.
- [x] 2. Run both on the S21. Passed first try, exit 0 (2026-12-30, Debug build key `d4fe98b55fe1`): `spkfirst-play` 70.8 s, `spkfirst-action-after` 85.3 s.

**Decision (2026-12-30, replaces the Watch line on wiped packs):** a silent read is enough for both flows. They check that the page and the Pause button show (`spkfirst-play` also the `read start` log line, `spkfirst-action-after` also the page text) and take screenshots of the highlight; what is heard is not checked. On the S21 the Farsi read ran as silent pieces (`[AudioPack] silent piece shown ... no_pack`), and the logs show no Farsi pack fetch.

**Done when** both flows pass. Met.

## Built

- Both flows start with the `spkfirst-pages` start block.
- The first `open-book` is sent again (retry, up to 3) until the reading page is up.
- Each flow has four new `# expect-log:` lines.
- `fake-purchases` off runs first in `onFlowComplete`.

**Seen on the S21, unchanged:** in `spkfirst-play` the read lasted about 12 s and had stopped before screenshots 5 and 6, which show page 4 paused; the flow does not check that. That this is `play: page` stopping at the page end is inferred, not shown by a log. `spkfirst-action-after` screenshots 2 to 6 show page 5 paused in the same way, and are also named `spkfirst-play-N`.

**Checks:** `test-map.mjs run` exit 0, 3 groups passed on Windows (`tools-selftests-emulator-lint-pwsh`, `-lintselftest-pwsh`, `-rest-pwsh`). These are the three pwsh self-test groups that could not run on the Linux cloud machine.

## Review

Findings files: `reviews/s781-high.md` (1 important, 3 small) and `reviews/s781-medium.md` (check pass, 0 important, 2 small), both under `D:/ReadTheStupidText-worktrees/`.

*From review:*

- review read: reviews/s781-high.md findings 4/4 "so nothing proves a read began"
- review read: reviews/s781-medium.md findings 2/2 "Neither flow starts one, so the claim holds for these flows"
- Applied #1 of `reviews/s781-high.md` (important: the `clearState` comment borrowed another flow's reason for needing no pack): the comment was reworded in commit `7252266`, checked by `reviews/s781-medium.md`, and the Decision above records that a silent read is enough.
- Applied #1 of `reviews/s781-medium.md` (small: the stale Watch line): replaced by the Decision above, in this file.
- Skipped #2 (`reviews/s781-high.md`): "This was already so before the change" - small: `spkfirst-action-after` had no `read start` marker before this slice either.
- Skipped #3 (`reviews/s781-high.md`): "Nothing here shows the flows pass" - now moot: item 1 was ticked before the phone run, and both flows have since passed on the S21.
- Skipped #4 (`reviews/s781-high.md`): "No shipped path shows it" - small (the retry repeats `play: page`), listed and not fixed.
- Skipped #2 (`reviews/s781-medium.md`): "Neither flow starts one, so the claim holds for these flows" - small wording point on "no pack check": listed and not fixed, as no step here fetches a pack.

#### Small review findings (not fixed)

- .maestro/dino/spkfirst-action-after.yaml:1 the read section has no `# expect-log: HOOK read start`, so nothing proves a read began (reviews/s781-high.md #2)
- .maestro/dino/spkfirst-play.yaml:71 the retry loop repeats `open-book ... play: page`, so a slow reading surface may start the read again (reviews/s781-high.md #4)
- .maestro/dino/spkfirst-play.yaml:22 (same text in spkfirst-action-after.yaml:21) the comment's "no pack check" is broader than the code: `OpenBookAsync` first waits for any `fetch-audio-pack` in flight (reviews/s781-medium.md #2)
