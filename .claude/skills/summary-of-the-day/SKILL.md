---
name: summary-of-the-day
description: The owner's daily overview of Dino Reader's real users - who they were (country, device, new or returning, how often and how long), what they did (books downloaded, opened, finished, waits), when and where they left, whether they pay, what went wrong for them (crashes, fallbacks, billing and store errors) and why from the code, and whether any came from an ad link - every number read live and cross-checked between Ninjalog and Analytics Engine. Use when the owner asks about today's (or a named day's) users, "summary of the day", "who used the app today", "how did today go", "tell me about the users".
---

# Summary of the day

One answer the owner can read in two minutes: who the users were, what happened to them, what went
wrong and why. Read-only: nothing in the repo, stores or analytics changes. Every number comes from a
query run this turn; every cause is checked against the code; every guess says it is a guess.

Day = the UTC day the owner names (default today). Run all fetches in step 1 together.

## 1. Fetch (in parallel)

**Ninjalog** (main thread, `mcp__claude_ai_Ninjalog_MCP__execute`; load it with ToolSearch):
root `ashkan-sirous`, project `dino-book-reader`, `start`/`end` as ISO times (`2026-12-09T00:00:00Z`;
relative forms like `-14d` are refused). Use one `execute` script with `Promise.all`, `format:"text"`,
and aggregations (raw events cut off at `max_chars`). `eval` has only `if()` and `like()`, no `strptime`.

| Index | What it holds |
|---|---|
| `dino_usage` | app events: `name`, `detail`, `session` (one per launch, not per person), `country`, `platform`, `form`, `installAge` (`first`, `d0`, `d1`... = new or returning), `planState`, `version`, `screen`, `seq`, `sinceLaunch` (s), `book`, `language`, `uiLang`, `launchNo`, `count`, `seconds` |
| `dino_spans` | the same as timed spans: `span.name`, `duration_ms`, `detail`, `trace_id` = session. `wait_shown` (detail = what was waited for and a time bucket), `store_download`, `audio_pack_download`, `first_books`, `book_opened` |
| `campaigns` | ad short-link clicks (`go.elinsoft.co.uk/<target>/<campaign>`): `campaign`, `channel`, `medium` (`qr`/`link`), `device` (`mobile`/`desktop`/`other`), `country`, `timestamp`. No IP or user agent. |

Queries to run (all with `version!=99.0.0 version!=1.0`):
1. Event names: `index=dino_usage | stats count by name`.
2. Per session: `stats min(seq), max(sinceLaunch) as s_end, count(eval(name="app_opened")), count(eval(name="book_opened")) as opened, count(eval(name="book_finished")) as finished, min(eval(if(name="store_download", sinceLaunch, null))) as dl_at, min(eval(if(name="book_opened", sinceLaunch, null))) as open_at, values(planState) by session, country, platform, form, version, installAge, launchNo`.
3. Last 5 events of every session (`stats count by session, seq, sinceLaunch, name, screen, detail | sort session, -seq`), to say where and how each one left (`close_question:confirm`, `app_backgrounded`, mid-download, mid-book).
4. Fallbacks: `name=fallback | stats count, min(sinceLaunch) by detail, session, country, platform, version, screen`.
5. Purchases: `name=purchase | stats count by detail, session, country, platform`.
6. Downloads and waits: `index=dino_spans span.name IN (wait_shown, store_download, audio_pack_download) | stats count, sum(duration_ms), max(duration_ms), dc(book) by trace_id, span.name, detail`, and `name=audio_pack_download | stats count by session, detail` (started vs done).
7. Ad clicks since 3 days before the day: `index=campaigns | stats count by campaign, medium, device, country, timestamp`.

**Analytics Engine** (the `analytics-query` agent, Haiku; it reads the token from the secrets store):
ask in one brief for the day's `dino_usage` rows per session (country, platform, version, plan state
`double8` decoded by `PLAN_STATES` in `worker/events/lists.ts`), leaving out test builds in every
`dino_usage` query (`blob6 <> '99.0.0'`, Slice 639), and **every `app_crashes` row** with its
time, kind, version, platform, country and any session or detail. `app_crashes` is only in AE.

## 2. Cross-check before writing a word

- **Two sources agree.** Session counts, countries and versions from Ninjalog and AE should match.
  Where they differ, say so and say which you trust and why. Never report from one agent's summary
  when a query can check it.
- **Downloads:** a download "left unfinished" only if Ninjalog shows `started` greater than `done` for that
  session. Equal counts mean it finished, whatever an earlier summary said.
- **Purchases and plan:** read the `purchase` events and `planState` both. A `bought` today is news.
  Purchases on the owner's own phone (GB Android, returning, repeated test purchases) are flagged as
  "possibly you testing".
- **Who is not a real user:** new iOS sessions on a version newer than the live App Store version (read the
  live version, e.g. the latest `dino-v*` release and the store state) that go through intro screens
  and open no book are probably Apple reviewers or testers. Windows sessions of 2-3 s on launch are
  probably Microsoft's checks. Say "probably", give the reason, and keep them out of the user count.
