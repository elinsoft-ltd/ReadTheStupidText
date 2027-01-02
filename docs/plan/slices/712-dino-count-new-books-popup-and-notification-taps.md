### Slice 712 — Dino: count the new-books pop-up, how many books it held, and taps on the notification
**Product:** Dino

*Plan cleanup 2027-01-02 (Watch): half seen. `dino_usage` (SQL API, 11:32 UTC, `blob6 <> '99.0.0'`) has 6 `new_books_shown` rows on 1.150.6, all detail `start`, with `count` (`double3`) 1 to 10. No `new_books_notification_opened` row and no `notification` pop-up yet, about two hours after the first send (run 53279738475, 09:40 UTC). The Watch stays for the notification tap only.*

*Plan cleanup 2026-12-31 (Watch): the store condition is met (App Store 1.150.6, public Play page 1.150.18), and `dino_usage` (SQL API, last 10 days) has no `new_books_shown` or `new_books_notification_opened` row. No notification has gone out since (run 52817249570, 2026-12-30: "no new books this week ... nothing sent"). Not seen; the Watch stays, read again after the next notification that announces a book (first chance: Saturday 2027-01-02).*

*Plan cleanup 2026-12-27 (Watch): not due. App Store 1.149.1, public Play page 1.148.0 (Microsoft Store 1.150.11). 1.150.6, which has the change, is waiting for Apple's review (Slice 444 check, 16:01 UTC). `dino_usage` was not queried.*

*Plan cleanup 2026-12-25 (Watch): not due. First tag with the change is `dino-v1.149.15`; public are App Store 1.149.1 and Play production 1.148.0, and `dino_usage` (SQL API) has no `new_books_shown` or `new_books_notification_opened` row.*

*Plan cleanup 2026-12-23: not started (no PR, no branch), keep open. The code facts were re-read on `origin/main` f79253957 and hold; the dashboard `new-book-notifications` was read live (6 widgets, its first tile counts `notify_ask`). Item 8 no longer waits on the release, and the after-release data check moved out to a plan* Watch *line.*

*Built 2026-12-25: merged as PR #2497 (81d5966b5); item 7 (the Worker with the new rules live) confirmed 2026-12-25; the iOS check was not run and is in docs/plan/unverified.md.*

**Untried:** none

