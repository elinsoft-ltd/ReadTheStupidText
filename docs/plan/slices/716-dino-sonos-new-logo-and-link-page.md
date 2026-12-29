# Slice 716 — Dino: the new logo on Sonos, and Sonos opens the link page by itself

**Product:** Dino

*Built 2026-12-24, merged as PR #2494 (12e374ea6); the portal upload (item 2b) was done 2026-12-25 and the portal texts (item 4) 2026-12-26, merged as PR #2586 (a6887cf24). All work items are done; only the look at the logo and texts in the Sonos app on the S21 is left, under* Not yet verified.

**Touches:** `docs/design/dino-reader/sonos/*.{svg,png}`, `tools/dino/icon/{make-sonos-logos.mjs,sonos-logos.test.mjs,package.json,package-lock.json,README.md}`

**Analytics:** none: logo files only, no screen or button changed.

**Untried:** Sonos opening the link page by itself

## Why
Moved out of Slice 479 (items C1 logos and C2). Owner, 2026-12-18: "it has still the old name and old logo! it should be fixed!". The name is fixed; the portal logos still show the dinosaur on flat pink, not the Slice 498 icon.
A link completed on 2026-12-22 (`sonos_link` `app_link`, `confirm_ok` from Dino 1.147.0, `token_ok`) with the Worker unchanged; it is not known whether Sonos opened the page by itself (on 2026-12-18 it opened nothing).

## Work
1. [x] probe: `[phone]` S21, Sonos app, add the service: record whether the Dino Link screen or the browser opens with no help, plus the `sonos_link` rows.
   - 2026-12-24 (UTC), S21 R3CR30FQT0V, Sonos 92.01.7, released Dino 1.149.13. Sonos app > Dino service > "Add a new account" > Authorise at 20:30:13: Sonos sent a VIEW intent for `https://dino.elinsoft.co.uk/...` straight to Dino. The Link screen ("opened by Sonos") showed with no help and no browser, and was still there after 40 s. Cancelled before Connect; the existing link was left alone.
   - Server rows: `sonos_link` `app_link` 1 (20:30:05); `token_retry` 15, paired with 15 `sonos_fault` `Client.NOT_LINKED_RETRY:getDeviceAuthToken` (20:30:10-20:31:25). No `confirm` or `token_ok`, which fits the cancel.
   - Limit: this added a second account to a home that already had Dino. It does not cover a first-time add, which would mean removing the owner's linked service.
