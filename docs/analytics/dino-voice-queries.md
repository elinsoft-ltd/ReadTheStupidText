# Dino: which voice read a book, and how a pack download went (Slice 267)

Dataset `dino_usage` (production; the TestFlight twin is `dino_usage_beta`, never mixed). Columns as in `worker/CLAUDE.md`: `blob1` name, `blob2` book (the 32-hex package id, or `own`), `blob3` language, `blob9` detail, `blob16` session, `double1` sampling weight (count with `SUM(double1)`), `double2` seq. **Every query takes `AND blob6 <> '99.0.0'`** (test builds, Slice 639).

Names and details (the Worker accepts exactly these; `worker/events.ts`, `AudioPackUsage` in `src/Dino/DinoReader.Core/AudioPackUsage.cs`):

- `read_voice`: one per read, about a book. Detail `premade` (every spoken piece had a clip), `partial` (some pieces had a clip and the rest fell back to the device voice; Slice 272's fault read as `premade` before Slice 273), or `device:no_pack` (no pack published or installed for that book and language: an own book, or none yet; not a fault), `device:newer_app` (Slice 801: the store lists a pack only a newer app can read), `device:delisted` (Slice 801: a known store list does not name the book any more; both were `no_pack` on older builds), `device:pack_failed` (a download of that pack failed in this launch), `device:text_mismatch` (the pack is there but its pieces do not line up with the text), `device:clip_missing` (lined up, but no piece had a clip). `blob3` is the language the book was read in. `double3` = pieces read by clips, `double4` = pieces read by the device voice (-1 on builds before Slice 273).
- `fallback` (Slice 273): a feature fell back to something else. Detail `<area>:<reason>`, e.g. `premade_audio:text_mismatch`, `premade_audio:clip_missing`, `premade_audio:pack_failed` (`no_pack` is never sent as a fallback for premade audio: no pack published is normal). A `partial` read's reason is whichever of `text_mismatch` or `clip_missing` caused more of its misses (a tie says `text_mismatch`). `double3` = how many times that (area, reason, book, language) happened in the session: the first is sent at once with 1, and if it happened again one more row with the session total is sent at each usage flush (book left, app stop or sleep, start-up) when the count grew, not only at session end, so a session can have several rows. So **a session's count is `MAX(double3)` per `blob16` + area + reason + book + language, never `SUM(double3)`** (a `store:*` row is counted per source and call site too, so add `double12` and `double13` for those, Slice 754); `SUM(double1)` counts rows. `double4` is -1 for a fallback, except `store:billing_error` (Slice 565) and `store:acknowledge_failed` (Slice 721): there `double4` is `store_code`, the store's own error number (Android: Play `BillingResponseCode` as is, negative codes as `100 - code`, so SERVICE_DISCONNECTED -1 is 101; iOS: the StoreKit error code, a negative one as `100000 - code` (offline -1009 is 101009), the domain not kept; Windows: the low 16 bits of the HRESULT; -1 = no code known). The first row of a session carries its code, and the session-total row carries the latest code seen. The Worker constant is `FALLBACK_STORE_CODE_DETAILS` in `worker/events/lists.ts`. Example: `SELECT double4 AS store_code, COUNT() FROM dino_usage WHERE blob1 = 'fallback' AND blob9 = 'store:billing_error' AND blob6 <> '99.0.0' GROUP BY store_code` (the detail is `blob9`; `blob2` is the book. Slice 647 fixed this example, which said `blob2`) (check the column names above first).

`double3` and `double4` mean different things per event name (`read_voice`: pieces by clips and by the device voice; `fallback`: times this session, and none except on `store:billing_error` and `store:acknowledge_failed`, where `double4` is the store's own error number (see above); `audio_pack_download`: the pack version asked for and none; `pack_wait`: seconds waited and none), so always filter on `blob1`.
- `audio_pack_download`: one per download step, about a store book. Detail `queued` (Slice 720: asked for while another pack downloads, so it waits; sent before its `started`), `started`, `done`, `failed:network`, `failed:size`, `failed:unzip`, `failed:clip`, `failed:missing` (the store has no such pack version, a 404), `failed:storage` (disk full or no access), `cancelled` (the reader ended a running download), `not_fitting` (Slice 720: the book's text is behind the store's and the pack says another text, so it was thrown away and is not fetched again until the pack or the text changes; not a failure). A pack that did not have to wait sends no `queued`; a `queued` with no `started` is a wait that was cancelled, a pack another download brought in meanwhile, or an app that closed first. `started` minus `done`, `failed:*`, `not_fitting` and `cancelled` is what was still in flight when the session ended. A pack that failed is tried at most twice per launch. `blob3` is the pack's language.
- `pack_wait` (Slice 720): one per read that waited for its sound pack, sent when the wait ends, about a shelf book. Detail is how it ended: `installed` (the pack came in), `cancelled` (the reader pressed Cancel), `left` (the page was left, or another read took the page over) or `gave_up` (no network, a failed download, a pack that did not fit the book's text, or a language picked that has nothing on its way). `blob2` is the book, `blob3` the language it was about to be read in, `double3` the whole seconds waited until the pack was settled (the time a finished download then held the read, a locked screen or an open language list, is not in it), `double4` -1. A read that did not have to wait sends none, and the first run's demo read sends none (like every other reading count, Slice 750 G). Example: `SELECT blob9 AS ended, SUM(double1) AS waits, AVG(double3) AS seconds FROM dino_usage WHERE blob1 = 'pack_wait' AND blob6 <> '99.0.0' GROUP BY ended`. The wait on screen (over 500 ms) also sends `wait_shown`, and `wait_cancelled` on Cancel, both with detail `getting_file:<bucket>`; a read that went on without the pack also sends `fallback` `premade_audio:pack_missing_on_play`, once per book, language and page visit.
- `book_update` (Slice 313): a shelf book's text was behind the store's, about a store book. Detail `<result>:<from version>:<to version>` with result `staged` (the newer text is downloaded and waits), `updated` (swapped in), `skipped_edited` (the grown-up changed the book, left as it is) or `failed` (download, baseline or swap failed; tried at most 3 times per store version, then the book is given up and its pack no longer waits for the text). Versions only, never text or a title. One count per book, versions and result in each launch, except `failed`, which is counted at every try, so `failed` rows show the retries.

## Which voice did session X use

```sql
SELECT double2 AS seq, blob1 AS name, blob2 AS book, blob3 AS language, blob9 AS detail, timestamp
FROM dino_usage
WHERE blob16 = '<32 hex session id>' AND blob1 IN ('read_voice', 'audio_pack_download', 'read_started')
ORDER BY double2
```

Order by `seq`, never by timestamp (the timestamp is the batch's send time).

## Share of reads on the device voice, by reason, per day

```sql
SELECT blob8 AS day, blob9 AS detail, SUM(double1) AS reads
FROM dino_usage
WHERE blob1 = 'read_voice'
GROUP BY day, detail ORDER BY day, reads DESC
```

(`read_voice` exists from the build that ships Slice 267, so older days have no rows. `blob6` is the app version if a split by build is needed.)

## Fallbacks per session, by reason

```sql
SELECT blob3 AS language, blob9 AS detail, blob16 AS session, blob2 AS book, MAX(double3) AS times
FROM dino_usage
WHERE blob1 = 'fallback'
GROUP BY language, detail, session, book
```

Sum `times` over that result for occurrences, or count its rows for sessions affected.

## Why a piece was silent (Slice 351)

`premade_audio:clip_missing` used to be the catch-all. From the build that ships Slice 351 a silent piece (and a read with no clip at all) reports its real cause, and the fallback names its book and reading language instead of `none` (a fallback with no book open still says `none`):

- `premade_audio:no_pack`: no pack is downloaded for that shelf book and language. An own book (`blob4 = 'own'`) never has a pack, so its silent pieces send no `premade_audio` fallback at all.
- `premade_audio:newer_app`, `premade_audio:delisted` (Slice 801): as `no_pack`, with the cause known: the listed pack needs a newer app, or the store list does not name the book any more.
- `premade_audio:pack_failed`: a pack download for that book and language failed in this launch.
- `premade_audio:text_mismatch`: the pack is there but a clip's text hash did not match the shown text.
- `premade_audio:no_clip`: the pack has no entry at all for that piece's position (a new or untranslated line).
- `premade_audio:file_missing`: the pack lists a clip whose file is not on disk.
- `premade_audio:clip_missing`: older builds, and a pack opened where nothing was looked up.
- **Read-level and piece-level causes can differ within one read.** The read's own `read_voice` / `partial` detail comes from the whole read (a partial read says `text_mismatch` or `clip_missing`, whichever caused more misses), while each silent piece reports its own cause (`no_clip`, `file_missing`). So one read can show `text_mismatch` at read level and `no_clip` rows for its silent pieces; count causes from the `fallback` rows, and read the `read_voice` detail only for how the read went overall.
- `speech:animal_clip_copy_failed` (copying the bundled animal clip to the cache failed) and `speech:animal_clip_play_failed` (the player threw) replace `speech:animal_clip_unplayable` on new builds; old builds still send the old reason.

```sql
SELECT blob9 AS detail, blob7 AS platform, SUM(double1) AS rows
FROM dino_usage
WHERE blob1 = 'fallback' AND (blob9 LIKE 'premade_audio:%' OR blob9 LIKE 'speech:animal_clip_%') AND timestamp > NOW() - INTERVAL '14' DAY
GROUP BY detail, platform ORDER BY rows DESC
```

## Pack downloads that fail, by kind and language

```sql
SELECT blob3 AS language, blob9 AS detail, SUM(double1) AS downloads
FROM dino_usage
WHERE blob1 = 'audio_pack_download' AND blob9 LIKE 'failed:%'
GROUP BY language, detail ORDER BY downloads DESC
```

A `started` without a later `done` or `failed` in the same session is a download that was killed (the app closed or was stopped), which the next launch resumes.

## Can't buy and prices shown (Slice 647)

With paid books listed, the app sends `store:billing_error` and `store:prices_missing` when the retry schedule ends (2, 5 and 15 s; at once for a failure not worth asking again, such as BILLING_UNAVAILABLE) with a paid book still unpriced and the device online; it does not wait for the later triggers (network back, app to front), so a price can still follow. A read with no paid book, or of the subscription alone, sends at once (`PriceProblemLedger` in `src/Dino/DinoReader.Core/PriceReport.cs`). `prices_missing` ends with the price groups left without a price (`store:prices_missing:standard`, up to four joined with `+`, `none` for a book with no group); `store:buy_ask_failed:<32-hex book id>` is a Buy press whose own product the store could not be asked for. Keep all of them apart from our own server's store errors (`store:store_failed`, `store:store_timeout`, `store:store_no_network` and the other `store_*` causes): those are the Worker or the network, never the store's prices.

Apps before 1.152.5 send `store:prices_missing:none` for books sold only through Dino Plus, although the prices arrived, so the two queries below that read `store:prices_missing%` leave those rows out (Slice 817: docs/plan/slices/817-dino-old-apps-false-price-missing-rows-out-of-alarms.md). Only the first query was run with that line, on 2027-01-01, weighted by `_sample_interval`: it removed only the `:none` row (38).

```sql
SELECT blob9 AS detail, SUM(double1) AS rows
FROM dino_usage
WHERE blob1 = 'fallback' AND blob6 <> '99.0.0' AND timestamp > NOW() - INTERVAL '7' DAY
  AND (blob9 LIKE 'store:billing_error%' OR blob9 LIKE 'store:prices_missing%' OR blob9 LIKE 'store:buy_ask_failed%')
  AND NOT (blob9 = 'store:prices_missing:none' AND (blob6 LIKE '1.14%' OR blob6 LIKE '1.150.%' OR blob6 LIKE '1.151.%' OR blob6 IN ('1.152.0', '1.152.1', '1.152.2', '1.152.3', '1.152.4')))
GROUP BY detail ORDER BY rows DESC
```

The first launches' can't-buy rows per session (Slice 792). A session's second row has `double3` = the session total, sent at the next flush: it is not a second time stamp of a failure. Code 3 (BILLING_UNAVAILABLE) is left out of the 1%/5% target, from both the failures and the launches, and is always shown beside it. Slice 792 counted versions 1.141.5 and later only.

```sql
SELECT blob7 AS platform, blob10 AS country, blob6 AS version, blob16 AS session, blob9 AS detail, double4 AS store_code, MAX(double3) AS times
FROM dino_usage
WHERE blob1 = 'fallback' AND blob18 = 'first' AND blob6 <> '99.0.0' AND timestamp > NOW() - INTERVAL '30' DAY
  AND (blob9 LIKE 'store:billing_error%' OR blob9 LIKE 'store:prices_missing%' OR blob9 LIKE 'store:buy_ask_failed%')
  AND NOT (blob9 = 'store:prices_missing:none' AND (blob6 LIKE '1.14%' OR blob6 LIKE '1.150.%' OR blob6 LIKE '1.151.%' OR blob6 IN ('1.152.0', '1.152.1', '1.152.2', '1.152.3', '1.152.4')))
GROUP BY platform, country, version, session, detail, store_code
ORDER BY session, detail
```

`prices_shown` has detail `live:<try>` or `saved:<try>` (try 1 to 9; `saved` is a price from the last 24 hours shown after the store answered without one), sent once per session. `prices_recovered` has detail `<first failure's reason>:<store code>` (-1 = none): a retry worked after a failure, so it counts the errors the retries hid. The share of first launches that got a price is the sessions with a `prices_shown` row over the sessions with an `app_opened` row, both with `blob18 = 'first'` (`installAge`):

```sql
SELECT blob1 AS name, blob18 AS install_age, COUNT() AS rows
FROM dino_usage
WHERE blob1 IN ('app_opened', 'prices_shown') AND blob18 = 'first' AND blob6 <> '99.0.0' AND timestamp > NOW() - INTERVAL '7' DAY
GROUP BY name, install_age
```

(Check the column names above first. Only a build with paid books on and a paid book listed can show a price, so read the share against launches of builds that sold books.)
