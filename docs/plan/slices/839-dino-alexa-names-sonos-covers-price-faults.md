# Slice 839 — Dino: Alexa book names, Sonos covers and store price faults
**Product:** Dino

*Planned 2027-01-02 from faults that stood in `plan.md`, *Outstanding work*, with no slice (owner, 2027-01-02: "cant you put anything to be implemented now?"). Each was checked on `origin/main` b258f7320 before planning: all five were still open.*

**Untried:** none

**Analytics:** none: no screen, button or choice changes (word lists, a removed unused product file, how a Sonos picture is cut, store scripts)

**Touches:** `tools/dino/alexa-book-names.mjs` and its test, `alexa/skill-package/**`, `worker/alexa-purchase.ts`, `worker/alexa.test.mjs`, `worker/alexa.ts`, `wrangler.jsonc`, `wrangler.workers-dev.jsonc`, `worker/CLAUDE.md`, `.github/scripts/book-prices.mjs`, `.github/scripts/msstore-output.mjs` and their tests

## Work items

- [ ] **A. Alexa: a small word of a title starts no book.** "his" alone named The Fisherman and His Wife, "who" and "cried" The Boy Who Cried Wolf. All 33 live titles (`/api/stories`, read 2027-01-02) were checked: "his", "who", "cried" go into `STOP_WORDS`; the ordinary words "new", "happy", "magic", "north" and "forty" into `GENERIC_WORDS`; models rewritten with `--write`. The Worker's own matcher (`findBooks` in `worker/alexa.ts`) sees the bare spoken word too, so "his", "who" and "cried" go into its stop words.
- [ ] **B. Alexa: no yearly plan** (owner, 2026-12-10). Remove `dino_subscription_yearly.json`, its name in `worker/alexa-purchase.ts` with its tests, and "or yearly" in `skill.json` `testingInstructions`. Read 2027-01-02 (`ask smapi get-isp-list-for-skill-id`, stages `live` and `development`): only `dino_subscription_monthly`. Nothing is sent to Amazon.
- [ ] **C. Sonos covers are cut square.** Add `"images": { "binding": "IMAGES" }` to both wrangler configs (`check-configs.mjs` already fails when they differ). Cost, read 2027-01-02 (developers.cloudflare.com/images/pricing): the binding is on the free plan of every account, 5,000 unique transformations a month at no charge; above that the free plan answers an error (the Worker then serves the uncut cover) and charges nothing. A unique transformation is one source picture with one set of parameters a month: 33 live covers now.
- [ ] **D. Microsoft sale price.** `microsoftMarket` takes `MSRP` as the normal price whenever it is higher than `ListPrice`; still no offer row without an end date (*Known fault, part E* in Slice 786).
- [ ] **E. A failed Microsoft Store publish keeps the reason of a failed read.** `msstore-output.mjs` also keeps the "Received HTTP response headers ... - 4xx/5xx" and "Could not retrieve your application" lines (Slice 511 item 5).

**Verification:** the tests of each part; after the deploy a live cover with `?sq=1` measures 600x600.
