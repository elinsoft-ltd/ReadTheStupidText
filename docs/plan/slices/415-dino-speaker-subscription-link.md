# Slice 415 — Dino: paid books on Sonos and Alexa through the subscription, linked from the Dino app
**Product:** Dino

**Plan-cleanup check 2027-01-02 (the yearly leftover line only; other items not re-read):** still open. Read on `origin/main` (f3f15a3a6): the yearly ISP file, `worker/alexa-purchase.ts` lines 2 and 19, `worker/alexa.test.mjs` lines 1699 and 1704 and `skill.json` line 39 still name the yearly plan; the live ISP list shows only `dino_subscription_monthly` (PUBLISHED, PURCHASABLE).

**Plan-cleanup check 2027-01-02 (the owner test-purchase line):** still open. `ask smapi` read today: certification `C3afC0qY` SUCCEEDED, `dino_subscription_monthly` PUBLISHED and PURCHASABLE; `user-says` ("test purchase", "alexa") shows no report of an Alexa Test-tab purchase.

**Plan-cleanup check 2026-12-31 (the two *Outstanding work* lines):** both still open. Read: certification `C3afC0qY` SUCCEEDED; live ISP list holds only `dino_subscription_monthly` (PUBLISHED, PURCHASABLE, 1.99 USD); on `origin/main` (4c07268b8) the yearly file, the name in `worker/alexa-purchase.ts` line 19 (and its comment, line 2), its tests and `skill.json` line 39 are still there; `user-says` ("alexa", "test purchase") shows no report of the Test-tab purchase.

**Plan-cleanup check 2026-12-27 (the two *Outstanding work* lines):** both still open. Read: certification `C3afC0qY` SUCCEEDED; the live ISP list shows `dino_subscription_monthly` (PUBLISHED, PURCHASABLE) and no yearly product; on `origin/main` (c7438ef5a) the yearly file, names and tests are still there; `user-says` shows no report of the Test-tab purchase.

**Plan-cleanup check 2026-12-25 (the two *Outstanding work* lines):** both still open. Read: the certification `C3afC0qY` is SUCCEEDED; the live stage lists only `dino_subscription_monthly` (PUBLISHED, 1.99 USD on amazon.com), so removing the yearly file changes nothing live. On `origin/main` the yearly file, the name in `worker/alexa-purchase.ts` line 19, its two tests in `worker/alexa.test.mjs` and "(monthly or yearly)" in `alexa/skill-package/skill.json` line 39 (`testingInstructions`) are still there. `user-says` shows no report of the owner's Test-tab purchase.

**Plan-cleanup check 2026-12-23 (the `plan.md` Watch line):** the tax and payment step is done (`unverified.md`: owner, 2026-12-16, "tax identity is filled for amazon developer", "415 done"), and certification passed (`ask smapi get-certifications-list`: C3afC0qY SUCCEEDED 2026-12-17T07:40Z). The "Certification blocked (2026-12-10)" paragraph below is superseded. Left: the owner's one Test-tab purchase (`unverified.md`, *Outstanding work*). The yearly leftover is still on `main` (`dino_subscription_yearly.json`, and the yearly name in `worker/alexa-purchase.ts` line 19); moved to *Outstanding work*.

*Alexa items D, F, G built 2026-12-09, merged as PR #1750 (d6f34c21a) and PR #1836 (2026-12-10, the Alexa simulate test); not yet verified in the Alexa console or on an Echo (see Not yet verified). Sonos items: Slices 438 and 439. Planned 2026-11-18.*

**Plan-cleanup check 2026-12-10 (owner lines):** verdict keep open. Of the three `**You:**` lines in *Not yet verified*, none is a plain owner step: the ISP submit is not a separate step (monthly ISP exists and is associated, goes with the skill certification, owner's go given 2026-12-10); the icons exist and Amazon holds them; the US/UK offer test is run by `ask smapi simulate-skill-v2` (own work, below). Really the owner's: Amazon's Royalty Tax Identity Interview and Payment Information (validation 18c1b02a failed on them; the result expired from the API after 60 minutes, so it could not be re-read, and no tool can read whether they are filled in), then one test purchase in the console. Own work still open: delete `dino_subscription_yearly.json` and the yearly name in `SUBSCRIPTION_REFERENCE_NAMES` (`worker/alexa-purchase.ts` line 19, still there on origin/main) with its tests; run the simulate check; after the account items, `ask smapi submit-skill-validation` then `submit-skill-for-certification` (the owner's go of 2026-12-10 covers it).

