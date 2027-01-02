# Analytics events

| Event | Fields | When it fires | Question it answers | Slice |
| --- | --- | --- | --- | --- |
| `audio_pack_download` | detail (`queued`, `started`, `done`, `failed:<reason>`, `cancelled`, `not_fitting`), book, language, count (the pack version) | each download step of a store book's sound pack; `queued` when the download has to wait behind another; `not_fitting` when the pack came down whole but was made for another text than the phone's and was thrown away; for a sound download beside a book's own download `cancelled` is only the grown-up's Cancel, so there a `started` with no end means the book's own download ended first, or the book or pack was removed; on the path that is not beside a book, stops where nobody pressed Cancel (such as leaving a preview or a shelf restart) are still counted as `cancelled` | did the app ever ask for the pack, and how did the download go | 267, 720 |
| `record_line` | detail `<line>:<action>` (line `title` or `ending`; action `shown`, `record`, `stop`, `record_again`, `play`, `play_old`, `keep_old`, `next`, `skip`, `done`, `back`, `use_dino`, `undo`, `recorded`), book, language | the book's name step or the ending step of the Record screen is on screen (`shown`, once per showing), a button on it is tapped (`play_old` and `keep_old` are the two buttons beside a new take; `back` also counts the swipe to the step before in "Listen and change", and an iOS edge swipe that leaves the screen from the title or ending step), or its take is kept (`recorded`) | how many families record the title and the ending, how many skip them, and where they leave | 486 |
| `record_save_failed` | detail `<where>:<outcome>` (where `first`, `next`, `back_swipe`, `leave`; outcome `shown`, `retry_saved`, `retry_failed`, `left_unsaved`), book, language | saving a take on the Record screen failed (`shown`: the person is told, with Try again), then what became of it: saved on Try again (`retry_saved`), failed again (`retry_failed`) or not saved in the end (`left_unsaved`: left without saving, replaced by a new take, dropped with Keep the old one, or the page no longer visible so it could not ask); `next` also covers the save that Undo makes first | how often saving a take fails, and whether the take is saved in the end | 735 |
| `spoken_line` | detail `<line>:<voice>` (line `title`, `ending` or `now_story`; voice `family` or `narrator`), book, language | the title or ending clip of a read starts playing | how often families hear their own title and ending instead of the narrator's | 486 |
| `book_closed` | detail `<reason>.<stage>` (reason `coming`, `failed`, `offline`, `newer_app`, `not_listed`; stage `shown`, `tap`, `update`, `arrived`, `failed`, `left`), book, language (the reading language), count (how many of the family's languages have the book's sound on the phone) | a store book is first drawn closed in a shelf visit (`shown`); a tap on its dark cover (`tap`) or on the update it leads to (`update`); a language change to a language it has no sound in (`tap`); a wait inside the book ends (`arrived`, `failed`, `left`); not sent for the demo read | how many books the door keeps closed and why, how many taps and updates that brings, and how often the sound then arrived | 801 |
| `pack_wait` | detail (`installed`, `cancelled`, `left`, `gave_up`), book, language, count (whole seconds waited until the pack was settled, not the time the read was held after that) | a read that waited for its sound pack stops waiting; not sent for the demo read | how many reads waited, how each wait ended and how long it took | 720, 750 |
| `purchase` | detail `<what>.<outcome>[.<offer>]`, outcomes now including `abandoned`; `seconds` on a settled outcome; `deviceCount` = store code on `failed` and, since Slice 754, on `cancelled` (900009: the person stopped the check before the store's sheet, or the shelf locked before it opened); a press that the check ended before the sheet is `failed` with 900007 (the store did not answer the check), 900008 (an earlier purchase is waiting for approval), or the store's own refusal, 3 (Google Play) or 200103 (iOS); a Buy on a locked shelf book that finds no book or product is `started` and `failed` too, with 900004 (the store was not reached) or 900005 (not for sale), although no sheet opened; `ownedUnread` = true (`double18` = 1) when the store's sheet opened although the store had not said what the account owns. Buy pressed on something already being finished is `already_owned`, not `failed` (Slice 754). Book: `book.*` names the book bought (source `shelf`); since Slice 793 `sub_monthly.*` and `sub_yearly.*` name the book whose page the Dino Plus page was opened from (source `shelf`, language `und`) and no book (source `none`) from any other place or an app before it; `restore.*` and `code.*` never name one. A locked shelf book that only Dino Plus has shows no Buy and counts no purchase (Slice 793) | A started buy settles, by the store's answer or by a later store read | How does every started purchase end, and why did the failed ones fail? Which books bring subscribers? | 721, 754, 793 |
| `store_list` | detail `<live\|saved\|none>:<wait bucket>` (buckets as `wait_shown`), language `und`, no book | once per visit to the shop: when a book list is first on screen (`live` the server's, `saved` the phone's own copy), or `none` when the visit ends, or the app goes to the background, before any list came. A page over the shop, a redraw, a retry or coming back from the background is the same visit | do people see books, how fast, and from where | 754 |
| `store_offer` | detail `buy`, `loading`, `unpriced`, `blocked` or `not_sold`, language `und`, no book | once per visit to the shop, its best state: `buy` (a price with a Buy button) at once, any other when the visit ends or the app goes to the background. `loading`: prices still on their way (also when no list ever came); `unpriced`: books for sale but no price; `blocked`: the store takes no payment on this device; `not_sold`: nothing here is for sale to this person (all free, owned or included) | do people see a price with a Buy button | 754 |
| `payments_blocked` | detail the platform (`android`, `ios`, `windows`), language `und`, no book | the text that says this device cannot pay is on screen, once per run of the app: Google Play has no billing here (Android), or purchases are turned off in Screen Time (iOS) | how many people cannot pay, by country and platform | 754 |
| `purchase_finishing` | detail `<shown\|listed\|ruled_out>:<book\|plan>`, language `und`, no book | a purchase the store took but does not list yet: `shown` when it is first said to be "being finished", then once at its end, `listed` (the store lists it) or `ruled_out` (a certain answer says it is not there) | how often a paid purchase is listed late, and how often never | 754 |
| `fallback` | detail `<area>:<reason>` (both closed lists, declared as `FallbackArea` and `FallbackReason` in `src/Shared/Sirous.Reading.Application/Usage/FallbackKind.cs`; the Worker's `FALLBACK_AREAS` and `FALLBACK_REASONS` in `worker/events/lists.ts`), with a third part only as `library:<reason>:<book id>` (story and backup reasons), `store:prices_missing:<price groups>` (since Slice 793 a paid book with no buy product, only in Dino Plus, is never a missing price) or `store:buy_ask_failed:<book id>`; book and source (a store book, the grown-up's own book or none); language; count (times in the session); `deviceCount` (the store's code, only on `store:billing_error` and `store:acknowledge_failed`); `textVersion`, `packVersion`, `missedPosition` (only on `premade_audio` rows) | a feature fell back to something else; the first of each area, reason, book and language in a session is queued at once, and one that happened again gets one more row with the session total | where and why do features fall back, and how often | 273, 793 |
| `fallback` `store:*` | since Slice 754 also `failSource` (`double12`: 1 our_server, 2 google, 3 apple, 4 microsoft, 5 app = the phone itself), `failSite` (`double13`: 1 other, 2 book_list, 3 cover, 4 inside_picture, 5 book_file, 6 book_update, 7 saved_list, 8 shop_page, 9 prices, 10 owned, 11 buy, 12 redeem, 13 manage, 14 plan_end, 15 acknowledge), `httpStatus` (`double14`, 100-599, -1 none), `network` (`double15`: 1 offline, 2 wifi, 3 cellular, 4 ethernet, 5 other; the phone's at the moment the call failed, not when the row was sent), `tryNo` (`double16`, 1-9: which try of a job the app retries, the book list or the price and purchase read, 1 for the first and starting again after a good read; -1 for a call nobody retries), `elapsedMs` (`double17`, -1 none); 0 in a list column = not said (an older app). Read `double12` with `double15`: the source is who was asked, not who is at fault, so a row with `double15` = 1 (offline) is the phone's missing connection, never our server's or a store's failure (`store_no_network` with `our_server` and Wi-Fi or mobile data = the phone had a network and the connection still could not be made). `double9`-`double11` are -1 on these rows. `deviceCount` 900010 on `store:billing_error` = an iPhone price request with no answer in time | a call to a store or to our server for the shop failed. Counted once per session for each reason, source and call site, then one more row with the total, so take `MAX(double3)` per session, reason, `double12` and `double13`. One failed load of the book list is one row, with the number of its last try | which side failed (our server, Google, Apple, Microsoft, the phone or its network), what it answered and how long it took | 754 |
| `fallback` `store:acknowledge_failed` | `deviceCount` = Play's response code | Google Play refuses to acknowledge a paid purchase (Android) | Are paid purchases at risk of being refunded? | 721 |
| `screen` | detail `<screen>:<action>` (a screen from Screens below; action `shown` or `quick_upgraded`, and on `sonos_link` also how the link ended), language `und`, no book | `shown`: the screen on view changes to a named one, also when a pop-up closes and the screen beneath returns (not after `rate_popup`, `new_books` or `slow_popup`, which never leave the screen beneath, Slice 750 J1; `new_books` sends no `shown` of its own). `quick_upgraded`: the shelf, when a quick first book is replaced by its standard package. The closed list also holds `next`, `back`, `skip` and `close`, which nothing sends | which screens people open, and how often | 352, 750 |
| `tap` | detail `<screen>:<control>` (a screen from Screens and a control from Controls below), language `und`, no book | a counted button or control is pressed on a named screen | what do people press on each screen | 352 |
| `screen` `rate_popup` | detail `rate_popup:shown` | the rate popup opens | How often is the popup shown? | 724 |
| `tap` `rate_popup` | detail `rate_popup:rate`, `rate_popup:not_now`, `rate_popup:never` | a choice on the rate popup; a tap outside, Android Back and Esc count as `not_now`; a press the popup does not take (while it closes, or Rate while the store's dialog holds it) is not counted (Slice 750 J1) | What do people choose? | 724, 750 |
| `tap` `corner_settings` | detail `corner_settings:rate_dino` | the "Rate Dino" row at the end of Settings is tapped, counted at the tap (so also when the store then does not open); the generic `corner_settings:settings_row` is sent too. No opened or failed store event; a timeout or error of the store open sends `fallback` `ui:tap_failed` | How many people go to rate from Settings? | 827 |
| `tap` `new_books` | detail `new_books:book`, `new_books:more`, `new_books:main`, `new_books:back` | a cover, the "+N" tile, the main button or Back (on screen or Android Back, once per close) on the new-books pop-up; the screen name has no `screen new_books:shown` row (Slice 712's `new_books_shown` is the showing) | do people tap a book, go to the store or leave? | 724 |
| `screen` `sonos_link` | detail `sonos_link:handback`, `sonos_link:result_returned`, `sonos_link:result_failed`, `sonos_link:result_cancelled`, `sonos_link:callback_opened`, `sonos_link:callback_failed` | the linked home is handed to Sonos: `handback` the grown-up gate was passed and the app starts the return to Sonos (both routes, Android and iOS, once per link; it carries the real platform and app version); `result_returned` the result went back to the Sonos app that started Dino (Android); `result_failed` that result could not be returned (Android); `result_cancelled` Back on the link screen answered "cancelled" to the Sonos app that waited for a result and closed Dino's window, once per Back (Android; Slice 823); `callback_opened` the callback address was opened instead (every platform); `callback_failed` that address could not be opened, because nothing takes it or the opening threw (every platform, once per try, since Connect tries again). Nothing about the home or the account is sent | how do links end, which route (result or address), and how often does the way back to Sonos fail? | 766, 780, 823 |
| `screen` `sonos_link` (Plus rule) | detail `sonos_link:plus_offered`, `sonos_link:plus_opened`, `sonos_link:plus_taken`, `sonos_link:plus_left`, `sonos_link:store_not_reached`, `sonos_link:plus_refused`, `sonos_link:reconnect_shown`; country, platform and app version as for every screen count; no code, proof, claim or home | `plus_offered`: Connect read the store and it says the account has no running plan, so Plus is offered and nothing is linked; `plus_opened`: the grown-up took the offer (past the gate) and the Dino Plus page opens; `plus_taken` / `plus_left`: after the trip to the Plus page the next store read found a running plan / still none (counted once per trip); `store_not_reached`: Connect stopped with "try again" because the store was not reached or had not said what the account owns; `plus_refused`: the Worker answered 403 (Plus needed) although the store read said otherwise; `reconnect_shown`: the page opened when the kept 3-month date had passed. Android and iPhone alike; Windows sends the grown-up to the phone and counts none of them | how many homes meet the Plus rule at Connect, how many take Plus and how many are stopped by the store | 771 |
| `book_page_opened` origin | detail `new_books`, `preview_end` (else empty) | `new_books`: the first book page the Store opens after a press on the pop-up passed the lock, for a book of its group. `preview_end`: that book's page, opened after "For grown-ups" at the end of a preview from the child's shelf passed the lock (only apps of 1.152.x and before send it: since Slice 805 no preview starts on the shelf; the detail stays accepted). Spent by the first book page, cleared when the lock ends. `store_download` (detail is the filter) and `purchase` (detail is `<what>.<outcome>`) cannot carry it | which store visits began on the pop-up; does the shelf lead to the page | 724, 775 |
| `new_books_shown` | detail (`start`, `notification`), count (books in the pop-up) | the new-books pop-up is shown, once per pop-up, from a cold start or a notification tap | how many pop-ups were shown, from where, and how many books each held | 712 |
| `new_books_notification_opened` | none | a new-books notification is tapped (a tap with a valid release time, counted once even if the pop-up cannot open) | how many new-books notifications were opened | 712 |
| `tap` `corner_store` | detail `corner_store:plus_yearly` | the yearly plan on the Dino Plus page is pressed and it was not the plan the page showed as chosen (so repeat presses, and the first press on the preselected yearly plan, do not count; Slice 750 J1) | Which plan do people pick before the store's sheet? | 724, 750 |
| `tap` `corner_store` | detail `corner_store:plus_monthly` | the monthly plan on the Dino Plus page is pressed and it was not the plan the page showed as chosen (Slice 750 J1) | Which plan do people pick before the store's sheet? | 724, 750 |
| `tap` `corner_store` | detail `corner_store:plus_continue` | Continue on the Dino Plus page is pressed with a plan chosen, before the store's own sheet opens | How many people go on to the store's sheet? | 724 |
| `tap` `corner_store` | detail `corner_store:terms` | the subscription terms link is pressed (not while another link or store sheet is open) | Do people read the terms? | 724 |
| `tap` `corner_store` | detail `corner_store:privacy` | the subscription privacy link is pressed (not while another link or store sheet is open) | Do people read the privacy page? | 724 |
| `tap` `corner_store` | detail `corner_store:manage_subscription` | Manage subscription is pressed (not while another link or store sheet is open) | Do subscribers open the store's subscription page? | 724 |
| `tap` `corner_store` | detail `corner_store:all_books_open` | the All books button on the store home is pressed while All books is closed | Is All books used? | 724 |
| `tap` `corner_store` | detail `corner_store:all_books_close` | the on-screen Back arrow on All books is pressed while it is open (the system Back closes All books without a tap) | Do people leave All books by Back? | 724 |
| `tap` `corner_store` | detail `corner_store:filter_open` | Add filter on All books opens the filter sheet | Is the filter used? | 724 |
| `tap` `corner_store` | detail `corner_store:filter_clear` | Clear all is pressed while a filter is on | Do people start the filter over? | 724 |
| `tap` `corner_store` | detail `corner_store:like_see_all` | "See all" beside "If you like this one" is pressed on a two-pane book page (unfolded Duo or foldable) | Do people go from a book to all books? | 698 |
| `book_opened` | detail (read origin, see Origins), book, source, language | a book's reading page is shown for the first time in that open | how many books are opened and from where | 352 |
| `book_finished` | book, source, language | the reader reaches the end of a book | how many books are read to the end | unknown |
| `book_first_finish` | book, language (shelf books only) | the phone's first finish of a store book | how many store books are ever finished | 643 |
| `book_replayed` | book, language (shelf books only) | a store book is started again after the phone finished it once | do families read a book again | 643 |
| `book_started_month` | book, language (shelf books only) | a store book is started for the first time in 30 days | do books stay in use over a month | 643 |
| `store_download` | detail (`none`, `age`, `author`, `age+author`: the store filters on), book, language (shelf) | a store book is downloaded to the shelf | which books are fetched and with which filter | unknown |
| `own_book_added` | detail `<kind>:<page bucket>` (kind photo, pdf, scan, typed, docx, txt, mixed, restore; bucket 1, 2-5, 6-10, 11+; `restore` counts a book a backup put back), source own | an own book is saved (or put back by a backup restore, one per book) | how families add their own books and how long they are | 178, 191 |
| `recording_made` | detail (page-count bucket 1, 2-5, 6-10, 11+), book, language | a family recording of a book is saved | how many books get a family voice | unknown |
| `reading_language_changed` | language (the new reading language), detail (the reading language before the change), no book | the reading language is changed on the Language page | which reading languages are chosen | unknown |
| `start_time` | count (whole seconds), detail (`picture`: the start picture was on screen until the first page's first layout; `picture_expired`: its 60 s limit closed it first; `no_picture`: it never showed), no book, no language; Windows only | once per launch, when the first page has its first layout: seconds from the process start | how long a Windows start takes, whether the PCs that start twice are the slow ones, and whether the start picture showed | 764 |
| `app_opened` | language, OS major version, no book | each cold start of the app | how many launches there are | unknown |
| `install_source` | detail (a campaign name such as `tiktok-parents-en-2701`, or `google-ads`, `apple-ads`, `organic`, `other`, `unavailable`), language `und`, no book | once per install, when the store has said where it came from (Android; on iPhone, Apple's answer `apple-ads` or `organic`; `unavailable` after three launches with no answer) | where installs come from | 756 |
| field `installCampaign` | the same value, on every count once it is known (Ninjalog only; absent on older builds and on Windows) | with every other count | do people from a campaign finish setup, finish a book, start a trial, buy | 756 |
| `wait_shown` | detail `<stage>:<seconds bucket>` (stages `preparing_voice`, `stalled`, `downloading_model`, `translating`, `reading_pictures`, `saving`, `getting_file`, `getting_quick_file`), language `und`, no book | a wait indicator has been on screen (sent when it ends) | which waits do people sit through and for how long | 148 |
| `wait_cancelled` | same detail as `wait_shown`, language `und`, no book | the grown-up cancels a wait | which waits make people give up | 148 |
| `store_download_resume` | detail `<file>:<outcome>` (files `book`, `audio`; outcomes `resumed`, `restarted`, `gave_up`), language `und`, no book | one download of a user's store run that was cut and then carried on from the bytes on disk (`resumed`), had to start again from zero (`restarted`), or ran out of retries (`gave_up`); not counted for a download that was never cut, nor for shelf audio, book updates or previews, nor when the grown-up cancels | how often a dropped download carries on, by country | 739 |
| `download_cancel_shown` | no detail, a store book and its language | the book page first shows Cancel in a download run of a user's store download | on how many downloads Cancel could be used | 739 |
| `download_cancel_tapped` | detail `purchase_wait`, `network_wait`, `book` or `audio`, a store book and its language | the grown-up presses Cancel on the book page during that part of the download | where people give up | 739 |
| `store_download_ended` | detail `done`, `failed`, `cancelled` or `audio_cancelled`, a store book and its language | once per download run started on the store page (not a run it only joined, not shelf audio, updates or previews) | how downloads end | 739 |
| `kept_free` | detail `shelf`, `download`, `update` or `refused`, a store book and its language | when a kept free book opens on the shelf for the first time in a run, downloads again, updates, or is refused by our server; the Worker accepts it since Slice 773 part B, and the app sends it from part A (#2818) | how many families rely on their old free books, and whether any is locked out | 773 |
| `store_download_time` | detail `<stage>:<seconds bucket>` (stages `purchase_check`, `book_fetch`, `book_import`, `audio_fetch`, `audio_unpack`; buckets as `wait_shown`), language `und`, no book | one finished stage of a user's store download (audio stages once per pack); not for shelf audio, book updates or previews; a store-page tap that joins a download the background queue or first-book prefetch already started adds no stage times | where the time of a store download goes, by country | 739 |
| `intro_started` | detail (`first_run`, `replay`), no book | the first-run intro begins (or is replayed) | how many installs start the intro | 155 |
| `intro_step` | detail `<step>:<tried or skipped>`; steps `language`, `story_languages`, `listen`, `voice`, `notifications` (`books` and `corner` are retired: only apps released before their removal send them) | a setup step is left | how far do people get in the setup, and which step do they skip | 362, 629, 701 |
| `intro_ended` | detail (`finished`, `skipped_all`), no book | the intro ends | how many finish the intro | 155 |
| `notify_ask` | detail `<where>:<answer>` (where `onboarding`, `unlock`; answer `yes_allowed`, `yes_blocked`, `not_now`), no book | the new-book news page is answered | do grown-ups allow new-book news | 692 |
| `book_list_sync` | detail `<how>:<result>` (how `first`, `changes`; result `ok`, `failed`, `count_differs`), `count` the books received, `seconds` the whole seconds the read took, language `und`, no book | a read of the book list from the books API ends | does every phone get its list, how slow is it, how much is sent | 789 |
| `tour_step` | detail one step name: `free_book`, `book_menu`, or `done` for the tour ending; no book. (`playlists`, `settings` and `lock` are only the Worker's list for older apps: since Slice 778 this app never sends them, and a saved retired step sends nothing) | the tour after setup, or (Slice 701 part F) the tour an old-app install begins at its first grown-up unlock, reaches a stop for the first time in a run of the app, and when the tap on the dots ends it (production builds only; taps on the targets count as the usual `book` and `book_more` presses) | how far do grown-ups get in the two-stop tour | 701, 778 |
| `shelf_arrived` | detail `<ready>:<first quality>` (ready `none`, `some`, `all`; first quality `quick`, `standard`, `hd`); no book | 20 seconds after the shelf (the child's or the grown-up's Books list) first shows with at least one book added after setup, during the tour or after it; taken whether or not the shelf is still in front then; a book still downloading or failed is not ready; once per install (production builds only) | how many of the added books can be opened shortly after the parent first sees them on the shelf | 596 |
| `download_plan` | detail `<device>:<plan>` (device `phone`, `tablet`, a PC counts as `tablet`; plan `normal`, `slow`, `high_only`); no book | the first book of an app run judges the internet, or the first book is fetched with "only high quality" on; once per app run | how many families are on slow internet, and which plan they get | 596 |
| `first_download` | detail `<quality>:<result>` (quality as above; result `done`, `failed`, `retried` for a book that came after an earlier failed try); no book | each try of a background download of a new book ends; a cancel is not counted | do the background downloads work, and does trying again help | 596 |
| `quality_upgrade` | detail `<from>:<to>:<result>` (from `quick`, `standard`; to `standard`, `hd`; result `done`, `failed`); no book | the better copy of a book is on the shelf, or its fetch or swap failed | do books that came in low or standard quality get better later | 596 |
| `story_languages_set` | language (the app language), detail `<how many>:<intro or settings>` | Continue on the setup's story languages step, and leaving the Settings page after a change (each added language also counts one `story_language_added`) | how many families read in more than one language | 173, 701 |
| `story_language_added` | language (the one added), no book | one count per story language added when the set is saved | which story languages are added | 173 |
| `story_language_switched` | book (or none), language (the one switched to) | a story language is picked while reading or on the gallery, or with a flag on the first run's listen step (no book, screen `reading`) | do families read in more than one language | 173, 701 |
| `store_story_language` | language (the story language shown), no book, no detail | the shop shows its books in a story language other than the app language, once per language per app run | how many families browse the shop in another language, and which | 698 |
| `shop_language_pick` | detail `<where>:<outcome>` (where `home`, `all_books`, `book_page`, `preview`, `search`, `author`; outcome `saved`, `cancelled`, `failed`), language (the one chosen), no book | a grown-up picks on the shop's flag button (saved, or the menu closed with no pick = cancelled) or on a preview's switch (saved after the sound loaded, cancelled or failed); picking the language already shown counts nothing | do families switch the shop's language, and does a preview switch work | 698, 776 |
| `read_started` | detail (read origin), book, source, language | playback of a book starts | how many reads start and from where | 250, 352 |
| `read_paused` | book, source, seconds (audio played since the last paused or stopped row) | playback is paused | how long people listen before a pause | 250, 288 |
| `read_resumed` | book, source | playback resumes after a pause | do people come back after a pause | 250 |
| `read_stopped` | detail (`left_book`, `finished`, `cancelled`, `language_changed`, `restarted`, `window_stopped`, `skipped`, `failed`, `other`), book, source, seconds | playback stops | why and when reads end | 250, 288 |
| `book_left` | book, source | the reading page is left | where in a session people leave a book | 250 |
| `book_listened` | book, source, language (no seconds) | a reading reaches 30 s of played audio, once per reading | how many reads are real listens | 288 |
| `read_voice` | detail (`premade`, `partial`, `device:no_pack`, `device:pack_failed`, `device:text_mismatch`, `device:clip_missing`; since Slice 801 `device:newer_app`, the store's sound needs a newer app, and `device:delisted`, the store no longer lists the book, both counted as `device:no_pack` before; a silent piece of such a read sends `fallback` `premade_audio:newer_app` or `premade_audio:delisted`), count (pieces read by clips), deviceCount (pieces by the device voice), book | a read starts (after its voice is chosen) | how often the pre-made voice is used instead of the device voice | 267, 273 |
| `book_update` | detail `<result>:<from>:<to>` (result `staged`, `updated`, `skipped_edited`, `failed`, `skipped_schema`; versions only; `failed` at a swap that keeps failing is counted once per staged book and version from Slice 838, a marker file beside the staged package, removed with it), shelf book | a shelf book meets a newer text from the store | do book updates reach phones | 313 |
| `setting_changed` | detail `<setting>:<value>` (see Settings), no book | a setting is changed | which settings are used and how | 352 |
| `app_backgrounded` | detail (the screen name), no book | the app goes to the background | which screens people leave from | 352 |
| `app_resumed` | detail (the screen name), no book | the app comes back from the background | how long and on which screen people return | 352 |
| `prices_shown` | detail `<live|saved>:<try>`, no book, once per session | the store's prices are first shown in a session | are prices read live or from the saved copy | 647 |
| `prices_recovered` | detail `<reason>:<store code>` (of the first failure), no book, once per session | a price read that failed at first succeeds | why price reads fail first | 647 |
| `lock_closed` | detail `tap`, `after_buying`, `background` or `story`, no book | the visit's lock closes, once per real change from open to locked (never for a lock already closed) | what ends a visit | 774 |
| `gate_passed` | detail `lock`, `store_tab`, `settings_tab`, `playlists_tab`, `preview_end` (apps of 1.152.x and before only; Slice 805) or `other` (where the gate was opened from), no book | the grown-ups' question is answered right, once per showing of the gate | how many grown-ups get in, and from where | 774 |
| `gate_wrong_answer` | detail as `gate_passed`, never the answer typed, no book | an answer is sent and it is wrong, each time | is the question too hard | 774 |
| `gate_left` | detail as `gate_passed`, no book | the gate is left unanswered with "Back to my books", the system's Back or Esc, once per showing (not when the app closes the gate itself) | who gives up, and where | 774 |
| `reorder_entered` | detail (book-count bucket), no book | the shelf's reorder mode is entered | is reordering used | 604 |
| `reorder_moved` | no detail, no book | a book is moved in reorder mode | do people actually move books | 604 |
| `reorder_left` | detail (moved or not), no book | reorder mode is left | do people leave having moved something | 604 |
| `reorder_slow` | no detail, no book | the first 3 seconds of reorder mode dropped more than a quarter of their frames (sent once the 3 seconds passed) | is reorder mode smooth enough | 604 |
| `reorder_cover_restored` | no detail, no book | a book's cover that a Windows system drag had hidden was shown again because the drag's normal end (drop, drop completed) never came | how often Windows loses a drag's end (the cover would have stayed invisible) | 788 |
| `preview_started` | detail (`book_page`; since Slice 805 only this. `shelf` stays accepted for apps of Slice 775 to 1.152.x and is marked old; empty from apps before Slice 775), book, language (shelf) | a store book's preview starts playing, from the book page in the Store (from the child's shelf only in apps of 1.152.x and before) | how many previews are heard, and where they start | 648, 775 |
| `preview_finished` | book, language (shelf) | a preview plays to its end | do previews run to the end | 648 |
| `preview_end_choice` | detail (`back_to_books`, `for_grown_ups`; apps before Slice 775 send `buy`, `dino_plus`, `back`), book | "Back to my books" or "For grown-ups" is pressed at the end of a preview (of a preview from the book page, both return to that page) | do children hand the phone over | 648, 775 |
| `book_offer_state` | detail (`buy`: a price; `offer`: a price with the normal price crossed out; `plus_only`: the store answered and has no product for the book, so Preview and the Dino Plus card only; `connect`: the store has not answered, the connect note), book, language (shelf) | a paid book's page shows one of those states; counted once for each state a visit shows (not while prices load, never for a free book or a download) | what buyers see: how many books are Plus only or on offer | 775 |
| `after_purchase_choice` | detail (`shelf`: "Back to the shelf" locks Dino; `store`: "Keep looking in the store"), book, language (shelf) | "Thank you!" after a purchase the store finished, and one of its two buttons is pressed (a purchase that waits or is being finished shows no page and counts nothing) | what buyers do after buying | 775 |
| `paperback_shown` | detail (the link's language, one of the story languages; `en` also when the row says "in English"), book, language (shelf) | a book page shows the row "Buy the paperback, On Amazon"; counted once per page opening and link language, never on a redraw | is the Amazon row seen | 775 |
| `paperback_opened` | detail (the link's language, as above), book, language (shelf) | a tap on that row opened the Amazon page (one for each tap; a link that did not open counts nothing) | is the Amazon row used, for which books and languages | 775 |
| `dino_plus_opened` | detail (`book_page`, `member_badge`, `store_home`, `plans_link`; `preview_end` only from apps before Slice 775, which name no book); since Slice 793 `book_page` names the book whose page it was opened from (source `shelf`, language `und`), and that includes the book page a free preview's end leads to; the others and older apps no book (source `none`) | the Dino Plus page is opened | where Dino Plus visits come from, and which books bring them | 648, 793 |
| `dino_plus_plan` | detail (`yearly`, `monthly`: the plan picked), language `und`, no book | a plan is pressed by hand on the Dino Plus page and that changes the selected plan; the first, automatic selection and a press on the plan already selected count nothing | which plan people compare | 777 |
| `dino_plus_left` | detail (`yearly`, `monthly`: the plan selected at that moment), language `und`, no book | the Dino Plus page closes and the grown-up did not become a member: by its Close button or system Back, and also by closes the person did not choose as such, when the Store tab goes off screen (another tab, the shelf, the grown-up side ending or locking, or the gallery page disappearing, for which its code names the app in the background or a locked phone; not checked on a device). Once per opening; nothing when no plan is selected (prices still loading or failed) | how many visits end without buying, and with which plan selected | 777 |
| `filter_applied` | detail (filter id: `new`, `kids_favourite`, `popular`, `bedtime`, `animals`, `funny`, `fairy_tales`, `short_reads`, `free`, `not_on_shelf`), no book | a filter is applied on All books | which filters are used | 648 |
| `sonos_fault` | detail `<fault code>:<SOAP action>` (the action is one of the 29 Sonos SMAPI actions, exact case, else `unparsed`); platform `sonos`, country; no book, language or version (written by the Worker, `worker/sonos-fault-usage.ts`) | the Sonos service returns a fault (only with `telemetry.enabled`, production only) | which Sonos call fails, and with which fault | 479, 749 |
| `sonos_fault` (skipped play report) | detail `report_skipped:<reason>`: `report_skipped:update_only` (an in-progress report, not a finished play), `report_skipped:other_type` (neither `final` nor `update`), `report_skipped:no_id` (no item id, and its address is neither one of our books' sound addresses nor the `x-sonos-http:<our track id>.mp4?..` form a real player holds; another service's id and any other x-sonos form land here), `report_skipped:no_played_time`, `report_skipped:too_short` (under 30 s), `report_skipped:unknown_book`; platform `sonos`, country; no book, language, version, id or household (written by the Worker, `worker/sonos-fault-usage.ts`) | a Sonos player's `timePlayed` request holds a report that is not counted as a play: one row per reason and request, however many reports it holds (only with `telemetry.enabled`, production only) | why a play on Sonos has no `book_listened` row | 771 |
| `sonos_link` | detail (`app_link`, `confirm_ok`, `confirm_refused`, `token_retry`, `token_ok`, `token_failed`, `refresh`, `account_reported`, `login_missing`, `login_partial`, `login_other_home`, `login_old_token`, `reconnect_asked`, `reconnect_done`; the `login_*` details say why a Sonos call was refused as not logged in; `reconnect_asked` (Slice 771 B4) a home that connected 3 calendar months ago or more was told to connect again (a browse, getMediaURI, token refresh or the first request of a play), `reconnect_done` such a home connected again; and, Slice 766 item 7, `refused:<call>:<reason>` for a link the flow refuses: `refused:app_link:` `no_household`, `bad_callback`, `no_state` (old rows only: since Slice 771 F1 a callback with no state is accepted), `unavailable`; `refused:confirm:` `bad_request`, `not_subscription`, `subscription_inactive` (the plan ended), `unknown_link`, `rate_limited`, `unavailable` (the store could not be asked), `no_plan` (Slice 771: "Sonos needs Plus" is on and the Connect had no Plus); `refused:token:` `bad_request`, `not_linked`, `unavailable`, `three_months`; `refused:browse:` `three_months`; `refused:play:` `no_proof` (a home linked with no plan), `ended` (its plan ended), `three_months` (the first request of a play from a home over the limit), `store_not_reached` (Slice 771; counted only while the rule is on; a reason name only, never a home id, token or proof); written beside `confirm_refused` and `token_failed`, never an address, code, state or household); platform `sonos`, country, app version from the confirm body only; no book or language (written by the Worker, `worker/sonos-fault-usage.ts`) | a step of linking a Sonos home happens (only with `telemetry.enabled`, production only); `account_reported` when Sonos calls `reportAccountAction`; a `login_*` detail when a Sonos call is refused as not logged in | how far a Sonos link gets | 479, 759, 766 |

# Closed lists

Every value the app may send in a count's screen, control, setting or origin; the Worker's lists are `worker/events/lists.ts`, the app's `src/Dino/DinoReader.Core/UiUsage.cs`.

## Screens

`screen` and `app_backgrounded`/`app_resumed` carry a screen; a `tap` detail is `<screen>:<control>`. Slice 352.

- `intro_1`
- `intro_2`
- `intro_3`
- `intro_4`
- `first_run`
- `first_books` (retired: only apps released before Slice 701 send it)
- `shelf`
- `reading`
- `corner_books`
- `corner_store`
- `corner_settings`
- `corner_playlists`
- `gate`
- `story_languages`
- `language`
- `reading_speed`
- `animal_sounds`
- `music`
- `record_intro`
- `record`
- `backup`
- `usage_counts`
- `about`
- `report_problem`
- `update`
- `close_question`
- `drop_language`
- `rate_popup` — the rate popup
- `sonos_link` — the speaker link page
- `new_books` — the new-books pop-up (a name for its presses; no `screen new_books:shown` row, its showing is `new_books_shown`)
- `slow_popup` — the slow-internet pop-up on a tablet or PC, once per install (Slice 596)

## Controls

The second half of a `tap` detail, `<screen>:<control>`. Slice 352; later ones Slice 724.

- `play` — Play pressed
- `pause` — Pause pressed
- `stop` — Stop pressed
- `next_page` — next page
- `previous_page` — previous page
- `sentence` — a sentence tapped
- `back` — Back
- `close` — Close
- `done` — Done
- `cancel` — Cancel
- `confirm` — Confirm
- `next` — Next
- `skip` — Skip
- `skip_all` — Skip all
- `try_it` — Try it
- `continue` — Continue
- `retry` — Retry
- `save` — Save
- `restore` — Restore
- `send` — Send
- `copy_code` — copy a code
- `update` — Update
- `download` — Download
- `delete` — Delete
- `filter` — a filter chip
- `language` — a language row
- `voice` — a voice row
- `speed` — a speed row
- `mode` — a reading-mode row
- `book` — a book cover
- `book_more` — the more-books control
- `read_now` — Read now
- `record` — Record
- `open_corner` — open the corner (grown-up area)
- `tab_books` — the Books tab
- `tab_store` — the Store tab
- `tab_settings` — the Settings tab
- `tab_playlists` — the Playlists tab
- `settings_row` — a settings row
- `toggle` — a switch
- `reorder` — reorder (on a playlist card: counted only when the drop moves a card, Slice 750 J1)
- `pick` — a pick
- `dismiss` — dismiss
- `gate_key` — a key of the grown-up lock
- `see_stories` — See stories
- `rate` — rate popup: Rate
- `not_now` — rate popup: Not now
- `never` — rate popup: Never
- `rate_dino` — the Rate Dino row in Settings (Slice 827)
- `plus_yearly` — Dino Plus yearly plan
- `plus_monthly` — Dino Plus monthly plan
- `plus_continue` — Dino Plus Continue
- `terms` — terms link
- `privacy` — privacy link
- `manage_subscription` — Manage subscription
- `all_books_open` — All books opened
- `all_books_close` — All books closed by its Back arrow
- `filter_open` — the filter sheet opens
- `filter_clear` — Clear all filters
- `like_see_all` — See all beside "If you like this one" (Slice 698 part C)
- `connect` — connect a speaker (Slice 724 part D; counted only when the press starts a connect, Slice 750 J1)
- `more` — the "+N" tile of the new-books pop-up
- `main` — the main button of the new-books pop-up
- `ok` — OK on the slow-internet pop-up (Slice 596)
- `high_only` — "Only download high quality" on the slow-internet pop-up
- `cover_retry` — the retry badge on the dark cover of a book that did not download
- `not_ready` — a tap on the dark cover of a book that is not here yet

## Settings

The detail of `setting_changed` is `<setting>:<value>`; the values allowed are listed after each setting.

- `usage_counts` — values: on / off
- `animal_sounds` — values: on / off
- `reading_speed` — values: slow, normal, fast
- `reading_mode` — values: text, picture, picture_text
- `app_language` — values: an app language code
- `new_books_notification` — values: on / off
- `music_choice` — values: dino_and_mine, only_mine
- `music_mode` — values: play_next, repeat_same
- `music_track` — values: on / off (sent only when the tick really changes, Slice 750 J1)
- `music_repeat_track` — values: picked
- `music_playlist` — values: reset
- `music_own` — values: added, removed
- `playlist_lock_screen` — values: on / off

## Origins

Where a read started (`book_opened`, `read_started` detail) and where a store visit began (`book_page_opened` detail).

### Read origins

- `wizard`
- `shelf`
- `corner`
- `resume`
- `next_book`

### Store origins

- `new_books` — a press on the new-books pop-up
- `preview_end` — "For grown-ups" at the end of a free preview
