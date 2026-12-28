### Slice 762 — Dino: the Microsoft Store's English name is still the old one

**Product:** Dino

*Planned (2026-12-28). Found while reading the Microsoft Store submission for Slice 480 C3.*

**Untried:** that a release's `msstore submission update` carrying the English title "Dino: Kids Books & Stories" is published under that title, and that the same call accepts the German title from `de.md` (Slice 412: the API refused a localized title that is not a reserved name, HTTP 400).

**Analytics:** none: a release step, nothing a user of the app sees or does.

**Touches:** `.github/scripts/store-listings.mjs` (20 lines), `.github/scripts/store-listings.test.mjs` (20 lines), `docs/store-listings/dino/microsoft.md` (under 20 lines), `docs/store-listings/dino/de.md` (under 20 lines)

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

#### Work

- [ ] 1. Probe: find where the English title is lost. Read the Partner Center submission history (and submission 107) in the owner's Chrome, read only, for the Product name of each listing, and make the release log the en-us, de and zh-hans titles as `submission get` read them and as the merged payload sends them. Read the Microsoft docs on `title` in an app submission. Write the result here before item 2; if a sent reserved name is not published, redesign (a name set by hand in Partner Center is the owner's step) instead of building item 2.
- [ ] 2. Every Dino release sends the settled English title on each `en-*` listing, read from `tools/dino/public-name.json`, never from the draft. Test: a draft holding "Dino Book Reader" comes out with the settled name.
- [ ] 3. Every Dino release sends the German title from `de.md`. First confirm the API accepts it: `de.md` has "Dino: Kinderbuch & Geschichten" under a heading for Play and the App Store only, and a refused title fails the whole listing update, which the workflow only warns about (the release then ships without any listing text). If it is not accepted, send the English name for `de` or leave `de` alone, and say which here. Test included.
- [ ] 4. `microsoft.md` and `de.md` say what the release sends.

The change reaches the Store only with a release; this slice sends nothing by itself.

#### Verification

- `node --test .github/scripts/store-listings.test.mjs`.
- After the next Dino release: `partner-center-read.yml` prints the en-us title "Dino: Kids Books & Stories", and `https://apps.microsoft.com/detail/9N9VHRLCZXN5?hl=en-US` shows it (a *Watch* line in `plan.md` once items 2 to 4 are merged, not an item of this slice).