**Plan-cleanup check 2026-12-09:** verdict keep open, Alexa D (with F, G) only; nothing changed since 2026-12-08. Read on origin/main: `alexa/skill-package/skill.json` line 42 `"allowsPurchases": false`, lines 9 and 23 still say "nothing to buy", `worker/alexa.ts` has no entitlement or In-Skill Purchasing code (last commit 2026-11-26, Slice 457). Slice 439 still `planned` (its own work). `user-says` found no new Alexa price or purchase answer; decision 7 stands. No outside wait.

**Plan-cleanup check 2026-12-08:** verdict keep open, Alexa D (with F, G) only; all own work, still unbuilt. Read on origin/main: `alexa/skill-package/skill.json` line 42 `"allowsPurchases": false`, both locale descriptions still say "nothing to buy" (lines 9, 23), `worker/alexa.ts` has no purchase or entitlement code (last commits Slice 457 and a URL move), `wrangler.jsonc` `ALEXA_SKILL_ID` is set. Slice 439 is `planned` (its own work). `user-says` (alexa, in-skill) found no new Alexa price or purchase answer; decision 7 stands. No outside wait.

**Plan-cleanup check 2026-12-05 (night run):** verdict keep open, Alexa D (with F, G) only; all three are own work and unbuilt. Read on origin/main: `alexa/skill-package/skill.json` line 42 `"allowsPurchases": false`; `worker/alexa.ts` has no entitlement or In-Skill Purchasing code (last commits are Slice 457); both locale descriptions still say "nothing to buy"; `PRIVACY.md` Alexa paragraph has no purchase text; `ALEXA_SKILL_ID` is set in `wrangler.jsonc`. No outside wait is left: the price is settled (decision 7) and the UK test is part of D's build. `user-says` found no newer Alexa price or purchase answer. Sonos side: Slice 439 is `planned` (its own work).

**Plan-cleanup check 2026-11-25:** verdict keep open, Alexa only. Sonos items B, C and the Sonos part of E, F, G are
Slices 438 and 439 (both `planned` on origin/main; moved out 2026-11-24). What is left here is D (Alexa In-Skill
Purchasing, kid skill) plus the Alexa lines of F and G. Checked: `worker/alexa.ts` has no purchase code and
`alexa/skill-package/skill.json` has `"allowsPurchases": false`; `wrangler.jsonc` has `ALEXA_SKILL_ID: ""`, so the Alexa
skill is not created yet (Slice 282 owner step). **Starts after:** Slice 282's skill exists and its id is set. The Alexa
price and period are still the owner's choice, asked when D starts (`user-says` 2026-11-25 found no Alexa price answer).

