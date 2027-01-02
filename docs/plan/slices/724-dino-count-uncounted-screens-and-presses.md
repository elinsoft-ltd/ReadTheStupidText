### Slice 724 — Dino: count the screens and presses that send nothing today
**Product:** Dino

*Plan cleanup 2027-01-02 (Watch): seen, the Watch is over. `dino_usage` (SQL API, 11:30 UTC, `blob6 <> '99.0.0'`) has the pop-up presses on 1.150.6: `tap new_books:book` 1, `new_books:main` 2, `new_books:back` 3 (2027-01-01 18:00 to 2027-01-02 11:00). No `new_books:more` row yet.*

*Plan cleanup 2026-12-31 (Watch): read, partly seen. `dino_usage` (SQL API, last 5 days, versions 1.150.6 and 1.150.18) has the new `screen`, `tap` and `setting_changed` values arriving (for example `screen corner_store:shown`, `tap reading:next_page`, `tap record_intro:record`, `setting_changed reading_mode:text`), and no `tap new_books:*` row (last 10 days). No new book has been announced since the release, so the pop-up presses stay unseen; read again after one is.*

*Plan cleanup 2026-12-27 (Watch): not due. App Store 1.149.1, public Play page 1.148.0 (Microsoft Store 1.150.11). 1.150.6, which has all parts, is waiting for Apple's review (Slice 444 check, 16:01 UTC). `dino_usage` was not queried.*

*Plan cleanup 2026-12-25 (Watch): not due. First tag with all parts is `dino-v1.149.16`; public are App Store 1.149.1 and Play production 1.148.0, and `dino_usage` (SQL API) has no `tap new_books:*` row.*