- **A person vs a launch:** sessions are launches. Group launches into one likely person by country +
  platform + form + version + `installAge`/`launchNo` running in order, and say that this is a guess.
- **Crashes:** match each crash to a session by time, country, platform and version. An `unclean_exit`
  right after `close_question:confirm` is the app closing itself, not a real crash; say which it was.
- **Why:** for every fallback reason, billing error and crash kind, `Grep` the reason in `src/` and read
  the reporting line (e.g. `FallbackReason.BillingError` in `Purchases/BookPurchases.cs`; the
  platform's own `*Purchases.cs` says what the code means). State the cause the code gives, what the
  user saw, and what the logs cannot tell. A `fallback` row with detail `store:billing_error` carries the
  store's own error code in `double4` (`store_code`, Slice 565; -1 = none, e.g. a timeout or a build
  from before Slice 565): read it, never guess. Android: Play `BillingResponseCode` as is: `3`
  BILLING_UNAVAILABLE (no Play account, Play store missing or too old, or billing not allowed for the
  user), `2` SERVICE_UNAVAILABLE (Play billing service unreachable, usually network, transient), `6` ERROR
  (fatal error inside Play), `12` NETWORK_ERROR, `5` DEVELOPER_ERROR (our bug); negative Play codes are
  sent as `100 - code`: `101` SERVICE_DISCONNECTED (-1, connection to Play lost), `102` is -2
  (FEATURE_NOT_SUPPORTED), `103` is -3 (SERVICE_TIMEOUT, old libraries only). iOS: the StoreKit/SKError
  code after the last colon of the error (a negative code, such as a URL error -1009 offline, is sent as
  `100000 - code`, so `101009`; the error domain is not kept). Windows: the low 16 bits of the HRESULT, which drop the
  facility (0x80070005 and 0x803F0005 are both 5); `0x6107` (24839, from 0x803F6107) is the app not associated
  with the Microsoft Store (an unpackaged or sideloaded run). The first row of a session carries its code and the
  session-total row carries the latest code seen.
- **"Can't buy" (Slice 647):** the count of people who could not buy is the price errors that survived the
  retries: `fallback` rows `store:billing_error` and `store:prices_missing[:<groups>]` (the app sends them only
  after the whole 2, 5, 15 s schedule found no price), plus `store:buy_ask_failed:<book id>` (the Buy-time
  ask failed). Keep them apart from our own server's store errors (`store:store_failed`, `store:store_timeout`...
  and the `book` list/pack errors): those are the Worker or the network, not the store's prices. The share of
  first launches that got a price is `prices_shown` (detail `live|saved:<try 1-9>`; a high try number or `saved`
  means the store was slow) against the sessions (`session`) of `app_opened` with `installAge = 'first'`; `prices_recovered`
  (`<first failure reason>:<store code>`) is a retry that worked, so it says how many errors the retries hid. Queries:
  `docs/analytics/dino-voice-queries.md`, *Can't buy and prices shown*.
- **Ads:** a click with `device=other` is a program, not a person. Compare the click time with when the
  pack was made (`git log origin/main -- docs/marketing/packs/<campaign>`). Link a click to an install
  only as a labelled guess (same country, install within ~10 minutes, nothing else close).

## 3. The answer

Direct answer first (how many real users, how many new, anything urgent). Then:

1. **Users table**, one row per likely person: country (flag), platform and form, version, new or
   returning, opens, total time, books downloaded / opened / finished, paid or plan state, when and
   where they left (time UTC and last screen).
2. **What went wrong:** crashes, billing and store errors, other fallbacks; for each: when (UTC), who,
   screen, why (from the code), what the user saw, and whether it made them leave.
3. **Waiting and downloads:** time to first download and first open book, longest wait, how long after it
   they left, how much they downloaded. Point at the step where people drop off.
4. **Ads:** clicks per campaign, which are people, any likely install.
5. **Not real users** left out, with the reason.
6. **Things to know:** at most 3, each a fact with its number. A problem with no plan slice yet is named as
   such (search `plan.md` and `docs/plan/slices/`). Writing a slice needs the owner's yes, so ask in
   one plain sentence at the end.

Corrections: if a number contradicts something said earlier in the conversation, say so plainly first.

## Known owner test rows in `dino_usage` (leave out of every answer)

These are the owner's own store test buys that reached production before Slice 623 sent a tester install's counts to beta. They age out of Analytics Engine about 90 days after they were written. Slice 502 item 6's Dec 1-3 rows are the same kind.

- 2026-12-11, Android 1.138.3: `sub_yearly.started.paid` (2), `sub_monthly.shown.paid` (4), `sub_yearly.shown.paid` (4).
- 2026-12-10, Android 1.138.3: `sub_yearly.started.paid` (1).
- 2026-12-10, Android 1.138.2: `book.started` (2) on book `0fa29ae0d09643a9a16a5e586e8c7119`.
