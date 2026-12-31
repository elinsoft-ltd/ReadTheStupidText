### Slice 792: Dino: Android readers who get no price on their first launch

**Product:** Dino

*Built 2026-12-31: investigation, no code change; merged as PR #2915 (7f770f6c0).*

**Touches:** `src/Dino/DinoReader.App/Purchases/*.cs` (under 20 lines until the cause is known), `docs/analytics/dino-voice-queries.md` (under 20 lines)

**Untried:** none: no design is chosen yet; work items 1 and 2 find the cause before any fix.

**Analytics:** none: the events exist already; add one only if the re-read shows a gap.

## Why

Slice 647's after-release read (2026-12-31, `dino_usage`, first launches since 2026-12-19, versions 1.141.5 and later): "can't buy" after all retries on Android 2 of 16 first launches (12.5%), iOS 1 of 49 (2.0%), Windows 0 of 5. Owner, 2026-12-14: "maybe 1% is acceptable, but for sure above 5% means that something was implemented wrong". The sample is small (2 sessions).

The store codes, both on 1.148.0:

- code 3, BILLING_UNAVAILABLE (country IR, 2026-12-25 22:09). Never retried by design; this phone may have no usable Play billing at all.
- code 2, SERVICE_UNAVAILABLE (MY, 2026-12-29 00:35). Retried; no `prices_shown` followed in the session, although the reader stayed several minutes.

## Work

- [x] Re-read the same counts per platform (`docs/analytics/dino-voice-queries.md`, "Can't buy and prices shown"), with country and store code per session.
  - Android 2/16, iOS 1/51, Windows 0/5 can't buy (Result A).
- [x] For a code 2 session with no price: find out in code and on a device whether the later retry triggers (network back, app to front, store page open) ran; fix what did not.
  - On an emulator with a pretend store every trigger asked again. No missed trigger found, so no fix (Result C).
- [x] Say here how code 3 counts against the target (it is a phone Play cannot sell to), and show the owner the number with and without it.
  - Left out of the target, shown beside it: 12.5% with, 6.7% without (Result B).
- [x] Re-read iOS: 2.0% is above the 1% target and under the 5% line.
  - 2.0% is one session. No code change (Result D).

## Result (2026-12-31)

### A. Numbers

`dino_usage`, first launches since 2026-12-19, versions 1.141.5 and later, 99.0.0 excluded. Share = sessions with the row over sessions with `app_opened`. Also left out: 3 Android sessions on 1.199.0 that look like tests (judged by inference).

- Android: 17 sessions, 16 with `app_opened` (one, PK 12-26, has a price but no `app_opened` row). Can't buy with code 3 counted: 2/16 = 12.5%. With code 3 left out of both numbers: 1/15 = 6.7%.
- iOS: 52 sessions, 51 opened. Can't buy 1/51 = 2.0%. No price for any reason 7/51 = 13.7% (1 client error, 2 with only our server's store errors, 4 with no error; those 4 never opened the shop).
- Windows: 0/5. 2 of 5 had no price and no error (MX, UY; 2 events each, never opened the shop).

| Platform | Country | Version | UTC time | Detail | Store code | Session |
|---|---|---|---|---|---|---|
| Android | IR | 1.148.0 | 12-25 22:08 | `billing_error` | 3 | `80c8066169e735478a3a726399b0fa79` |
| Android | MY | 1.148.0 | 12-29 00:32 | `billing_error` | 2 | `15000b29e0d62b86a64eaef0ce397717` |
| iOS | US | 1.149.1 | 12-21 11:06 | `prices_missing:standard` | -1 | `9a6f1ad7a0a12e6ce79e719f03d362c7` |

- Android AF code 3 five times (12-24 to 12-29) are later days (install age `d1_7`), not first launches.
- `prices_recovered`, all ages: 3 (iOS 2, Android 1, all code -1).

### B. How code 3 counts

Code 3 (BILLING_UNAVAILABLE) means Google Play cannot sell on that phone, and no retry by the app can change it. So it is left out of the 1%/5% target, from both the failures and the launches, but always shown beside it: 12.5% with, 6.7% without.

Without it Android is still above the owner's 5% line, on one session of 15. One session alone is over 5% while there are fewer than 20 launches, so this sample can neither pass nor fail the target.

### C. Retry triggers for code 2

- **Code:** 1.148.0 (the version both readers had) already had the same schedule (2, 5, 15 s) and the same later triggers as today (app to front, network back, store page open, Try again).
- **Device probe:** emulator, Debug build of this branch's code, a pretend store answering code 2, 14:42 to 14:52Z. After "schedule used up" each trigger asked the store again: app to front 14:49:52, network back 14:50:23 and 14:50:27, store page opened 14:50:54 and 14:51:23, Try again 14:51:48. Prices then came back in the log (`prices_shown` `live:9`).
- No missed trigger found, so nothing to fix.
- **Limits:** a pretend store, not the real Google Play; today's code, not the 1.148.0 build; the price on the row was not looked at on screen.
- **MY session:** `billing_error` count 1 at 32 s, shop shown at 449 s and 477 s, app to background at 665 s with `billing_error` count 2 (session total). A total of 2 means a second price problem was sent after 32 s, so at least one later ask very likely ran and failed too.
- Likely reading, not proven: Play itself kept answering "unavailable" on that phone.

### D. iOS

2.0% is one session (code -1, no price for the standard group), above the 1% target, under the 5% line. No code change: one session shows no pattern.

*Watch:* re-read these counts, with and without code 3, once Android has 100 first launches; at 100 launches one session is 1%.

## Review

Docs only, no code changed, no code review.

*From review:* no findings skipped (no review ran).
