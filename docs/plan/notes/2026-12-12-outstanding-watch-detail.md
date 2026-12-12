# Outstanding work, Watch detail moved from plan.md (2026-12-12)

Moved verbatim for size; plan.md keeps a shortened line linking here.

## Slice 435

- **Watch (Slice 435, closed): 40 of 60 read-aloud videos still to upload.** x-marks-the-treasure from fa (10), gingerbread-man (15), three-little-pigs (15) wait on YouTube's upload limit for the dino channel (stopped x-marks-the-treasure/fa 2026-12-09 about 11:21Z; no API reads the limit). The old work folder youtube-work is gone, so a run re-renders each video, fine. Check by trying, from a worktree on current origin/main: `node tools/dino/promo/youtube/run.mjs --yes --out D:/ReadTheStupidText-worktrees/youtube-work --book all --lang all` (lists the channel's uploads first and skips what is up; exit 2 = limit not reset; all unlisted), or detached: `pwsh -NoProfile -File D:\ClaudeSkills\skills\run-all-waves\start-detached.ps1 -Repo D:\ReadTheStupidText -Command "node tools/dino/promo/youtube/run.mjs --book x-marks-the-treasure,gingerbread-man,three-little-pigs --lang all --yes"`. Page to look: https://studio.youtube.com/channel/UC1UhTkgJzx8G_nXlPcrHySQ/videos/upload. When it exits 0, read each video back, add ids to docs/plan/notes/2026-12-08-youtube-upload-ids.md (the `qrcode` package must be installed in the worktree first; a dry run stopped on it on 2026-12-12).

## Slice 461

- Watch (Slice 461, release fired 2026-12-09, data not yet meaningful; unfired by its own date on 2026-12-12, newest tag dino-v1.139.3): the shelf highlight shipped in dino-v1.138.0 (published 2026-12-09T16:07Z; 1.138.1 at 22:01Z; Slice 461 PR #1649, merge ee8bd41d8 is in both tags). Read only once users have had the build a few days (not before about 2026-12-13): Ninjalog `index=dino_usage`, count sessions with `event=book_opened` within 120 s of `onboarding_done` (baseline 15 of 21, 19-26 Nov) and the share leaving right after `corner_store` (baseline 5 of 9); the shelf-highlight own `ui` event was NOT built, so use tap `shelf:play` plus `intro_ended` (docs/analytics/dino-session-queries.md); filter to version >= 1.138.0; write the result in docs/plan/slices/461-dino-after-onboarding-next-book-and-store.md.

## Slice 479

- Watch (Slice 479 A1/B1) read 2026-12-12 detail: dino_usage has 2 rows with blob7='sonos' today, `sonos_link` 07:18Z (app version `99.0.0`, a probe/test value, not a store build) and `sonos_fault` 08:20Z (no detail), no `app_link`/`confirm_ok` fields visible; S21 `pm get-app-links uk.sirous.dinoreader` shows `dinoreader.sirous.uk: 1024` and `dino.elinsoft.co.uk: 1024` (not verified/approved). Treated as probe rows, so unfired.

## Slice 571 item 3

- Watch (Slice 571 item 3, rest) detail: ships in dino-v1.138.2+ (latest tag dino-v1.139.3). Re-read 2026-12-12: 42 `unclean_exit` (Android 39, iOS 3), 0 `unclean_followup`. One new report, Android 1.139.1, 2026-12-12T08:25Z, exit reason UserRequested `[FORCE STOP]` (the user force-stopped the app, not a crash). iOS still 3, all 1.136.5/1.137.x.

## Slice 590

- Watch (Slice 590) detail: the fix (c524e8356, PR #1816) is in dino-v1.138.4 and every later tag (newest dino-v1.139.3, read 2026-12-12; stays unfired and unreadable). No iOS user-adoption read exists (the repo has only `.github/scripts/asc-confirm-build.mjs`, no ASC version-read script), so the iOS rate is still unreadable; it would need the App Store version via a JWT GET to ASC.

## Slice 480

- **Slice 480, Play preview video and Microsoft trailer (only on the owner's ask that turn):** after the landscape trailer is re-rendered (slice items 3-4) and uploaded to YouTube (item 5), send the Play preview-video change and the Microsoft trailer replacement through the store-listing agent, then take YouTube 5-XsKgwvaA4 private once Play shows the new video. Not yet possible: the re-record has not succeeded (PR #1759 still open, 3 failed tries; re-read 2026-12-12 21:24). Microsoft state read 2026-12-11 20:46Z (`partner-center-read.yml` run 48872241512, still the only run on 2026-12-12 21:24): pending 1152921505702682526 CommitStarted, lastPublished 1152921505702681608; the older ids are stale; re-run `gh workflow run partner-center-read.yml` before pushing. Play: open an edit, read, delete it, for a change in review first ([Partner Center](https://partner.microsoft.com/dashboard/apps-and-games/overview); [Play Console](https://play.google.com/console/u/0/developers/5892509739539100062/app/4974567301865424326/store-listing)).

## Slice 570

- **Watch (Slice 570, dino-store.yml publish-store):** four earlier runs failed (48517936234 no bucket `dino-free-files`; 48592063085, 48619922481, 48647484213 purge token without zone access). Both causes fixed (bucket 2026-12-10T10:43Z, token in 925b2dc16). Latest runs green, newest 49023694208 (workflow_dispatch, 2026-12-12T20:40Z, success; also 49012023880, 48994769066), but its log has no 'public files' line and 0 'could not be deleted' hits, so the purge path (`deletePaidPublicFiles`, `.github/scripts/publish-store-books.mjs`, error text at line 1086) did not run: still unproven. Check: after a run that deletes public files, `gh run view <id> --log | grep -i "public files"` shows no "could not be deleted or purged". Detail: [2026-12-10-plan-cleanup-detail.md](docs/plan/notes/2026-12-10-plan-cleanup-detail.md#slice-570-dino-storeyml-publish-store-four-failed-runs); ([slice](docs/plan/slices/570-dino-edge-cache-book-downloads.md))