**Update 2026-11-26:** the skill now exists (`ALEXA_SKILL_ID` set, PR #1372), so the start condition is met. **Alexa price,
owner 2026-11-26 ("agree" to the suggestion): the same as the app, £1.99 a month or £14.99 a year, no free trial** (Decision 7
below). Free and locked books on Alexa are worded by Slice 457 until D is built.

**Plan-cleanup check 2026-11-28:** verdict keep open, Alexa item D only. Checked on origin/main: `alexa/skill-package/skill.json`
still has `"allowsPurchases": false` and `worker/alexa.ts` has no In-Skill Purchasing or entitlement code, so D is not built.
Slice 438 is `built` (#1416); Slice 439 is `planned` (its own work). Items F and G are now part of D: the Alexa kid skill has
no account linking and no link store (Q-B answer), so the link-storing privacy text of F does not apply to Alexa. F is
rewritten below as the Alexa purchase privacy line (Amazon holds the purchase, we store nothing new), G as the Alexa skill
description (still says "nothing to buy" in both locales). The Sonos halves of F and G belong to Slices 438 and 439. The UK
test is part of D's build, not an outside wait.

**Touches:** `worker/sonos.ts`, `worker/sonos-soap.ts`, `worker/sonos.test.mjs`, `worker/alexa.ts`, `worker/alexa*.test.mjs`,
`worker/speaker-link.ts` (new), `worker/speaker-link.test.mjs` (new), `worker/index.ts`, `worker/schema/stats.sql` (the
link table), `alexa/skill-package/skill.json`,
`src/Dino/DinoReader.App/SpeakerLinkPage.xaml` (new), `src/Dino/DinoReader.App/SpeakerLinkPage.xaml.cs` (new),
`src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Platforms/Android/AndroidManifest.xml`,
`src/Dino/DinoReader.App/Platforms/iOS/Info.plist`, `src/Dino/DinoReader.Core/SpeakerLink.cs` (new),
`tests/Dino/DinoReader.Tests/SpeakerLinkTests.cs` (new), `PRIVACY.md`, `site/dino/privacy.html`,
`docs/plan/slices/415-dino-speaker-subscription-link.md`

## Why

User, 2026-11-18 (after the Sonos sandbox add failed and the question of how a speaker listener pays): "plan a slice for
the paid account on sonos. I will not have buy book. just subscriptions on sonos and alexa. save my decision".

Today both speaker services are anonymous (Slice 283 Sonos, Slice 282 Alexa kid skill): they send no identity we can
tie to a store purchase. Slice 346 left Sonos and Alexa out of paid books on purpose (user, 2026-11-09: "we'll figure
sonos and alexa later"); its known limit is that the speaker catalogues list paid books while the listening-track route
refuses them. The subscription (Slice 384, £1.99 a month or £14.99 a year) is bought in the Dino app through Google
Play, the App Store or the Microsoft Store and proved to the server by a store proof (`worker/entitlements/proof.ts`,
checked by `worker/entitlements/gate.ts`).

## Decisions

User, 2026-11-18 (this session, Decision 175):
1. **Subscription only on Sonos and Alexa.** Buying a single book is not offered or honoured on a speaker; only an
   active Dino subscription opens paid books there.
2. **Unlinked homes get the free books and see the paid ones locked** (answer "Free books + locked paid"): every book
   is listed; a paid book played without a linked active subscription plays a short spoken "subscribe in the Dino
   app" message instead of the story.
3. **Linking goes through the Dino app**, no email or password: the speaker side shows a link or short code, the Dino
   app on the phone (which holds the store subscription) confirms it.
4. **At most one Sonos account per subscription** (user: "they should not be able to get more than 1 sonos account
   connected to the app").
5. **A second Sonos home replaces the first link** (user, 2026-11-18, answering O1: "replace"). Linking a new household
   with the same subscription removes the old household's link; the old home falls back to free books and the locked
   message.
6. **Alexa has the same limit: one Amazon account per subscription** (user, 2026-11-18, answering O2: "yes"), and by
   the same rule a new Alexa link replaces the old one.
7. **The Alexa subscription costs the same as the app: £1.99 a month or £14.99 a year, no free trial** (owner,
   2026-11-26, "agree" to: one price everywhere so parents never see two prices; Amazon's cut accepted).
   **Update (owner, 2026-12-09): the Alexa prices are US only, $1.99 a month and $9.99 a year** (Amazon allows in-skill
   purchases in kid skills only in the US, at $9.99 at most). The GBP figures above apply to the app, not Alexa. The UK
   test lines below no longer expect an offer on en-GB: the skill still ships to the UK, with free books only.
   **Update (owner, 2026-12-10): no yearly plan on Alexa; only the monthly subscription at $1.99, US only** ("then we dont
   sell yearly subscription. only monthly 1.99. that is my decision"). The owner wanted $14.99 a year, which is over
   Amazon's $9.99 kid-skill limit. Done the same day: `dino_subscription_yearly` (amzn1.adg.product.150017f7-...) was detached
   from the skill with `ask smapi disassociate-isp-with-skill`; the skill's development stage now lists only the monthly
   product at 1.99 USD. Left to do in code: delete `alexa/skill-package/isps/subscription/dino_subscription_yearly.json`
   and the yearly name in `SUBSCRIPTION_REFERENCE_NAMES` (`worker/alexa-purchase.ts`) and its tests (harmless meanwhile:
   Amazon no longer returns the product).
   **Certification blocked (2026-12-10, validation 18c1b02a):** Amazon's validation fails on two REQUIRED account items:
   the Royalty Tax Identity Interview and Payment Information are not done for the vendor. Only the owner can enter them
   (tax and bank details). After that: run `ask smapi submit-skill-validation`, then `submit-skill-for-certification`
   (the owner gave the go on 2026-12-10).
   Yearly is `ALL_AMAZON_CHANNELS` (bought from the skill's Amazon page), monthly is `IN_SKILL_ONLY` (offered in the skill); both were created and associated on the development stage 2026-12-09, and Amazon accepted the en-GB locale blocks with US-only distribution.

User, 2026-11-18: "you can start doing the research now. dont do the implementation yet". Item A runs; B-G wait for the
user's go after the research is read.

## Facts to establish first (research items, written here before any design)

- Sonos AppLink for a content service: whether one service can mix anonymous free browsing with AppLink, or whether
  AppLink makes every household link before anything plays (decides how decision 2 is built on Sonos). Sources:
  docs.sonos.com `add-authentication`, `getappLink`, `getdeviceauthtoken`, `refreshauthtoken`.
- Alexa: whether a child-directed custom skill (`isChildDirected: true`, `alexa/skill-package/skill.json`) may use
  account linking at all, and what Amazon requires (kid-skill policy, parental consent). If it may not, Alexa keeps the
  free books only and paid books stay locked there; that result goes back to the user as one question.
- Sonos support case 09396143 (filed by the user 2026-11-18, see Slice 283): the sandbox add fails before any call to
  our endpoint. Its answer may change the authentication choice; this slice's server work waits on it only if Sonos
  says the sandbox needs AppLink to add at all.

## Research results (item A, 2026-11-18)

Read by a web-research agent; the decisive lines re-read from the live pages by the main session (curl, 2026-11-18).

**Sonos.**
- Anonymous is a supported choice with limits: "You can decide not to use any authentication, also known as anonymous
  access." It "limits the features available for your service"; the docs' own example is "anonymous access to offer
  a limited free trial" (https://docs.sonos.com/docs/add-authentication.md).
- With authentication, linking happens when the service is added: "When users add your service to their household,
  they enable Sonos to access their account. Sonos can send the user to your mobile app or to a webpage" (same page).
  No page read says one service can serve some households anonymously and link others, so **decision 2 (unlinked homes
  hear the free books) is not shown to be possible on Sonos**; read as written, an AppLink service makes every home link
  when adding it. Not stated anywhere read: mixing anonymous and linked content in one service, replacing a household's
  link.
- AppLink calls: `getAppLink` (request: householdId, hardware, osVersion, sonosAppName, callbackPath; result has a
  required `authorizeAccount`), `getDeviceAuthToken` (request: householdId, linkCode, linkDeviceId; returns `authToken`,
  "The authorization token for the household") (https://docs.sonos.com/docs/getapplink.md,
  https://docs.sonos.com/docs/getdeviceauthtoken.md).
- Faults for an unlinked or expired link: `NOT_LINKED_RETRY`, `AuthTokenExpired`, `LoginUnauthorized`
  (https://docs.sonos.com/docs/error-handling.md); no documented "play a message instead" for a locked track.

**Alexa.**
- "Child-directed skills – Account linking isn't supported for skills directed toward children."
  (https://developer.amazon.com/en-US/docs/alexa/account-linking/add-account-linking.html). Our skill is
  child-directed (`alexa/skill-package/skill.json`: `isChildDirected: true`), so **linking from the Dino app (decision 3)
  is not allowed on Alexa** while it stays a kid skill.
- The same page: "Non-child-directed skills that add account linking don't appear in the" parent dashboard.
- The only paid route Amazon documents for kid skills is its own In-Skill Purchasing: "At this time, ISP in kid skills is
  available only in the US", and Amazon "can't offer ISPs for a price higher than $9.99 USD"
  (https://developer.amazon.com/en-US/docs/alexa/in-skill-purchase/isp-kid-skills.html). That is a separate Amazon
  subscription, not the Dino app's.

**Questions these raise for the user (asked 2026-11-18, not defaulted):**
- **Q-A (Sonos):** decision 2 may not be possible. Choose: link required for every home (free books too, through the Dino
  app); or two Sonos services (an anonymous free one, a linked one for subscribers); or ask Sonos in case 09396143
  whether one service can mix the two, and decide after their answer.
- **Q-B (Alexa):** keep the kid skill with free books and locked paid ones (no subscription on Alexa); or make the skill
  not child-directed so it may link (it leaves the kids' category and the parent dashboard); or Amazon's own kid-skill
  purchase (US only, at most $9.99, sold by Amazon, separate from the Dino subscription).

**Answers (user, 2026-11-18):**
- **Q-A Sonos: "Link required for all".** Every Sonos home links through the Dino app when it adds the service, free
  books included. This replaces decision 2 on Sonos: there is no unlinked Sonos home any more. A linked home without an
  active subscription (lapsed, or a free-only Dino app) hears the free books and the locked message on paid ones.
  Consequence to settle in item C: linking needs the Dino app, so a family without the app cannot add the Sonos service.
- **Q-B Alexa: "Amazon's own purchase".** Alexa sells its own subscription through Alexa In-Skill Purchasing for kid
  skills; the skill stays child-directed and has no account linking. This replaces decisions 3 and 6 on Alexa (no Dino
  app link, so no Alexa link limit). Amazon's limits, from the page above: kid-skill ISP is "available only in the US",
  at most $9.99, purchases need a parent's approval.
- **Alexa outside the US (user, 2026-11-18): "we build for the fucking us and test on the fucking uk".** Amazon's
  page only describes the US; it does not say other countries are refused. Build the purchase for the US, then test it
  on the UK skill. Nothing is decided for the UK until that test shows what Amazon does there. (An earlier version of
  this answer said "Outside the US the skill keeps free books and the locked message"; that was the session's own
  inference, never the user's decision, and is withdrawn.)
  The Alexa price and plan are not yet chosen by the user (asked when item D starts).

## Work

**Sonos moved out (owner's Claude Design canvas `docs/design/sonos/`, 2026-11-24):** items B, C and E's Sonos link are
now Slice 438 (every home links once through the Dino app, "Link required for all" kept, plus a story language per
home) and Slice 439 (a linked home with an active subscription plays paid books; subscription only, decision 1 kept).
Owner, 2026-11-24: "Slice 415 had "link required for all" is the correct decision!" and "sonos only works with
subscriptions!". This slice keeps Alexa (D) and the Alexa parts of F and G.

- [x] **A. Research** the two facts above; write the answers and source lines into this file; ask any
      result that changes a decision as one question set. (Done 2026-11-18; answers above.)
- [x] **B. Server link store** (MOVED to Slice 438, 2026-11-24) (`worker/speaker-link.ts`, D1 table in STATS), **Sonos only**: a link row holds the
      Sonos household id (hashed), the store proof's key (`proofKey`, never the raw token), created and last-checked
      times. One row per proof key; a new household with the same proof key replaces the old row (decisions 4, 5).
      Endpoints: start a link (from `getAppLink`, a short code), confirm a link (the Dino app sends the code plus its
      subscription proof), remove a link.
- [x] **C. Sonos** (MOVED to Slices 438 and 439, 2026-11-24): authentication changes from Anonymous to AppLink in the portal and the server (`getAppLink`,
      `getDeviceAuthToken`, `refreshAuthToken`); `getAppLink`'s `authorizeAccount` opens the Dino app; every paid track
      checks the household's link and runs the stored proof through the existing subscription gate (cached as `gate.ts`
      does); no active subscription: the locked spoken message. Single-book purchase proofs are ignored (decision 1).
      Settled (owner, 2026-11-24): a family without the Dino app gets the app's download page for their phone's
      system ("they should see the download page of the app on their phone with their os").
- [x] **D. Alexa (built for the US, tested on the UK)**: an Alexa In-Skill Purchasing subscription product for the kid skill (price and period
      chosen by the user, at most $9.99); `worker/alexa.ts` asks Amazon whether the customer is entitled and plays paid
      books only then, else the locked message; the purchase offer follows Amazon's kid-skill rules (parent approval).
      The product is also offered in the en-GB locale, and the UK test (below) shows whether Amazon sells it there;
      the result is written here and taken to the user. Skill manifest (`allowsPurchases`) and testing instructions
      updated to match.
- [x] **E. (MOVED to Slice 438: the link page is Sonos only, Alexa has no link, 2026-11-24)** Dino app, Android and iOS (same slice, both)**: a "Link a speaker" page in the grown-up area (Settings,
      "Books and buying" group of Slice 399) that opens from the speaker's link, shows which speaker it links, and
      confirms with the subscription proof; shows the linked Sonos home and an Unlink button. Only offered while a
      subscription is active. Windows: not in scope unless the user asks (the subscription is sold there too; noted
      for the user).
- [x] **F. Privacy text (Alexa part, part of D; rewritten 2026-11-28)**: `PRIVACY.md` and `site/dino/privacy.html` say the
      Alexa purchase is made and held by Amazon and that we store nothing new for it. (Sonos link-storage text: Slices 438, 439.)
- [x] **G. Store texts (Alexa part, part of D; rewritten 2026-11-28)**: the Alexa skill description (`skill.json`, en-GB and
      en-US) stops saying "nothing to buy" once paid books are reachable there. (Sonos service text: Slices 438, 439.)

## Verification

- Worker tests: link start/confirm/remove; one Sonos link per proof key; paid track with no link, a lapsed
  subscription and a single-book proof all give the locked message; an active subscription plays.
- Sonos sandbox: adding the service asks to link through the Dino app; a linked home without a subscription plays a
  free book and hears the locked message on a paid one; with an active subscription, linked from the Dino app on
  Android and on iOS, a paid book plays; a second household replaces the first link (the first then hears the locked
  message).
- Alexa (US): with no purchase, a paid book gives the locked message and the purchase offer; after a test purchase in
  the Alexa developer console, it plays.
- Alexa (UK): the same steps on the en-GB skill (developer console simulator, then a UK Echo): does Amazon offer the
  purchase, does a test purchase go through, does the paid book then play. Record exactly what Amazon shows.
- Android and iOS: the Link a speaker page on the emulator and the S21, and on an iOS simulator.

## Built (Alexa items D, F, G; 2026-12-09)

- `worker/alexa-purchase.ts` (new): asks Amazon's inSkillProducts API whether the customer is entitled; HMAC-signed paid-audio URLs (`GET /alexa?m=<language>/<book>&v=<version>&exp=<ms>&sig=<hmac>`, 6 h expiry) signed with the Worker secret `ALEXA_MEDIA_KEY`; no secret means paid books stay locked (fail closed).
- `worker/alexa.ts`: entitlement is asked lazily, with a 5-minute in-memory entitled cache per Alexa user (positive answers only); an entitled customer gets the paid tracks with signed URLs; not entitled gets the locked message, and where Amazon sells the product, an `Upsell` directive (`Connections.SendRequest`); `Connections.Response` is handled (accepted, already purchased, pending, declined, error).
- `alexa/skill-package/isps/subscription/dino_subscription_monthly.json` and `dino_subscription_yearly.json` (new ISP product JSONs, en-GB and en-US, GB and US distribution); `skill.json`: `allowsPurchases` true and the "nothing to buy" description lines changed (item G).
- `PRIVACY.md` and `site/dino/privacy.html`: Subscription on Alexa paragraph (Amazon sells and holds the purchase; the server asks Amazon per catalogue-needing request and logs only anonymous result words) (item F).
- `.github/scripts/upload-worker-secrets.mjs` (`WANTED`) and its test: `ALEXA_MEDIA_KEY` added; `docs/DEPLOYING.md` step 5 of the Sonos proof section (steps renumbered 1 to 5 in order in this branch).

**Changed while building:** the entitlement check is lazy (only when a locked book is asked for or the entitled tracks are needed) instead of on every request; only the monthly product is sent in the Upsell, the yearly product exists in the console but has no voice path yet; the privacy text says the result words are logged (review finding 2).

## Not yet verified (Alexa, items D, F, G; built 2026-12-09)

- Done (ALEXA_MEDIA_KEY): Key generated, stored in D:\secrets and set on the Worker (2026-12-09, owner's yes; secrets commit d74eefe).
- [x] ~~**You:** submit both ISP products in the Alexa console~~ Not an owner step (plan-cleanup check 2026-12-10). Read live: `ask smapi get-isp-list-for-skill-id -g development` lists only `dino_subscription_monthly` (1.99 USD, `COMPLETE`, `PURCHASABLE`, `IN_SKILL_ONLY`, last updated 2026-12-09); the yearly product was detached (decision 7). An ISP is not submitted on its own: it goes to certification with the skill, and the owner already gave that go (2026-12-10). The only owner part left is the two account items in decision 7 (tax interview, payment information); see the *Watch* line in the index block.
- [x] ~~**You:** confirm the US prices and whether the yearly plan is offered~~ Answered (owner, 2026-12-09: "yes" to "US only at $1.99 a month and $9.99 a year"; Amazon allows in-skill purchasing in kid skills only in the US, at $9.99 at most). Both ISP files are now US only, monthly 1.99 USD, yearly 9.99 USD, and both products were created and linked to the skill's development stage by ASK CLI on 2026-12-09 (`get-isp-list-for-skill-id --stage development`: `dino_subscription_monthly` 1.99 and `dino_subscription_yearly` 9.99, both `COMPLETE`).
- [x] **Own work (moved from "You", 2026-12-10): US and UK test** | run 2026-12-10 by a tool, not the owner. The ASK CLI has no `simulate-skill-v2`; `ask smapi simulate-skill` plus `get-skill-simulation` were used on skill `amzn1.ask.skill.32f02175-4e96-4a88-98c1-b858c48c048d`, development stage, phrase "alexa, ask dino books to play The Little Red Hen" (a paid book per the live `/api/stories`). Both runs SUCCESSFUL, intent `ReadBookIntent`:
  - en-GB: speech "The Little Red Hen is a paid book. Say: search.", no `Upsell` directive. PASS, matches decision 7 (US only).
  - en-US: same speech and no `Upsell`. The simulator's `inSkillProducts` shows `dino_subscription_monthly` entitled `NOT_ENTITLED`, purchasable `NOT_PURCHASABLE`, purchaseMode `TEST`, endpoint `api.eu.amazonalexa.com` (the simulator user is most likely in Amazon's EU marketplace, so the US product is not purchasable there). `worker/alexa-purchase.ts:67` offers only when purchasable is `PURCHASABLE`, so the locked-message path works but the Upsell path is NOT proven by simulation.
  - `&` in a title: no live title has `&`; the SSML returned is XML-escaped and valid and `worker/alexa.test.mjs:476` asserts "Goldilocks &amp; Bears"; the `upsellMessage` text itself was not exercised.
- *Watch* (not a hold on this slice): the US offer, the `upsellMessage` `&` reading, and a test purchase followed by "ask again, it plays" are confirmed by the owner on a US-marketplace account in the Alexa console Test tab (https://developer.amazon.com/alexa/console/ask, Test) or on a US Echo after certification passes. No ASK CLI call makes a purchase.
- [x] ~~**You:** check the `upsellMessage` and ISP icon paths~~ Icons settled (plan-cleanup check 2026-12-10): `alexa/skill-package/assets/en-GB_*Icon.png` and `en-US_*Icon.png` (small and large) exist on origin/main (Slice 569), and `ask smapi get-isp-definition --product-id amzn1.adg.product.d50380fb-... -g development` shows small and large icon URIs on both locales, so Amazon accepted the icons. The `file://assets/...` paths in the repo's ISP JSON are only the source; they are not what Amazon holds. Left, own work: whether `upsellMessage` reads `&` in a title correctly was run through `ask smapi simulate-skill` on 2026-12-10 (see the own-work line above): no live title has `&`, so only the *Watch* line above remains.
- US console: no purchase gives the locked message plus the offer; after a test purchase a paid book plays.
- UK console and Echo: does Amazon offer and sell on en-GB, does a test purchase go through, does the paid book play. Record what Amazon shows.
- [x] ~~ISP files under `alexa/skill-package/isps/subscription/` were written from Amazon's docs; the folder path and some key names (`entitled`, `purchasable`, pricing block) are unconfirmed until `ask deploy` or the console accepts them.~~ Checked 2026-12-09: Amazon's `createInSkillProduct` accepted both files after one fix (`promotableState` `NOT_PROMOTABLE` is not a valid value; now `IN_SKILL_ONLY`). `ask deploy` of the skill package does not create ISPs (the list stayed empty after the package deploy); they were created with `ask smapi create-isp-for-vendor` and `associate-isp-with-skill`, with the skill's own uploaded icon URLs in place of the `file://assets/...` paths.

## Review

- `D:\ReadTheStupidText-worktrees\reviews\slice-415-high.md`
- `D:\ReadTheStupidText-worktrees\reviews\slice-415-medium.md`
- 2026-12-10 simulate-skill test record: docs only, no code reviewed.

#### For CLAUDE.md (lifted 2026-12-09)

- `worker/CLAUDE.md` Alexa paragraph is stale: add the entitlement check (`worker/alexa-purchase.ts`, asked lazily, 5-minute in-memory cache), the signed paid-audio GET route (`ALEXA_MEDIA_KEY`, fail closed), the `purchase=` log result words, and that the kid skill sells through Amazon In-Skill Purchasing with no account linking (Slice 415: docs/plan/slices/415-dino-speaker-subscription-link.md).

#### From review

- review read: `reviews/slice-415-high.md` findings 7/7 "worker/alexa-purchase.ts:103, nit (unauthenticated 500 on a malformed signature, no data exposed)"
- review read: `reviews/slice-415-medium.md` findings 4/4 "worker/alexa.ts:1048, important. A paid book's PlaybackStopped/PlaybackFinished is not counted"
- High #1, #2, #3, #4, #5, #6 applied (per the file's Outcome); #6 escapes the title, whether Amazon reads `upsellMessage` as SSML stays unconfirmed (see the medium #2 skip below).

- Skipped #7 (`reviews/slice-415-high.md`): "Both ISP files price the US listing at 1.99 / 14.99 USD, copied from the UK GBP numbers (Decision 7 fixes only GBP; the slice's own note, line 198, says "owner to confirm")." - the owner confirms the US prices and whether the yearly plan is offered before submission; already recorded as an open point above, not a code change.
- Skipped #2 (`reviews/slice-415-medium.md`): "worker/alexa.ts:480, nit." - whether `upsellMessage` is read as SSML is unconfirmed in Amazon's docs; verify in the console test (listed in Not yet verified), no change until then.
- Skipped #3 (`reviews/slice-415-medium.md`): "worker/alexa-purchase.ts (signed audio URL, 6 h TTL; validity check near line 111), nit." - a 6 h signed URL is acceptable; a resume after expiry re-asks through a new request that signs a fresh URL.
- Skipped #4 (`reviews/slice-415-medium.md`): "alexa/skill-package/isps/subscription/dino_subscription_monthly.json:13 (and yearly, en-US), nit." - the icon paths need console/`ask deploy` confirmation; already listed in Not yet verified (ISP folder path and key names).
- Final pass (`reviews/slice-415-final.md`): #1 and #6 applied (a Cancel response gets an empty answer; `alexa purchase=nokey` is logged).
- Skipped #2 (`reviews/slice-415-final.md`): "worker/alexa.ts:480, nit: upsellMessage built with escapeXml(track.title); the upsell message is" - already skipped before (medium #2): unconfirmed until the console test.
- Skipped #3 (`reviews/slice-415-final.md`): "worker/alexa.ts:1048, nit: askEntitlement comment says pause/stop never wait for Amazon," - negatives are not cached on purpose, so a customer who just subscribed is recognised at once.
- Skipped #4 (`reviews/slice-415-final.md`): "worker/alexa.ts:1048, nit: PlaybackStopped/Finished for a paid book answer NOT_ENTITLED unless" - already covered by the cold-cache regression test (countSegment uses the play token, not the catalogue).
- Skipped #5 (`reviews/slice-415-final.md`): "worker/alexa-purchase.ts:134, nit: signed media URL expires 6 h after creation" - already skipped before (medium #3): a resume re-asks and signs a fresh URL.
- Finding #1 (`reviews/slice-415-medium.md`) was wrong in code: `countSegment` builds the listen row from the validated play token and never needs the catalogue track, so a paid book's stop/finish with a cold entitlement cache is already counted (only the seconds cap falls back to the max). A regression test pins it.
