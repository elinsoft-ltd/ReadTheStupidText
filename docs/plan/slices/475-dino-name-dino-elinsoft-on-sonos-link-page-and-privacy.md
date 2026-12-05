# Slice 475: Dino: name dino.elinsoft.co.uk on the Sonos link page and in the privacy text

**Product:** Dino

*Built 2026-12-05, merged as PR #1542 (d14602e63; not yet released). Fast checks pass (`reviews/s475-suite.md`); the live pages are not yet checked.*

**Depends on:** Slice 467 (merged; `dino.elinsoft.co.uk` is live).

**Touches:** `site/dino/sonos-link.html`, `site/dino/privacy.html`, `PRIVACY.md`, `site/privacy.html`, `worker/sonos-link.test.mjs`, this file.

Touches note: `site/privacy.html` was added after review (`reviews/s475-high.md` #1): it is the published RTST privacy page whose Server request log paragraph must stay in step with `PRIVACY.md`.

## Why

Slice 467 review follow-ups, skipped there as outside its Touches: the Sonos link page hard-codes `https://dinoreader.sirous.uk/` for its Home and Get-the-app links (lines 34 and 41); the privacy text names only `dinoreader.sirous.uk` as the server, though `dino.elinsoft.co.uk` is the same Worker and operator.

## Work

- [x] 1. Moot, no change (built 2026-12-05): the page no longer hard-codes `dinoreader.sirous.uk`; Home and Get-the-app already point at `https://elinsoft.co.uk/dino` (the company's Dino page with every store button, same on both hosts; `DINO_HOME` in the tested `storeFor` block). Using `location.origin` would send visitors to the Worker host's root instead of that page and change tested behaviour, so it stays.
- [x] 2. Named `dino.elinsoft.co.uk` next to `dinoreader.sirous.uk` in `site/dino/privacy.html` (Network use and Server request log) and `PRIVACY.md` (Server request log), kept in step.
- [ ] 3. Not in this slice: `SonosLink.cs` `SiteHost` (the app keeps the old host by Slice 467's Decision).

*Changed while building:* review found `site/privacy.html` (the published RTST privacy page) carried the same Server request log paragraph, so it was added to Touches and edited in step with `PRIVACY.md`. Item 1 turned out moot (see above).

#### From review

- review read: `reviews/s475-high.md` findings 5/5 "RTST privacy page not in step with PRIVACY.md"
- High #1 applied (`site/privacy.html` now names `dino.elinsoft.co.uk`), #4 applied (one phrasing), #2 applied on line 138 only (the "no other server" sentence), #3 applied (item 3 left open as deferred, see Work).
- review read: `reviews/s475-medium.md` findings 3/3 "a reader cannot tell which servers the nested clause covers"
- Skipped #1 (`reviews/s475-medium.md`): "Server request log sentence nests" - a wording nit on a sentence that is true; the same Worker and operator serve both hosts.
- Skipped #2 (`reviews/s475-medium.md`): "still name only dinoreader.sirous.uk as where the app sends data" - the other lines name the old host, which the app still uses (Slice 467's Decision), so they remain true.
- Skipped #3 (`reviews/s475-medium.md`): "Item 3 is still `[ ]` though it says" - a Touches note on an unchanged test file is harmless and item 3 is kept out of this slice (Slice 467's Decision keeps the app on the old host).

- Skipped #5 (`reviews/s475-high.md`): "Touches now lists `worker/sonos-link.test.mjs`, which the diff does not change; parallel-check would treat the slice as claiming it." - a Touches entry for an unchanged test file is harmless, and item 3 stays out of this slice (Slice 467's Decision keeps the app on the old host).

#### For CLAUDE.md

None: a text-only change, no new rule.

#### Not yet verified

- [chrome] After deploy, `https://dino.elinsoft.co.uk/privacy` and `https://readthestupidtext.sirous.uk/privacy` show `dino.elinsoft.co.uk` in the Server request log paragraph (and Network use on the Dino page).
