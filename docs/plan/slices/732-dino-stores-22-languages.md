### Slice 732: Dino: the stores get 22 languages (new public version and listing texts, 29 December or later)
**Product:** Dino

*Cleanup check 2026-12-27 (run 20261227-1600): keep open, no work item done; today is before the start date and the picker says "starts after a date". Read live about 16:10 UTC. App Store (API GET): **1.150.6 is `WAITING_FOR_REVIEW`** with release type `AFTER_APPROVAL`, so it goes public by itself once approved; it has 16 listing languages and no `hi`; public is 1.149.1. So the planning table's "no editable version / nothing open" is out of date: read item 1 again, and item 4's new version comes after that review ([Slice 444](444-dino-iphone-duo-store-screenshots-and-preview.md) B7c waits for the same review to add its Duo pictures, so use one new version for both if they meet). Google Play (edit opened, read, deleted): production 1.148.0, alpha 1.150.3, internal 1.150.9, 17 listings, none of it, pl, uk, ko, tr, ro, hi; the Publishing overview was not read. Microsoft public catalogue: package 1.150.11.0 lists Hindi, text still "FIFTEEN LANGUAGES". `LANGUAGES` still lacks the seven new ones. Newest tag `dino-v1.150.11`. Subscription listing texts not read.*

*Cleanup check 2026-12-25: keep open, no work item done yet; only the date still holds it. Read live: Slice 664 is built (PR #2481 merged 2026-12-24), so the 22-language texts are on `main`; Hindi is in `dino-v1.149.14` and later (newest `dino-v1.150.1`). Play production 1.148.0, internal and alpha 1.150.1, 17 listings (en-GB says 15). App Store public 1.149.1. Microsoft publishes package 1.150.1.0, which has Hindi, and its en-us text still says "FIFTEEN LANGUAGES", so item 5's "once the published package has Hindi" is met. `LANGUAGES` in `store-listings.mjs` still lacks the seven new ones. Not read: what is in review on Play and the App Store.*

*Cleanup check 2026-12-26: keep open, no work item done; only the date holds it (the picker says "starts after a date"). Public pages read today: Play 1.148.0 and "15 languages"; App Store 1.149.1 and "FIFTEEN LANGUAGES"; Microsoft catalogue (updated 20:43Z) lists Hindi among the package's languages, en-us and it-it text still "FIFTEEN LANGUAGES". Newest tag `dino-v1.150.9`; `git tag --contains 8271df747` starts at `dino-v1.149.14`, so item 2's release has run (picking the tested build is still open). Slice 736 is built (PR #2628, pictures saying 22 in `elinsoft-ltd/dino-marketing`, none uploaded); uploading them is part of items 3 to 6, on the owner's ask. For item 5: the release tool pushes 13 Dino languages, not `en` or `de` (`store-listings.mjs`, `LANGUAGES`), so those two Microsoft texts are changed by hand. Not read today: what is in review, the signed-in listings and subscription texts.*

*Planned 2026-12-24 (owner).*

**Starts after:** 28 December (UTC; offered from the 29th). The plan row's `starts after 2026-12-28` is what the night picker reads.

*2026-12-25: the wait on Slice 664 is over, built in PR #2481 (merged 2026-12-24); part H's texts are on `main`.*

**Untried:** none

**Analytics:** none: store pages and a release of already built features; no new screen, button or choice in the app.

**Touches:** `docs/store-listings/dino/**` (under 20 lines), `.github/scripts/store-listings.mjs` (under 20 lines), `.github/scripts/store-listings.test.mjs` (under 20 lines)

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

## Work items

Screenshots: the pictures that say 22 languages, the Hindi set among them, come from [Slice 736](736-dino-store-phone-captions-fit-in-every-language.md); they go to a store only on the owner's ask.

- [ ] 1. Read all three stores live, read-only: public version, what is in review, the current listings (with the subscription listings). Play's pending review has no API: read the Publishing overview in the owner's Chrome.
- [ ] 2. Check that the batched release with PR #2459 has run (`git tag --contains 8271df747`) and pick the newest tested build that contains Hindi. Check the texts of Slice 664 part H are on `main`.
- [ ] 3. Google Play: prepare a new public version with that build, the listing texts in all 22 languages (7 new listings: it, pl, uk, ko, tr, ro, hi) and what's new. A commit sends every pending change to review: list them first. [Production](https://play.google.com/console/u/0/developers/5892509739539100062/app/4974567301865424326/tracks/production)
- [ ] 4. App Store: the same: a new version with that build, 22 listings (the same 7 new, App Store code `hi` for Hindi) and what's new in every language. [Distribution](https://appstoreconnect.apple.com/apps/6825053435/distribution)
  - Moved here from plan.md *Outstanding work* on 2026-12-27 (found by [Slice 736](736-dino-store-phone-captions-fit-in-every-language.md)): when adding the `hi` listing, decide whether to render an iPhone Duo **inner** picture set for Hindi. `elinsoft-ltd/dino-marketing` `main` holds 21 languages in `iphone-duo-inner-captioned` (no `hi`) and 22 in `iphone-duo-outer-captioned` (read 2026-12-27). Check: `gh api "repos/elinsoft-ltd/dino-marketing/contents/store-listings/screenshots/dino/iphone-duo-inner-captioned" --jq ".[].name"`.
- [ ] 5. Microsoft Store: listing texts only, once the published package has Hindi. Move the "Description, 22 languages" sections into `## Description` and add the seven languages to `LANGUAGES` in `.github/scripts/store-listings.mjs`, as `docs/store-listings/dino/microsoft.md` and Slice 664 part H say. That change makes the next release send them, so it merges only on the owner's ask for Microsoft. [Partner Center](https://partner.microsoft.com/en-us/dashboard/products/9N9VHRLCZXN5/overview)
- [ ] 6. Stop and ask the owner, one line per store (decision 4). Send only what he names, through the `store-listing` agent and the pipeline.
- [ ] 7. Read each store back (version, review state, every locale's text) and write the result here.

## Verification

The store read APIs show the new public version with Hindi on Play and the App Store (or its review state), and 22 listings saying 22 on all three stores; the Microsoft public catalogue shows the new text.
