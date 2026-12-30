### Slice 781 — Dino: `spkfirst-play` and `spkfirst-action-after` flows need the clean start

**Product:** Dino

*In progress (2026-12-30), branch `feat/s781`.* Found by [Slice 779](779-dino-store-tablet-and-spkfirst-flows-fail.md).

**Untried:** none

**Touches:** `.maestro/dino/spkfirst-play.yaml` (under 70 lines), `.maestro/dino/spkfirst-action-after.yaml` (under 70 lines)

**Analytics:** none: test flows only.

## Found (read from the files and `App.CompleteFirstRun`, not run)

Both flows run `skip-first-run`, wait for `StoryTile` before `import-test-book id: all`, open `the-tortoise-and-the-hare`, and have no `clearState`, test store or pretend store. On a clean device `skip-first-run` itself starts the four test books, so that wait should pass there. It is likely to fail, as `spkfirst-pages` first did, on an install already past first run with an empty shelf. A leftover lock could also stop the open (never proven).

## Work items

- [x] 1. Apply the start block of `.maestro/dino/spkfirst-pages.yaml` to both flows: `clearState` with its comment, `test-store mode=rich`, `fake-purchases mode=on` with the tortoise paid and owned, `skip-first-run`, wait for `GalleryTitle`, import `tortoise-and-hare` by name (not `all`), and `fake-purchases mode=off` in `onFlowComplete`.
- [ ] 2. Run both on the S21.

**Watch:** both flows read aloud (`play: page`), and `clearState` wipes downloaded packs, so the comment's "needs no pack" reason does not carry over.

**Done when** both flows pass.
