# Privacy Policy — Read The Stupid Text

**Effective date:** 2 January 2027

Read The Stupid Text ("the app") reads text aloud. It ships as a Windows tray
utility, an Android app and an iPhone app. This policy explains how the app
handles your data on **all** platforms.

## The short version

**The Read The Stupid Text app does not ask for, collect or share personal information such as names, accounts, photos or recordings. Every request it makes carries the device's IP address, as all internet traffic does; the only place this project's server keeps that address is a
short technical request log, deleted within seven days (see *Server request log*
below).** It has no accounts and no advertising, and what you read, scan or type
never leaves your device: everything the app does with it happens **locally**.
The Windows, Android and iPhone apps send only small **anonymous counts** (no
names, no identifiers, nothing you read) that you can switch off (in the control
panel on Windows, in Settings on the phones); see *Anonymous usage counts* below. The
Android and iPhone apps (and Dino on Windows) can also send a **crash report** if the app crashes, on the same
switch; see *Crash reports* below. Like most web servers, this project's server
keeps a short technical log of requests, which can include the IP address, for at
most seven days; see *Server request log* below.

## What the app processes, and where

- **Text you select, copy, type, paste, or send via the hotkey** is read aloud
  and held only **in memory** for as long as it takes to speak it. It is not
  permanently logged or sent anywhere.
- **Uploaded files** (`.txt`, `.pdf`, `.docx`) are opened and parsed locally to
  extract their text. The file itself is never transmitted or copied anywhere
  by the app.
- **Camera scans** (Android and iPhone): a photo you take is read by on-device
  text recognition, which runs entirely on your phone: a downloaded language
  recognition pack, or Google's ML Kit on Android and Apple's Vision framework
  on iPhone while that pack is not installed. The photo is processed to extract
  text and is not uploaded, saved permanently, or shared — it exists only to be
  read aloud.
- **Translation** (Android and iPhone, off by default): when you turn on "Translate to my
  language", the app identifies the language of your text with Google's
  on-device ML Kit language identification and translates it with ML Kit's
  on-device translation, then reads the result. Both run entirely on your
  phone; your text is never sent to Google or anyone else. The translation is
  casual quality.
  On **Windows** (off by default) translation runs on your PC with offline Opus-MT and ElanMT translation models from
  downloaded translation packs (Persian is not covered); your text is never sent anywhere.
- **Speech synthesis is performed entirely on your device**, using a neural
  voice model that the app downloads once as a language pack. No text or audio is
  sent to any server or third party, on any platform.
- The app's **activity log** (an optional diagnostic view) lives in memory,
  shows recent read activity, and is cleared when the app closes.
- **Cached audio of read sentences (Android, iPhone and Windows):** to start reading sooner, the app keeps the
  audio it generated for sentences it has read on your device only, in the app's private
  storage, capped at 100 MB. It is removed when you clear the app's cache or storage (on
  Windows, when you uninstall the app), and it is never sent anywhere.
- **Settings** you choose (reading speed, selected voice, and platform toggles
  such as auto-read and launch-at-startup) are stored **locally** on your
  device. They never leave it.
- **Windows only — on-disk diagnostic logs:** the Windows app additionally
  writes two small local log files per day (system events and a per-read
  history) to help diagnose problems, kept for 7 days and then deleted
  automatically. Anything resembling a URL, email address, password, card
  number, or file path is automatically replaced with a short description
  (e.g. "an email address") before it's written. These files stay on your
  machine and are never transmitted anywhere.

## Network use

**Language packs, and the optional counts.** The Android, iPhone and Windows apps download the natural-voice
language pack for the language you choose on first launch (about 145 MB, so a
Wi-Fi connection is advisable). The Android and iPhone apps also download the text-recognition
pack for that language (up to about 85 MB, depending on the language). The download is a plain file request to this
project's public GitHub Releases page: no account, no identifier and none of
your text, images or scans is sent. (The apps' separate, optional usage counts,
which you can switch off, are described in *Anonymous usage counts*. For the requests
themselves, this project's server keeps only the short request log described next.)
Once a pack is installed the app works fully offline for reading and makes no network requests for the pack (it does not even re-check the catalog); the only other requests are the usage counts and the small settings file they ask for, and none if you switch them off. Until it arrives, and if
you are offline, your device's own built-in voice reads instead (the Windows voice on
Windows, the phone's voice on Android and iPhone).

**Translation packs (Windows).** If you turn on translation, the app downloads one translation
pack per language direction (about 110 MB each; English is the go-between, so a pair such as
French to Russian needs two) from the same public GitHub Releases page, as a plain file request
that carries none of your text. Once installed, translating works fully offline. If a pack is
missing the app reads the original text.

**Translation models (Android and iPhone).** The first time you translate to or from a
language, Google's ML Kit downloads that language's translation model (about
30 MB each; English is used as a go-between for most pairs) from Google's
servers, using ML Kit's own on-device model download (on Android it may use Google Play
services on Android). This is a request for a model file, not for your text: none of your
text, images or scans is sent. Once a model is on the phone, translating works
offline. If a model cannot be downloaded the app reads the original text.

