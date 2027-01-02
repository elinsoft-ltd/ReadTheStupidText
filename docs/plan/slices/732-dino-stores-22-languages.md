### Slice 732: Dino: the stores get 22 languages (new public version and listing texts, 29 December or later)
**Product:** Dino

*Plan-cleanup check 2027-01-02 11:25Z (run 20270102-0920, origin/main f0cbb201c; items 3 to 7 checked, items 1 and 2 not re-read): keep open, only owner-asked store writes and their read-back left. Play (read-only edit, deleted): production is 1.152.4 with no release notes (alpha 1.152.5, internal 1.152.13), 24 listings, all 24 say 22 languages; the public en-GB page still names only the $0.99 price. App Store (API): 1.152.13 `WAITING_FOR_REVIEW`, release after approval, submission `4b5434a8`; public is 1.150.6; Apple's review is the Watch line, not work. Microsoft (public catalogue, last modified 2027-01-02 08:10Z): `ar` says 22, `en-us` and `de` still say 15, `it` and `hi` show the English fallback (no listing of their own). The names page was not re-read (no Chrome tool in this check). No store write.*

*Plan-cleanup check 2026-12-31 (run 20261231-1207, origin/main 4c07268b8, items 1 to 7 read, stores read about 12:20Z): keep open. Play: public production 1.150.18 and 24 listings saying 22 are live (public page in en-GB, it, hi), so the review is over; left there is the what's new, since the production release has no release notes. App Store: public 1.150.6 still says FIFTEEN LANGUAGES; version 1.152.3 now exists (`PREPARE_FOR_SUBMISSION`, made by Slice 444 B7c), no review is open, the send tool's dry run says "ready to apply". Microsoft: published submission 1152921505702899738; Arabic says 22, `en-us` and `de` say 15; it, pl, uk, ko, tr, ro and hi were refused again at 02:35Z (release run 52885498773, names not reserved). Each write left needs the owner's own message in that turn; the price line in the Play texts is moved out (not this slice's work).*

*Owner's answer, 2026-12-31:* yes to all stores (Play sent; App Store: build item 4's send tool, then ask before the send).

*Note 2026-12-29 (feedback loop): row moved from parked to planned. It was parked because item 6 waits for the owner's go per store; that still holds.*

*2026-12-30, owner's go for Microsoft texts only.* The question, verbatim: "Should the new store texts, and the new pictures, go out, and to which stores? The texts are ready in 22 languages; I suggest Microsoft only for now. The pictures still have two flaws". The answer, verbatim: "5- yes." Read narrowly: the 22-language texts to the Microsoft Store. Not Google Play, not the App Store, no new app version there, no pictures on any store.

