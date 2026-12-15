# Slice 549 — Dino: Apple rejected 1.137.3, read why and fix
**Product:** Dino

**Touches:** set once item 1 names the cause; likely `docs/store-listings/`, `site/dino/privacy.html`, `src/Dino/` (Android and iOS together).

*Planned 2026-12-09 by the plan cleanup (Slice 504 follow-up). Built: item 1 merged as PR #1817, items 2 and 3 merged as PR #1834 (ee44c975c, 2026-12-10); the owner decision is in `unverified.md`.*

*Plan-cleanup check 2026-12-09 (evening): verdict **keep open**, all three items still open. Checks: `git log origin/main -- site/dino/privacy.html docs/store-listings` shows nothing after Slice 504 item 8 (no fix built yet); the rejection reason has no API field (repo `ios-review-cadence.mjs` reads builds and submissions only) and `user-says` finds no pasted Apple text. The owner asked at 2026-12-09T14:39 "open apple connect and tell me why ... they rejected my submission again", so item 1 is wanted now: read the Resolution Center page below.*

*Owner, 2026-12-10: "I replied to the request they made" (their reply on the b4e2d2c3 thread; what Apple asked and what was answered is not pasted, so item 1 stays open). App Store Connect GET 2026-12-10T03:15Z, after that reply: version 1.137.3 still REJECTED, review submission b4e2d2c3 still UNRESOLVED_ISSUES, its item REJECTED, build 20261205.204816 VALID; production stays 1.136.5. The API shows no message thread, so whether Apple has read the reply cannot be read by tool.*

## Why

Slice 504 resubmitted Dino iOS as 1.137.3 (Made for Kids, band 5 and under, parental gates). App Store Connect read 2026-12-09: version 1.137.3 REJECTED, review submission b4e2d2c3-c545-48c5-850a-01fbf1143bf5 UNRESOLVED_ISSUES (submitted 2026-12-05T22:00Z). Production stays 1.136.5.

## Work

- [x] 1. Read Apple's rejection reason (Resolution Center page of the submission https://appstoreconnect.apple.com/apps/6825053435/distribution/reviewsubmissions/details/b4e2d2c3-c545-48c5-850a-01fbf1143bf5; the API has no field for it; if the owner pastes it, use that). Write the guideline and Apple's words here.
  Read in App Store Connect via Chrome, 2026-12-10 (owner asked 'Slice 549: what do you want me to do?'):
  ```text
  Submission b4e2d2c3-c545-48c5-850a-01fbf1143bf5, iOS App 1.137.3 (20261205.204816), submitted Dec 5, 2026 10:00 PM by API user ZB69F5CR4L
  Review status: Rejected - "2.1.0 Performance: App Completeness" (shown in the Items table). Page banner: "Unresolved Issues. Your app version was rejected and no other items submitted can be accepted or approved."
  Attachments: none named on the page.

  --- Apple message, 2026-12-08 10:16 PM (verbatim) ---
  App Review Guideline Issue

  This is an automated message. Additional information is required for review of this submission to proceed. See below for more information.

  The app has been submitted for the Kids Category and we need additional information about how it complies with App Review Guideline 1.3.

  Reply to this message in App Store Connect and provide complete and detailed responses to the following questions:

  - Does the app include third-party analytics? If so, please provide details about what data is collected for this purpose.
  - Does the app include third-party advertising? If so, please provide a link to the ad network's publicly-documented practices and policies for kids apps.
  - Will the data be shared with any third parties? If so, for what purposes and where will this information be stored?
  - Is the app collecting any user or device data for purposes beyond third-party analytics or third-party advertising? If so, please provide a complete and clear explanation of all planned uses of this data.

  Support
  - Reply to this message in your preferred language if you need assistance. If you need additional support, use the Contact Us module.
  - Consult with fellow developers and Apple engineers on the Apple Developer Forums.

  --- Reply already posted by Ashkan Sirous, "Yesterday 2:48 PM" (page time as read 2026-12-10) ---
  Third-party analytics? No third-party analytics SDK is included. The app sends anonymous usage counts to our own server (dinoreader.sirous.uk, a Cloudflare Worker). Each count uses fixed lists only: the screen shown, the button pressed, the book id for our own books, the app language, a coarse install-age range and a coarse country/device bucket. There is no name, account, advertising ID, device ID or install ID, and no IP address is kept with the counts. A random per-launch session id is not tied to any device or person. A grown-up can turn counting off in Settings, behind the parental gate.

  Third-party advertising?
  No. The app has no ads and no ad SDKs.

  Shared with third parties?
  Not sold or shared for advertising or tracking. The anonymous counts are stored with Cloudflare Analytics Engine, and a copy without IP or identifiers goes to Ninjalog (EU-hosted log search). Both are processors working for us only. Crash reports go to our own server and are stored with Cloudflare.

  Other data collection?
  No. The app does not collect any PII data including names, photos, recordings, contacts or even deviceIds. Purchases go through Apple's In-App Purchase, behind the parental gate.

  Privacy policy: https://dinoreader.sirous.uk/privacy

  (Page also shows: "Resubmit to App Review" button disabled; "Cancel Submission" link.)
  ```
  Cause: not a defect. Apple's automated Kids Category (Guideline 1.3) questionnaire; the item shows 2.1.0 App Completeness because the answers were missing. The owner's reply is posted; 'Resubmit to App Review' is disabled, so it waits on Apple reading the reply.
  Two mismatches to settle in item 2: (a) the reply cites https://dinoreader.sirous.uk/privacy while the App Privacy page lists https://elinsoft.co.uk/dino/privacy; (b) the reply says no device ID, but App Store App Privacy was published 2026-12-10 with Identifiers > Device ID (App Functionality, not linked) for Slice 470 push, which 1.137.3 does not contain.
