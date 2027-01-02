# Dino usage in Ninjalog: session timeline, new-user funnel, where users stop (Slice 419)

**Status: every query below was run in the project's Search on 2026-11-19 and parses** (no rows yet: forwarding went live with the deploy of 21f4925a). The Worker forwards every production `dino_usage` count to Ninjalog (project `ashkan-sirous/dino-book-reader`, index `dino_usage`); no old data is copied (owner, 2026-11-19). Search: https://app.ninjalog.dev/t/ashkan-sirous/dino-book-reader/- . Still unconfirmed until the first live rows: which document field Ninjalog uses as the event time (the Worker sends ISO-8601 `timestamp`, the batch receive time).

Fields are the named ones of `worker/events.ts` (`name`, `detail`, `book`, `language`, `source`, `version`, `platform`, `day`, `session`, `seq`, `sinceLaunch`, `count`, `deviceCount`, `seconds`, `uiLang`, `installAge`, `launchNo`, `screen`, `country`, `os`, `form`, `arch`, `cores`, `ram`, `sampleRate`, `sampleInterval`). A field a count did not carry is absent. There is no install or device id (Decision 140): a funnel is per launch (`session`).

Engine rules learned on 2026-11-19 (the query language is a Splunk subset, reference at https://app.ninjalog.dev/docs):

- `sort` orders an aggregation's rows only; raw events cannot be sorted, so a timeline is a `stats ... by seq` table.
- `count(eval(...))` works only in the first aggregation; after a `stats`, `eval` a 0/1 column and `sum` it.
- `eventstats` works on events (before a `stats`), not after one.
- `timechart` picks its own bucket (`span=` is automatic only).
- There is no `last()` for text fields: the last event of a session is the row whose `seq` equals the session's `max(seq)`.
- An error shows as one red line under the query box (for example ``unknown command `x` ``).

Test rows are not sent (the Worker forwards only what it wrote to `dino_usage`), but `dino_usage` holds Play testing-track builds too; the last query lists versions so they can be kept apart. **Every query of `index=dino_usage` also takes `version!=99.0.0`** (Slice 639): that is the version emulator, phone and iOS simulator test builds are stamped with, and rows they wrote before the Worker dropped them are still there.

## Session timeline

```
index=dino_usage session=<32 hex> | stats values(sinceLaunch) as sinceLaunch, values(name) as name, values(screen) as screen, values(detail) as detail, values(book) as book, values(language) as language by seq | sort seq
```

## New-user funnel (first launches)

One row per first-launch session with what it reached, then totals by platform (add `version` to both `by` lists to split by version):

```
index=dino_usage installAge=first platform!=sonos platform!=alexa
| stats count(eval(name="intro_ended")) as onb, count(eval(name="book_opened")) as bo, count(eval(name="read_started")) as rs, count(eval(name="book_listened")) as l30 by session, platform
| eval onboarded=if(onb>0,1,0), book_opened=if(bo>0,1,0), read_started=if(rs>0,1,0), listened_30s=if(l30>0,1,0)
| stats count as sessions, sum(onboarded) as onboarded, sum(book_opened) as book_opened, sum(read_started) as read_started, sum(listened_30s) as listened_30s by platform
```

`book_listened` is sent once a reading has played 30 s. Ninjalog gets every event the Worker wrote, without Analytics Engine's own sampling. The app's own sampling still applies: an event sent at `sampleRate` below 1 stands for `sampleInterval` (= 1 / `sampleRate`) events. While every event has `sampleRate` 1 (check with `index=dino_usage | stats count by sampleRate`), plain counts are exact; otherwise weight with `sum(sampleInterval)`. The speaker platforms (`sonos`, `alexa`) are left out of the new-user queries and widgets (they have no first launch and their `seconds` is an estimate; the Slice 288 rule).

## Where first sessions stopped

The screen and event of each first-launch session's last count:

```
index=dino_usage installAge=first platform!=sonos platform!=alexa | eventstats max(seq) as lastseq by session | where seq == lastseq | stats count by screen, name
```

## Likely the same phone

There is no id, so this is a guess, never stored: sessions with equal platform, version, country, os, form, cores and ram. Whether they were minutes apart is read from each session's timeline (`timestamp` is the batch receive time):

```
index=dino_usage platform!=sonos platform!=alexa | stats count as events by session, day, platform, version, country, os, form, cores, ram | stats count as sessions, values(session) as session_ids by day, platform, version, country, os, form, cores, ram | where sessions > 1 | sort -sessions
```

## Churn: listened 30 s or more versus not

`compare` lists the field values and numbers that differ most between the two groups (version, uiLang, screen, detail, os ...); it needs events in both groups:

```
index=dino_usage installAge=first platform!=sonos platform!=alexa | eventstats count(eval(name="book_listened")) as l by session | eval cohort=if(l>0, "listened", "not") | compare by=cohort
```

Fallbacks by reason:

```
index=dino_usage name=fallback | stats count by detail | sort -count
```

Store failures at first run (Slice 460, not run yet: written 2026-11-27 before the release). Builds before Slice 460 send only `store:store_unreachable` or `store:store_failed`; from the Slice 460 build a network failure is one of `store_timeout`, `store_no_network`, `store_dns`, `store_tls`, `store_http_5xx`, `store_http_4xx`, and the others are `store_not_associated`, `store_no_window`, `store_settle_timeout` (`store_failed` stays "other"; from this build a purchase read that fails with no named cause, on Windows, Android and iOS alike, is also `store_failed` where older builds sent `store_unreachable`). So a drop in `store_unreachable` alone proves nothing: count every `store:` detail, and split by version:

```
index=dino_usage name=fallback detail=store:* screen=first_run | stats dc(session) by platform, version, detail
```

## Play testers (versions kept apart)

Play's open and closed testing tracks post to `dino_usage` like production (only TestFlight has its own dataset). List the versions, read the testing-track ones from the Play Console tracks (1.129.0 on 2026-11-19), and add `version!=1.129.*` to the funnel to leave them out:

```
index=dino_usage platform=android | stats count as events, count(eval(installAge="first")) as first_launches by version | sort version
```

## Event flow and journeys (spans, Slice 421)

Each Dino session is also one trace in index `dino_spans` (trace id = the session, span = one count, parent = the previous `seq`). Run these in Ninjalog Search once spans arrive. A lost event cuts the chain, so paths after a gap start a new branch. Every query of `index=dino_spans` also takes `version!=99.0.0` (Slice 639): old test-build spans are still there.

Event flow (step to step):

```
index=dino_spans version!=99.0.0 | spantree | stats count by parent.name, span.name | sort -count
```

Where sessions end:

```
index=dino_spans version!=99.0.0 | spantree | where child_count=0 | stats count by span.name | sort -count
```

Screens a session visited (the screen spans only, one row per session; this is the set of screens, not their order, because `values()` returns distinct sorted values; the order is the waterfall below or `span.path` from `spantree`):

```
index=dino_spans version!=99.0.0 name=screen | stats values(span.name) by trace_id
```

One session as a waterfall (replace `<session>` with the 32-character session id):

```
trace_id=<session> | spantree | sort start_ns
```

## Dashboard widgets

**Forced update (Slice 430):** https://app.ninjalog.dev/t/ashkan-sirous/dino-book-reader/-/d/forced-update (template
`docs/analytics/ninjalog-forced-update.template.json`, same script). The app itself decides it is below the remote
config's `minVersion` and shows the "please update" page, counted as `screen=update`; the button press is `name=tap
detail="update:update"`. Grouped by platform: sessions that saw the page, presses, both per version, launches by version
per platform (old versions should shrink as the new one grows) and launches per version over the last 24 hours. Builds
older than the screen counts (1.118.0, 1.123.3 seen) send no `screen`, so they show only as an old version in the launch
charts. No id links a press to the next launch on the new version.

**One dashboard per platform (Slice 429).** Ninjalog dashboards have no filters (the format has widgets and a time range
only, read 2026-11-22), so the platform filter is the dashboard you open; in a platform dashboard the first-launch, funnel, launch and device
charts are split by app version (listening seconds, where-stopped, fallbacks and the span tables are not):

- All platforms (split by platform): https://app.ninjalog.dev/t/ashkan-sirous/dino-book-reader/-/d/new-users
- Android: https://app.ninjalog.dev/t/ashkan-sirous/dino-book-reader/-/d/new-users-android
- iOS: https://app.ninjalog.dev/t/ashkan-sirous/dino-book-reader/-/d/new-users-ios
- Windows: https://app.ninjalog.dev/t/ashkan-sirous/dino-book-reader/-/d/new-users-windows

A table row's key links to Search narrowed to it (one version, say). Edit only
`docs/analytics/ninjalog-dashboard.template.json` (tokens `{{app}}`, `{{any}}`, `{{split}}`) and run
`node tools/dino/ninjalog-dashboards.mjs --upload` with `NINJALOG_MCP_TOKEN` set (from
`D:\secrets\dinoreader\secrets.env`): it rewrites `docs/analytics/ninjalog-dashboards/`, runs every widget query and
saves nothing if one fails, then replaces the four dashboards by slug; `tools/dino/ninjalog-dashboards.test.mjs` fails when they are out of date. The device and app
widgets count `app_opened` events (launches, not people: there is no id) by `version`, `os`, `form`, `arch`, `ram`,
`cores`, `uiLang` and `country`.

The "New users" dashboards use:

```
index=dino_usage installAge=first name=app_opened platform!=sonos platform!=alexa | timechart count by platform
index=dino_usage name IN (read_paused, read_stopped) seconds>=0 platform!=sonos platform!=alexa | timechart sum(seconds) as seconds
index=dino_usage name=fallback | timechart count by detail
```

plus the funnel and where-stopped queries above, and the "Event flow" and "Where sessions end" tables (the span queries above). Seconds are whole seconds of audio heard since the previous paused/stopped row of that reading; a Sonos or Alexa `book_listened` row holds an estimated track length, so those platforms stay out.

## Campaign short links (Slice 508)

Index `campaigns` (a `test-` campaign goes to `campaigns_test` instead, so a live check never counts as an ad). One document per real hit, posted by the Worker after the 302 (`worker/campaign-links.ts`); fields `campaign` (the slug, or `other`), `channel`, `audience`, `lang`, `month`, `n`, `target`, `purpose` (`product` or `career`), `medium` (`qr` or `link`), `country`, `device` (`mobile`, `desktop`, `other`). No IP, cookie or user-agent string. Link-preview robots and HEAD requests are never counted. The list of ads is `docs/marketing/campaigns.md` in the private marketing repo (`D:\DinoMarketing`, Slice 694); the dashboard is `docs/analytics/ninjalog-dashboards/campaigns.json` (slug `campaigns`, hand-written, not made by `tools/dino/ninjalog-dashboards.mjs`).

```
index=campaigns | timechart count by campaign
index=campaigns | stats count by channel | sort -count
index=campaigns | stats count by audience | sort -count
index=campaigns | stats count by lang | sort -count
index=campaigns | stats count by purpose | sort -count
index=campaigns | stats count by medium | sort -count
index=campaigns | stats count by campaign, target | sort -count | head 20
index=campaigns | stats count by country | sort -count | head 20
```

Career (LinkedIn) rows are one filter value: add `purpose=career` to any query. Test links: `index=campaigns_test | stats count by campaign, target, medium, country, device`.

## Installs per campaign (Slice 756)

`installCampaign` is on every count of an install whose source is known: a campaign name of our short links (the same text as `campaign` in index `campaigns`), or `google-ads`, `apple-ads`, `organic`, `other`, `unavailable`. It is absent for builds before Slice 756, for iOS until part B, for Windows and the speakers, and for the first counts of an install. `install_source` (detail = the same value) is sent once per install, so it is the count of installs. The other steps are counts of events, not people: one install that finishes three books adds three. An install made before the update that brought this also sends one `install_source`, so the first weeks after that release hold older installs too. The owner's phones are left out with the same `where NOT (...)` as the `dino-marketing` dashboard. Dashboard: `docs/analytics/ninjalog-dashboards/ads.json` (slug `ads`, hand-written, not made by `tools/dino/ninjalog-dashboards.mjs`). A tap and an install meet only by the campaign name; nothing links one tap to one install.

```
index=campaigns purpose=product | stats count as taps by campaign, target | sort -taps | head 50
index=dino_usage version!=99.0.0 name=install_source | where NOT (country="GB" AND platform="android" AND form="phone" AND ram="8+" AND (os="17" OR os="15")) | stats count as installs by detail | sort -installs
index=dino_usage version!=99.0.0 installCampaign=* | where NOT (country="GB" AND platform="android" AND form="phone" AND ram="8+" AND (os="17" OR os="15")) | stats count(eval(name="install_source")) as installs, count(eval(name="intro_ended" AND detail="finished")) as setup_finished, count(eval(name="book_finished")) as books_finished, count(eval(name="purchase" AND like(detail,"sub_%.bought.trial"))) as trials, count(eval(name="purchase" AND (like(detail,"sub_%.bought.paid") OR detail="book.bought"))) as purchases by installCampaign | sort -installs
```

(All three ran on 2026-12-26; the last two had no rows yet, because no released build sends the field.)

## Test-looking sessions (Slice 462)

What still counts as a real user although it may be a test: first sessions under 2 s and sessions with 10 or more cancelled downloads (the two criteria the queries apply; version strings that look unreleased are not measured, so the number does not include them). The Worker and the app cannot tell these from people, so they are read here, never dropped. Run over 7 days after a release; the share of first sessions (`installAge=first`) that look like tests should stay under 5%. Cancels are `wait_cancelled` plus `audio_pack_download` with `detail=cancelled`.

```
index=dino_usage installAge=first platform!=sonos platform!=alexa | stats dc(session) by country, version
index=dino_usage installAge=first platform!=sonos platform!=alexa | stats max(sinceLaunch) as seconds, count(eval(name="wait_cancelled" OR (name="audio_pack_download" AND detail="cancelled"))) as cancels by session, platform, version | where cancels >= 10 OR NOT seconds>=2
index=dino_usage installAge=first platform!=sonos platform!=alexa | stats max(sinceLaunch) as seconds, count(eval(name="wait_cancelled" OR (name="audio_pack_download" AND detail="cancelled"))) as cancels by session, platform, version | eval test=if(cancels>=10,1,if(seconds>=2,0,1)) | stats count as sessions, sum(test) as testlike | eval pct=100*testlike/sessions
```

One denominator for all three queries and for the 38% baseline: first sessions seen in any event (not only those that logged `app_opened`), phones and desktops only (Sonos and Alexa out). A first session with no `sinceLaunch` (null `seconds`) counts as test-like (`NOT seconds>=2`; Ninjalog has no `isnull`). The third query gives the percentage (`pct`) of those sessions that look like tests. (Parsed and run on 2026-11-27; a 7-day window needs the data of a released build.) Builds from the release that ships Slice 462 skip Android Test Harness Mode devices (Firebase Test Lab has been skipped since Slice 167); the effect is unproven until the next window's count of sessions with 10 or more cancels. A group that still appears is a gap to write up, not data to subtract by hand.

## New-books pop-up (Slice 724 part E)

Three searches, also the last tiles of every `new-users*` dashboard. The pop-up sends no `screen new_books:shown` row: its showing is Slice 712's `new_books_shown` (detail `start` or `notification`, `count` the books in it). A press is `name=tap` with detail `new_books:<control>` (`book`, `more`, `main`, `back`). The origin `new_books` is only on `book_page_opened`'s detail.

```
index=dino_usage version!=99.0.0 name=new_books_shown | timechart count by detail
index=dino_usage version!=99.0.0 name=tap detail=new_books:* | stats count by detail | sort -count
index=dino_usage version!=99.0.0 name=book_page_opened detail=new_books | timechart count
```

## The server's own times and the book update (Slice 786 part C)

Rows arrive since 2026-12-31 09:00 UTC. Two indexes; one row per answered request or per update, never a book id, IP or user-agent text.

**`api_requests`**: one row per answered `/api/` request of the Dino site (and Sonos, Alexa). Fields, each from a closed list: `route` (`stories`, `cover`, `inside`, `download`, `audio`, `listen`, `preview`, `preview_audio`, `print_access`, `subscription`, `windows_ticket`, `purchase_test`, `sync`, `app_config`, `sonos`, `alexa`, `other`), `status` (HTTP status; 499 = the phone hung up before the answer), `ms` (start to the answer's headers), `outcome` (`answered`, `client_gone`), `source` (list route only: `isolate`, `location`, `database`, `file`, `none`), `fault` (Sonos answers that are a SOAP fault only, else no field: the code of `FaultCode`, `Client.NOT_LINKED_RETRY`, `Client.NOT_LINKED_FAILURE`, `Client.AuthTokenExpired`, `Client.ItemNotFound`, `Server.ServiceUnavailable`, `Server.ServiceUnknownError`; no text, no id; Slice 816), `country`, `colo`, `client` (`ios`, `android`, `windows`, `speaker`, `other`), `build` (`release`, `test`, `unknown`), and `sampleRate` (10 on a good cover, which is sent one time in ten: multiply). Always add `build=release` for real customers; `unknown` (older apps, speakers) is read apart and sets off only the server error alert below.

```
index=api_requests build=release route=stories | stats count, perc50(ms) as median, perc95(ms) as p95 by source
```

**`book_sync`**: one row per run of the book update. Fields: `trigger` (`hourly`, `publish`), `result` (`ok`, `unchanged`, `refused`, `failed`), `changed` (books written), `listed` (books listed after the run; absent when the run stopped early), `ms`. A call refused for a wrong key is no update and has no row.

```
index=book_sync | stats count, sum(changed) as changed, max(ms) as slowest by trigger, result
```

The dashboard [`api-health`](https://app.ninjalog.dev/t/ashkan-sirous/dino-book-reader/-/d/api-health) shows both from row 54 down (Slice 786 part D): time by route and by country, lists by `source`, 5xx and hang-ups by route, each for `release` and `unknown` apart, and the last book updates. A save replaces the whole dashboard: fetch it, add to it, send it all back. Its alerts:

- `api-server-5xx-24h`: more than 2 answers of 500 or above in 24 hours, `release` and `unknown`. Slice 816: a Sonos call that answered with a SOAP fault carries `fault`, so the query is `index=api_requests build IN (release, unknown) status>=500 NOT fault=Client.* | stats count | where count > 2`. Left out: every `Client.*` code (`NOT_LINKED_RETRY`, `NOT_LINKED_FAILURE`, `AuthTokenExpired`, `ItemNotFound`), answers the Sonos protocol expects (one connect attempt made 145 of them). Still fires: `Server.ServiceUnavailable` (also any unexpected error in the Sonos call), `Server.ServiceUnknownError`, and every 500 with no `fault` (other routes, a thrown error), because `NOT fault=...` keeps rows without the field (probed live). The saved alert takes this query only after the Worker with the field is live; the slice file records when.
- `api-list-p95-24h`: the list's 95th percentile over 1000 ms in 24 hours, `release` only, from 20 answers up. Hang-ups (499) are left out.
- `book-sync-quiet-3h`: no `ok` or `unchanged` update for 3 hours. It also reads `api_requests` and `dino_usage`, because Ninjalog's help says an alert does not fire on a window with no rows at all.
- `api-errors-24h` and `api-timeouts-24h` are older alerts that stay as they were. `dino-fallbacks-spike-over-20-in-the-window` (more than 20 fallbacks of any kind in 1 hour) is older too, and got the filter under *App alarms* below (Slice 817, saved 2027-01-01).

## Sessions per reader schema, and books that need a newer app (Slice 806 part D)

How many sessions run an app that reads each book format, by platform. Events hold no device number, so this counts sessions, not people. The schema is worked out from the app version: 1 from 1.139.7, 2 from 1.149.11, 3 from 1.152.0, 4 from 1.152.6 (the first app of each is in the store's `reader-schemas/first-apps.json`; `before` is an app older than schema 1). **After a raise of `ReaderSchema.Version`, put its first app in front of the first `if`.** Run on 2027-01-02 over 7 days: it parses and gives rows.

```
index=dino_usage version!=99.0.0 version!=1.199.0 platform!=sonos platform!=alexa
| rex field=version "^(?<major>[0-9]+)[.](?<minor>[0-9]+)[.](?<patch>[0-9]+)"
| eval build=major*1000000+minor*1000+patch
| eval schema=if(build>=1152006, "4", if(build>=1152000, "3", if(build>=1149011, "2", if(build>=1139007, "1", "before"))))
| stats dc(session) as sessions by schema, platform | sort -sessions
```

How many sessions met a book that needs a newer app, where (`detail`: `store_card`, `book_page`, `shelf`), and how many went on to update. No rows before the first app with part D:

```
index=dino_usage version!=99.0.0 version!=1.199.0 name IN (needs_app_update_shown, needs_app_update_tapped) | stats count, dc(session) as sessions by name, detail, platform
```

## App alarms (Slice 813)

Six [alerts](https://app.ninjalog.dev/t/ashkan-sirous/dino-book-reader/-/alerts), saved 2027-01-01, say when people get no sound, a fallback or a crash. Each looks at the last 24 hours and emails the project's default group; on 2027-01-01 a test alert showed on the owner's phone as a Gmail notification seconds after it was saved. In the queries below `V` stands for `version!=99.0.0 version!=1.199.0`: `dino_usage` has no `build` field, so the test versions are left out by number.

| Alert | Fires at | When it fires |
|---|---|---|
| `dino-no-sound-24h` | more than 4 sessions | Books were read with the phone's own voice, or a preview had no sound. See which version and platform, then whether the book audio is on the server. |
| `dino-audio-pack-failed-24h` | more than 3 failed downloads | Read the `detail` after `failed`, then check the pack's files are on the server. |
| `dino-other-fallbacks-24h` | more than 7 | Open the alert's table and look at the biggest `detail`. Meanings: `events.md`, row `fallback`. |
| `dino-noisy-fallbacks-24h` | more than 60 | Kinds seen every day (saved settings used, no network, a store price missing). Only a jump matters. |
| `dino-crashes-24h` | more than 0 | Run `node tools/crashes/report.mjs -App dino` for the stack. |
| `dino-unclean-exits-24h` | more than 8 | The app ended without closing normally. Compare versions before looking for a bug. |

```
index=dino_usage V ((name=read_voice detail="device*") OR (name=fallback detail IN ("premade_audio*", "preview_no_sound*"))) | stats dc(session) as sessions | where sessions > 4

