# Slice 414 — Dino: tune the iOS keyword field from App Store search impressions, 4–6 weeks after the new name is live

**Product:** Dino

*Built 2026-12-26, merged as PR #2588 (a568badf6): item 1 done, item 2 closed "no change", item 3 dropped. Nothing was sent to a store. The plan's Watch line for this slice is removed.*

*Plan cleanup 2026-12-25:* item 1 is done; only item 2 is left, and it is unstarted. App Store Connect API (GET only): newest iOS version 1.149.1 `READY_FOR_DISTRIBUTION`, no editable iOS version, live en-US keywords still equal `appstore.md` line 18, so the *Watch* line has not fired. Item 2's claim holds: every word of the Slice 412 popularity phrases except "for" is in the name, subtitle or keyword field. If item 2 closes with "no change", there is nothing to push and the *Watch* line goes too. `appstore.md` line 3 still says "NOT pushed" about the Slice 412 text, although the keywords are live. No open PR or branch for this slice. The picker leaves it out only for its place in the order, not for a wait (the start date passed). Verdict: keep open (item 2; finish by about 2027-01-05).

*Plan cleanup 2026-12-23:* startable now (start date 2026-12-22 passed); nothing built (last commit on `appstore.md` is 72a514dae, 2026-12-05, Slice 504). Read through the App Store Connect API (GET only): iOS 1.149.1 `READY_FOR_DISTRIBUTION`, no editable iOS version listed; live en-US keywords equal `appstore.md` line 18; name and subtitle are the Slice 412 ones. Two earlier notes were wrong: `SubscriptionKey_NU7V4JG9B5.p8` is the In-App Purchase key, not a read key (the API key is `ASC_API_*` in the Lets-Call-Mom secrets, as `tools/dino/offer-codes/lib.mjs` reads it), and that API key gets **403** on `/v1/apps/6825053435/analyticsReportRequests`, so item 1 reads App Analytics in the owner's Chrome. The push and the after figures wait on an owner-asked submission and a release, so item 3 is now a *Watch* line. Verdict: keep open (items 1 and 2).