*2026-12-30:* PR [#2727](https://github.com/elinsoft-ltd/ReadTheStupidText/pull/2727) brought up to date with `main` (Slice 762's title pass kept next to the seven new languages; 44 script tests pass) and merged for that go; the night's next batched Dino release sends the 20 texts. Read before the merge (09:20 UTC, `partner-center-read` run [52719884599](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52719884599) and the public catalogue): published submission 1152921505702886855 with package 1.150.18.0 (Hindi among its languages), no pending submission, `en-us` and `de` text still say 15. Open: read the 20 texts back after certification (item 7), and `en-us` and `de` by hand.

*2026-12-30, later: the 20 texts did **not** go out.* The first release carrying them, `dino-v1.151.0` (run 52748132566 attempt 2), had its listing update refused (`msstore submission update failed (-1)`) and committed the app version with the old texts. [Slice 783](783-dino-msstore-listing-update-refused.md) (merged as PR #2840) makes a refused update print the reason and retry with less text; the cause is still unknown, and the Microsoft part of items 5 and 7 waits for the next release.

Still true from the earlier cleanup checks:

- [Slice 736](736-dino-store-phone-captions-fit-in-every-language.md) is built (PR #2628): the pictures saying 22 are in `elinsoft-ltd/dino-marketing`, none uploaded; uploading them is part of items 3 to 6, on the owner's ask.
- The release tool pushes 13 Dino languages, not `en` or `de` (`LANGUAGES` in `.github/scripts/store-listings.mjs`), so those two Microsoft texts are changed by hand.
- [Slice 444](444-dino-iphone-duo-store-screenshots-and-preview.md) B7c waited for the 1.150.6 App Store review, over on 2026-12-29 (public 05:52Z); use one new version for both its Duo pictures and item 4 if they meet.

*2027-01-02: the App Store version was submitted for review (item 4). Google Play was sent (02:26Z); the Microsoft Store has the existing languages only. Work left: Play's what's new (item 3), the Microsoft names and texts (items 5 to 7) and the Watch below.*

*2026-12-31: the date condition of this slice (29 December or later) is met, so the line that held it back is removed.*

*2026-12-25: the wait on Slice 664 is over, built in PR #2481 (merged 2026-12-24); part H's texts are on `main`.*

**Untried:** none

**Analytics:** none: store pages and a release of already built features; no new screen, button or choice in the app.

**Touches:** `.github/scripts/asc-listing.mjs` (new), `.github/scripts/asc-listing.test.mjs` (new), `.github/scripts/asc-listing.json` (new), `.claude/store-writes.json` (under 20 lines), `docs/store-listings/dino/**` (under 20 lines), `.github/scripts/store-listings.mjs` (under 20 lines), `.github/scripts/store-listings.test.mjs` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines), `.github/scripts/ios-review-cadence.mjs`, `.github/scripts/ios-review-cadence.test.mjs`, `.github/workflows/appstore-submit.yml` (under 20 lines)

## Why, and what the owner decided

The stores say 15 languages; the app has 22. Owner, 2026-12-24, told that neither public version has Hindi: "ok then. create a task for updating them on Dec 29 th or after, so after we are done, google and apple have time to review".

Decisions:

1. The owner said yes to updating the store page texts to 22 languages (Play, App Store, Microsoft Store) on 2026-12-24.
2. He set the date: 29 December or later.
3. A yes to putting an app version into public production was **not** given in words.
4. `home/rules/store-publishing.md` needs the owner's own message in the turn of each store write. Neither decision 1 nor this slice is that message. A night or an agent prepares everything, then stops with one line per store (what is sent, version, what is in review, console link) and asks.
5. The new texts are machine translations with no native read. Say so in the ask.

## Live state at planning (2026-12-24, read it again before anything)

| Store | Public | Listings | In review |
| --- | --- | --- | --- |
| Google Play (`uk.sirous.dinoreader`) | 1.148.0 (no Hindi); internal and alpha 1.149.13 | 17, all say 15; none for it, pl, uk, ko, tr, ro, hi | the API does not show it; [Publishing overview](https://play.google.com/console/u/0/developers/5892509739539100062/app/4974567301865424326/publishing) read 19:08Z listed no changes (managed publishing off, last published 24 December) |
| App Store (6825053435) | 1.149.1 (no Hindi), no editable version | 16, all say 15; none for it, pl, uk, ko, tr, ro, hi | nothing open (18:49Z) |
| Microsoft Store (9N9VHRLCZXN5) | packages 1.149.13.0 and two 1.78.1.0 | 15, all say 15; none for it, pl, uk, ko, tr, ro, hi | no pending submission (18:49Z) |

Hindi is on `main` (PR #2459) and in no `dino-v*` tag at planning (newest `dino-v1.149.13`). Subscription listing texts on Play and the App Store were not read.

## Live state read 2026-12-29 (01:47-01:55 UTC, read-only; both Play edits deleted)

- **Google Play:** production 1.148.0, alpha 1.150.3, internal 1.150.9, "Public beta" track 1.129.0, beta empty. 17 listings, all say 15; none for it, pl, uk, ko, tr, ro, hi. Subscription live (GB monthly 1.99, yearly 14.99), 17 locales; its texts name no language count. Something is in review: CI commits were refused `CHANGES_ALREADY_IN_REVIEW` from 26 December 20:07Z to 28 December 18:42Z, so 1.150.10 to 1.150.15 are not on Play. What is in review was not read: the Publishing overview has no API and the Chrome extension was not connected (three tries, 01:56Z to 02:00Z).
- **App Store:** public 1.149.1. 1.150.6 (build 20261226.91901) has been `WAITING_FOR_REVIEW` since 26 December 10:19Z, release type `AFTER_APPROVAL`, and is the only open submission (read 2026-12-29 06:28Z: it is `READY_FOR_SALE`, public since 05:52Z, and no review submission is open). 16 locales, every description says 15, while 1.150.6's en-US what's new already says 22 (other languages' what's new not read). Subscription texts: 16 locales, `APPROVED`, no language count.
- **TestFlight:** 1.150.15 (20261228.183544) is internal; .14 is waiting for beta review; .13, .10 and .9 are ready to submit; .11 (20261227.93443) and .6 are approved for external testers.
- **`hi`** is in Apple's own locale list; no write with it has been tried.
- **Microsoft Store:** published 1.150.15.0 (with Hindi) plus 1.78.1.0; no pending submission; 15 listings, all say 15, none mentions a subscription. The subscription add-ons are live (`9NQSJT497RH8` monthly, `9MT0B184J9N3` yearly), so the 18 November note in `microsoft.md` is out of date. Partner Center's codes for the seven new languages were not read.
- **Release:** `8271df747` (Hindi, PR #2459) is in `dino-v1.149.14` and later; the newest tag is 1.150.15. Slice 664 part H's texts are on `main`; there is no missing text and no length overrun for Play (22 languages) or the App Store (21; Apple has no Farsi).
- **Test evidence is thin:** CI green; TestFlight 1.150.6 had 4 installs, 1 session, 0 crashes; .9, .11, .14 and .15 had 0 sessions; the Play crash query returned no rows. Our own check on the S21 the same night, on the Play install of 1.150.9: 4 of 4 passed (start with no crash; the language list has the seven new languages; the Hindi shelf shows no missing letters on the part seen; The Gingerbread Man opens in Hindi and its clips play, volume 0 so not heard). Evidence: `s732-device-1.150.9` in the reviews folder. The same release cannot start on the x86_64 emulator (it is arm64 only). No iPhone build was tried on a device.
- **Found:** the Play full descriptions for en, ar, da, de, es, fi, fr, ja, nb, nl, pt, ru, sv and zh name only the $0.99 one-time price though the subscription is live (English text with the subscription is in `play-subscription.md`, not pushed); the seven new languages mention it; Farsi was not determined. What's-new claims were not checked in a build.

### Read again 2026-12-29 19:32-19:36 UTC (Chrome, read-only)

- **Google Play: nothing is in review any more.** The Publishing overview lists no changes; managed publishing is off. The newest one is submission 131 (sent through the API 29 December 13:31, published 13:56 console time; what waited on 28 December was not identified): 1.150.9 to closed testing (alpha), the en-GB listing's video, and the privacy policy address `https://elinsoft.co.uk/dino/privacy`. Now: production 1.148.0, alpha 1.150.9, internal 1.150.9. The public page still says 15 languages (en-GB and it).
- **The console opens under `/u/1/` in the owner's Chrome;** `/u/0/` is an account with no developer console and lands on a sign-up page.
- **App Store:** the public lookup shows 1.150.6 with all 22 app languages, Hindi included.

## Work items

Screenshots: the pictures that say 22 languages, the Hindi set among them, come from [Slice 736](736-dino-store-phone-captions-fit-in-every-language.md); they go to a store only on the owner's ask.

- [x] 1. Read all three stores live, read-only: public version, what is in review, the current listings (with the subscription listings). Play's pending review has no API: read the Publishing overview in the owner's Chrome.
  - 2026-12-29: all read, Play's Publishing overview last, at 19:33 UTC (see *Read again 2026-12-29*). Read what is in review once more right before any send.
- [x] 2. Check that the batched release with PR #2459 has run (`git tag --contains 8271df747`) and pick the newest tested build that contains Hindi. Check the texts of Slice 664 part H are on `main`.
  - 2026-12-29 pick: Play 1.150.9 (the newest build uploaded there; 1.150.10 to .15 were refused), App Store 1.150.11 (the newest build approved for external testers; 1.150.6 was in review then; public since 2026-12-29 05:52Z). Microsoft needs none (texts only). 1.150.9 was tested on the S21 (4 of 4, *Test evidence* above). Still open: 1.150.11 was not opened on an iPhone by us; that needs an iPhone with TestFlight, or the owner's word that Apple's beta approval is enough.
  - Cleanup 2026-12-31: done. `git tag --contains 8271df747` lists up to `dino-v1.152.3`; Play production is 1.150.18, which holds it. A check of a build on an iPhone is a device check and does not hold this item.
- [ ] 3. Google Play: prepare a new public version with that build, the listing texts in all 22 languages (7 new listings: it, pl, uk, ko, tr, ro, hi) and what's new. A commit sends every pending change to review: list them first. [Production](https://play.google.com/console/u/0/developers/5892509739539100062/app/4974567301865424326/tracks/production)
  - 2026-12-29: ready: build 1.150.9, and the texts for 22 languages are on `main` with no length overrun. The write waits on the owner.
  - 2026-12-31 02:26Z, on the owner's go: sent. The commit held 24 store locales of text (7 new), the 504 screenshots (Slice 504) and the preview video (Slice 480); the listing was read back at 02:27Z with 24 locales and the video on en-GB. Production already had 1.150.18, so no track was changed. Review state not read (no API). The 15 older locales still name only the $0.99 price.
  - Cleanup 2026-12-31 (read-only Play edit, deleted): production 1.150.18 completed, 24 listings, 23 match "22" in digits and Farsi says ۲۲; the public page shows the new text in en-GB, it and hi. **Left:** what's new. The production release 1.150.18 has no release notes; adding the "new-languages release" text is a Play write on the owner's ask.
  - Cleanup 2027-01-02: **left:** what's new only. Production is now 1.152.4, still with no release notes; 24 listings say 22 (read-only Play edit, deleted).
  - The price line (en-GB still names only $0.99, pl-PL has the subscription paragraph; read 2026-12-31) is store text for the subscription, not the 22 languages: moved to plan.md *Outstanding work*.
- [x] 4. App Store: the same: a new version with that build, 22 listings (the same 7 new, App Store code `hi` for Hindi) and what's new in every language. [Distribution](https://appstoreconnect.apple.com/apps/6825053435/distribution)
  - Moved here from plan.md *Outstanding work* on 2026-12-27 (found by [Slice 736](736-dino-store-phone-captions-fit-in-every-language.md)): when adding the `hi` listing, decide whether to render an iPhone Duo **inner** picture set for Hindi. `elinsoft-ltd/dino-marketing` `main` holds 21 languages in `iphone-duo-inner-captioned` (no `hi`) and 22 in `iphone-duo-outer-captioned` (read 2026-12-27). Check: `gh api "repos/elinsoft-ltd/dino-marketing/contents/store-listings/screenshots/dino/iphone-duo-inner-captioned" --jq ".[].name"`.
  - 2026-12-29: ready: build 1.150.11, and the texts for the 21 languages Apple takes are on `main` with no length overrun. The write waits on the owner.
  - `hi` decision (decided by this session, 2026-12-29): yes, make an iPhone Duo inner set for Hindi, because the other 21 languages have one and the raw pictures are the same for each language; only the captions are rendered. Render it in `elinsoft-ltd/dino-marketing` when the owner says to send the App Store version, together with Slice 444 B7c (re-read 2026-12-29: inner still has 21 languages, no `hi`).
  - 2026-12-31: the Hindi Duo inner set (6 pictures) is rendered and merged in `elinsoft-ltd/dino-marketing` ([PR 48](https://github.com/elinsoft-ltd/dino-marketing/pull/48), merge `9a3d9b4a`; review 0 findings). `asc-listing.json` reads the iPhone 6.9 and iPad 13 pictures from commit `f92ffbd6`, and the send tool does not send the Duo set.
  - 2026-12-31, owner's go for all stores: nothing sent. 1.150.6 is public, no review is open and there is no editable version. No tool in the repo sends the listing texts or the iPhone and iPad screenshots to the App Store: build it here (a script plus its line in `.claude/store-writes.json`, dry run by default), render the Hindi Duo inner set, then ask the owner before the send.
  - **Design of the send tool (2026-12-31), `.github/scripts/asc-listing.mjs`.** Follows `asc-duo-media.mjs` (same helpers, same `Refusal`, same secrets route, never imports `store-products*.mjs`, write methods literal). It never submits for review, cancels a review, or deletes a version.
    1. **Dry run by default:** without `--apply` its client can only read, and it prints per locale what would change. `--apply` is run only on the owner's ask in that turn. Its line in `.claude/store-writes.json`: flag `--apply`, store `apple`.
    2. **Texts** come from `docs/store-listings/dino/<lang>.md` (`appstore.md` for English): name, subtitle, keywords, promotional text, description, and what's new from the "new-languages release" section only, without its note line. All the layouts these files use today are read; a missing field, or one over Apple's limit (name and subtitle 30 characters, keywords 100 bytes, promotional text 170, description and what's new 4,000 characters), stops the run before any write and names file and field.
    3. **Locales:** the 16 in `asc-duo-media.json` plus it, pl, uk, ko, tr, ro, hi: 23 locales from 21 languages (es and pt serve two each). Farsi is left out. A locale the version or the app info lacks is created, support and marketing URL as in English.
    4. **Screenshots:** the captioned iPhone 6.9 and iPad 13 sets (`APP_IPHONE_67`, `APP_IPAD_PRO_3GEN_129`), 7 per language, read as git blobs from `elinsoft-ltd/dino-marketing` at the commit named in `asc-listing.json`, in Slice 433's order (1-picture, 2-voices, 3-record, 4-language, 4-language-ja, 5-shelf, 6-ages), never folder order. A set already holding the same files (checksum) in that order is left alone; else the old screenshots of that set are deleted only after all seven new files have been read and checked locally. Previews and every other set stay as they are.
    5. **Version:** uses the one editable version, else creates one with the newest valid build's version number and release type after approval; refuses (dry run reports it) while a review is open.
    6. **Read back:** after `--apply` every locale's texts and screenshot order are read again and any difference fails the run. A second run changes nothing.
    7. Tests (`node --test`) use fixtures and a fake client, so they need neither the marketing checkout nor a key.
    - Built 2026-12-31 (cloud batch 1): `.github/scripts/asc-listing.mjs`, `asc-listing.json`, `asc-listing.test.mjs` (27 tests, fake client) and the line in `.claude/store-writes.json`. Commit `d8aa4852`.
    - Live dry run 2026-12-31 04:59Z, exit 0, read only. App Store version 1.150.6 is live (`READY_FOR_DISTRIBUTION`), no review is open and no version is being prepared. The tool would create version 1.152.3, update the texts and replace both picture sets (7 iPhone, 7 iPad each) in 16 existing locales, and create 7 new locales with 7 + 7 pictures each. It ended with "ready to apply". All picture paths at the marketing commit resolved.
    - Read-only call, 2026-12-31: Apple returns `sourceFileChecksum` on the live screenshots as 32 lowercase hex characters (28 pictures read, `en-US` and `de-DE`), the same form the tool compares, so finding 6 of the high review is answered for the form.
    - Not proven on 2026-12-31: a real `--apply` run (it ran on 2027-01-02, below). Item 4 stays unticked.
    - The tool attaches no build to the version it creates (`createVersion`, `.github/scripts/asc-listing.mjs:342`); the number 1.152.3 is not the 1.150.11 pick of item 2.
    - Cleanup 2026-12-31: version 1.152.3 exists now (created by Slice 444 B7c for the Duo pictures, release type `AFTER_APPROVAL`), so "there is no editable version" above is out of date. A new dry run (reads only) lists versions `1.152.3 PREPARE_FOR_SUBMISSION` and `1.150.6 READY_FOR_DISTRIBUTION`, no review submission open, texts to update and 7 iPhone + 7 iPad pictures to replace in 16 locales, 7 locales to create, "ready to apply". Whether a build is attached to 1.152.3 was not read.
  - 2027-01-02, live, on the owner's ask: `asc-listing.mjs --apply` wrote 16 locales, then stopped at `it` at 08:11 UTC: `POST /v1/appStoreVersionLocalizations` 409 "Entity with locale: it already exists. Try updating." Read right after: creating the app-info localization makes Apple create the version localization by itself, empty (`it`: description 0, whatsNew 0). Still to send: `it` (half made), pl, uk, ko, tr, ro and hi (the tool writes in the order of `asc-listing.json`, where `it` comes right after the 16 older locales).
  - 2027-01-02, fix: one helper reads before creating (app info, version texts, screenshot sets), PATCHes what Apple made, and after a 409 reads again (up to 4 times, 15 s apart) instead of failing; a version row with no description also gets support and marketing URLs; a rerun sends only what is missing. Tests 36 of 36 (the fake now behaves like Apple; without the fix 20 fail with the live 409). Only the version-text 409 was seen live.
  - 2027-01-02: the real `--apply` run finished (16 languages, then 7 after PR #3072). All 23 languages have texts and pictures.
  - 2027-01-02 09:35 UTC, live: the review submission (`appstore-submit.yml` run 53279190745) was refused, `POST /v1/reviewSubmissionItems failed (409): This resource cannot be reviewed`, for one reason only: 7 app-info localizations had no `privacyPolicyUrl` (hi, tr, it, ko, pl, ro, uk, the ones `asc-listing.mjs` created that day). The other 16 held https://elinsoft.co.uk/dino/privacy.
  - 2027-01-02, fix (PR #3081): `ios-review-cadence.mjs` fills a missing link on the editable app info from the other languages before the version joins the draft (it stops when they disagree or none has one) and says how many in the result line. `asc-listing.mjs` sets and checks the link (`privacyPolicyUrl` in `asc-listing.json`), and its read-back names other empty required fields.
  - State on Apple's side after the refusal: version 1.152.13 (build 20270102.92248) was attached to the editable version and an empty review draft `4b5434a8-42eb-4118-9d02-7eb82317961e` existed; nothing was in review.
  - 2027-01-02, owner: "submit it to the App Store" (twice: the 09:35 run failed on the 7 missing privacy links, fixed by PR #3081). Read back before the run: 23 languages, each with description, keywords, support link, what's new and finished pictures; the 7 new languages have no iPhone Duo pictures, only iPhone 6.7 and iPad.
  - 2027-01-02 10:20 UTC, run [53283840081](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/53283840081) (`appstore-submit.yml`) succeeded: 1.152.13 (20270102.92248) submitted with 2 in-app purchases and 0 subscriptions; privacy policy link filled in 7 languages (hi, tr, it, ko, pl, ro, uk), the first live use of the link fill. Read back at 10:21: version and submission `4b5434a8-42eb-4118-9d02-7eb82317961e` are `WAITING_FOR_REVIEW`; release after approval is on.
- [ ] 5. Microsoft Store: listing texts only, once the published package has Hindi. Move the "Description, 22 languages" sections into `## Description` and add the seven languages to `LANGUAGES` in `.github/scripts/store-listings.mjs`, as `docs/store-listings/dino/microsoft.md` and Slice 664 part H say. That change makes the next release send them, so it merges only on the owner's ask for Microsoft. [Partner Center](https://partner.microsoft.com/en-us/dashboard/products/9N9VHRLCZXN5/overview)
  - 2026-12-31: release run 52880327249 committed submission 1152921505702898917 (PreProcessing at about 02:10Z) with the existing languages' texts; it, pl, uk, ko, tr, ro and hi were left out because their titles are not reserved names; the English and German texts still say 15 languages. Next: find out whether names can be reserved by API, else hand the owner the Partner Center link, and send once no submission is pending.
  - 2026-12-31: Microsoft's documentation shows no API or command line for reserving a name, so it is a hand step (under Not yet verified). The docs describe it for a new product; its exact place for an existing app was not seen. Unused reservations are removed after three months.
  - 2026-12-31 05:25Z, read in the owner's Chrome, signed in, nothing changed: the [names page](https://partner.microsoft.com/en-us/dashboard/products/9N9VHRLCZXN5/names) (Product management > Manage app names) lists 17 names ("Dino Reader", "Dino Book Reader" and 15 "Dino: ..." titles) and none of the seven. Whether another product holds one of them was not checked. The overview page showed "Submission 203: Last modified on 12/31/2026" as live.
  - Cleanup 2026-12-31: `LANGUAGES` holds the seven (PR #2727, the release builds 20 Dino listings). Release run 52885498773 committed submission 1152921505702899738 (read `Published` by partner-center-read run 52962649839, 12:14Z) with the existing languages and titles; it, pl, uk, ko, tr, ro and hi were refused for their titles. Public catalogue: `ar` says 22, `en-us` says FIFTEEN LANGUAGES and `de` FÜNFZEHN SPRACHEN. The `en`/`de` hand change is written in `docs/store-listings/dino/microsoft.md` and waits for no pending submission. The names page was not re-read after 05:25Z. Release run 52961676290 (12:07Z) was still building at the check.
  - Cleanup 2027-01-02: partner-center-read run 53110897407 (2027-01-01 08:07Z) showed submission 1152921505702909193 `Published`; the public catalogue (modified 2027-01-02 08:10Z) still has `en-us` FIFTEEN LANGUAGES, `de` FÜNFZEHN SPRACHEN, no `it` or `hi` listing, and `ar` saying 22. Left: the seven names (Not yet verified), the seven listings, and `en`/`de`.
- [x] 6. Stop and ask the owner, one line per store (decision 4). Send only what he names, through the `store-listing` agent and the pipeline.
  - The asks (2026-12-29). No yes to putting an app version into public production was ever given (decision 3).
  - **Play:** send version 1.150.9 to production (public now 1.148.0) plus the listing texts in 22 languages (7 new listings), what's new and Slice 736's pictures saying 22? Nothing is in review there (read 2026-12-29 19:33 UTC), so this send replaces nothing. The texts are machine translations with no native read. Say too whether a correction of the price line in the listings (they name only the one-time price) goes in the same push or not. [Production](https://play.google.com/console/u/0/developers/5892509739539100062/app/4974567301865424326/tracks/production)
  - **App Store:** send a new version with build 1.150.11, with the listings the texts cover (21 languages), what's new and the pictures saying 22? We have not opened 1.150.11 on an iPhone. 1.150.6 was approved and is public since 2026-12-29 05:52Z, so nothing is in the way of the new version. The texts are machine translations with no native read. (Item 4 says "22 listings"; the texts on `main` cover 21, since Apple has no Farsi.) [Distribution](https://appstoreconnect.apple.com/apps/6825053435/distribution)
  - **Microsoft Store:** answered 2026-12-30: yes, texts only (above).
  - Cleanup 2027-01-02: done, all three were asked and answered ("732: all" on 2026-12-31; App Store "submit it to the App Store" on 2027-01-02). A later write still needs the owner's ask in that turn.
- [ ] 7. Read each store back (version, review state, every locale's text) and write the result here.
  - Cleanup 2027-01-02: Play read back (24 listings saying 22). App Store: the public read after approval is the Watch line below. Left: the Microsoft read-back after its seven names and `en`/`de` are sent.

## Verification

The store read APIs show the new public version with Hindi on Play and the App Store (or its review state), and 22 listings saying 22 on all three stores; the Microsoft public catalogue shows the new text.

**Owner's answer, 2026-12-31:** "732: all" stores: send Google Play, App Store and Microsoft Store.

*Changed while building:*

- Fixed on the way: two outdated line numbers in `.github/scripts/test-map-selftests.test.mjs` (`run-flows.ps1:95` to `:101`, `test-activity.ps1:113` to `:144`) made the "Slice 750 K2" self-test fail on `origin/main` too; now 39 of 39.
- Checks, 2026-12-31: `asc-listing` tests 27 of 27 in the cloud; the `test-map` run on the PC passed `scripts-node-owner`; `scripts-node` runs on GitHub on the pull request after the push (result not read).

#### From review

*From review:* no important findings in any of the six passes.

- review read: reviews/s732-2-b1-high.md findings 9/9 "No progress line while a locale uploads 14 pictures"
- review read: reviews/s732-2-check.md findings 1/1 "the line that reads run-flows.ps1 is :144"
- review read: reviews/s732-2-check2-medium.md findings 3/3 "is an error message, not the line that reads the script"
- review read: reviews/s732-hindi-duo-medium.md findings 0/0 "The diff is six new PNGs"
- review read: reviews/s732-privacy-high.md findings 2/2 "can fail on an empty supportUrl that the script never fills"
- Applied #1 (`reviews/s732-2-check.md`): the stale `test-activity.ps1` line number now cites `:144`.

#### Not yet verified

- [owner] **You:** reserve the seven titles as names in Partner Center | Open https://partner.microsoft.com/en-us/dashboard/products/9N9VHRLCZXN5/names (menu: Product management > Manage app names). For each title below, paste it in "Name", press "Check availability", then "Reserve product name". Or say "reserve the seven names" and an agent does it in your Chrome. Read 2026-12-31 05:25Z: none of the seven is reserved for this app yet. A reserved name is lost if the app is not submitted with it within three months.
  ```text
  Dino: Libri e Storie Bambini
  Dino: Bajki dla dzieci
  Dino: казки та книги дітям
  Dino: 읽어 주는 동화책
  Dino: Çocuk Masalları
  Dino: Povești pentru copii
  Dino: बच्चों की कहानियाँ
  ```

#### Watch

- When 1.152.13 is public on the App Store, read the public page (22 languages, the age text, the pictures) and tick [Slice 504](504-dino-ages-1-to-9-and-apple-kids-category.md) B6 and this slice's App Store part of item 7.

#### Small review findings (not fixed)

- 12 lines, moved to docs/plan/small-findings.md
- .github/scripts/asc-listing.mjs:401 after a 409, up to 45 s wait with no log line (reviews/s732-locale-high.md #1)
- .github/scripts/asc-listing.mjs:532 the log shows the old plan's delete and upload counts for an adopted set (reviews/s732-locale-high.md #2)
- .github/scripts/asc-listing.mjs:454 an adopted version row gets existing URLs overwritten; no shipped path reaches it (reviews/s732-locale-high.md #3)
- .github/scripts/asc-listing.mjs:522 missing space after ")", and a joined "});" at asc-listing.test.mjs:637 (reviews/s732-locale-high.md #4)
- .github/scripts/asc-listing.mjs:305 `--apply` can fail on an empty supportUrl that it never fills (reviews/s732-privacy-high.md #1)
- .github/scripts/ios-review-cadence.test.mjs:197 the `noProducts` doc comment sits on `appInfoRoutes` (reviews/s732-privacy-high.md #2)

## Review

Findings files in `D:\ReadTheStupidText-worktrees\reviews\`:

- `reviews/s732-2-b1-high.md`: 0 important, 9 small.
- `reviews/s732-2-check.md`: 0 important, 1 small, fixed.
- `reviews/s732-2-check2-medium.md`: 0 important, 3 small.
- `reviews/s732-hindi-duo-medium.md`: 0 findings.
- `reviews/s732-locale-high.md`: 0 important, 4 small.
- review read: reviews/s732-locale-high.md findings 4/4 "findAfterConflict can wait up to 45 s with no log line"
- `reviews/s732-privacy-high.md`: 0 important, 2 small, not fixed.
- review read: reviews/s732-privacy-high.md findings 2/2 "can fail on an empty supportUrl that the script never fills"
