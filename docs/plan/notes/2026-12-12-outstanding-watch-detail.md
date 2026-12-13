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

## Details dropped by the plan.md trim of 2026-12-12, restored from git history (Slice 635 item 24, 2026-12-13)

Copied from `plan.md` as it stood at `b964eb8e6~1` (before the plan cleanup trim of 2026-12-12; `git show b964eb8e6~1:plan.md`). The shortened lines in `plan.md` keep the verdicts; the facts below were lost.

### Worker not deployed: timestamps and check-run sha (Slice 627 item 1)

- `npx wrangler deployments list` newest deployment: 2026-12-12T00:41:24Z (version 27dd8222), read 2026-12-12 about 08:40Z; re-read by the 2026-12-12-0031 feedback loop: still nothing after 00:41:24Z.
- The check run "Workers Builds: readthestupidtext" on commit 95015251b (`gh api repos/elinsoft-ltd/ReadTheStupidText/commits/95015251b/check-runs`) was `skipped` at 07:52:48Z, after the 06:56Z hook call and the hook call of that run, so the hook did not produce a deploying build.
- Batched release 2026-12-12T16:00Z (base 7c9f2c0): dino-store 48994769066, public-name 48994771621, release-dino 48994774230, all success. The Workers Builds check on the later merge a156feb24 (#1952) was also `skipped` at 17:29:50Z (read 2026-12-12), so the Worker was still undeployed.
- Pending Worker changes then: worker/events/batch.ts, worker/events/dino.ts, wrangler.jsonc, wrangler.workers-dev.jsonc. (Later: the check on main 4da6ef538 is `failure`, read about 21:30Z; owned by Slice 627 item 1.)

### Slice 575 item 12 (plan-cleanup concurrency hook): the grep detail

- Check: `git -C D:/ClaudeSkills show origin/main:home/settings.json | grep -i plan-cleanup` shows no cap hook. Read 2026-12-12: its one plan-cleanup match is line 291, `"plan-cleanup-check": "name-only"`, a skill-name setting, not a cap hook; there is none in `skills/` either, only prose (the cap is prose at `skills/plan-cleanup/SKILL.md` step 3; 7 ran on 2026-12-09), a command-hygiene message and tests. Slice 575 is closed, so no tick is needed; done when the hook exists and a test covers it. ([slice](docs/plan/slices/575-pick-and-leftover-worktree-tooling.md))

### Slice 574 item 3 (Windows subscription counts): the Partner Center detail

- Code is on main and in dino-v1.138.2+. Read 2026-12-10: no `store` row existed in dino_usage yet, and Partner Center showed `TotalCount: 0`.
- After the first paid Windows subscription: query dino_usage name=store platform windows, compare with `node tools/dino/partner-center-read.mjs`, and write the result and the row delay in docs/plan/slices/574-dino-windows-subscription-counts-partner-center.md. Detail: [2026-12-10-plan-cleanup-detail.md](docs/plan/notes/2026-12-10-plan-cleanup-detail.md#slice-574-item-3).