- [x] 2. Fix the cause in the repo (code, listing text, metadata or privacy page) for Android and iOS together.
  Checked 2026-12-10 (slice session): **no repo defect, nothing to change.** `site/dino/privacy.html` is byte-identical to the live https://dinoreader.sirous.uk/privacy (41355 bytes) and already names the counts, Ninjalog, Cloudflare and the opt-in push text. `docs/store-listings/dino/appstore.md` (lines 55 and 75) names https://elinsoft.co.uk/dino/privacy, a separate older page (40362 bytes, no Firebase text) that is not built from this repo. Mismatch (a) therefore lives in the Elinsoft site and App Store Connect's Privacy Policy URL field; mismatch (b) is App Store Connect's App Privacy label (Device ID published for Slice 470 push, which 1.137.3 lacks). Neither has an API field the repo can set, so both are the owner's decision, recorded as the `**You:**` line of this slice in `docs/plan/unverified.md`. No Android change applies (the Play Data safety form is separate and was not the rejection).
*Read 2026-12-14 (Slice 635 item 37):* 1.137.3 was resubmitted 2026-12-12T00:57:50Z (review submission b4e2d2c3, "submit 200 WAITING_FOR_REVIEW", session c1f6977e) and is **live**: public lookup https://itunes.apple.com/lookup?id=6825053435 gives version 1.137.3, released 2026-12-14T01:28:08Z. Mismatches (a) and (b) below are still open for the owner; nothing waits on a resubmit.
*Read 2026-12-15 (App Store Connect GET, Slice 635 item 37):* submission 24336760 (subscription languages, submitted 2026-12-12T00:58:38Z) is COMPLETE with all 3 items APPROVED; submission b4e2d2c3 is COMPLETE; 1.137.3 is READY_FOR_SALE and is the newest iOS version; both new pictures are APPROVED (Slice 402).

- [x] 3. Prepare the resubmission and stop; resubmitting goes only on the owner's own message that turn (`home/rules/store-publishing.md`).
  Prepared: the reply is posted and 'Resubmit to App Review' is disabled until Apple answers; nothing is left to build. Resubmit only when the owner says so in that turn, after Apple has read the reply (the owner line in `unverified.md` names the page).