index=dino_usage V name=audio_pack_download detail="failed*" | stats count | where count > 3

index=dino_usage V name=fallback NOT detail IN ("premade_audio*", "preview_no_sound*", store:store_http_5xx, store:store_http_4xx, store:store_unreachable, store:store_failed, store:store_dns, store:store_tls, store:update_check_failed, store:store_timeout, config:config_cached, store:store_no_network, "store:prices_missing*") | stats count | where count > 7

index=dino_usage V name=fallback detail IN (config:config_cached, store:store_no_network, "store:prices_missing*") NOT (detail="store:prices_missing:none" version IN ("1.14*", "1.150.*", "1.151.*", 1.152.0, 1.152.1, 1.152.2, 1.152.3, 1.152.4)) | stats count | where count > 60

index=app_crashes app=dino version!=1.199.0 kind!=unclean_exit kind!=unclean_followup | stats count | where count > 0

index=app_crashes app=dino version!=1.199.0 kind=unclean_exit | stats count | where count > 8
```

Apps before 1.152.5 send `store:prices_missing:none` for books sold only through Dino Plus, although the prices arrived. `dino-noisy-fallbacks-24h` (trigger and display query) and `dino-fallbacks-spike-over-20-in-the-window` leave these rows out. A newer version's row and every other `prices_missing` detail still count. Leave them out of any price query with the same filter. (Slice 817: docs/plan/slices/817-dino-old-apps-false-price-missing-rows-out-of-alarms.md)

The server kinds left out of `dino-other-fallbacks-24h` (`store:store_http_5xx` to `store:store_timeout`) belong to the API alerts above.

**`app_crashes`**: one row per Dino crash report the Worker stored (`worker/crashes.ts`). Fields: `app`, `platform`, `version`, `kind`, and the time. No stack, device or text: those stay in the stored report. Store builds only, and a report the user wrote is no crash, so it has no row. `unclean_followup` (iOS) is a second report about an `unclean_exit` already counted, so neither crash alert counts it. A row is a hint, not proof: a report the phone sends again after a lost answer makes a second row, and the address takes reports without a sign-in (10 a minute per network address), so check the stored reports before acting.

The dashboard `api-health` shows the alerts' numbers from row 79 down: one tile per alert, then crashes, no sound and fallbacks by version. Its tile "App: offline or missing-price fallbacks" and its chart "Apple and Google price errors per day" do not have the Slice 817 filter, so they can show more than the alert counts.

**To change a limit:** fetch the alert (`list_alerts`), edit it, save it whole (`save_alert`). Try the new query on past days first with `test_alert`, which looks back 7 days at most. An alert's query cannot use `by`, `eventstats` or `now()`; the split by version goes in its `display_query`.