2. Sonos logo files (split into 2a and 2b):
   - [x] **2a.** Make the Sonos logo files from the Slice 498 app icon (`docs/design/dino-reader/sonos/`).
     - 2026-12-24: the 12 files are made from the new icon by `tools/dino/icon/make-sonos-logos.mjs`: the dinosaur with night hat, glasses and book on flat violet `#7872DE` (Sonos wants a solid ground with no gradient, [add logos](https://docs.sonos.com/docs/add-logos)). The 20 and 40 px files show the head only, the badge and full logo are a one-colour white drawing, the banner is on white. Name paths are unchanged. The SVGs are plain traced shapes (imagetracerjs 1.2.6, Unlicense, dev only).
     - Weakest: the character in the full logo at its real 20 px height is small.
   - [x] **2b.** Upload `service-logo-400.svg`, `full-logo.svg`, `support-banner.svg` and `badge-40.svg` in the portal and Send to the sandbox ([portal editor](https://developer.sonos.com/s/new-sandbox-content-integration?applicationId=a6BPs000000qWNBMA2&page=brandAssets); a session does it in the owner's signed-in Chrome), then look at the logo in the S21's Sonos app.
     - 2026-12-25: all four files replaced and saved, then Send (distribution type DEVELOPMENT, the owner's Sonos account only): "ICS has successfully received your integration". The look in the Sonos app is under *Not yet verified*. The old files are in git before `e43552409`.
3. [x] Only if nothing opens in item 1: Slice 479 item C2 as written there (custom scheme as `appUrl`, else no `appUrl`), with Worker tests, then repeat item 1.
   - Not needed: item 1 opened the Link screen. No Worker change.
4. [x] `[chrome]` Found 2026-12-25 in the server response to Send: the en-US `service-promo` and `service-description` still say "Dino Book Reader", and the description says "No sign-up, no account". Correct the name and check each sentence against today's app (paid books, the link to the app) in the portal's Localization Resources, every language there, then Send again.
   - Done 2026-12-26 in the Sonos portal (sandbox integration `a6BPs000000qWNBMA2`), in the owner's signed-in Chrome. en-US is the only language in Localization Resources.
   - Service Summary, unchanged, already right: "Gentle picture-book stories for children aged 1 to 9, read aloud with a voice for every character."
   - Service Description, old: "Dino Book Reader is a free children's reading app. This service plays its free story-store books as listening tracks: pick a language, pick a book, press play. Books are read by a narrator and character voices. No sign-up, no account, no advertising, no tracking. The service keeps no information about households, speakers or listeners; each play only adds one anonymous count (book, language, length, day and country)."
   - Service Description, new: "Dino: Kids Books & Stories is a children's story app. This service plays its story books as listening tracks, read by a narrator and character voices. A grown-up connects your Sonos home once through the Dino app and chooses the story language; then pick a book and press play. Some books are free, the others play with a Dino subscription. No advertising. To disconnect, remove Dino in the Sonos app."
   - Service Promo, old: "Free bedtime stories from Dino Book Reader, in English and more languages. No account needed."
   - Service Promo, new: "Bedtime stories from Dino: Kids Books & Stories, in English and more languages. Connect once through the Dino app."
   - Explicit Filter Description: empty, left alone.
   - Checked against: `site/dino/privacy.html` (linking, language choice, unlinking), Decision 175 (paid books on Sonos only with a subscription), `docs/store-listings/dino/play.md` (no ads, some stories free), `tools/dino/public-name.json` (the name).
   - Send pressed once, distribution type DEVELOPMENT, the owner's Sonos account only: "ICS has successfully received your integration". The server response holds both new texts and no "Dino Book Reader". Not published to production.

*Changed while building:*
- No Worker file changed, so `worker/sonos-link.ts` and `worker/sonos*.test.mjs` left the Touches line.
- The logo generator and its test were added under `tools/dino/icon/`.

## Checks

- PR #2494 at `e43552409`: `all-checks` passed; Dino Linux tests 7316 passed, 8 skipped, 0 failed; Windows 189 passed.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s716-high.md`: high, 0 important, 6 small, no second review.
- Item 4 (2026-12-26) is docs only plus a portal edit: no code review applies.

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s716-high.md findings 6/6 "a rename of the app leaves the support banner's dino at the old x"
- Applied #6 in this docs pass: the Touches line now lists the `tools/dino/icon/` files. `.claude/test-map.json` is not on it, because this branch leaves that file unchanged (see #2).
- Skipped #1 (`reviews/s716-high.md`): "a rename of the app leaves the support banner's dino at the old x" - small, and the gate fixes only important findings.
- Skipped #2 (`reviews/s716-high.md`): "the new sonos-logos.test.mjs is not picked for this change" - small, and the gate fixes only important findings. The test passed 16/16 when run alone by the implementer and by the reviewer, but no CI job runs it for this change; the fix is one line in `.claude/test-map.json` sending `tools/dino/icon/*sonos-logos*.mjs` to `tools-node`.
- Skipped #3 (`reviews/s716-high.md`): "full-logo.svg is pinned at exactly 180 x 20" - small, and the gate fixes only important findings.
- Skipped #4 (`reviews/s716-high.md`): "looks only at explicit" - small, and the gate fixes only important findings.
- Skipped #5 (`reviews/s716-high.md`): "writes all 12 files, then throws from" - small, and the gate fixes only important findings.

#### Small review findings (not fixed)

- 5 lines, moved to docs/plan/small-findings.md

#### Not yet verified

- [owner] ~~Sign in to the Sonos developer portal in Chrome~~ Done 2026-12-25: owner, "sonos is logged i".
- [phone] After the Send: the Sonos app on the S21 shows the new logo and the new description. Not looked at on 2026-12-26.

- Live check 2026-12-26 (S21, installed Sonos app): the service page and Add-service search showed the old logo and the old description; the name is new. Cause not proven (likely a Sonos cache or not yet published). Follow-up: look again, and if still old, check the portal's published state.

#### For plan.md (index pass)

- The row for 716 becomes *built*; widen its `[phone]` line in `docs/plan/unverified.md` to "After the Send: the Sonos app on the S21 shows the new logo and the new description. Not looked at on 2026-12-26."
- `docs/plan/slices/283-dino-sonos-music-service.md`, *Submission text* (about lines 207-214): its "Longer description" is out of date ("No sign-up, no account", no tracking, and only a one-way hash of the subscription proof kept, while `site/dino/privacy.html` lines 143-165 say the proof key itself is kept too). Replace it with the new Service Description (item 4) before any production submission.
- Watch line on `Server.ServiceUnknownError:unparsed`: the rows keep coming (5 on 2026-12-22, 2 on 12-23, 4 on 12-24, newest 16:24:37) and a row cannot name the method, since `worker/sonos-fault-usage.ts` writes `unparsed` for any method that is not one of the service's own. Workers logs were not read. Keep it on the Watch line, no longer pointing to this slice.
