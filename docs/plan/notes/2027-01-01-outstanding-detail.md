# Outstanding detail, 2027-01-01

Full text behind lines of `plan.md`'s *Outstanding work*.

## Dino release

- `release-dino.yml` run 53098147613 (2027-01-01 06:04Z, head 6ef8a8ff5) failed at `schema-packs-gate`: 638 of 638 sound packs are not published for reader 4.
- `dino-store.yml` run 53098138804 (same head) ended failure at 09:07Z on its 180-minute publish budget, not a publish error: books 1-21 of 29 started, none reported "Not published". Not started: man-boy-and-donkey, north-wind-and-sun, red-riding-hood, three-little-pigs, tortoise-and-hare, town-mouse-country-mouse, ugly-duckling, x-marks-the-treasure. A hand start or the daily run should carry on from these 8 (per the script header, unverified). Fix, no slice yet.
- A later release can only pass the gate after all books are published; whether the 21 books' packs now count for reader 4 was not checked. Until then no app change since run 52664401812 (2026-12-30 02:38Z) that needs `release-dino` is shown as released by a successful run.
- Older, still with no slice: `release-dino.yml` run 53040216746 failed only in `store-listing-text-check`: text not sent for it, pl, uk, ko, tr, ro, hi (the app version itself was committed; also runs 52961676290 and 52880327249). Run 52961676290's iPhone build also never started (no runner, also 52748132566). `dino-book-store-products.yml` run 52961659440 needs no fix: the workflow is gone (Slice 793).

## Dino release line as it stood before run 53157708801

Moved verbatim from *Outstanding work* (only the link paths are made relative to this file).

- **Fix, Dino release, no slice yet:** `dino-store.yml` run 53098138804 (2027-01-01, 6ef8a8ff5) failed at 09:07Z on its 180-minute publish budget, not a publish error: books 1-21 of 29 started, none "Not published", 8 not started. Two later `dino-store.yml` runs succeeded (read 2027-01-01): 53120397061 (hand start, ced3ba1d1, 09:38Z) and 53132761905 (daily, d97cf2b7f, 11:35Z); whether all books are now published was not read, and `release-dino.yml`'s newest run is still the failed 53098147613. `release-dino.yml` run 53098147613 failed at `schema-packs-gate` (638 of 638 packs not published for reader 4) and can only pass after all books are published; whether the 21 books' packs now count was not checked. Older, Microsoft listing text: not sent for it, pl, uk, ko, tr, ro, hi (run 53040216746). No successful release run since 52664401812. ([full text](2027-01-01-outstanding-detail.md), [older](2026-12-31-outstanding-detail.md))

## Same dispatch

- `privacy-in-step.yml` run 53098141621 succeeded (2027-01-01). The fix line for the failed run 53040209649 (2026-12-31, "paragraph 3 differs") is dropped from `plan.md`; the cause of that failure was not established.
- `public-name` run 53098144758 succeeded (2027-01-01).
- **Slice 480, Microsoft Store trailer (main chat):** you said yes on 2026-12-31; not sent. Read 2026-12-31 12:14 UTC (`partner-center-read.yml` run 52962649839): published 1152921505702899738, nothing pending, no trailer. A later Dino release (run 52961676290) has finished and its Microsoft Store submit step succeeded, so a submission may be pending; read again, then stage, dry run, apply. Google Play is done; take down YouTube `j7EsKF6VTSU`. ([Partner Center](https://partner.microsoft.com/en-us/dashboard/products/9N9VHRLCZXN5/overview), [slice](../../../docs/plan/slices/480-dino-rerecord-landscape-trailer-alone.md))
- **Slice 591 known risk (re-read 2026-12-27, origin/main):** the generic `catch (Exception ex)` in `StagedBookUpdates.ApplyOneAsync` (`src/Dino/DinoReader.App/StagedBookUpdates.cs`, lines 544-551, "swap failed, entry kept for the next apply") still calls `ReportApply(entry, BookUpdateResult.Failed)` on every apply (line 549); PR #2602 (merged 2026-12-27) edited the file and kept that call. Small fix, not a slice: report Failed once per entry and version in that catch, not in `BookUpdateEvents.Report`, which counts every `Failed` on purpose. (Slice 591: docs/plan/slices/591-dino-book-update-failed-17-18.md)
