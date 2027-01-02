### Slice 817 — Dino: old apps' false "price missing" reports stay out of the alarms
**Product:** Dino

*Built 2027-01-01, merged as PR #3026 (84a7acaa2). Both alerts saved; a `:none` row from 1.152.5 or newer not seen live.*

**Untried:** whether Ninjalog accepts `NOT (detail="..." version IN (...))` in an alert trigger (probe, item 1). Answered: yes.

**Analytics:** none: no app change; only which rows the alarms count.

**Touches:** `docs/analytics/ninjalog-queries.md` (under 20 lines), `docs/analytics/dino-voice-queries.md` (under 20 lines)

**Kind:** bug

split-ok: a different cause from Slice 816 (old apps' price reports, not Sonos answers), and one cause per slice was asked.

#### Why

App versions before 1.152.5 report `store:prices_missing:none` although the prices arrived. At 21 rows on 2027-01-01 they add to the noisy-fallbacks alarm (limit 60) and hide a real missing price.

#### Evidence (read 2027-01-01, about 23:08Z)

- Last 7 days: 39 rows in 31 sessions. iOS 1.150.6: 27 rows, 20 sessions; Android 1.150.18: 7, 6; Android 1.152.4: 2, 2; iOS 1.149.1, 1.150.15, 1.150.18: 1 each. By sessions: US 15, DE 6, GB 3, PL 2; SA, MD, NO, OM, IR 1 each. None from 12-25 to 12-30.
- The first row is in the 16:00Z hour of 2026-12-31. The first book with no product of its own went live at 15:07Z that day.
- **Nothing shows anyone was stopped from buying Dino Plus or a single book.** 30 of the 31 sessions also logged live prices (`prices_shown live`), 7 saw a Buy button in the shop (`store_offer buy`), 2 opened the Dino Plus purchase sheet. None finished a purchase in those sessions; the logs do not say why.
- Code: since Slice 793 nine paid books have no product of their own (Dino Plus only). Apps without 793 part B1 (commit b2591c080, first in `dino-v1.152.5`) count them as books with a missing price (`BookPurchases.cs`, `PriceProblemOf`; the suffix `none` means such a book has no price group).
- Stores, read only: App Store 22 one-book products approved, 3 waiting for review, 2 ready to submit (the 5 are for books the app asks no price for), both subscriptions approved; Google Play 27 products and the subscription active. Every id the app asks a price for is sellable, on Apple in all 175 territories and on Play in US, GB, SA and DE (the countries read).
- Cause: **very likely** the nine books (code, store state and timing agree). The rows name no book, and no run on a device reproduced it.
- Not answered: whether any of the sessions is a store tester or robot (most read books, so they look like people).
- What the person sees in those versions: on the nine books "This book can't be bought right now" beside the Dino Plus button. Accepted by the owner in Slice 793, decision 3. The fix reaches them with an app update.
- The public iOS app is 1.150.6. The App Store version prepared for Slice 732 is 1.152.3, which does not have the fix.

#### Decisions (by the planning session)

1. No app or Worker change: the app is already fixed, and an old app cannot be changed.
2. Only the rows `store:prices_missing:none` from versions before 1.152.5 are left out. The same detail from a newer app, and every other `prices_missing` detail, still counts.

#### Work

- [x] **1.** Probe: `test_alert` of the new trigger over 7 days against the old one; the difference is the rows above. Write the numbers here.
  - Result (`test_alert`, 7 days to 2027-01-01 23:23Z): Ninjalog accepts the `NOT (...)` group in a trigger.
  - Noisy trigger: the highest 24-hour count was 54 before and 26 after. Neither version opens an episode at 60.
  - Spike trigger: the highest 1-hour count was 17 before and 15 after. Neither reaches 20.
  - All fallback rows: 212 before and 173 after, exactly the 39 rows. Per detail, `config_cached` 46, `store_no_network` 29 and plain `prices_missing` 1 are unchanged.
- [x] **2.** Check the version list against the release tags and the live rows, then save `dino-noisy-fallbacks-24h` and `dino-fallbacks-spike-over-20-in-the-window` with `NOT (detail="store:prices_missing:none" version IN (1.149.1, 1.150.6, 1.150.15, 1.150.18, 1.152.0, 1.152.1, 1.152.2, 1.152.3, 1.152.4))` in the trigger and the display query.
  - The version list changed. The nine listed versions missed other releases before 1.152.5. The `:none` suffix exists from `dino-v1.141.5` on (code at the release tags). The fix b2591c080 is in `dino-v1.152.5` and not in 1.152.4. Live rows also come from versions such as 1.150.11, 1.150.14 and 1.151.0.
  - So the saved list uses wildcards: `NOT (detail="store:prices_missing:none" version IN ("1.14*", "1.150.*", "1.151.*", 1.152.0, 1.152.1, 1.152.2, 1.152.3, 1.152.4))`. This is Decision 2 exactly.
  - Checked on all `dino_usage` rows of 7 days: the list matches 1.140.x to 1.152.4 and does not match 1.136 to 1.138, 1.152.5 or 1.152.5.0.
  - Both alerts saved 2027-01-01 and read back. The other ten alerts are unchanged. The spike alert has no display query of its own, so only its trigger changed.
- [x] **3.** `docs/analytics/ninjalog-queries.md` and `docs/analytics/dino-voice-queries.md`: the filter, why, and that a price query leaves these rows out.

**Verification:** a read of the saved alerts shows the filter; a run of the noisy trigger over 2026-12-31 to 2027-01-02 counts no `:none` row of a listed version and still counts `config:config_cached` and `store:store_no_network`.

**Verification result:** the noisy filter over 2026-12-31 to 2027-01-02 (run 2027-01-01 about 23:25Z) counts no `:none` row (39 before). It still counts `config:config_cached` 18, `store:store_no_network` 10 and `store:prices_missing` 1.

Built on the PC, not in the cloud: the alerts need the Ninjalog connector.

#### Not yet verified

- [session] A `store:prices_missing:none` row from 1.152.5 or newer is counted: not seen live, since none has been sent. It follows from the version match in item 2.

## Review

Docs only, no code review.

*From review:* no findings skipped (no review was run).

## For the index pass

Nothing to lift to CLAUDE.md or README.