- Park note (night 2026-12-08-0824, parked twice again with the same reason; moved back to planned by that night's feedback loop): outside: starts after 2026-12-22 (today 2026-12-08); needs an App Store Connect analytics credential and an owner-asked iOS submission.
- Park note (night 2026-12-07-2319, moved back to planned by the feedback loop so the next night retries): outside: starts after 2026-12-22; needs an App Store Connect analytics credential and an owner-asked iOS submission.

**Unparked 2026-12-24** (owner: "I've signed in to app sotre. unpark 654 and 414"). App Analytics opens in the owner's Chrome. The park note of the same day is superseded; its open risk is confirmed: neither the breakdown list nor the filter list for Impressions has a search term (offered: Device, Platform Version, Product Page, Page Type, Region, Territory, Source Type, App Referrer, Web Referrer, Campaign). API facts from that note that still hold: `analyticsReportRequests` answers the Sales key 200 with 0 report requests, and only an Admin key can create one.

Source: phone scope "Dino: store name, subtitle and keywords that parents search for" (2026-11-18), milestone 4 — https://drive.google.com/file/d/1pSYzLLe3EkJs7rU6VWhTJ6reKgFn_QZ5/view?usp=drivesdk

**Touches:** `docs/store-listings/dino/appstore.md` (2 lines) (keyword line only)

Starts 4 weeks after Slice 412's English App Store name and subtitle go live; finish by week 6.

**Starts after:** 2026-12-22 (4 weeks after Slice 412's English App Store name went live 2026-11-24); finish by about 2027-01-05. This is a start condition, not a wait inside the work.

*Plan cleanup 2026-11-28:* Slice 412 is built and closed 2026-11-24 (slices-done.md row 412 on origin/main), so the start date holds; 24 days to the start. Nothing is started; all three work items are the slice's own work. Verdict: keep open (not started). The old Watch wording is replaced by the Starts after line.

*Plan cleanup 2026-12-05:* rechecked. Slice 412 row is still closed 2026-11-24 in slices-done.md (origin/main); start date 2026-12-22 is 17 days away; no commit touched this file's work since 2026-11-28; all three items are the slice's own work and unstarted. Verdict: keep open (not started, starts after 2026-12-22).

*Plan cleanup 2026-12-08 (15:19):* rechecked. Slice 412 still closed 2026-11-24 (slices-done.md row 412 on origin/main); start date 2026-12-22 is 14 days away; nothing started. The park notes' claim "needs an App Store Connect analytics credential" is not a blocker: an App Store Connect API key exists in the secrets store (`D:\secrets\lets-call-mom\AppStoreConnect_AuthKey_*.p8`, the Apple account Dino reuses; also `D:\secrets\dinoreader\SubscriptionKey_*.p8`), so item 1 reads impressions through the API (read-only) when it starts. The iOS submission in item 3 is an owner-asked step, not a wait inside the work: the builder prepares the keyword line and reports the submission as due. Verdict: keep open (not started; starts after 2026-12-22).

*Plan cleanup 2026-12-09:* rechecked. Slice 412 row still closed 2026-11-24 in slices-done.md (origin/main); start date 2026-12-22 is 13 days away; no commit touched the work since the 2026-12-08 cleanup; a read key still exists (`D:\secrets\dinoreader\SubscriptionKey_NU7V4JG9B5.p8`, plus the Lets-Call-Mom ASC key). All three items are the slice's own work and unstarted. Verdict: keep open (not started, starts after 2026-12-22). Item 3's iOS submission is owner-asked: the builder reports it as due.

*Plan cleanup 2026-12-09 (22:12):* rechecked again. Row 412 still in slices-done.md on origin/main; the last commits touching this slice or `appstore.md` are plan cleanups, no work started; start 2026-12-22 is 13 days away. All three items are own work and unstarted. Verdict: keep open (not started).

*Plan cleanup 2026-12-10 (22:39):* rechecked. Row 412 still closed in slices-done.md; start 2026-12-22 is 12 days away; no work commit on `appstore.md` for this slice (last commit is Slice 504, unrelated). All three items are own work and unstarted. Verdict: keep open (not started).

*Plan cleanup 2026-12-11 (20:37):* rechecked. Row 412 still closed 2026-11-24 in slices-done.md (origin/main); start 2026-12-22 is 11 days away; last commits on this file and `appstore.md` are plan cleanups, no work started; read key `D:\secrets\dinoreader\SubscriptionKey_NU7V4JG9B5.p8` still exists. All three items are own work and unstarted. Verdict: keep open (not started).

*Plan cleanup 2026-12-12 (08:33):* rechecked. Row 412 still closed 2026-11-24 in slices-done.md (origin/main); start 2026-12-22 is 10 days away; last commit on `appstore.md` is Slice 504 (unrelated), no work started; read key `D:\secrets\dinoreader\SubscriptionKey_NU7V4JG9B5.p8` still exists. All three items are own work and unstarted. Verdict: keep open (not started). The batched release of this run (dino-store.yml, public-name.yml, release-dino.yml, all success) does not touch the keyword field.

*Plan cleanup 2026-12-12 (21:24):* rechecked. Row 412 still closed in slices-done.md (origin/main 4da6ef538); start 2026-12-22 is 10 days away; last commits on this file and `appstore.md` are plan cleanups; read key `D:\secrets\dinoreader\SubscriptionKey_NU7V4JG9B5.p8` exists. All three items are own work and unstarted. Verdict: keep open (not started).

*Plan cleanup 2026-12-13 (11:41):* rechecked. Row 412 still closed in slices-done.md (origin/main); start 2026-12-22 is 9 days away; last commit on `appstore.md` is Slice 504 (unrelated); read key `D:\secrets\dinoreader\SubscriptionKey_NU7V4JG9B5.p8` exists. All three items are own work and unstarted. Verdict: keep open (not started).

*Plan cleanup 2026-12-13 (14:48):* rechecked. Row 412 still closed in slices-done.md (origin/main); start 2026-12-22 is 9 days away; last commit on `appstore.md` is Slice 504 (unrelated); read key `D:\secrets\dinoreader\SubscriptionKey_NU7V4JG9B5.p8` exists. All three items are own work and unstarted. Verdict: keep open (not started).

*Plan cleanup 2026-12-15 (19:00):* rechecked. Row 412 still closed in slices-done.md line 586 (origin/main); start 2026-12-22 is 7 days away; last commit on `appstore.md` is Slice 504 (unrelated); read key `D:\secrets\dinoreader\SubscriptionKey_NU7V4JG9B5.p8` exists. The batched release (public-name.yml 49643111243, release-dino.yml 49643117823, success) does not touch the keyword field. All three items are own work and unstarted. Verdict: keep open (not started).

*Plan cleanup 2026-12-16 (00:12):* rechecked. Row 412 still closed (slices-done.md line 587, origin/main); start 2026-12-22 is 6 days away; last commit on `appstore.md` is Slice 504 (unrelated); read key `D:\secrets\dinoreader\SubscriptionKey_NU7V4JG9B5.p8` exists. All three items are own work and unstarted. Verdict: keep open (not started).

*Plan cleanup 2026-12-16 (03:03):* rechecked. Row 412 still closed (slices-done.md line 587, origin/main); start 2026-12-22 is 6 days away; last commit on `appstore.md` is still Slice 504 (886b8219e, unrelated); read key `D:\secrets\dinoreader\SubscriptionKey_NU7V4JG9B5.p8` exists. No outside wait inside the work. All three items are own work and unstarted. Verdict: keep open (not started).

*Plan cleanup 2026-12-18:* rechecked. Row 412 still closed (slices-done.md line 592, origin/main); start 2026-12-22 is 4 days away; last commit on `appstore.md` is Slice 504 (886b8219e, 2026-12-05, unrelated); read key `D:\secrets\dinoreader\SubscriptionKey_NU7V4JG9B5.p8` exists. All three items are own work and unstarted; item 3's submission is owner-asked (builder reports it as due). Verdict: keep open (not started).

*Plan cleanup 2026-12-21:* rechecked. Row 412 still closed (slices-done.md line 610, origin/main); start 2026-12-22 is 1 day away; last commit on `appstore.md` is Slice 504 (72a514dae, 2026-12-05, unrelated); read key `D:\secrets\dinoreader\SubscriptionKey_NU7V4JG9B5.p8` exists. All three items are own work and unstarted; item 3's submission is owner-asked (builder reports it as due). Verdict: keep open (not started; startable from 2026-12-22).

## Work items

1. [x] *(done 2026-12-24, see "Before figures" below; search terms are not available in App Analytics)* Read App Store Connect search impressions and the search terms that brought views, GB and US
   (App Analytics, https://appstoreconnect.apple.com/apps/6825053435/distribution as the app's page; through the
   App Store Connect API where it can). Record these "before" impressions, with their date range, in this file.
2. [x] *(closed 2026-12-26 with "no change", see "Search positions" below)* *(2026-12-24: "words that brought nothing" cannot be read, Apple shows no per-term figures. The Slice 412 table gives no swap either: the name, subtitle and keyword field together already hold the words of every phrase in it. So first find another basis for a swap, or close this item with "no change" and that reason; never guess a swap.)* Swap the keyword-field words that brought nothing for terms from the Slice 412 popularity table; keep 100 bytes
   and no word repeated from the name or subtitle. Only the keyword field changes (name and subtitle stay). Write the new
   line in `docs/store-listings/dino/appstore.md`, marked not pushed.
3. Dropped 2026-12-26: item 2 changed nothing, so there is nothing to push and no "after" figures to read. (It was moved
   2026-12-23 to a *Watch* line; the index pass removes that line.)

## Search positions (item 2, closed "no change")

Read 2026-12-26 through Apple's public iTunes Search API (`entity=software`, `limit=200`, country US and GB; app 6825053435).
It gives the app's place in the results for a phrase. It is not the App Store app's own search, so the places are an
indication, not the exact rank a parent sees. "-" means not among the results returned (127 to 195 per phrase).

Each keyword word in its best phrase of those tried:

| Keyword | US | GB |
| --- | --- | --- |
| bilingual | 26 (bilingual kids books) | 8 (bilingual kids books) |
| narrated | 47 (narrated kids stories) | 14 (narrated kids stories) |
| preschool | 79 (preschool story books) | 27 (preschool story books) |
| read, aloud | 110 (read aloud kids books) | 45 (read aloud kids books) |
| storytime | 120 (storytime books for kids) | 63 (storytime books for kids) |
| children | 133 (children bedtime books) | 60 (children bedtime books) |
| audiobook | 175 (kids audiobook stories) | 74 (kids audiobook stories) |
| storybook | - | 158 (storybook for kids bedtime) |
| picture | - | 99 (picture books for kids) |
| toddler | - | 185 (toddler books) |
| fairy | - | - (fairy tales, fairy tales for kids) |

The Slice 412 phrases: "kids stories" 159 US, 123 GB; "stories for kids" - US, 126 GB; "kids books" - US, 182 GB; "books for kids",
"bedtime stories", "children's stories", "read aloud", "picture books" and "storybook" - in both.

- **Weakest words:** `fairy` (no place in either country) and `toddler` (last places, GB only).
- **Why no swap:** the only allowed source of new words, the Slice 412 table, has none left: every word of its phrases except
  "for" is already in the name, subtitle or keyword field. A word the listing does not carry cannot be measured this way, so any
  replacement would be a guess, which this item forbids. Both weak words also describe what the app holds.
- **What the table suggests:** Dino places on longer, specific phrases and hardly at all on the short popular ones it already
  names, so the keyword field is not what holds those back. That is a reading of the positions, not something tested.

## Review

Docs only (this file and one status sentence in `appstore.md`): no code review. Built on the PC, not in the cloud: there was no code to send.

**For the index pass:** set the plan row to built, remove the *Watch (Slice 414, Dino)* line under *Outstanding work*. No rule or README line to lift.

## Before figures (item 1)

Read 2026-12-24 in App Analytics (owner's Chrome): Impressions, Source Type "App Store Search", last 90 days, 2026-09-25 to 2026-12-23. The first counted day is 2026-11-16; the new name went live 2026-11-24.

| Territory | Search impressions |
| --- | --- |
| All | 13,013 (all sources: 13,313) |
| Saudi Arabia | 4,593 |
| United States | 2,771 |
| Denmark | 1,771 |
| United Kingdom | 202 |

- **Spike:** 2026-12-01 to 2026-12-04 holds 7,989 of the 13,013 (5,272 on 2026-12-02); cause not looked into. Compare "after" figures with the quiet days, never with the total.
- **Quiet baseline, all territories:** 2026-12-09 to 2026-12-23, 2,758 search impressions in 15 days, about 184 a day.
- The daily figures were not split by territory, so there is no quiet GB or US baseline yet: read it with the same filter plus Territory when the "after" figures are read (the dates stay readable).