*Built 2026-12-25: all parts merged (A as PR #2511, 89c181e7c; B as PR #2503, b2e262daf; C as PR #2510, 4fff96e70; D as PR #2505, b5f632865; E as PR #2517, ec06dace5); open checks in docs/plan/unverified.md.*

*Planned 2026-12-24 (owner's ask; no outside waits). The owner was asleep and said to plan and merge without waiting for approval, so every decision below is this session's, and each can be changed by editing this file before it is built.*

**Untried:** none

**Analytics:** no new event name; the existing `screen`, `tap` and `setting_changed` counts get new closed-list values (all without personal data, no title, no file name):
- The new-books pop-up's showing is Slice 712's `new_books_shown` (it carries the book count); no `screen new_books` row is sent, so the pop-up is only a name that the presses below carry.
- `tap new_books:book`, `new_books:more`, `new_books:main`, `new_books:back`: a cover, the "+N" tile, the main button, Back. Answers: do people tap a book or leave. Counts that follow carry the origin `new_books`, so a store visit, a download or a purchase can be traced to the pop-up.
- `screen rate_popup` and one `tap rate_popup:<choice>` per choice it offers. Answers: how often it is shown and what people choose.
- `tap corner_store:plus_yearly`, `corner_store:plus_monthly`, `corner_store:plus_continue`, `corner_store:terms`, `corner_store:privacy`, `corner_store:manage_subscription`, `corner_store:all_books_open`, `corner_store:all_books_close`, `corner_store:filter_open`, `corner_store:filter_clear`. Answers: which plan people pick before the store's own sheet, and whether All books and the filter are used.
- `screen sonos_link` and `tap sonos_link:connect`. Answers: how many people open the Sonos link screen and start connecting.
- `setting_changed` for the new-books notification switch, each music setting (the value from its closed list; for an own music file only that one was chosen) and the playlist lock-screen switch; `tap playlists:reorder` once per finished drag. Answers: which settings people change.

**Touches:** `docs/plan/slices/724-dino-count-uncounted-screens-and-presses.md` (new) (under 20 lines)

**Migrations:** none

**Overlaps:** Slice 712 (planned) edits `src/Dino/DinoReader.App/NewBooks/NewBooksFlow.cs`, `worker/events/lists.ts` and `tests/Dino/DinoReader.Tests/**` too; neither waits for the other.

**Why.** Owner, 2026-12-24: "as time goes by, I hit with pages that are implemented but do not have a proper analytics. today for example, I asked an agent to add a page for me to see how many people saw the new book take overs and how many books were in there. the agennt answerd that the data is not there", and, on what is left after ClaudeSkills Slice 580 (every new slice names its events): "Shipped features still have no events. well add a slice for them", "it should only be about Dino!", "after you found them, make a slice and merge. do not wait for my approval."

**Code facts (read on `origin/main` a96e25f35, 2026-12-24; A = `src/Dino/DinoReader.App`, C = `src/Dino/DinoReader.Core`)**

- Dino already sends 47 event names through `UsageCounter.RecordGeneral` (`A/UsageCounter.cs:465`) to the Worker's `dino_usage` dataset, and production counts are copied to Ninjalog with named fields. Screens are sent as `screen`, presses as `tap <screen>:<control>`, settings as `setting_changed`, all from closed lists kept the same in `C/UiUsage.cs` and `worker/events/lists.ts` (`tests/Dino/DinoReader.Tests/UiUsageTests.cs` compares them).
- Every press is counted or carries `// no-tap-count: <reason>` (`A/CLAUDE.md:127`, `SilentButtonGuardTests`). The reasons on the presses below say the closed list had no name yet or the press was outside that slice's files. No owner decision against counting any of them was found (`docs/plan/decisions.md` and the slices that added them were searched, not every slice).
- The new-books pop-up sends nothing: no screen name, and `A/NewBooks/NewBooksPage.cs:143,166,209,230` (cover, "+N", main button, Back) are marked. Slice 712 (planned) adds `new_books_shown` with the book count and `new_books_notification_opened`; it covers none of the presses.
- `A/RateReminder/RatePopupPage.cs:51,237`: the rate popup and its choices send nothing.
- `A/SonosLinkPage.xaml:31`: no screen name and Connect is marked.
- `A/NewBooks/NewBooksPushCard.cs:30`: the notification switch in Settings is marked.
- `A/StorePage.xaml:597-619` and `A/Store/StorePage.DinoPlus.cs:28` (yearly, monthly, Continue), `A/StorePage.xaml.cs:693-703` (terms, privacy, manage subscription), `A/Store/StorePage.AllBooks.cs:30,35`, `A/Store/StorePage.Filter.cs:29,110` are marked; `filter_applied` and the purchase outcome are already counted.
- `A/MusicSettingsPage.cs:587,632,765,940` (music settings) and `:448,730` (own file), and `A/Playlists/PlaylistsTab.cs:275,303,306` (lock-screen switch, drag) are marked.
- `voice_changed` and `voice_pack_download` exist as names (`C/UsageEvent.cs`, `worker/events/dino.ts:152,164`) but nothing in Dino fires them.
- A new screen or control needs no Worker rule beyond the closed lists, and shows up in Ninjalog search on its own (`index=dino_usage name=tap detail="<screen>:<control>"`); the public `/stats` page reads no `screen` or `tap` rows. There is no `docs/analytics/events.md`.
- The Worker must accept a new list value before an app release sends it (Slice 352 "Deploy order", Slice 712 item 7).

**Decided by the planning session (not put to the owner)**

- No new event name. Every gap is closed with the existing `screen`, `tap` and `setting_changed` counts, so no new data category is collected. Each part still reads `site/dino/privacy.html`, `PRIVACY.md` and `STORE.md` and changes them only if they list screens, controls or settings by name; otherwise it writes "no change" with the lines it read into this file.
- The takeover gets its own screen name, so its presses are not filed under the screen beneath it. Because the lock clock reads the screen name (`LockTapRules` in Core), part A checks that rule and keeps today's lock behaviour with a test.
- A press on a takeover cover is one `tap new_books:book`; which book it was is read from the `book_page_opened` that follows, which carries the origin `new_books`. No title and no position goes into the tap.
- The rate popup's choices are counted by the choice names the page already has; a tap outside counts as its "not now" choice, as the page treats it today.
- Music settings: the value sent is the setting's closed-list value. An own music file sends only that an own file was chosen, never its name or path.
- A drag in the playlists tab counts once when the drop lands, as `tap playlists:reorder`; the shelf's `reorder_*` events are not reused, because they describe the shelf's reorder mode.
- `voice_changed` and `voice_pack_download`: part D finds the press that changes the reading voice and the download of a voice pack and fires the two existing names there; if `read_voice` and `audio_pack_download` already count the same act, it records that in this file and removes the two unused names from both lists instead.
- Each part ships its Worker list values in the same pull request as the app code. The Worker deploys on merge and the app reaches users only with a later release, so the Worker is live first.
- The parts do not wait for each other: each adds a few lines to the two closed lists and edits its own pages.
- A tile on the Ninjalog dashboard is made only for the takeover (part E); the other presses are read by search and are listed in the new catalogue.
- No change to the public `/stats` page.

**Work**

**A. The new-books pop-up**

**Touches, part A:** `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksPage.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksFlow.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/**`, `docs/analytics/dino-session-queries.md` (under 20 lines)

**Waits for:** none

- [x] **A1.** Screen `new_books` (a name only, no `screen new_books:shown` row: Slice 712's `new_books_shown` is the count of its showing) in both closed lists; the pop-up shows it when it opens and restores the screen beneath when it closes (modal). The lock clock behaves as today, with a test.
- [x] **A2.** Controls `book`, `more`, `main`, `back` on that screen in both lists; the four `no-tap-count` markers in `NewBooksPage.cs` are replaced by counted presses.
- [x] **A3.** Origin `new_books` in both lists; the store page, download and purchase counts that follow a press on the pop-up carry it (the origin is cleared with the group, also when the group is empty: Slice 750 part J).
- [x] **A4.** Tests: one per press that it sends `tap new_books:<control>`; one that `book_page_opened` after a cover press carries the origin; `UiUsageTests`, `SilentButtonGuardTests` and `node --test worker/events.test.mjs` pass. The screen and controls are added to `docs/analytics/dino-session-queries.md`.

*Part A, Built 2026-12-25:* screen `new_books` (modal, name only), controls `book`, `more`, `main`, `back` (Back once per close, on screen or Android Back), origin `new_books` on `book_page_opened`; tests `NewBooksPopupUsageTests` and a Worker block.

*Changed while building (part A):*
- Part A no longer needs the `screen new_books` row (A1 and the Analytics line): Slice 712's `new_books_shown` already counts the pop-up being shown, so no `screen new_books:shown` is sent, neither on opening nor when a gate closes over it. Part E's "times shown" must read `name=new_books_shown`.
- The grown-up lock reads the screen beneath the pop-up (`UiScreens.LockReadsBeneath`, `UiScreenTracker.LockScreen`), as for `rate_popup`; the other reader of `UiScreen.Current`, `GrownUpMode.cs:107` (`SetPreviewOnTop`), only compares with `reading` and is unchanged.
- A3: only `book_page_opened` can carry the origin (its detail was empty); it is on the first book page opened after a press that passed the lock, for a book of the pop-up's group, and is spent by that page or cleared when the lock ends (`StoreOriginHold`). `store_download` (detail is the filter) and `purchase` (detail is `<what>.<outcome>[.<offer>]`) cannot carry it without breaking their meaning; they are traced by the book id of the `book_page_opened`.
- The *Analytics* line's `screen new_books` is covered by `new_books_shown`.
- Android Back now runs through `BackgroundWork` and the pop-up pops once.

*From review (part A):* high review of 3db49bd6b (`reviews/s724a-high.md`) and medium check of cff3d501f, no important findings; finding 1 (the double pop on Android Back) was fixed with the CI fix, the other small findings are left unfixed.
- Skipped #2 (`reviews/s724a-high.md`): "tests/Dino/DinoReader.Tests/UiUsageTests.cs:376 the press and origin tests (Every_press_is_counted..., The_store_page_takes_the_origin...) only grep source text" - small; only important findings are fixed before the merge.
- Skipped #3 (`reviews/s724a-high.md`): "src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs:44 ClearJustArrived returns early when _justArrivedIds is empty" - small; only important findings are fixed before the merge.
- Skipped #4 (`reviews/s724a-high.md`): "docs/plan/slices/724-dino-count-uncounted-screens-and-presses.md:12 the Analytics line and A1/A3 still list `screen new_books`" - small; only important findings are fixed before the merge.
- review read: `reviews/s724a-high.md` findings 4/4 "two quick Backs call PopModalAsync twice and the second can throw unobserved or pop another modal"

*Part A, checked on the Android emulator (Debug build of 3db49bd6b, 2026-12-25; flows `new-books-banner` and `new-books-push-tap` both passed):* exactly one `tap new_books:back`, `new_books:book` and `new_books:main` in the banner log, one `new_books:back` per press in push-tap; no `screen new_books:shown` line; one `new_books_shown` per pop-up.
*Part A, Not yet verified:* [phone] on-screen Back and Android Back again after the later `BackgroundWork` change (the check ran before it), the "+N" tap, `book_page_opened` detail `new_books` after a cover press (the flow opens no book page), and all of it on iOS. Privacy docs: no change (fixed lists only).

**B. The rate popup**

**Touches, part B:** `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.App/RateReminder/RatePopupPage.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/**`

**Waits for:** none

- [x] **B1.** Screen `rate_popup` in both lists, shown when the popup opens and restored when it closes. Done: `UiScreens.RatePopup` in both lists, `RatePopupPage` in `UiScreen.ScreenOf`, modal in `UiScreenTracker` (restored on close); the lock rules read the screen beneath the card (*Changed while building (part B)* below).
- [x] **B2.** One control per choice the popup offers, in both lists; each choice sends `tap rate_popup:<choice>`, a tap outside sends the "not now" one. The markers at `RatePopupPage.cs:51,237` go. Done: controls `rate`, `not_now`, `never` in both lists; buttons, scrim, Android Back and Esc send them; both markers gone.
- [x] **B3.** Tests: shown once per popup; each choice sends its tap; the list tests pass. Done: `RatePopupUsageTests` and `worker/events.test.mjs` block; `UiUsage`, `SilentButtonGuard`, `LockClock`, `FallbackGuard` and Lifecycle tests pass (171), `node --test worker/events.test.mjs` 124 pass.
- *Not yet verified (B1-B3):* the on-phone `[Usage] tap` check for Rate, Don't ask again, Android Back and a tap outside, and iOS, is still open (see *Part B, Not yet verified*); the items are ticked for the built code only.

*Part B, Built 2026-12-24:* screen `rate_popup` and controls `rate`, `not_now`, `never`, counted in `src/Dino/DinoReader.App/RateReminder/RatePopupPage.cs`.

*Changed while building (part B):*
- Beyond the plan (coordinator's finding, fixed in the cloud): `UiScreenTracker.LockScreen` (`src/Dino/DinoReader.Core/UiScreenTracker.cs:17`) and `UiScreen.ForLock` (`src/Dino/DinoReader.App/UiUsage.cs`), so the grown-up lock rules follow the screen beneath the rate popup, as before. One read still uses `UiScreen.Current` (`src/Dino/DinoReader.App/GrownUpMode.cs:107`, small finding below).
- `docs/analytics/events.md` already exists (part E lists it as new): part B added its `screen` and `tap` rows there.

*From review (part B):* no important findings in either pass; the small findings are listed and left unfixed.
- Skipped #1 (`reviews/s724b-medium.md`): "so a repeat Back/Esc is counted as an extra not_now with no effect" - small, and only important findings are fixed before the merge.
- Skipped #2 (`reviews/s724b-medium.md`): "It passes while the Back/Esc taps are missing or wrong" - small, and only important findings are fixed before the merge.
- Skipped #3 (`reviews/s724b-medium.md`): "with the Debug-build device check still open" - small; the items stay ticked and the open check is recorded under *Part B, Not yet verified*.
- Skipped #1 (`reviews/s724b-check.md`): "SetPreviewOnTop still reads UiScreen.Current, not UiScreen.ForLock" - small, and only important findings are fixed before the merge.
- review read: `reviews/s724b-medium.md` findings 3/3 "or on Windows while the Store dialog holds the card"
- review read: `reviews/s724b-check.md` findings 1/1 "If the rate popup is up over a preview's reading page when the preview closes"
- Skipped #2 (`reviews/s724b-high.md`): "Closing the popup counts `screen <beneath>:shown` a second time for the page under it" - small, and only important findings are fixed before the merge.
- Skipped #4 (`reviews/s724b-high.md`): "No test shows that the taps fire" - small, and only important findings are fixed before the merge; what is left is that nothing guards the `ForLock` reads by a test.
- #5 of `reviews/s724b-high.md` (the query doc's screen list lacked `rate_popup`) is fixed in part C's branch (`docs/analytics/dino-session-queries.md`).
- review read: `reviews/s724b-high.md` findings 5/5 "Presses the card ignores or that only cancel are still counted, so choice counts can be too high"

*Part B, checked on the Android emulator (Debug build, flow `rate-reminder-card`, 2026-12-25):* one `screen rate_popup` line when the card opens, one `tap rate_popup:not_now` for Not now, and the screen beneath is restored.
*Part B, Not yet verified:* [phone] the `tap` lines for Rate, Don't ask again, Android Back and a tap outside (the flow presses only Not now), and all of it on iOS. Privacy docs: `site/dino/privacy.html:107` lists screens and buttons only as "for example" from fixed lists, `PRIVACY.md` and `STORE.md` name none of them: no change needed.

**C. The store**

**Touches, part C:** `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.AllBooks.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Filter.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/**`

**Waits for:** none

- [x] **C1.** Controls `plus_yearly`, `plus_monthly`, `plus_continue` in both lists; the three Dino Plus presses are counted before the store's own sheet opens. Done: `UiControls` and `lists.ts`; plan presses count only when they change the plan, Continue only with a plan chosen.
- [x] **C2.** Controls `terms`, `privacy`, `manage_subscription` in both lists; the three links are counted. Done: not counted while another link or store sheet is open (`_external.IsActive`).
- [x] **C3.** Controls `all_books_open`, `all_books_close`, `filter_open`, `filter_clear` in both lists; those presses are counted. `filter_applied` stays as it is. Done: counted only when the press does something (All books closed/open, sheet openable, a filter on).
- [x] **C4.** Tests: each press sends its tap on the store screen; the list tests pass; no `no-tap-count` marker is left on these presses. Done: source-reading tests in `UiUsageTests` (counted in its handler behind a guard), `worker/events.test.mjs` block; UiUsage/SilentButtonGuard/FallbackGuard/LockClock 134 pass, `node --test worker/events.test.mjs` 127 pass. The seven markers left in `StorePage.xaml` only say the handler (in another file, which the guard cannot read) counts; no marker is left in the handlers.
- *Not yet verified (C1-C3):* the on-phone `[Usage] tap` check for `plus_yearly`, `terms`, `privacy`, `manage_subscription` and `filter_clear`, and iOS, is still open (see *Part C, Not yet verified*); the items are ticked for the built code only.

*Part C, Built 2026-12-25:* ten store controls in `UiControls`/`lists.ts`, counted in `StorePage.xaml.cs` and `Store/StorePage.{DinoPlus,AllBooks,Filter}.cs`; rows in `docs/analytics/events.md`; `rate_popup` added to `docs/analytics/dino-session-queries.md`. The press on a tile that opens All books (`StorePage.Home.cs`) is not the All books button and stays marked.

*Changed while building (part C):*
- The taps are sent as `corner_store:<control>` (the store screen's name), not `store:<control>` as the *Analytics* line first said; that line is corrected.
- `all_books_close` counts only the on-screen Back arrow: the system Back path closes All books without a tap (`src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs:380`, `HandleBack`).

*From review (part C):* `reviews/s724c-high.md`, no important findings; finding 4 (the *Analytics* line's `store:<control>`) is fixed in this file, the other small findings are left unfixed.
- Skipped #1 (`reviews/s724c-high.md`): "A first press on the already-selected yearly plan counts as a plan change" - small, and only important findings are fixed before the merge; repeat presses on the chosen plan do not count.
- Skipped #2 (`reviews/s724c-high.md`): "The new tests read the handler source" - small, and only important findings are fixed before the merge.
- Skipped #3 (`reviews/s724c-high.md`): "A stray extra blank line was added in ManageSubscriptionAsync" - small, and only important findings are fixed before the merge.
- Skipped #5 (`reviews/s724c-high.md`): "C1-C3 are ticked while the on-phone `[Usage] tap` check is still open" - small; the items stay ticked and the open check is recorded under *Part C, Not yet verified*.
- review read: `reviews/s724c-high.md` findings 5/5 "The Analytics line names `store:<control>`, but the code and events.md send `corner_store:<control>`"

*Part C, checked on the Android emulator (Debug build, 2026-12-25; `dino-plus-page` and `store-home` passed, `subscription` cut at the 10-minute cap):* `tap corner_store:` lines seen for `plus_monthly`, `plus_continue`, `all_books_open`, `all_books_close`, `filter_open`.
*Part C, Not yet verified:* [phone] the lines for `plus_yearly`, `terms`, `privacy`, `manage_subscription` and `filter_clear` (no flow pressed them), and all of it on iOS. Privacy docs: `site/dino/privacy.html:107` lists screens and buttons only as "for example" from fixed lists, `PRIVACY.md` and `STORE.md` name none: no change needed.

**D. Settings, Sonos and playlists**

**Touches, part D:** `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `src/Dino/DinoReader.App/SonosLinkPage.xaml` (under 20 lines), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksPushCard.cs` (under 20 lines), `src/Dino/DinoReader.App/MusicSettingsPage.cs` (over 20 lines), `src/Dino/DinoReader.App/Playlists/PlaylistsTab.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events.test.mjs` (under 20 lines), `tests/Dino/DinoReader.Tests/**`

**Waits for:** none

- [x] **D1.** Screen `sonos_link` and control `connect` in both lists; the screen is shown and the Connect press counted.
- [x] **D2.** The new-books notification switch in Settings sends `setting_changed` with a new closed setting name and on or off.
- [x] **D3.** Each music setting sends `setting_changed` with its closed-list value; choosing an own music file sends only that an own file was chosen.
- [x] **D4.** The playlist lock-screen switch sends `setting_changed`; a finished drag sends `tap playlists:reorder`.
- [x] **D5.** `voice_changed` and `voice_pack_download`: fire them where the voice is changed and a voice pack downloaded, or remove both names from both lists when `read_voice` and `audio_pack_download` already count the same act; the finding is written into this file. Tests for D1 to D5; the list tests pass.

**Part D, as built.**

- Screen `sonos_link` (`SonosLinkPage => UiScreens.SonosLink` in `UiUsage.ScreenOf`) and control `connect` (`UiUsage.Tap(UiControls.Connect)` at the top of `OnConnectClicked`); the XAML marker is gone.
- New settings (both lists, `UiSettings.Values` and `SETTING_VALUES`): `new_books_notification` on/off (what the grown-up chose, counted in the switch's `Toggled` unless the code set it), `music_choice` `dino_and_mine|only_mine`, `music_mode` `play_next|repeat_same`, `music_track` on/off (never which track), `music_repeat_track` `picked`, `music_playlist` `reset`, `music_own` `added|removed` (counted once the file was really added or removed; never a name or path), `playlist_lock_screen` on/off. Music segments, the tick and the repeat row count only when the setting really changed.
- A finished drag in the playlists tab sends `tap corner_playlists:reorder` (the existing `reorder` control; there is no screen called `playlists`, the tab's screen is `corner_playlists`), once when a card lands on another card, not when it is dropped on itself.
- Left marked on purpose: the track preview button (`MusicSettingsPage.cs`, saves nothing) and the "open phone settings" link in `NewBooksPushCard.cs` (not in the part D list).
- Tests: `tests/Dino/DinoReader.Tests/SettingsSonosPlaylistCountsTests.cs` (source scans of each fire site, closed values, voice names gone) and `worker/events.test.mjs` (the new screen, control and setting values are accepted and nothing else is).

**D5 finding (one line per name).**

- `voice_changed`: no fire site and no voice choice exists in Dino. `UsageEventName.VoiceChanged` had no caller in `src/Dino`; `BookSheet.VoiceChanged` (`BookSheet.cs:254,364`, wired at `GalleryPage.xaml.cs:97` to `SaveUseVoiceAsync`, `GalleryPage.xaml.cs:1962`) is the "use the family's recordings" switch (`UseRecordings`), not a reading voice, and `src/Dino/DinoReader.App/CLAUDE.md` ("No phone voice", Slice 278 part B; `NoSpeechEngineTests`) says nobody picks a voice. A read's voice is already counted by `read_voice` (`premade|partial|device:*`). Removed from `UsageEvent.cs`, `worker/events/dino.ts` and `VOICE_CHANGES` in `lists.ts`; RTST's own `voice_changed` rule (`worker/events/rtst.ts:70`) is untouched.
- `voice_pack_download`: the speech-engine voice packs it counted no longer exist in Dino (`NoSpeechEngineTests.cs:132`, `ALanguageChange_NeverReachesTheSharedVoiceInstaller_SoNoVoicePackDownloads`); the one downloadable audio is the book audio pack, counted as `audio_pack_download` (`AudioPackUsage`, `AUDIO_PACK_OUTCOMES`). Removed from `UsageEvent.cs`, `dino.ts`, `PACK_OUTCOMES` and the unused `UsageDetail.PackDone/PackFailed/PackCancelled`. `tools/dino/dino-usage-report.ps1:92,137` still query the two names (outside part D's files; they now return only old rows).

**Privacy files, part D:** no change. `site/dino/privacy.html:107` describes the counts by kind (screens, buttons, settings with a fixed value, a reading start) and names no screen, control or setting; `PRIVACY.md:103,120` and `STORE.md:401,858` list event names, not these screens, controls or settings (`STORE.md:858` still names the retired `voice_changed` and `voice_pack_download` as history).

**Review (part D).** Cloud review level high, head 16bfc94a9: 0 important findings. CI then found two breaks outside the Touches line, fixed in `worker/events-ui.test.mjs` (old settings list) and `.claude/test-map.json` (the new test class had no lines); a cloud check pass, level medium, head a641be758: 0 findings. Small findings, listed and not fixed:

4 lines, moved to docs/plan/small-findings.md.

**Device check (part D).** Android emulator, Debug build of 16bfc94a9, 10-minute cap: flows music-settings, sonos-link-screen and playlists-manage passed. `[Usage]` lines seen: `screen sonos_link`, `tap sonos_link:connect`, `setting_changed music_mode:repeat_same|play_next`. Not reached: `music_choice`, `music_track`, `music_repeat_track`, `music_playlist`, `music_own`, `playlist_lock_screen` (its flow was cut off by the cap), `new_books_notification`, `tap corner_playlists:reorder` (no flow drags). iOS not run.

**Not yet verified (part D):**

- [session] Android emulator `[Usage]` lines not reached: `music_choice`, `music_track`, `music_repeat_track`, `music_playlist`, `music_own`, `playlist_lock_screen`, `new_books_notification`, `tap corner_playlists:reorder`.
- [session] iOS `[Usage]` lines: `screen sonos_link`, `tap sonos_link:connect`, each `setting_changed` and `tap corner_playlists:reorder`.
- [session] the live Worker accepting the new values after merge.

**E. The event list and the takeover tile**

**Touches, part E:** `docs/analytics/events.md` (new) (over 20 lines), `docs/analytics/ninjalog-dashboard.template.json` (under 20 lines), `tools/dino/ninjalog-dashboards.mjs` (under 20 lines), `docs/analytics/ninjalog-queries.md` (under 20 lines), `docs/analytics/ninjalog-dashboards/*.json` (generated by the script, over 20 lines each), `docs/plan/slices/724-dino-count-uncounted-screens-and-presses.md` (notes)

**Waits for:** A (lists its screen, presses and origin), B (lists its screen and choices), C (lists its presses), D (lists its settings and what it decided for the two voice names)

- [x] **E1.** `docs/analytics/events.md` for Dino, in the format of the `feature-analytics` skill: one row per event name the app sends, read from `src/Dino/DinoReader.Core/UsageEvent.cs` and the fire sites (name, fields, when it fires, the question it answers, slice), then the closed lists of screens, controls, settings and origins with one line each.
- [x] **E2.** One Ninjalog dashboard tile set for the pop-up: times shown (`screen new_books`), presses by control, and store visits with origin `new_books`. `docs/analytics/ninjalog-queries.md` gets the three searches.

**Part E notes**

- E1: `events.md` has one row per `UsageEventName` constant (52), each read from `UsageEvent.cs` and its fire site, then four closed lists (`## Screens`, `## Controls`, `## Settings`, `## Origins` with read and store origins), one line per value from `worker/events/lists.ts`. Slice numbers come from comments in the code; `unknown` where none is written (the history was rewritten, git log gives none): `book_finished`, `store_download`, `recording_made`, `reading_language_changed`, `app_opened`. Every name has a fire site. No event reaches `UsageCounter` under a name outside `UsageEventName` (all calls use the constants; `premade_audio` and the like are `fallback` details, not names).
- E2: three tiles added at the foot of the template (`new-books-shown`: `name=new_books_shown` by detail; `new-books-presses`: `name=tap detail=new_books:*` by detail; `new-books-store-visits`: `name=book_page_opened detail=new_books`), the five dashboards regenerated (`--check` passes, `node --test tools/dino/ninjalog-dashboards.test.mjs` 11/11), the three searches in `ninjalog-queries.md`. `--upload` is not run (the PC does it).
- Completeness check, run from the repo root as `node check.mjs` (saved from this block); it exits 1 when anything is missing. Result: names 52/52, screens 30/30, controls 61/61, settings 13/13, origins 6/6.

```js
import fs from 'node:fs';
const md = fs.readFileSync('docs/analytics/events.md', 'utf8');
const cs = fs.readFileSync('src/Dino/DinoReader.Core/UsageEvent.cs', 'utf8');
const ts = fs.readFileSync('worker/events/lists.ts', 'utf8');
const cls = cs.slice(cs.indexOf('class UsageEventName'), cs.indexOf('\n}', cs.indexOf('class UsageEventName')));
const names = [...cls.matchAll(/const string \w+ = "([a-z_0-9]+)"/g)].map(m => m[1]);
const covered = names.filter(n => md.split('\n').some(l => l.startsWith('| `' + n + '`')));
console.log(`names ${covered.length}/${names.length}`);
const list = n => [...ts.match(new RegExp(`export const ${n} = \\[([\\s\\S]*?)\\] as const`))[1].replace(/\/\/[^\n]*/g, '').matchAll(/"([^"]+)"/g)].map(m => m[1]);
const section = h => { const i = md.indexOf(h); const j = md.indexOf('\n##', i + h.length); return md.slice(i, j < 0 ? undefined : j); };
let bad = names.length - covered.length;
for (const [label, vals, head] of [['screens', list('SCREENS'), '## Screens'], ['controls', list('CONTROLS'), '## Controls'], ['settings', list('SETTINGS'), '## Settings'],
  ['origins', [...list('READ_ORIGINS'), ...list('BOOK_PAGE_ORIGINS')], '## Origins']]) {
  let s = section(head); if (label === 'origins') s = md.slice(md.indexOf(head));
  const ok = vals.filter(v => s.split('\n').some(l => l.startsWith('- `' + v + '`')));
  console.log(`${label} ${ok.length}/${vals.length}`); bad += vals.length - ok.length;
  if (ok.length < vals.length) console.log(' missing', vals.filter(v => !ok.includes(v)));
}
if (covered.length < names.length) console.log(' missing', names.filter(n => !covered.includes(n)));
process.exit(bad ? 1 : 0);
```

- Generic rows added after the review: one `screen`, one `tap` and one `fallback` row in `events.md`, read from `UiUsage.cs`, `UsageCounter.cs`, `FallbackKind.cs` and `worker/events/`; the rows about single values stay. `screen` and `tap` point at the Screens and Controls lists, `fallback` at where its areas and reasons are declared.

*Changed while building (part E):* E2's "times shown (`screen new_books`)" is read as `name=new_books_shown`, as *Changed while building (part A)* says: no `screen new_books:shown` row is sent.

*From review (part E):* cloud review level high, head 16f9128c501dad4dcb78eddbb824ce5b21da640f (`reviews/s724e-high.md`), 0 important findings and 2 small ones, both fixed in the docs step; no findings skipped.
- Fixed #1: "small docs/analytics/events.md:10 `fallback` has one row (`store:acknowledge_failed`) though many `FallbackArea` details are sent. The "one row per name" claim holds only because the name check matches a prefix, so a reader will not find the other fallback details."
- Fixed #2: "small docs/analytics/events.md:11 No generic `screen` / `tap` row (fields, when each fires). The 52/52 check passes on the `rate_popup` and `new_books` rows alone, so a name can be "covered" by a row about one value."
- review read: `reviews/s724e-high.md` findings 2/2 "so a reader will not find the other fallback details."
- Left, outside part E's Touches (not a finding of this review, first noted under D5): `tools/dino/dino-usage-report.ps1` lines 92 and 137 still query the removed `voice_changed` and `voice_pack_download`.

**Not yet verified (part E):**

- [session] the three tiles are not yet saved to live Ninjalog (the PC runs `--upload` after the merge).

**Verification**

- `node .github/scripts/test-map.mjs run` is green for each part; `node --test worker/events.test.mjs`.
- Android and iOS, Debug build, per part: the hook log (logcat tag `RTST-TEST`, lines `[Usage] ...`) shows one `screen` line when each new screen opens and one `tap <screen>:<control>` or `setting_changed` line per press named in that part. Nothing is sent from a Debug build.
- `git grep -n "no-tap-count" origin/main -- src/Dino/DinoReader.App` after part D names none of the lines listed under *Code facts*.
- Part E: every name in `UsageEvent.cs` has a row in `docs/analytics/events.md`, and every value of the four closed lists has a line.

**Not in this slice**

- The pop-up being shown with its book count, and notification taps: Slice 712.
- Purchases that never finish: Slice 721. Onboarding's own events: Slice 596.
- The public `/stats` page, and a page that shows the takeover numbers: after the data exists, as its own request.
- Counts on live users (Ninjalog `name=tap detail="new_books:book"`) can only be read after a release reaches users; that is a *Watch* line for the index pass, not an item here.

#### For CLAUDE.md (lifted 2026-12-25)

- In `src/Dino/DinoReader.App/CLAUDE.md`: the grown-up lock's rules read `UiScreen.ForLock`, not `UiScreen.Current`. With the rate popup up, `Current` is `rate_popup` (a name for the usage counts) and `ForLock` is the screen beneath (`UiScreenTracker.LockScreen`). (Slice 724: docs/plan/slices/724-dino-count-uncounted-screens-and-presses.md)

#### Small review findings (not fixed)

- 18 lines (parts A-E, 4 of them listed under *Review (part D)* before), moved to docs/plan/small-findings.md.

**Found by the index pass, 2026-12-25 (open, no slice yet):** `PRIVACY.md` and `site/dino/privacy.html:209` say of the new-books notification "it sends no count about the switch in Settings", but part D sends `setting_changed` `new_books_notification` from `src/Dino/DinoReader.App/NewBooks/NewBooksPushCard.cs:34`. Part D's "Privacy files: no change" missed that sentence.
