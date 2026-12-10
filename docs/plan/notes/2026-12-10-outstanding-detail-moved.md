# Outstanding work detail moved out of plan.md (2026-12-10, housekeeping 8 index pass)

Four open lines moved verbatim from `plan.md`'s Outstanding work to bring `plan.md` under its size budget. `plan.md` keeps a short line for each with a link here. They are still open.

## Fix item (new), `dino-store.yml` fails in `publish-store`

- **Fix item (new), `dino-store.yml` fails in `publish-store`:** run 48517936234 (workflow_dispatch by the night's batched release, sha c730b9e7, 2026-12-10 09:45Z) failed in the step "Upload the books that are behind the live store, delist the ones whose content folder is gone": "4 built: 0 uploaded, 4 up to date, 0 live newer (skipped), 0 invalid." then "public files of 0fa29ae0d09643a9a16a5e586e8c7119 could not be deleted or purged, so nothing of it was published: listing dino-free-files answered 404 | public files of 1f0f0cb207b244368b7aef26028f4ac5 could not be deleted or purged". Likely cause (from the code, not shown by a rerun): the Slice 570 publish code lists the public bucket `dino-free-files`, which does not exist until the owner's go for `setup.mjs --apply`, so the store-books workflow fails for these two entries until then. To do: make the delete/purge step treat a missing public bucket as nothing to delete (or run the setup), then re-run; the two ids are not mapped to titles yet. See Slice 570's line below ([slice](../slices/570-dino-edge-cache-book-downloads.md)). Update (2026-12-10): run 48592063085 (2026-12-10 16:23Z, sha de5102ae4) failed again in the same job and step with a different error: "public files of 0fa29ae0... could not be deleted or purged, so nothing of it was published: zone elinsoft.co.uk not found (200)" (the earlier run said "listing dino-free-files answered 404"). Same failure class; the Needs-you line for the free-files Cloudflare setup stays as it is.

## Play sales reports unreadable

- **Play sales reports unreadable (read again 2026-12-09, Play bucket):** the `auto-deploy-to-google-play@read-the-stupid-text` service account lists `gs://pubsite_prod_5892509739539100062` with `stats/installs/` present but `sales/`, `financial-stats/` and `earnings/` return no objects, so Dino's Play trial and book-buy counts can't be read. Owner: tick "View financial data, orders, and cancellation survey responses" for that account in [Play Console, Users and permissions](https://play.google.com/console/u/0/developers/5892509739539100062/users-and-permissions), then rerun the Play count with `analytics-query`. (Slice 346 line 356 says this was granted 2026-11-13; the bucket read says it is not effective.) Lasting fix: Slices 455 (built) and 458 (item 4 open).

## Dino privacy page copies

- **Dino privacy page copies (read 2026-12-09):** `site/dino/privacy.html` on origin/main says "aged 1 to 9"; live https://elinsoft.co.uk/dino/privacy says "aged 3 to 9" (curl, still differs). No test compares the two (`git grep -il privacy origin/main -- tests` finds only IosPrivacyStringsTests). Fix: pick the age, align both, add a check or single source (other repo elinsoft-site; findings `D:\elinsoft-site-worktrees\reviews\dinopriv-medium.md`). Not Slice 498's own work.

## Dino 1.138.0 iOS TestFlight upload: the ci-status update

  Update (ci-status read, 2026-12-10): the batched release's `release-dino.yml` run 48517948349 (sha c730b9e7, 2026-12-10 09:46Z) ended success with `testflight-submit-dino` and `store-submit-dino` green, so a newer build was received; whether build 1.138.0 itself ever appeared was not read, so the API read above is still open. Also release-dino.yml run 48592076524 (sha de5102ae4, 2026-12-10 16:23Z) ended success; public-name.yml run 48592069676 success.

## Slice 552 follow-up and Slice 439 C3

- **Slice 552 follow-up (built, #1806):** raise the remaining ReadingMoments (`PageShown`, `PieceAudioFinished`, `WindowStopped`, `WindowResumed`, `PageLeft`) and move the recorded-page follow cluster out of `ReadingPage.xaml.cs` ([slice](../slices/552-dino-reading-code-one-file-per-feature.md)).
- Slice 439 C3 (no owner step left): the allow line exists; a session renders the 15 clips (GEMINI_API_KEY, ffmpeg), listens to a sample, runs `python tools/dino/sonos-subscribe/subscribe_clips.py upload`, reads back `curl -s -o /dev/null -w "%{http_code} %{content_type}" https://dinoreader.app/sonos/subscribe/en.m4a` (404 on 2026-12-09, expect 200 audio/mp4).

## Config follow-up of Slice 437

- **Config follow-up of Slice 437 (built, #1398), read 2026-12-09:** `"images"` still absent from `wrangler.jsonc` and `wrangler.workers-dev.jsonc` on origin/main (`git cat-file -p origin/main:wrangler.jsonc | grep -c '"images"'` = 0). Live `https://dino.elinsoft.co.uk/api/stories/<id>/cover?sq=1` returns the same 384x288 jpeg (22379 bytes) as without `sq`, so the square crop is not active. Add `"images": { "binding": "IMAGES" }` to both root files; after the merge deploy, re-run that curl and expect a square image ([slice](../slices/437-dino-sonos-browse-shelves.md), *From review*).