Your text, images, scans and documents are never transmitted anywhere; reading
and text recognition happen on the device.

## Anonymous usage counts (Windows, Android and iPhone)

The Windows, Android and iPhone apps send small anonymous counts so the project can see which
languages are read, in which countries, whether translation is noticed and used, whether voices are changed,
and how long waits such as the first translation take. This is **on by default**, and you
can turn it off at any time with **Settings > Help improve the app** on the phones, or the
**Help improve the app** switch at the bottom of the control panel on Windows: when it is off,
nothing is queued or sent, and anything waiting is deleted. The phones' first-run language screen
says so once; an app updated from an older version says so once on its first start. On Windows
the switch's own text says what is sent.

A count is a name plus a few values from fixed lists:

- `app_opened`: the platform (Windows, Android or iPhone), the operating system's major version,
  the app version and the language of the app's words.
- `read_started`: the language detected in the text (when the app could tell), the language
  it was read in, whether it was read as written or as a translation, which kind of voice
  read it (the phone's own voice, the Windows voice or one of the app's voice engines), whether you still use
  the default voice, and the text's length as a coarse bucket (under 200, 200 to 1000,
  1000 to 5000, or over 5000 characters). On Windows it also says what started the read: a
  selection, a copy, the hotkey or the control panel (never the name of the app or window).
- `translate_offered` and `translate_chosen`: the language pair, when the app offered
  to translate a text and when you chose to. On Windows, `translate_chosen` is sent when you
  turn translation on, with the language you picked.
- `voice_changed`: the language and the kind of voice, when you pick a voice.
- `timing`: which wait it was (getting a translation model, translating, or the time until
  the first sound), the language pair when known, how it ended (finished, cancelled or failed)
  and how long it took as a coarse bucket (under 0.5 s, 0.5 to 1, 1 to 2, 2 to 5, 5 to 10,
  10 to 20, or over 20 seconds).