**Touches:** `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `src/Dino/DinoReader.Core/NewBooksUsage.cs` (new, under 120 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksFlow.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksPushRouter.cs` (under 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/**`, `worker/events/lists.ts` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events.test.mjs` (over 20 lines), `tests/Dino/DinoReader.Tests/**`, `.claude/test-map.json`, `site/dino/privacy.html` (under 20 lines), `PRIVACY.md` (under 20 lines), `STORE.md` (under 20 lines)

**Migrations:** none

**Overlaps:** Slice 709 changes `NewBooksPushController` and the question page, not the pop-up or the tap. Either can go first.

**Why.** Owner, 2026-12-23: "add a page on ninja logs for number of people who enabled notifications and for how many have seen the new books notification and how many saw new books pop up and how many books was in that popup", then "add them to the plan". The Ninjalog dashboard `new-book-notifications` ("New book notifications") exists and shows the first number, from `notify_ask` (Slice 692). The other three are not in the log: nothing counts them.

**Code facts** (read on `origin/main` f0d44d7, 2026-12-23)

- The pop-up is `NewBooksPage`, the takeover of Slice 470. `NewBooksFlow.ShowAsync` is the one place it opens, both from a cold start (`ShowOnColdStartAsync`) and from a notification tap (`ShowSinceAsync`). After the page is pushed it calls `NewBooksRules.RecordShown`, and `slots.Total` holds the real number of books, including those behind the "+N more" tile. Only a Debug log line records it.
- A notification tap arrives at `NewBooksPushRouter.Receive(DateTimeOffset)`, from `MainActivity` on Android and the notification delegate on iOS. Only a Debug log line records it.
- `App.OpenNewBooksFromPushAsync` calls `ShowSinceAsync` again until the pop-up shows, and falls back to the cold-start pop-up when it gives up. So one tap can mean several tries.
- `UsageCounter.RecordGeneral` already takes a `count`. The Worker keeps it only for a rule with `counts: true`; `deviceCount: false` leaves the other number out.
- The Worker drops an event name it does not know.
- A notification that arrives while the app is open is not shown on iOS.

**Decisions**

- Decided by this session: the notification number is "opened" (tapped), not "seen". The app has no dependable signal for someone who saw the notification and did not tap it.
- Decided by this session: no install or person id is added. The counts stay anonymous, so the numbers are pop-ups shown and notifications opened. The pop-up shows once per batch of books and waits 7 days, so pop-ups shown in one week is close to people. A tap ignores that wait.

**Work items**

- [x] **1.** New event `new_books_shown`, about no book. Detail is where it came from: `start` or `notification`. `count` is `slots.Total`. Counted once, in `NewBooksFlow.ShowAsync`, right after `RecordShown`; a pop-up that was skipped or failed to open counts nothing. The cold-start fallback after a tap that gave up counts as `start`.
- [x] **2.** New event `new_books_notification_opened`, about no book, no detail. Counted once per tap that carries a valid release time, when the tap is received, not on each try to show the pop-up. A tap that started the app is counted too, once the counter exists. It is counted even when the pop-up cannot open (no network, no books), so the gap between the two is visible.
- [x] **3.** Worker: rules for both names, with a closed list for `start` and `notification`, and `counts: true, deviceCount: false` on `new_books_shown`. Tests hold the app's and the Worker's lists equal, as for `notify_ask`.
- [x] **4.** Both go through `UsageCounter`, so the grown-up's usage-counts switch, the remote switch and the production-only gate apply. A failed count never stops the pop-up or the tap.
- [x] **5.** Add both counts to `site/dino/privacy.html`, `PRIVACY.md` and `STORE.md`.
- [x] **6.** Tests: one count per pop-up with the real number of books (1, 5 and 7, where 7 shows four covers and "+3"); none when it is skipped or the push fails; the right detail for each way in; one count per tap when showing takes several tries; one for a tap that started the app; none for a message without a release time.
- [x] **7.** Release order: the Worker with the new rules is live before the app version that sends them, or the first counts are lost. *Verified 2026-12-25: the batch release of 78569de called the Workers Builds deploy hook at 02:36:06Z, build e98d6118 ended success, `wrangler deployments list` shows a deployment at 02:36:44Z, https://dinoreader.sirous.uk/dino/privacy.html serves the `data-slice="712"` text from that commit, and `release-dino.yml` run 51710518557 succeeded.*
- [x] **8.** At merge, without waiting for store approval or for data (an empty tile is expected), add to the Ninjalog dashboard `new-book-notifications`: notifications opened, pop-ups shown (split by `start` and `notification`), and books per pop-up (pop-ups by `count`, and the average). Leave out `version=99.0.0`, as the other tiles do. The new tiles say which date and version they count from. *Done 2026-12-24: dashboard saved and read back with 10 widgets; the 4 new ones are `Notifications opened` (`name=new_books_notification_opened`), `Books per pop-up, average` (`stats avg(count)`), `New-books pop-ups shown, per day` (`timechart count by detail`) and `Pop-ups by how many books they held` (`stats count by count`), all with `version!=99.0.0` and the note "Counted from 24 Dec 2026 (Slice 712), in Dino versions released after 1.149.14". Dashboard: https://app.ninjalog.dev/t/ashkan-sirous/dino-book-reader/-/d/new-book-notifications*

**Verification**

- `node .github/scripts/test-map.mjs run` is green; `node --test worker/events.test.mjs`.
- [x] Android, Debug build: `new-books-banner` and `new-books-push-tap` still pass, and the hook log shows one count per pop-up and one per tap. *(S21, Debug build of c9afcfc, 2026-12-24: `new-books-banner` passed with 3 pop-ups and exactly 3 `count new_books_shown from=start` (counts 3, 3, 7); `new-books-push-tap` passed with 2 taps, exactly 2 `count new_books_notification_opened` and 2 `shown from=notification count=3`; no batch sent, `not sent: DebugBuild`.)*
- [ ] iOS, Debug build: the same two flows. Not run, no iOS device or harness on the PC.
- *(Moved 2026-12-23 to a plan* Watch *line; it does not keep this slice open.)* Ninjalog after release: `index=dino_usage name=new_books_shown` has rows whose `count` is 1 or more, and after the next Saturday notification `name=new_books_notification_opened` has rows. If no one taps that week, say so; do not tick it as seen.

#### Built

All six code items shipped. `new_books_shown` is counted in `NewBooksFlow.ShowAsync` right after `RecordShown`, with `count` = `slots.Total` and detail `start` or `notification`. `new_books_notification_opened` is counted once per valid tap in `NewBooksPushRouter.Receive`, through `NewBooksTapCount` in `NewBooksUsage.cs`. The Worker has rules for both names, with `new_books_shown` as `counts: true, deviceCount: false`. Both go through `UsageCounter`. Privacy text updated in `site/dino/privacy.html`, `PRIVACY.md` and `STORE.md`. Both events are in `docs/analytics/events.md`.

#### Reviews

Cloud review `high` on 632870bb: 0 important. Its small findings 1 and 2 (Work item 6 not tested by behaviour) were fixed anyway. Cloud check pass `medium` on c9afcfc: 0 important. A second cloud check pass on the head with `main` merged in (daf9886) found 1 important (the public privacy text still denied the new counts), fixed in c8121d1; it also noted a visible "Slice 712:" label in the privacy page, removed in the same commit.

Fixed finding #1 (s712-medium-2.md): PRIVACY.md site/dino/privacy.html - tests/Dino/DinoReader.Tests/NewBooksUsageTests.cs

third review: code conflict with main (Slice 486) in worker/events.test.mjs and worker/events/lists.ts

*From review:* no findings skipped. The check pass on the merged head (68a7a6f) found 0 important and one small one: `NewBooksUsageTests` runs twice (listed in `dino-store`, also matched by `dino-shelf`).

#### Small review findings (not fixed)

- 2 lines, moved to docs/plan/small-findings.md.

#### For CLAUDE.md

None.

#### For README.md

None.

**Not yet verified:**

- [phone] The same two flows (`new-books-banner`, `new-books-push-tap`) on iOS: no iOS device or harness on the PC.
- [phone] A real notification tap, on Android and iOS, including a tap that starts the app before the counter exists (the debug hook calls `Receive` after the app started).
- [session] After release, `index=dino_usage name=new_books_shown` has rows with `count` 1 or more, and after the next Saturday notification `name=new_books_notification_opened` has rows (tracked as a plan Watch line).
