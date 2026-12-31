### Slice 792: Dino: Android readers who get no price on their first launch

**Product:** Dino

*Planned (2026-12-31, by the plan cleanup).*

**Touches:** `src/Dino/DinoReader.App/Purchases/*.cs` (under 20 lines until the cause is known), `docs/analytics/dino-voice-queries.md` (under 20 lines)

**Untried:** none: no design is chosen yet; work items 1 and 2 find the cause before any fix.

**Analytics:** none: the events exist already; add one only if the re-read shows a gap.

## Why

Slice 647's after-release read (2026-12-31, `dino_usage`, first launches since 2026-12-19, versions 1.141.5 and later): "can't buy" after all retries on Android 2 of 16 first launches (12.5%), iOS 1 of 49 (2.0%), Windows 0 of 5. Owner, 2026-12-14: "maybe 1% is acceptable, but for sure above 5% means that something was implemented wrong". The sample is small (2 sessions).

The store codes, both on 1.148.0:

- code 3, BILLING_UNAVAILABLE (country IR, 2026-12-25 22:09). Never retried by design; this phone may have no usable Play billing at all.
- code 2, SERVICE_UNAVAILABLE (MY, 2026-12-29 00:35). Retried; no `prices_shown` followed in the session, although the reader stayed several minutes.

## Work

- [ ] Re-read the same counts per platform (`docs/analytics/dino-voice-queries.md`, "Can't buy and prices shown"), with country and store code per session.
- [ ] For a code 2 session with no price: find out in code and on a device whether the later retry triggers (network back, app to front, store page open) ran; fix what did not.
- [ ] Say here how code 3 counts against the target (it is a phone Play cannot sell to), and show the owner the number with and without it.
- [ ] Re-read iOS: 2.0% is above the 1% target and under the 5% line.
