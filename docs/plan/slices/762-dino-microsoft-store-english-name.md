### Slice 762 — Dino: the Microsoft Store's English name is still the old one

**Product:** Dino

*Built 2026-12-29 (PR #2745), not merged yet. It takes effect only with the next Dino Windows release; this slice sent nothing to the Store.*

**Untried:** that a release's `msstore submission update` carrying the English title "Dino: Kids Books & Stories" is published under that title, and that the same call accepts the German title from `de.md` (Slice 412: the API refused a localized title that is not a reserved name, HTTP 400).

**Analytics:** none: a release step, nothing a user of the app sees or does.

**Touches:** `.github/scripts/store-listings.mjs` (20 lines), `.github/scripts/store-listings.test.mjs` (20 lines), `docs/store-listings/dino/microsoft.md` (under 20 lines), `docs/store-listings/dino/de.md` (under 20 lines), `.github/workflows/store-submit.yml` (under 10 lines: the checkout and its comment)

**Settled name:** "Dino: Kids Books & Stories" (`publicName`, `tools/dino/public-name.json`; Slice 412).

#### What was read (2026-12-28)

- The published submission 1152921505702858334 has the en-us title "Dino Book Reader" and the zh-hans title "Dino: 儿童绘本与故事"; its other 13 listings (fa, fr, es, pt, ar, ru, ja, da, fi, sv, nb, nl, de) have no title (`partner-center-read.yml` run 52297752722).
- The public English page (hl=en-US and en-GB) shows "Dino Book Reader". The public German and Chinese pages show the right names.
- Release log (job 161436328481): the answer to the listing `update` carried en-us "Dino Book Reader", de `null`, and "Dino: ..." titles for the 13 built languages. So a title that was sent is not always in the published submission: of those 13, only zh-hans is. Why is not known.
- Release order: `msstore publish --noCommit`, `msstore submission get`, `store-listings.mjs`, `msstore submission update`, `msstore submission publish` (`.github/workflows/store-submit.yml`).
- `store-listings.mjs` builds 13 languages and leaves Dino's `en` and `de` out on purpose ("pushed by hand", `languagesFor`), so both go back as the `get` read them.
- A draft read after a PUT can show "Dino Book Reader" for a title that was sent (Slice 480 C3 dry run 52292891950: zh-hans; Slice 412: en-us).
- Slice 412 item 7: the new Product name was set by hand on all 15 listings (submission 107, "In certification", 2026-11-24). Whether it was certified with that name, or a later release replaced it, is not known.
- `tools/dino/check-public-name.mjs` reads repo files only, never what a release sends or what is live.

**Likely cause, not proven:** the PUT inside `msstore publish` makes the draft read the old reserved English name, `store-listings.mjs` does not rewrite `en`, and the second PUT sends the old name back. Not shown: the `get` between the two PUTs is not logged, and the dropped titles of 12 other languages show that sending a title may not be enough.

#### Probe result (item 1, 2026-12-29): build items 2 and 3

- **A sent title is published.** Release run 52358073257 (submission 1152921505702868544, published) sent "Dino: ..." titles for 13 languages, and the public pages read 2026-12-29 show the names for each of those checked: fr, es, nl, ja, sv, zh. This corrects "a title that was sent is not always in the published submission" above.
- **The missing titles are a gap in the read, not lost names.** The API's GET leaves `title` out for a language code with no region or script (`fr`, `de`), and gives it for `en-us` and `zh-hans` ([msstore-cli issue 196](https://github.com/microsoft/msstore-cli/issues/196), a user report). It fits every read here: only en-us and zh-hans print a title, German prints none and its public page shows "Dino: Kinderbuch & Geschichten".
- **The English name is lost in our release.** That same release sent en-us "Dino Book Reader", and the public en-US and en-GB pages show it. `store-listings.mjs` never writes `en`, so it sends back what the draft held. The settled name was live after submission 107 (Slice 413, 2026-11-24), so a later release put the old one back. The CLI's source writes titles only for a new listing, so where the draft gets the old name (the CLI's publish or the Store itself) is not shown; writing the title on every release covers both.
- **The German title should be accepted.** The API refuses only names that are not reserved. The 14 local names were reserved under Manage app names on 2026-11-24, after the refusal in Slice 412, and submission 108 set the German one from this repo (Slice 413). The 13 sent in the release above come from that same batch.
- **Microsoft's docs** on the submission's base listing say only "The title for the app listing": not read-only, no rule for null ([Manage app submissions](https://learn.microsoft.com/en-us/windows/uwp/monetize/manage-app-submissions)).
- **Not read:** the Partner Center submission history; the Chrome extension was not connected (two tries, 2026-12-29, about 09:40Z). The public pages and the release log answer the question without it.
- **Still untried:** the English and German titles in a real release (the *Watch* line under *Verification*).

**Design for items 1 to 3:** a title-only pass for Dino in `mergeListings`, beside `setWebsiteOnEveryListing`: the `publicName` on every existing `en` and `en-*` listing, the German title on the existing German listing, nothing else in those listings changed and no listing created. The German title is the text under the `Title` heading of `de.md`. A missing or empty English or German title is an error like a bad listing file, so the check that runs before the publish step stops the release. `store-submit.yml` checks out only two folders, so `tools/dino/public-name.json` is added to its sparse checkout. The log lines name each `en*`, `de*` and `zh*` listing with its title as read and as sent (titles only, on stderr).

#### Work

- [x] 1. Probe (logging added to `store-listings.mjs`: titles as read and as sent for en*, de*, zh*): find where the English title is lost. Read the Partner Center submission history (and submission 107) in the owner's Chrome, read only, for the Product name of each listing, and make the release log the en-us, de and zh-hans titles as `submission get` read them and as the merged payload sends them. Read the Microsoft docs on `title` in an app submission. Write the result here before item 2; if a sent reserved name is not published, redesign (a name set by hand in Partner Center is the owner's step) instead of building item 2.
- [x] 2. Every Dino release sends the settled English title on each `en-*` listing, read from `tools/dino/public-name.json`, never from the draft. Test: a draft holding "Dino Book Reader" comes out with the settled name.
- [x] 3. Every Dino release sends the German title from `de.md`. First confirm the API accepts it: `de.md` has "Dino: Kinderbuch & Geschichten" under a heading for Play and the App Store only, and a refused title fails the whole listing update, which the workflow only warns about (the release then ships without any listing text). If it is not accepted, send the English name for `de` or leave `de` alone, and say which here. Test included.
- [x] 4. `microsoft.md` and `de.md` say what the release sends.

The change reaches the Store only with a release; this slice sends nothing by itself.

#### Verification

- `node --test .github/scripts/store-listings.test.mjs`.
- After the next Dino release: `partner-center-read.yml` prints the en-us title "Dino: Kids Books & Stories", and `https://apps.microsoft.com/detail/9N9VHRLCZXN5?hl=en-US` shows it (a *Watch* line in `plan.md` once items 2 to 4 are merged, not an item of this slice).

*Built:*

- A Dino release now puts the `publicName` from `tools/dino/public-name.json` as the title on every English (`en`, `en-*`) listing the Store already has, and the title under `## Title` in `de.md` on the existing German listing. No listing is created and nothing else in those listings changes. (`setTitlesOnly` and `dinoTitles` in `.github/scripts/store-listings.mjs`.)
- A missing or empty English or German title stops the release before publishing.
- The release logs a warning when no English or no German listing took the title.
- The release log prints each `en*`, `de*` and `zh*` title as read and as sent (`titleLog`).
- `store-submit.yml` now also checks out `tools/dino/public-name.json`. `microsoft.md` and `de.md` say what the release sends, and tests cover the title pass.

*Changed while building:*

- Item 1: the Partner Center submission history (and submission 107) was not read, because Chrome was not connected. The public pages and the release log answered the question instead (*Probe result*).
- Item 3: no real call has confirmed that the API accepts the German title. *Probe result* says why it should; see *Untried*.
- The warning for a listing that took no title was added after review.

*Checks (at c5ca3a3af):* `test-map.mjs run` on the PC passed (`scripts-node-owner`); on GitHub `scripts-node` and `dino-no-test-books` passed; `actionlint` on `store-submit.yml` passed.

*From review:*

- review read: D:/ReadTheStupidText-worktrees/reviews/s762-high.md findings 6/6 "A Dino release can ship without the settled title and nothing says so."
- review read: D:/ReadTheStupidText-worktrees/reviews/s762-medium.md findings 3/3 "The warnings fire even when the caller never asked for that language."
- Applied #1, the only important finding (`reviews/s762-high.md`): a release now warns when no English or no German listing took the title (commit 480c1b5a5).
- The second pass (`reviews/s762-medium.md`) found nothing important. The small findings of both passes are listed below.

#### For CLAUDE.md

For `.github/CLAUDE.md`:

- Every Dino release sends the Microsoft Store titles from the repo: `publicName` (`tools/dino/public-name.json`) on the `en*` listings, `## Title` of `docs/store-listings/dino/de.md` on the German one (`.github/scripts/store-listings.mjs`). A `submission get` or `partner-center-read.yml` that shows no title for a language code with no region (`fr`, `de`) does not prove the title is missing: check the public Store page. ([Slice 762](docs/plan/slices/762-dino-microsoft-store-english-name.md))

#### For plan.md

- *Watch:* after the next Dino Windows release: `partner-center-read.yml` prints the en-us title "Dino: Kids Books & Stories", https://apps.microsoft.com/detail/9N9VHRLCZXN5?hl=en-US shows it, and the German page still shows "Dino: Kinderbuch & Geschichten".

#### Not yet verified

- [chrome] That a release's `msstore submission update` carrying the English title "Dino: Kids Books & Stories" is published under that title, and that the same call accepts the German title from `de.md` (needs the next Dino Windows release).
- [chrome] Partner Center's submission history (and submission 107) was not read: Chrome was not connected.

#### Small review findings (not fixed)

- .github/scripts/store-listings.mjs:169 the `mergeListings` comment still says Dino's `en` and `de` are kept exactly and does not describe `titles` or `log` (reviews/s762-high.md #2)
- .github/scripts/store-listings.mjs:230 a corrupt `public-name.json` is reported as "missing publicName", and neither title is length-checked (reviews/s762-high.md #3)
- .github/scripts/store-listings.mjs:219 pointless aliases `read` and `sent`, and the `Listings` lookup is repeated (reviews/s762-high.md #4)
- docs/plan/slices/762-dino-microsoft-store-english-name.md (item 1) ticked though the submission history was not read, and the name reservation is dated differently in `microsoft.md` and the probe notes (reviews/s762-high.md #5)
- .github/workflows/store-submit.yml:107 a single file path in the sparse checkout, with no test tying it to what the script reads (reviews/s762-high.md #6)
- .github/scripts/store-listings.mjs:204 a warning fires for a language the caller gave no title for (reviews/s762-medium.md #1)
- .github/scripts/store-listings.mjs:204 the warning check matches by prefix, unlike the targeting (reviews/s762-medium.md #2)
- .github/scripts/store-listings.test.mjs:360 no test with only one of the two titles (reviews/s762-medium.md #3)
