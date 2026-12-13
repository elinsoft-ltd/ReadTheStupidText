# Outstanding work detail moved from plan.md (2026-12-13 plan cleanup)

Full text of the lines plan.md now shortens, as the 2026-12-13 14:48 plan-cleanup run rewrote them. plan.md keeps the trigger, the latest read and a link here.

## Slice 244 gap (removed from plan.md)

Moved from Slice 633 item 7: no way to run `.maestro/dino/ios-read-audio.yaml` on the real iPhone 8 from this PC; only needed if a symbolicated crash must be reproduced. The Slice 244 Watch line below already covers it, so the separate line was removed.

## Slice 444, iPhone Duo screenshots and preview

(store push only on the owner's ask that turn): read 2026-12-13: no Duo run has ever happened. The sim runs 49101136167 (10:58Z) and 49075889951 (06:17Z) were plain `workflow_dispatch` runs without `duo_store_shots`: their Duo steps (Set up Node, Install wrangler, Fetch the stored book packages, all "(Duo store shots)") show `skipped`. Duo shots never go to Actions artifacts anyway: by design (slice 444 item 2) they go to a draft release `store-shots-dino-iphone-duo-<display>-<run id>-<attempt>`, and `gh release list` shows no such release. The empty artifact list is therefore not a bug, no upload fix is needed. Next builder: dispatch `gh workflow run dinoreader-ios-sim.yml -f duo_store_shots=true -f device_patterns="iPhone Duo" -f duo_display=outer`, then `inner` (a CI run, not a store write), read the job log (does the Duo simulator boot, size of the PNGs, flow results), take the PNGs from the draft release, then caption (`store-captions.ps1 -Form iphone-duo-outer|inner`); push only on the owner's ask.

## Owner (Slice 504 8d)

Set Play Console target audience to include under 5 and 5-8: https://play.google.com/console/u/0/developers/5892509739539100062/app/4974567301865424326/app-content/overview . No API endpoint reads it; `user-says` (target audience, under 5, 5-8, Play Console audience) finds 0 messages (read 2026-12-13). The Apple 1.137.3 rejection reply is already posted (owner, 2026-12-10), nothing owed there. More: [2026-12-11 note](2026-12-11-outstanding-detail.md).

## Owner (Slice 479, iOS only)

Enable Associated Domains on the Dino App ID and regenerate `DinoReader_App_Store.mobileprovision` at https://developer.apple.com/account/resources/identifiers/list ; then a session adds the empty `src/Dino/DinoReader.App/Platforms/iOS/AppLinks.enabled`. Read 2026-12-13: `AppLinks.enabled` absent on origin/main (`git ls-tree`); the saved profile (`D:\secrets\dinoreader\ios\DinoReader_App_Store.mobileprovision`, dated 2026-12-10 20:36) contains no `associated-domains` (grep count 0, `aps-environment` present); `user-says` (Associated Domains, mobileprovision, AppLinks) 0 messages. The Play app-signing SHA-256 for `assetlinks.json` is a repo item of Slice 479 A2, not an owner step. ([slice](../slices/479-dino-sonos-link-opens-app.md))

## Slice 493 and 600 owner commands (re-read 2026-12-13)

Slice 493: `disk.vhdx` (`D:\ReadTheStupidText-worktrees\_desktop-vm\vm\disk.vhdx`) still 26,881,294,336 bytes, written 2026-10-28 18:17; `user-says` (UpdateOnly, Register-ElevatedRunner, elevated, desktop-vm) 0 messages. Slice 600: `Get-ScheduledTask -TaskName Rtst-DesktopVm-Refresh` empty and `%ProgramData%\RtstDesktopVm\logs\result.txt` absent.

## Crashes (Slice 394, 400, 311)

Slice 394 (built, verification in `unverified.md`); Slice 400 closed 2026-12-12 (stream-close fix and layout-walk tooling done). Crash store re-read 2026-12-13 ~15:00 (`node tools/crashes/report.mjs -App dino -Since 2026-12-09`, newest tag dino-v1.139.5): our reports 10 (unclean_exit 7, hang 1, native 2). The 2 Android unclean_exit on 1.139.1 (2026-12-12 08:25Z, 23:12Z) and one on 1.136.0 (2026-12-13 14:20Z) have no matching Apple/Play crash. The 12 Apple crash logs are old and triaged: the 10 readable ones are TestFlight builds 1.73.1 to 1.106.2 dated 2026-10-28 to 2026-11-06 (none newer; 2 ids now return 404 from Apple), none a current build, no 0x8BADF00D among them. Windows Store crash data still unread (Slice 311, `docs/plan/slices/311-windows-store-crash-data.md`).

## Watch (Slice 400, iOS scene-update watchdog fix)

Read `node tools/crashes/report.mjs -App dino -Since 2026-12-10` for an iOS 0x8BADF00D / scene-update report whose symbolicated stack names a page; when one does, open a new slice to fix that page (tools: `Testing/LayoutPassTrace.cs`, flow `.maestro/dino/ios-layout-walk.yaml`; never guess a page). Read 2026-12-13: ONE such report exists (iOS 1.138.3 TestFlight, iPhone iOS 16, RAM under 3 GB, 2026-12-10T20:09Z, MetricKit exception 10 signal 9, `0x8BADF00D scene-update watchdog ... 10.00 second`, build 20261210.163807, id 7ad023c5-29b9-40ad-ac1b-a69ecca965aa), but its stack has no frame of our images ("nothing to symbolicate"), so it names no page: not fixable yet. An iOS hang (20:04Z) and unclean_exit (20:05Z) on the same build came with it. Open the page slice only when a later report of this kind has frames.

## Watch (Slice 244 crashes)

Read `node tools/crashes/report.mjs -App dino -Since 2026-12-09`; if an iOS crash with `NSDictionary ... object cannot be nil` in layout or `0xdead10cc` appears with a build newer than 1.73.1, symbolicate it (Slice 243 tooling) and open a slice with the frame. Read 2026-12-13: none (the only `object cannot be nil` log is the old 1.73.1 one of 2026-10-28; the 1.138.3 0x8BADF00D belongs to the Slice 400 Watch above). Also: the iOS 1.138.4 SIGABRT in xamarin_main / mono_jit_exec (2026-12-11T12:05Z, 1 report) has not repeated in 1.138.5 to 1.139.5; open a slice only if it repeats. The iPhone 8 gap: there is no way to run `.maestro/dino/ios-read-audio.yaml` on the real iPhone 8 from this PC (needed only to reproduce a symbolicated crash).

## Watch (Slice 400): stream-close fix check

Read `node tools/crashes/report.mjs -App dino -Since 2026-12-09` and grep the raw pulls (`%TEMP%\rtst-crash-report`) for `FixedLengthSource`; if one appears on 1.132.0 or later, open a new slice. Read 2026-12-13: none in any report (grep of all pulls). The iOS shared-close-path device check stays in `docs/plan/unverified.md` ("Slice 400/StallGuardedRead iOS compile and Cancel during a first-book download"); no iOS cancel flow on origin/main 2026-12-13 (only `first-books-cancel*.yaml` Android flows).

## Watch (Slice 563)

Fix built by Slice 571, first in dino-v1.138.2 (published 2026-12-10T09:56Z). Re-read 2026-12-13 (`node tools/crashes/report.mjs -App dino -Since 2026-12-10`): Android store `unclean_exit` rows of version >= 1.138.2: still only the 2 on 1.139.1 (2026-12-12T08:25Z and 23:12Z), both "UserRequested ... [FORCE STOP]", log tails do not end in `close_question:confirm`; the one new row today is 1.136.0 (old build). Zero Close-question cases (three days). Judge by the saved log tail, not the report's "last page" field (Slice 563 item 1). Re-read about 2026-12-17; any Android row >= 1.138.2 whose log tail ends in `close_question:confirm` gets a new slice.

## Watch (Slice 571 item 3, rest)

Ships in dino-v1.138.2+ (newest tag dino-v1.139.5). Re-read 2026-12-13 (`node tools/crashes/pull-crashes.mjs --app dino --from 2026-11-20 --to 2026-12-13 --channel store --kind unclean_exit` and `--kind unclean_followup`): 44 `unclean_exit` (Android 41, iOS 3, all iOS 1.136.5), 0 `unclean_followup`; the 2 new rows are Android 1.139.1 (force-stop, see Slice 563) and 1.136.0 (old build), none a Close case on 1.137.9+. iOS reports on 1.138.3 and 1.138.4 exist only on the `testflight` channel (hang, signal 9, dyld signal 6 at launch 2026-12-11T12:05Z: test builds, not store). Re-read about 2026-12-17; an iOS store `unclean_followup` naming memory limit, watchdog, bad access or abnormal gets a fix slice; an Android report on 1.137.9+ with a reason other than the Close case gets a slice. Detail: [2026-12-10-plan-cleanup-detail.md](2026-12-10-plan-cleanup-detail.md#slice-571-item-3-rest); (Slice 571: docs/plan/slices/571-dino-ios-foreground-deaths-no-stack.md)

## Watch (Slice 571 item 4)

Unchanged; re-read 2026-12-13 (10 days of `app_opened`): 1.138.x about 26 (1.138.0.0 14, 1.138.3 6, 1.138.2 3, 1.138.5 3), 1.139.x about 14, still far below ~100 on any single new build; 1.136.5 109 and 1.136.0 75 are the old baselines. Re-read about 2026-12-19 with `SELECT blob6,SUM(_sample_interval*double1) FROM dino_usage WHERE blob1='app_opened' GROUP BY blob6`; at ~100 on 1.138.x write both rates in Slice 571's file. Query note: [2026-12-10-plan-cleanup-detail.md](2026-12-10-plan-cleanup-detail.md#slice-571-item-4).

## Watch (Slice 590)

The fix (PR #1816) is in dino-v1.138.4+; unfired. The iOS adoption IS readable from `dino_usage` (no ASC script needed): read 2026-12-13, `SELECT blob6,SUM(_sample_interval*double1) FROM dino_usage WHERE blob7='ios' AND timestamp > NOW() - INTERVAL '7' DAY GROUP BY blob6` shows iOS versions up to 1.138.3 (79 events) and none >= 1.138.4, so no iOS user runs the fix yet. `fallback` rows with `blob9 LIKE 'store:prices_missing%'` in the last 7 days: iOS 1.136.5 27, 1.136.13 1, 1.137.3 1; Android 1.136.0 11, 1.138.3 5, 1.138.5 3. Due once an iOS row with blob6 >= 1.138.4 appears: read the rate of `store:prices_missing` and `store:billing_error` for those iOS versions (`analytics-query`) plus the `products response` trace lines in Ninjalog for Saudi Arabia; baseline 86 `prices_missing` rows in 81 sessions, 5 `billing_error` in 3 (read 2026-12-09); write the rate in docs/plan/slices/590-dino-ios-store-prices-missing.md.

## Watch (Slice 564)

Unchanged, not yet due (read 2026-12-10, re-read due about 2026-12-17). Re-read 2026-12-13 (10 days, `blob1='fallback' AND blob9 LIKE 'premade_audio:text_mismatch%'`): rows only for 1.136.0 android 29, 1.136.5 ios 34, 1.137.2 android 5; none for >= 1.137.3. `book_listened` exists on >= 1.137.3 (1.137.8 17, 1.138.2 5, 1.138.3 4, 1.139.2 1) but book ids are hashed, so it is still not shown that the four books were played there. On 2026-12-17: still no rows for >= 1.137.3 while `book_listened` shows plays there: remove this line; rows for them: reopen the pack. Query and books: [2026-12-10-plan-cleanup-detail.md](2026-12-10-plan-cleanup-detail.md#slice-564).

## Watch: 30 behaviours only real use shows

(analytics, fallback events, crash store, problem reports), list in docs/plan/notes/2026-11-08-unverified-triage.md section "Watched in production data instead". Read 2026-12-13: fallback events last 3 days (production `dino_usage`, blob1='fallback'): `store:prices_missing` 26 rows iOS 1.136.5 + 11 Android 1.136.0 + 5 Android 1.138.3 + 3 Android 1.138.5, `store:update_check_failed` 14 iOS 1.136.5 and 8 Android 1.136.0, `store:store_unreachable` 11 iOS 1.136.5 and 11 Android 1.138.2, `premade_audio:text_mismatch` 17 Android 1.136.0 and 13 iOS 1.136.5, `store:store_failed` 6 Windows 1.138.0.0; `node tools/crashes/report.mjs -App dino -Since 2026-12-10`: 8 own reports (hang 1, native 2, unclean_exit 5), 12 Apple crashes, 0 Play, nothing new beyond known; no new single-behaviour spike read. Re-read with the SQL API (`tools/usage-sessions/usage-sessions-lib.mjs` readToken; use COUNT(DISTINCT ...), `uniq` is not supported there) and the crash report command; a bug report or fallback spike about one behaviour becomes a fix slice.

## Watch: first real trial start

Unfired; read live 2026-12-13 14:xxZ: `dino_usage` last 30 days has 0 rows with `trial_started` in any blob; the only `store` row is `ios.subscribed.code` 2026-12-11 14:46Z; 3 Windows `purchase` rows `sub_yearly.shown.trial / started.trial / sub_monthly.cancelled.trial` all at 2026-12-05 09:53:00 from 1.137.2.0, a single probe-like batch, not a store trial start; newest tag dino-v1.139.5. Read `dino_usage` for detail `ios.trial_started.trial` / `android.trial_started.trial` (SQL: `SELECT blob9, blob7, blob6, COUNT() FROM dino_usage WHERE blob1='store' AND blob9 LIKE '%trial%' GROUP BY blob9, blob7, blob6`) plus Apple's SUBSCRIPTION_EVENT report for that day; when it fires, settle the Apple/Google trial-conversion heuristics and review follow-ups 1-5 and skipped #5/#6 of Slice 458 against the real rows (own slice if code changes).

## Watch (Slice 461)

Read 2026-12-13, fired, small sample: `onboarding_done` is not an event name, `intro_ended` is the end of the intro. First-launch sessions on >= 1.138.0 with `intro_ended` since 2026-12-09: only 4 of 20 (the other 16 are 1.136.x); 4 of 4 opened a book within 120 s (2-6 s, origin shelf, 3 by `shelf:play`), 1 of 4 reached `corner_store`, 0 left after it (baseline 15 of 21 and 5 of 9). Result written in docs/plan/slices/461-dino-after-onboarding-next-book-and-store.md. Re-read once 15 or more such sessions exist (`SELECT COUNT(DISTINCT blob16) FROM dino_usage WHERE blob1='intro_ended' AND blob18='first' AND blob6 >= '1.138'` is not valid on strings, so filter versions in the script); then replace this line with the final share, or drop it if the share is at or above the baseline.

## Watch (Slice 574 item 3)

Code in dino-v1.138.2+; read live 2026-12-13: `dino_usage` blob1='store' in 30 days is one row (iOS `ios.subscribed.code`, 2026-12-11), no Windows row. Unfired; `node tools/dino/partner-center-read.mjs` cannot run here (env missing; `TotalCount` was 0 on 2026-12-10). After the first paid Windows subscription: query dino_usage blob1='store' blob7='windows', compare with Partner Center, write the result and row delay in docs/plan/slices/574-dino-windows-subscription-counts-partner-center.md. Detail: [2026-12-10-plan-cleanup-detail.md](2026-12-10-plan-cleanup-detail.md#slice-574-item-3).

## Watch (Slice 479 A1/B1)

Read live 2026-12-13: `dino_usage` blob7='sonos' last 30 days has `book_listened` 61 rows (old, 2026-11-26), `sonos_link` 1 row (app version 99.0.0 probe, `confirm_refused`, 2026-12-12 07:18Z), `sonos_fault` 1 row (`Client.AuthTokenExpired:getMetadata`, 2026-12-12 08:20Z); nothing newer, so no real Sonos link yet. The fault one hour after the 99.0.0 probe row is treated as part of the probe; it becomes a slice only if it repeats after the owner's real link. Unfired. When the owner adds Dino Reader in the Sonos app on their home (S21 with logcat for uk.sirous.dinoreader), read `dino_usage` rows platform `sonos` (events `sonos_link`, `sonos_fault`) and `adb shell pm get-app-links uk.sirous.dinoreader`; `sonos_link app_link` with no `confirm_ok`, or `Client.AuthTokenExpired` faults with no `app_link`, gets a new slice with the logcat; `confirm_ok` ticks the matching `unverified.md` lines. Detail: [2026-12-12-outstanding-watch-detail.md](2026-12-12-outstanding-watch-detail.md#slice-479).

## Watch (Slice 572)

The fix is in dino-v1.139.4 (PRs #1969 a1be87e, #1972 79a3892; newest tag dino-v1.139.5). Read 2026-12-13 15:00Z: rows now exist for 1.139.5 but only one device (53 rows, 13:20-13:21Z; one `read_voice` premade, no `premade_audio:*` fallback; none at all for 1.139.4), too few to judge, so still unfired. When 1.139.5 or later has real reads, run `SELECT blob6,blob9,SUM(_sample_interval) FROM dino_usage WHERE blob1='fallback' AND blob9 LIKE 'premade_audio%' AND timestamp > NOW() - INTERVAL '30' DAY GROUP BY blob6,blob9` (token `CF_ANALYTICS_READ_TOKEN` in D:\secrets\readthestupidtext\secrets.env, account 985d711340bd2cf7bf5d71f04a7e84c9) plus `read_voice` counts per version, and write the numbers beside 1.136.5's in docs/plan/slices/572-dino-premade-audio-fallbacks-in-production.md. Baseline re-read today (30 days): 1.136.5 text_mismatch 42, no_pack 11, pack_failed 2 (the plan's text_mismatch 28 was a smaller window); 1.136.0 text_mismatch 47, no_pack 25, pack_failed 8; 1.137.2 text_mismatch 5.

## Watch (Slice 570, dino-store.yml publish-store)

Four earlier runs failed, both causes fixed; every later run is green (newest 49068310144, 2026-12-13T04:46Z, "19 built: 1 uploaded, 18 up to date"), but the purge path (`deletePaidPublicFiles`) did not run in it either (no "public files" line): still unproven. Check: after a run that deletes public files, `gh run view <id> --log | grep -i "public files"` shows no "could not be deleted or purged". Detail: [2026-12-10-plan-cleanup-detail.md](2026-12-10-plan-cleanup-detail.md#slice-570-dino-storeyml-publish-store-four-failed-runs); ([slice](../slices/570-dino-edge-cache-book-downloads.md))

## Test row in the production `campaigns` index (2026-12-13)

One `other` row (slug `plancheck-g10-2612`, written 2026-12-13T14:58:24Z by a plan-cleanup check of Slice 627 item 16) is in the production Ninjalog `campaigns` index; leave it out of counts.