- `wait_shown` and `wait_cancelled`: when a "please wait" panel appeared (for example "Preparing
  the voice" or "Still getting the voice ready"), and when you tapped Cancel on it: which wait it
  was (from a fixed list) and how long the panel showed as a coarse bucket, with no text and no
  language.

- `store_story_language` (Dino): that the store showed its books in a story language other than the app's, and which
  language (from the fixed list of languages), once per language each time the app runs; no book and no text.

- `shop_language_pick` (Dino): that a story language was chosen on the store's language button or a preview's
  language switch, which language (from the fixed list), on which page (store home, all books, book page or preview)
  and whether the choice was saved, cancelled or failed; no book and no text.
- `record_save_failed` (Dino): that saving a recording failed, where in the Record screen (the first take, Next, the swipe back or leaving), and whether it was saved in the end (never the recording itself).

- `store_download_time` (Dino): which step of getting a book from the store just finished (checking the
  purchase, fetching the book, adding it to the shelf, fetching its audio, unpacking its audio; from a fixed list)
  and how long it took as a coarse bucket (under 0.5 s up to over 20 s); no book and no text.

- `store_list` and `store_offer` (Dino): once per visit to the store, whether a list of books was shown (a fresh one,
  the phone's saved one or none, and the wait as a coarse bucket) and whether a price with a buy button was shown.
- `payments_blocked` and `purchase_finishing` (Dino): that this device cannot pay in its app store, and that a book
  or subscription purchase is still being finished by the app store and how that ended. No price, account or book.
- A failed store request (Dino, on the `fallback` count) also says which side was asked (this project's server,
  Google, Apple, Microsoft or the phone itself), for which kind of thing, the error number it answered, the kind of
  network (none, Wi-Fi, mobile, cable or other), which try it was and how many milliseconds it took; a purchase count can
  say that the app store had not yet told the app what is already owned. Never a network name or an address.

- `store_download_resume` (Dino): that a book or audio download from the store that was cut off carried on from
  where it stopped, had to start again, or was given up (file `book` or `audio`, outcome from a fixed list); no
  book and no text.
- `download_cancel_shown`, `download_cancel_tapped` and `store_download_ended` (Dino): that the book page showed
  Cancel during a store download, that it was pressed (during the purchase check, the wait for the connection, the
  book or its audio) and how the download ended (done, failed, cancelled, or only its audio cancelled), each about the
  store book's catalogue id and the app language from fixed lists; no title and no text.

- `kept_free` (Dino): that one of the four books that used to be free, which this phone already holds, opened on the
  shelf, downloaded again, updated or was refused by our server (one of four fixed words), about the store book's
  catalogue id and the app language; no title and no text.

- `lock_closed`, `gate_passed`, `gate_wrong_answer` and `gate_left` (Dino): that the lock of the grown-ups' corner
  closed again (after a tap on it, after buying, because the app went to the background, or because a story was
  opened), and that the grown-ups' question was answered right, answered wrong or left without an answer, with where
  it was opened from (the lock, or elsewhere). About no
  book; never what was asked and never the answer typed. In app versions with a "Grown-up lock" page in Settings, a right or a
  wrong answer also says which way was used (face or fingerprint, passcode, sum or the device's screen code), and
  `lock_method_set`, `lock_ways_page`, `gate_face_failed`, `passcode_shown`, `passcode_set`, `passcode_forgot` and
  `passcode_wait` say which ways are switched on and which is the default, that the page for choosing them was shown and
  left, that face or fingerprint failed or was cancelled and what was done next, that a passcode was made, skipped,
  changed, reset or left unmade, that it was forgotten and how that ended, and that 5 wrong tries started a wait. None
  holds the passcode, a number typed or anything about a face or a finger (the app never sees or stores either).

- `start_time` (Dino, Windows only): once each time the app is started, how many whole seconds the start took (until
  its first page appeared), and which of three fixed words says what the start picture did (stayed until the first
  page, closed at its time limit, or did not appear). About no book.

- `shelf_arrived`, `download_plan`, `first_download` and `quality_upgrade` (Dino): how books come while the app is
  used: that a book was kept closed because its sound in the language it opens in was not on the phone yet (why: still coming, failed, no internet, only for a newer app, or not offered in that language; where it was met: shown on the shelf, tapped, the update tapped, or how a wait inside the book ended; how many of the family's languages have that book's sound on the phone; about the store book and the reading language, from fixed lists); whether none, some or all of the added books could be opened shortly after the shelf first showed them (and the picture quality of the first of them), whether the
  internet was judged normal or slow on a phone or a tablet, or that a grown-up had chosen to download only high
  quality, whether a book download worked, failed or worked on a later try (and in which picture quality), and whether
  a book's better pictures arrived (from which picture quality to which; all from fixed lists; no speed, no book and no
  text).

- `install_source` (Dino, Android and iPhone/iPad): once per install, where the install came from. On iPhone and
  iPad the app gets a one-day code from Apple (AdServices), sends it only to our server, and our server asks Apple
  with it whether the install came from an Apple ad. Only "yes" (Apple ad) or "no" (no ad or link) is kept, or
  "not known" if Apple has not answered after three tries, as below; the code and Apple's reply are not kept, logged or sent to anyone else, and the app does not ask to track
  you, does not read the advertising identifier and has no advertising software. On Android the app asks the Google
  Play app on the device for it, through Google Play's own Install Referrer (once; if Google Play does not answer,
  again the next times the app starts, three times at most). It keeps only one value on the device, sends it as
  this count and puts it on every later count as `installCampaign`: a name in the format of our own links and ads,
  taken from the link, or one of five fixed words (Google ad, Apple ad, no ad or link, something else, or not
  known). Everything else Google Play answers, such as an ad click number or the time of the click, is thrown away
  on the device: it is never kept or sent. Everyone who came from the same ad or link has the same name, and it
  says nothing about who they are. It is not a guarantee of anonymity on its own, though: if very few people came
  from one ad or link, their counts could stand out, so the name is used only to see the overall picture. The app
  contains no advertising software; the only addition is Google Play's own small library that answers this
  question. The app never reads the device's advertising identifier.

Every count also carries the app version, the platform and the UTC date (no time of day).
Counts never contain the text you read, file names, scanned images, names, or any install,
device, account or advertising identifier, so they cannot be put together into a history of
one person. (the counts of Dino: Kids Books & Stories also carry a random session number: it is made new every time the
app starts and never reused for a later start. It lives in memory, and is also written only inside counts
still waiting in the app's local send queue, and is gone once those counts are sent. It cannot tell two sessions of one person
apart. Read The Stupid Text sends none. Dino: Kids Books & Stories also counts when a book was listened to for 30 seconds or more, and
how many seconds of audio were played in a reading, as one whole number when it is paused or stopped: no time of day, no title. It also counts that the steps for recording a book's name and its ending line were shown, which button was pressed there and whether they were recorded or skipped, never the recording itself, and whether a reading said that line in the family's own voice or the narrator's. It counts that a book's front or back cover was shown and how it came or went (by itself, with the Next button, by a swipe or because the book was closed), and whether its title was said over the front cover, whether the ending line was heard to its end, and that "Read again" was pressed.) Only a share of launches may count at all, as set by the project.

Each batch of counts also says a few coarse things about the device, as fixed lists and ranges: the form
factor (phone, tablet, desktop or other), the operating system's major version, the processor type (arm64, x64,
x86, arm or other), the number of processor cores as a range (1 to 4, 5 to 8, or 9 or more) and the memory as a
range in GB (under 3, 3 to 4, 4 to 6, 6 to 8, or 8 or more). Never the device's model or maker, the exact chip,
exact memory or core numbers, the full system build, or any identifier. The server also records the **country** of
the request as a two-letter code (such as GB), which Cloudflare works out from the connection. It is approximate,
not your GPS position: the app never asks for location permission, never sends a location, and the IP address is not
stored with the counts (it can appear in the short server request log described below). These are coarse ranges, not exact values, and nothing here is a name, an account, a device model or an identifier. They are not a guarantee of anonymity on their own, though: in a small country a rare combination of ranges could stand out, so they are used only to see the overall picture.

