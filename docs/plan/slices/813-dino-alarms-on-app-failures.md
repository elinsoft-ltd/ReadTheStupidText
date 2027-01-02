### Slice 813 — Dino: an alarm when people get no sound, a fallback or a crash
**Product:** Dino

*Built 2027-01-01, merged as PR #3020 (6079772f5). The crash row is live only after the next Worker deploy.*

**Untried:** how a Ninjalog alert reaches the owner (where the three existing `api-health` alerts are delivered, and whether they arrive on the phone), and whether an alert can compare one hour with a usual level

**Analytics:** none: no new app event; alarms read events the apps already send, and crash reports gain one server row with no personal data.

**Touches:** `docs/analytics/ninjalog-queries.md` (over 20 lines), `worker/crashes.ts` (under 20 lines), `worker/crashes.test.mjs` (under 20 lines), `worker/index.ts` (under 20 lines), `worker/CLAUDE.md` (under 20 lines)

#### The owner's words (2027-01-01)

- "The audios were being published, so we failed in teh production with actual users. ... there should be a ... alarm if people are getting no audio error or any type of unexpected errors like this! why ... I dont see them in my alarms?"
- "anything that fails should end up with a warning or metric in my telemetry so I can trace it"
- On the plan for it (alarms read the apps' error events and reach the phone when unexpected errors pass a limit; the first work item reads what each app sends today): "yes. ok with me."

#### Read on 2027-01-01 (origin/main 0194f3f2c)

- **Why there is no alarm today.** The only alerts are for the server, on the Ninjalog dashboard `api-health`: `api-server-5xx-24h`, `api-list-p95-24h`, `book-sync-quiet-3h` (`docs/analytics/ninjalog-queries.md`, Slice 786 part D). None reads an app event. Where they are delivered cannot be told from the repo.
- **The apps already send what is needed.** `audio_pack_download` with `failed:<reason>`; `read_voice` with `device:no_pack`, `pack_failed`, `text_mismatch`, `clip_missing`, `newer_app`, `delisted`; `fallback` with `<area>:<reason>` from closed lists (`src/Shared/Sirous.Reading.Application/Usage/FallbackKind.cs`), including `premade_audio:*` and `preview_no_sound_*` (`docs/analytics/events.md`). Every production count is also posted to Ninjalog (`worker/ninjalog.ts`, Slice 419).
- **Crashes are not in reach of an alert.** They are posted to `POST /api/crash` and kept in R2 (`worker/crashes.ts`), read by hand with `tools/crashes/report.mjs`.
- **The incident** is Slice 801: a German phone on 1.150.18 got silent German books, because new audio packs were hidden from older reader versions. The events above were sent; nothing watched them.

#### Decisions (by the planning session)

1. Alarms are Ninjalog alerts beside the three that exist, not a new service.
2. They count only real production use: `build=release`, as the existing alerts do.
3. Each alarm is split by app version and platform in its query, so an alarm says which version is hurt.
4. A crash report writes one row to Ninjalog (app, platform, version, kind from a closed list; no message text, no stack, no id), so crashes can be counted by an alert. The whole report stays in R2 as today.
5. Limits start from the last 30 days of real numbers, read in work item 1, and are written beside each alert with the date.
6. Android, iOS and Windows are all covered by the same alerts, because all send the same events.

#### Item 1 results (read live from Ninjalog and Analytics Engine, 2027-01-01 22:37-22:50 UTC)

**(a) Delivery.** Six alerts exist, not three: also `api-errors-24h`, `api-timeouts-24h` and `dino-fallbacks-spike-over-20-in-the-window` (any fallback, over 20 in one hour). All go to the root's default group: an email to every member, and Telegram only when a chat is paired. Every firing in the delivery history says "email, accepted for 1 recipient"; none names Telegram or a webhook. So email works as far as the mail server; whether the phone shows it is item 4.

**(b) Numbers, 30 days.** `dino_usage` rows carry no `build` field, so the real-use filter is `version!=99.0.0 version!=1.199.0`, as the existing app-event alerts use (this is how decision 2 is met). `app_crashes` rows are production only by how they are written.

| What | 30 days | Worst day |
|---|---|---|
| No sound: `fallback premade_audio:*` (text_mismatch 81, no_pack 71, clip_missing 14, pack_failed 8, clip_unplayable 1); no `read_voice device:*` and no `preview_no_sound*` row at all | 175 | 24 events in 8 sessions (2026-12-31); before it 19 in 7 (12-13), 12 in 6 (12-11); none over 3 sessions 12-14 to 12-30 |
| Slice 801's incident alone: `premade_audio:no_pack`, 1.150.18, Android, Germany | 19 | 18 events in 5 sessions (2026-12-31) |
| Audio pack download failed: network 17, storage 1 (1636 started, 1584 done) | 18 | 3 (12-06, 12-15) |
| Other fallbacks that no server alert covers, without the three noisy ones below | about 70 | 7 (12-08, 12-23); most are `store:billing_error` (44) |
| The noisy ones: `config:config_cached` 153, `store:prices_missing*` 171, `store:store_no_network` 77 | 401 | 34 on a calendar day (12-11); 54 in a sliding 24 hours (01-01) |
| Crashes, store builds: `unclean_exit` 51, `native` 1 | 52 | 6 (12-16); `native` 1 (12-11) |

Backtest over the last 7 days (the longest Ninjalog allows), 24 hour window: no sound in more than 4 sessions opens one episode, on 2026-12-31, peak 8, and nothing else; more than 9 events opens the same one. Sessions is the better count: one phone repeating the same page cannot set it off.

**(c) Usual level.** An alert compares one number over its own window with a fixed limit. Its trigger takes no split and no comparison with an earlier window. So "above its usual level" is a fixed limit over the 30 day maximum, and decision 3's split by version and platform is the query the alert opens (its `display_query`), not the trigger.

**Limits chosen (2027-01-01), all over 24 hours:**

| Alert | Fires when |
|---|---|
| `dino-no-sound-24h` | more than 4 sessions |
| `dino-audio-pack-failed-24h` | more than 3 failed downloads |
| `dino-other-fallbacks-24h` | more than 7 other fallbacks (not no-sound, not the ones `api-errors-24h` and `api-timeouts-24h` watch, not the noisy ones) |
| `dino-noisy-fallbacks-24h` | more than 60 of the noisy ones together (phones offline, prices the store did not give), so no fallback is left unwatched |
| `dino-crashes-24h` | any crash, freeze or memory kill (every kind but `unclean_exit` and its iOS follow-up `unclean_followup`) |
| `dino-unclean-exits-24h` | more than 8 (a sliding window can hold parts of two days of up to 6) |

**The crash row (decision 4), settled before building.** Index `app_crashes`, one row per report kept in R2, with `app`, `platform`, `version`, `kind` and the receive time, nothing else. Only for Dino (Read The Stupid Text is dropped) and only for `channel=store`: TestFlight is not production. No row for a `user_report`, which is a person writing in, not a crash. Same switch and token as the other rows (`NINJALOG_ENABLED`, `NINJALOG_TOKEN`), posted after the answer through `ctx.waitUntil`, never throwing. A Debug build never gets one: its version is unstamped or a test version and the report is dropped before it is kept.

#### Work

- [x] **1.** Probe, results written here before the rest: (a) where the three existing alerts are delivered and whether one reaches the owner's phone, shown by making `book-sync-quiet-3h` fire in a test window or by its delivery history; (b) the last 30 days, per day and per app version, of each event in *Read* above, from Ninjalog with `build=release`; (c) whether an alert can compare with a usual level or only with a fixed number.
- [x] **2.** `worker/crashes.ts` and `worker/ninjalog.ts`: the crash row of decision 4, after the answer, never throwing, production only. Tests in `worker/crashes.test.mjs`: the row's fields, nothing else in it, none for a Debug build.
- [x] **3.** The alerts, saved to the dashboard the way Slice 786 part D did (fetch, add, send all back): no sound (`read_voice` failures and `fallback premade_audio:*` together), audio pack download failed, any other fallback above its usual level, crashes. Each with the limit from item 1.
- [x] **4.** Delivery to the phone, by the way item 1 showed to work; if none reaches the phone today, the alert's delivery is set to one that does and proven by one test alert the owner's phone shows.
- [x] **5.** `docs/analytics/ninjalog-queries.md` and `worker/CLAUDE.md`: each alert with its query, limit, date and what to do when it fires.

#### Built, item 2

`handleCrash` takes an optional last argument `ctx` (`{ waitUntil }`); after a report is kept it calls `sendCrashRow` (`worker/crashes.ts`), which posts one row to the Ninjalog index `app_crashes` (constant `NINJALOG_CRASH_INDEX`) through `postDocumentToIndex`, with `app`, `platform`, `version`, `kind` and the receive time only. Only for app `dino`, channel `store`, kind not `user_report`; dropped reports, refused reports and failed keeps return before it; switch off, no token or no `ctx` send nothing; it never throws. `serveCrash` in `worker/index.ts` passes `ctx`. `CrashesEnv` now extends `NinjalogEnv`. Tests in `worker/crashes.test.mjs` (37 pass; `npm run typecheck` clean). `worker/ninjalog.ts` needed no change.

#### Built, items 3 to 5 (2027-01-01, read back live)

- **Item 3.** The six alerts of the table above are saved in Ninjalog, enabled, 24 hour window, default group, none firing when saved. The dashboard `api-health` has nine new widgets from row 79 down. The fallback kinds that `api-errors-24h` and `api-timeouts-24h` already watch stay with them.
- **Item 4.** A test alert opened at 22:48:18 UTC and the owner's phone (S21) held it as a Gmail notification posted at 22:48:19. Whether it made a sound or a pop-up was not checked. The test alert is deleted.
- **Item 5.** `docs/analytics/ninjalog-queries.md`, *App alarms (Slice 813)*, and `worker/CLAUDE.md`.
- **Not live at the merge:** the crash row needs a Worker deploy. Workers Builds skips a merge marked `[skip ci]`, so the two crash alerts read an empty index until the next merge without that marker.
- **Seen on the way:** `store:prices_missing:none` is rising, 39 in 30 days, most of them in the last 3 days (iOS in the US 21, Android in Germany 7).
- **Seen on the way:** three older server alerts were firing at 2027-01-01 22:52Z: `api-errors-24h`, `api-timeouts-24h` and `api-server-5xx-24h` (the last is Slice 816).

#### Small review findings (not fixed)

- 1 line, moved to docs/plan/small-findings.md

## Review

Findings file: `D:/ReadTheStupidText-worktrees/reviews/s813-high.md`. After the review: 1 and 2 are met in the live alert's query, 3 and 4 are written in `ninjalog-queries.md`, 5 is done; 6 stays open, accepted as small.

Item 2, review 1 (high, `/root/reviews/s813-high.md`): Important findings: 0. Small findings, not fixed:

1. `unclean_followup` (iOS) also gets a row, so `dino-crashes-24h` ("every kind but `unclean_exit`") would count one iOS death twice; item 3's query leaves `unclean_followup` out too, or the wording changes.
2. "`app_crashes` rows are production only by how they are written" (item 1 results) is too strong: the only version gate is `isUnstampedVersion`, so a test build with another version (for example 1.199.0) sending channel `store` would get a row. Item 3's query adds the same `version!=1.199.0` filter as the other alerts.
3. Nothing authenticates a sender, so a made-up report can add a row (up to 10 a minute per IP). Item 3's limits stay above what one sender can reach, or this is documented.
4. A report retried after a lost 204 makes a second row (already true of R2). Accepted; to document in item 5.
5. The Touches line still names `worker/ninjalog.ts`, which item 2 did not change; `worker/CLAUDE.md` does not yet describe the `app_crashes` index (item 5).
6. No test for `unclean_followup`, a throwing `waitUntil`, or a send that never answers.

**Verification:** a read of the live dashboard lists the new alerts; one test alert arrives on the phone; the numbers of Slice 801's days (from item 1b) are run through the no-sound alert's query and shown to pass its limit.
