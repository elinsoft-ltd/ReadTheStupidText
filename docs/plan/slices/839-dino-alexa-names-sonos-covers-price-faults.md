# Slice 839 — Dino: Alexa book names, Sonos covers and store price faults
**Product:** Dino

*Built 2027-01-02, merged as PR #3119 (c89ebbd86; parts A, B, D, E) and PR #3125 (6ae0d555a; part C), both with `[skip ci]` while a batch release is open; one live check open (part C). Planned 2027-01-02 from faults that stood in `plan.md`, *Outstanding work*, with no slice (owner, 2027-01-02: "cant you put anything to be implemented now?"). Each was checked on `origin/main` b258f7320 before planning: all five were still open.*

**Untried:** none

**Analytics:** none: no screen, button or choice changes (word lists, a removed unused product file, how a Sonos picture is cut, store scripts)

**Touches:** `tools/dino/alexa-book-names.mjs` and its test, `alexa/skill-package/**`, `worker/alexa-purchase.ts`, `worker/alexa.test.mjs`, `worker/alexa.ts`, `.github/scripts/book-prices.mjs`, `.github/scripts/msstore-output.mjs` and their tests; part C: `.github/scripts/publish-square-covers.mjs` and its test (new), `.github/workflows/dino-store.yml`, `worker/sonos-art.ts`, `worker/sonos-art.test.mjs`, `worker/download-keys.mjs`, `worker/download-keys.d.mts`, `worker/CLAUDE.md`

## Work items

- [x] **A. Alexa: a small word of a title starts no book.** "his" alone named The Fisherman and His Wife, "who" and "cried" The Boy Who Cried Wolf. All 33 live titles (`/api/stories`, read 2027-01-02) were checked: "his", "who", "cried" go into `STOP_WORDS`; the ordinary words "new", "happy", "magic", "north" and "forty" into `GENERIC_WORDS`; models rewritten with `--write`. The Worker's own matcher (`findBooks` in `worker/alexa.ts`) sees the bare spoken word too, so "his", "who" and "cried" go into its stop words.
- [x] **B. Alexa: no yearly plan** (owner, 2026-12-10). Remove `dino_subscription_yearly.json`, its name in `worker/alexa-purchase.ts` with its tests, and "or yearly" in `skill.json` `testingInstructions`. Read 2027-01-02 (`ask smapi get-isp-list-for-skill-id`, stages `live` and `development`): only `dino_subscription_monthly`. Nothing is sent to Amazon.
- [x] **C. Sonos covers are cut square** (built and tested 2027-01-02: `publish-square-covers.mjs` with its test, the `dino-store.yml` step `Make the square covers Sonos shows` (continue-on-error, red at the end through its own fail step), `worker/sonos-art.ts` serving the stored `cover-square.jpg` with the `IMAGES` code removed, `storySquareCoverKey` in `download-keys.mjs`, `worker/CLAUDE.md`. **Not yet verified:** the live check below, a square `cover?sq=1` answer after the deploy and the publish run.) (its own pull request, after A, B, D and E). No `IMAGES` binding: the account's Images plan could not be read on 2027-01-02 (subscriptions and billing API 403; the dashboard's billing and plan pages never finished loading), so its cost cannot be shown to be nothing. Instead a square copy of each cover is made in the book publish pipeline (a script of its own, a step of `dino-store.yml` after the publish, cuts the centre of every live book's cover with ImageMagick on the runner and uploads `cover-square.jpg` beside it, and again when the cover changes; the book builder has no image library), and the Worker (`worker/sonos-art.ts`) answers `cover?sq=1` with it, else the uncut cover. Nothing here edits `worker/stories.ts`, `worker/sonos-link.ts` or `publish-store-books.mjs` (Slice 837 holds them).
- [x] **D. Microsoft sale price.** `microsoftMarket` takes `MSRP` as the normal price whenever it is higher than `ListPrice`; still no offer row without an end date (*Known fault, part E* in Slice 786).
- [x] **E. A failed Microsoft Store publish keeps the reason of a failed read.** `msstore-output.mjs` also keeps the "Received HTTP response headers ... - 4xx/5xx" and "Could not retrieve your application" lines (Slice 511 item 5).

**Verification:** the tests of each part; for part C, after the deploy and the publish run a live cover with `?sq=1` comes back square.

Not yet verified: a square `cover?sq=1`. Read 2027-01-02 18:40 UTC: 288x384 still (the Worker change deploys with the batch release; the squares are uploaded by the next `dino-store` run, daily cron 03:30 UTC).

Nothing was sent to Amazon: Alexa's own language model keeps the small title words until the skill is next sent (the owner's ask only); the Worker's matcher change for "his", "who" and "cried" goes out with the Worker deploy.

## Small findings, not fixed (reviews of 2027-01-02)

- Part C (review of 2027-01-02): `keptSquareCover` and the `IMAGES` type in `stories.ts` are dead code, removed when `worker/stories.ts` is free; the cut has no `-auto-orient` (covers are made upright); a listed book whose cover answers 404 or is not a JPEG turns the square step (not the publish) red on every run until fixed.
- Part C, check review (s839c-2-medium): `If-None-Match: *` is not a match for the square; the R2 body is left unread on a square 304; `redirect: 'error'` is on the cover fetch only; the worst case of 90 s per tool call can exceed the step's 20 minutes.
- Part C, check review (s839c-3-medium): `publish-square-covers.test.mjs` line 148: with `TMPDIR` unset on Windows the `/tmp` fallback fails when the folder is missing.
- Part C, check review (s839c-3-medium): `publish-square-covers.test.mjs` line 152: a missing space in `),(error)`.
- `msstore-output.mjs`: with six or more reason lines, two can give way to two failed-read lines (the cap is six).
- `worker/alexa.ts`: the model's ordinary words ("new", "happy" ...) are not stop words of the Worker's matcher.
- `msstore-output.test.mjs`: no test for a 2xx line whose first word the cleaner took.