Counts are sent in small batches to this project's own server
(`readthestupidtext.sirous.uk`) and stored in Cloudflare's Workers Analytics Engine
(Cloudflare is the processor) for about three months, then deleted. The counts of Dino: Kids Books & Stories (never those of Read The Stupid Text) are also sent from the project's server to Ninjalog (app.ninjalog.dev, hosted in the European Union), a log search service that is a second processor for the project; it keeps them for 90 days, and the project reads them there as totals and as the timeline of one start of the app (the counts sharing a session number). Ninjalog gets the same fields plus the time our server received them (no IP address, no install or device identifier). On Android, iPhone and iPad it also gets the campaign name (`installCampaign`; on iPhone and iPad the Apple ad answer) on every count, while Cloudflare holds that name only on the one `install_source` count. As with any web request,
the server sees your IP address while the request is handled; it is not stored with the
counts and is not used for anything else (only the country it maps to, as described above). It can appear
in the short server request log described below. The project can also switch counting off for everyone
from the server. Counts are not shared with anyone else. They are not used to show ads, or to
target or follow anyone. The campaign name is used only to see, in totals, which of our own ads
and links bring installs, and what those installs go on to do (finish setup, finish a book, start
a trial, buy). Test and development builds, and the test devices store review tools use, send no counts.

## Crash reports (Android, iPhone and, for Dino, Windows)

Dino: Kids Books & Stories on Windows also sends crash reports, on the same switch as its counts, with the same contents. If the Android or iPhone app crashes or stops unexpectedly, it can send a **crash report** to this project's own
server (`readthestupidtext.sirous.uk`) the next time it starts. It follows the same switch as the usage counts
(**Settings > Help improve the app**): when that is off, nothing is kept or sent, and anything waiting is deleted. A
report holds: the app and its version; the platform; whether the app came from the store or from TestFlight; the
kind of failure; the error's type, message and call stack (file paths are removed from messages); the last few
hundred lines of the app's technical log (32 KB at most), which hold technical events and error details, never the text
you read or typed, file names, names or scanned images; the time to the minute (UTC); and the same coarse device
ranges as the usage counts. The phone also passes on crashes and hangs that the system itself records for the app
(Apple's MetricKit on iPhone, Android's process exit reasons). No account, install, device or advertising identifier is
included, and the server gives each report a random name. The IP address is not stored with the report: the server only reads the
country it maps to, and its rate limiter uses the address briefly to stop one connection sending too many reports
(the upload request itself appears in the short server request log described below).

Reports are kept in Cloudflare's R2 storage (Cloudflare is the processor), read only by the project to find and fix
bugs, kept only as long as that needs, and not shared with anyone else or used for advertising or tracking. Test and
development builds, emulators and the test devices store review tools use send no reports; builds installed through
TestFlight do. The project can switch crash reports off for everyone from the server.

For Dino: Kids Books & Stories only: besides Cloudflare's log, its server itself records, for requests from the app, Sonos, Alexa and anything else that uses the same addresses (not web page visits): the time, how long the answer took, the kind of request, the result (including that the phone hung up), where the book list came from (when a list of books was asked for), the country, the Cloudflare data centre that answered, the kind of device (iPhone, Android, Windows, speaker or other) and whether the app is a store build, a test build or not known. A request for the book list or for a book's files can also hold the book-reading format number the app sent; a request for a book's files also holds the book's code and, for some requests, the language asked for, and whether the newest or an older copy was sent; a Sonos request answered with an error also holds the error's code. These records hold no IP address, no device or install identifier, no session number and no text. They are sent to Ninjalog (our processor, in the European Union) and kept 90 days. They are about the server's own answers, so they are made whether or not the usage switch is on.

**Reports you send yourself.** Dino: Kids Books & Stories, this project's children's reading app, has a **Report a problem** button
in its grown-ups' corner (Android and iPhone). Read The Stupid Text has no such button. Nothing is sent until a grown-up
presses **Send** on that page, whatever the usage switch says. The report holds the same things as a crash report
without an error: the app and its version, the platform, the store or TestFlight, the app's recent technical log
(32 KB at most; the app's recent technical log lines, which may include lines from earlier sessions, never a name, a title or anything typed), the
time to the minute and the coarse device ranges and country. It also holds a random 8-character code that the app shows
after sending, so you can quote it when you write to the project; the code names that one report and nothing else (not
you, your phone or your install). It goes to the same server, is stored the same way, is read only by the project to
find and fix bugs, is deleted automatically after 90 days (as crash reports are), and is not shared or used for
advertising or tracking.

**Dino: Kids Books & Stories on Sonos (optional).** The story-store books of Dino: Kids Books & Stories can also be played through its music service in the Sonos app. Adding the service links your Sonos home to Dino once, through the Dino app: Sonos opens the app, a grown-up chooses the language the stories play in and presses Connect. There is no account or sign-in. Playing Dino on Sonos needs a running Dino Plus subscription (a free trial counts), for every book, the free ones too, and Sonos asks you to connect again every 3 months. For each linked home the project's own database on Cloudflare (D1) keeps only these things: a one-way hash of the Sonos household id (the id itself is not kept), the story language you chose, one-way hashes of the two secret codes Sonos holds for the link (and, after a refresh, of the code Sonos has just replaced, which still plays for one hour, with the time it was replaced), a one-way hash of a random code the Dino app makes at Connect (so that the app can later give this link its subscription proof), a one-way hash of the subscription proof key the Dino app sends (so that one subscription links one home and a new home replaces the old; after the subscription renews, also the hash of the key just replaced), the subscription proof key itself as the Dino app sent it (the store's purchase token for your Dino subscription, kept encrypted, and only so the server can ask Apple or Google whether the subscription is active when Sonos browses or plays; it is replaced when the subscription renews and deleted with the row; nothing else about the purchase or the buyer is kept), and the time the home was last connected through the Dino app (the 3 months count from it) and the time it was last used (noted at most once a day). The date your subscription period ends is shown in the app and is not stored on the server; the app keeps the next reconnect date on your phone. Nothing about your child, a listener, a speaker, a name, an e-mail address or your Sonos account is kept. While you connect, a pending link (a hash of the home id, a hash of the link code, a hash of the app's random code, the subscription proof key and the Sonos address to return to) works for at most one hour and is deleted when the link finishes; one that is never finished is deleted the next time any Sonos link is started, confirmed, refreshed or removed. To unlink, remove Dino in the Sonos app: that ends the link on Sonos's side, and the unused row is deleted automatically after 400 days without use. When Sonos browses or plays the service, Sonos's servers ask this project's server for the list of books and for a book's audio; Sonos sends the request (and, when it fetches a book's audio, the audio request) with the link's secret code, and the server answers it. The server checks the code against the stored hash and keeps nothing else about the request. When you browse or play, the server then uses the stored subscription proof key to ask Apple or Google whether the subscription is active; the proof key is never sent to Sonos, to your speaker or to anyone but Apple or Google. When Sonos reports that a book was played for 30 seconds or more, the server adds one anonymous row to the project's usage counts: the book, its language, the number of seconds Sonos says were played (up to the book's length), the UTC day and the country the request came from. When Sonos asks for a book's audio that the server cannot play (an item it does not offer), the server adds one anonymous failure row instead, with no book: the kind of failure (the book could not be played), the UTC day and the country the request came from. The server also counts, in rows of the same anonymous kind, each step of connecting Sonos, each refusal with its reason (for example no subscription, or 3 months have passed), each time Sonos asks to connect again and each time that is done, each error it answers Sonos with and each play report it does not count, with the reason: a fixed word, the UTC day, the country and, for the Connect step, the app's version. These rows are the only lasting records in the project's usage counts. They are stored in the same places and for the same times as the apps' counts (Cloudflare about three months, Ninjalog 90 days), then deleted, and Sonos counting is switched off together with the apps' counts. The one other thing kept is the opaque report id that Sonos puts on each report: it is held about two days in Cloudflare's cache, only so a report that Sonos sends twice is counted once, and then it expires; it names no home, speaker or account. Nothing in them names your home, speaker or account. Apart from those rows, each request's entry in the short server request log described below holds the address asked for (with any query) and the other fields listed there, and is deleted after at most seven days. What Sonos collects about your listening is governed by Sonos's own privacy policy.

**Dino: Kids Books & Stories, the "new books" notification (optional, off until a grown-up says yes).** A grown-up is asked once whether the app may tell them on Saturday evening that new books have arrived: as the last step of the first set-up or, in an app that was set up before, the first time the grown-ups' area is unlocked (a phone that cannot receive such a notification is not asked). The answer can be changed any time in Settings. Only when the answer is yes, the app asks the phone for permission to show notifications and then registers the phone with Google's Firebase Cloud Messaging (and, on iPhone, Apple's push service), which delivers the notice. Google receives a random device token (an installation id held by Google, never by this project) and the name of one topic the phone joins, which holds only the app's language and the phone's time-zone offset (for example "en, UTC+1"), so that the notice arrives at about 17:00 local time. As with any such registration, Google also receives the technical details that come with it, such as the phone's model and system version, its language and time zone, the app and its version, and the connecting IP address. This project keeps no list of phones, tokens or topics, and the notice carries no name, account or personal detail; tapping it opens the app's own new-books page. The app counts the answer to the question above (yes, and whether the phone allows notifications, or "not now", and whether it was asked during the first set-up or at the first unlock), that the "new books" pop-up was shown (how many books it held and whether it came from opening the app or from a tapped notification), and that a notification was tapped; when a grown-up turns the switch in Settings on or off, it counts that too (on or off). These counts are anonymous like the other counts, carry no token, topic, phone, install or person id, and follow the usage-counts switch. Answering "not now" registers nothing and sends nothing to Google or Apple. Switching the notification off after a yes leaves the topic and removes the Firebase installation (without a connection, as soon as the app next starts with one), and the app then receives nothing from Firebase. An earlier iPhone version could register the phone with Google even when the answer was "not now"; when such an app is updated, it removes the leftover registration the first time it starts with a connection. Apart from this notification, the app store's own purchase service and the background music tracks (downloaded from this project's public release page on GitHub, a plain file request that sends nothing about the child; GitHub sees the connecting IP address) and, on iPhone and iPad, the Apple ad check (to make its one-day code, Apple's AdServices on the device may contact Apple, only while counting is on), Dino: Kids Books & Stories makes no request to any server other than this project's own. What Google and Apple process is governed by their own privacy policies.

**Dino: Kids Books & Stories, the free trial's reminder (optional).** When a grown-up starts the free trial of Dino Plus and the phone already allows notifications, the app sets one reminder on the phone itself for the morning of the fifth day (10:00 local time). It names the date of the first payment and says how to cancel in the store account. The phone's own notification system makes and keeps it; nothing is sent to this project or to any other server to make it, and the app never asks for the notification permission for it. If notifications are off, no reminder is set and the app's Dino Plus page promises none. On Android the app also declares the "run at startup" permission, used only while that reminder is waiting, to set it again after the phone was restarted or its clock or time zone was changed; the app is then started in the background and may make the same requests as at any other start, described on this page. The app counts, with no name, account, install or device id, that a reminder was set, that notifications were off, that it was shown, that it was tapped and that the trial was cancelled or ended before the payment.

**Dino: Kids Books & Stories on Alexa (optional).** The free story-store books of Dino: Kids Books & Stories can also be read by the Dino Books skill on Amazon Alexa. It is made for children, has no account linking and asks for no personal information. When you talk to the skill, Amazon's servers send this project's server the request (what was asked, and where a book is up to when you pause or resume); the server answers it and stores no name, household, device or Amazon account identifier, and no recording or transcript of what was said. The exceptions are the favourites list described next, which is kept only when you ask for it, and the weekly reminder described after it. Where a book is up to is held by Alexa, not by this server. Each time a book stops playing or finishes, the server adds one anonymous row to the project's usage counts, and that row is the only lasting record: the book, its language, how many seconds of it played, the UTC day and the country the request came from. A book you pause and later resume makes two rows, and nothing joins them. It is stored in the same places and for the same times as the apps' counts (Cloudflare about three months, Ninjalog 90 days), then deleted, and it is switched off together with them. Nothing in it names your home, speaker or account. **Favourites.** If you say "add this to my favourites" (or ask the skill to save a story), the server saves, in the project's own database on Cloudflare (D1), two things: the skill-user identifier Alexa gives this skill for your Amazon account (an opaque code, not your name, e-mail or address, and different for every skill) and the id of the book. Nothing else is saved with them: no name, device, household, time or anything that was said. It is used only to play, list and remove your favourites ("play my favourites", "what are my favourites", "remove" a book "from my favourites"); removing a book deletes its entry, and a child's list holds at most 50 books. If you disable the skill and enable it again Amazon gives it a new identifier, so the earlier list can no longer be reached. The skill's short request-log lines hold only which request it was and what the result was (for example a book's id, a page of the list or a favourite saved), never what was said and never the identifier. **Weekly reminder.** When you say "search", the skill may tell you how many more books come with the subscription, but at most once a week. To do that the server saves, in the same Cloudflare database, the same kind of opaque skill-user identifier and the time it last told you, and nothing else (no name, device, household or anything that was said). It is used only to decide whether a week has passed. It is stored under the same identifier as the favourites list, so the two rows belong to the same Amazon account id. The row is overwritten each time the skill tells you the line (at most weekly) and is otherwise kept; it is not deleted when you disable the skill, but after that the old identifier is never used again. Apart from that row, the favourites and this reminder, each request's entry in the short server request log described below holds the address asked for (with any query) and the other fields listed there, and is deleted after at most seven days. **Subscription on Alexa.** The Dino subscription can also be bought inside the skill, through Amazon's own In-Skill Purchasing (Amazon asks a grown-up on the account to approve each purchase). Amazon sells it, takes the payment and holds the purchase record; this project's server stores nothing new for it. On a request that needs to know (when a book that needs the subscription is asked for or queued, and when the skill lists books while paid books are locked), the server asks Amazon whether this customer has the subscription, using the short-lived permission token Amazon sends with the request. It uses the answer only to decide whether the paid books play, and may remember "has the subscription" in its memory for a few minutes (never written to storage). The token and the customer are not stored or logged; the server's log keeps only an anonymous result word (such as "entitled", "offered" or "declined"), with no identifier. What you buy, and how to cancel or get a refund, is handled in your Amazon account. What Amazon collects about your use of Alexa is governed by Amazon's own privacy policy.

## Server request log

This project's own servers (`readthestupidtext.sirous.uk` for Read The Stupid Text and
`dinoreader.sirous.uk` for Dino: Kids Books & Stories, which is also reachable as `dino.elinsoft.co.uk`
(the same Worker and the same operator); both work the same way) run on Cloudflare Workers,
and Cloudflare, which acts as the project's
processor, keeps a short technical log of each request to it for the project, whatever the
request is for. A log entry holds the address that was asked for (including anything after
a "?" in it), the time, the status of the server's answer, the approximate country, and
other request details Cloudflare records, which can include the connecting IP address.
The log also holds the server's own short error and status messages.
Entries are deleted automatically after at most seven days (three on Cloudflare's free plan).
The project uses it only to find and fix problems with the server and does not combine it
with the usage counts or crash reports; it is not shared and never used for
advertising or tracking. The server of Dino: Kids Books & Stories also serves a public page of usage totals
(`dinoreader.sirous.uk/stats`), which shows only totals.

## Permissions

**Windows** declares the `runFullTrust` capability, required so it can place a
system-tray icon, register a global hotkey, read selected/copied text from
other apps (via UI Automation and the Windows clipboard), and run its
on-device text-to-speech engine. It also declares the standard **Internet** (`internetClient`)
capability, used to download language voice packs and to send the anonymous usage counts you can switch off
(see *Network use* and *Anonymous usage counts*). It is not used to send anything else.

**Android** declares the **Internet** and **Network state** permissions, used
only to download language voice packs and to tell "offline" from a failed
download (see *Network use*). It also requests the **Camera** permission, used only when you tap the
scan action, so the app can point your camera at text to read it — nothing is
captured otherwise.

**iPhone** needs no network permission beyond the standard HTTPS access every app has
(used for the same pack downloads). It asks for **Camera** access when you tap the scan
action, and for **Photo library** access only when you choose a photo to read (the app never
writes to your library). Downloaded language packs are marked as excluded from iCloud and
device backups.

All platforms use the standard OS file picker to let you choose a document to read;
the app only opens the file you explicitly select.

## Third-party components

The app uses a small set of open-source, on-device components that never
transmit data (the Supertonic voice model is downloaded as a
language pack on every platform rather than bundled):

- **Cloudflare** (Workers and Analytics Engine) — hosts this project's website and
  receives the anonymous usage counts described above on the phone apps; it is a
  processor for the project, and no count holds anything that identifies you.
- **Ninjalog** (EU) — receives, from the project's server, the anonymous usage counts of
  Dino: Kids Books & Stories (not the app itself) and keeps them for 90 days; a second
  processor for the project.
- **Apple AdServices** (Dino: Kids Books & Stories on iPhone and iPad) — gives the app the one-day code and tells the
  project's server whether the install came from an Apple ad; only while counting is on.
- **Google Firebase Cloud Messaging** (Dino: Kids Books & Stories on Android and iPhone) — delivers the optional "new books"
  notification; the app registers with Google only after a grown-up says yes, and its analytics collection is switched off.
- **sherpa-onnx** and the **Supertonic** voice model — the offline neural
  text-to-speech engine, used on every platform.
- **Piper** (Persian voice) with **espeak-ng** data, and **MeloTTS** (Chinese
  voice) — more offline voices, each downloaded once as a language pack when you
  choose that language. They run entirely on your device; the only network use is
  the one-time download of the pack, and your text is never sent anywhere.
- **Google ML Kit Text Recognition** (Android only) and **Apple Vision** (iPhone) —
  the on-device models used to read text out of a scanned photo while a language's
  recognition pack is not installed. They run locally; nothing is sent to Google,
  Apple or anyone else.
- **PaddleOCR** text-recognition models and **ONNX Runtime** (Android and iPhone) —
  downloaded once per language as a recognition pack, run locally, and nothing you
  scan is sent anywhere.

- **Google ML Kit Language Identification and Translation** (Android; on iPhone ML Kit Translation only, with Apple's on-device language recognition) —
  the on-device models used to detect the language of your text and translate
  it. They run locally; nothing you type, paste or scan is sent to Google or
  anyone else. Only the translation model files are downloaded (see *Network
  use*).

## Children's privacy

The app does not ask for, collect or share personal information about anyone, including children. The only
personal data this project's server keeps is the connecting IP address in its short
request log (see *Server request log* above). Log entries hold no name or account, and they are deleted on their own within seven days. The
anonymous counts and crash reports hold no name, identifier or text you read or typed, and can be switched off in Settings.
See *Deleting your data* below for how long each kind of data is kept and how to ask for deletion.

## Deleting your data

The app keeps no account, so there is nothing to sign in to or delete in the app itself. What the project keeps, and for how long:

- **The server request log** (which can include the IP address) is deleted automatically after at most seven days (three on
  Cloudflare's free plan); see *Server request log* above.
- **The anonymous per-launch counts and crash reports** hold nothing personal and are deleted automatically after about three
  months (about three months at Cloudflare; for Dino also 90 days at Ninjalog). **Report a problem** reports are deleted after 90 days.
  For Dino, anonymous daily totals, which hold no identifier, are kept; Read The Stupid Text keeps none.
- **A Sonos link** is ended by removing Dino in the Sonos app, and its unused row is deleted after 400 days without use.
  **Alexa favourites** are removed by voice ("remove" a book "from my favourites"); the favourites and the weekly-reminder row are otherwise kept
  (see the Alexa paragraph above).

To ask for your data to be deleted sooner, or with any question about it, email
[info@elinsoft.co.uk](mailto:info@elinsoft.co.uk). Say what you want deleted and include what lets it be found: the
8-character code that **Report a problem** showed after sending, or, for Sonos, roughly when you linked it and the story
language; for Alexa, the books in your favourites. The anonymous counts and the request log hold no name, identifier or device id, so there is nothing to
match a request to; they leave on the schedule above.

## Changes to this policy

If this policy changes, the updated version will be published at this same
URL with a new effective date.

## Contact

Questions about this policy, and requests to delete your data, can be sent by email to
[info@elinsoft.co.uk](mailto:info@elinsoft.co.uk). General bugs and questions can also be raised by opening an issue at
<https://github.com/ashkansirous/ReadTheStupidText/issues> (public: do not put personal details in an issue).
