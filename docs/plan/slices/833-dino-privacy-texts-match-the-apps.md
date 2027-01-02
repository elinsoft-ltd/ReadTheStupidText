### Slice 833: Dino: the privacy texts match what the apps send
**Product:** Dino

*Built (2027-01-02): merged as PR #3090 (309c7c818), with elinsoft-site PR #38 (b304cfa38); the live page was checked the same day. Planned 2027-01-02, from bugs the helpers of that day's run found and no slice held.*

**Untried:** none

**Analytics:** none: privacy text only, nothing in the app changes

**Touches:** `PRIVACY.md` (under 20 lines), `site/dino/privacy.html` (under 20 lines). In the repo elinsoft-ltd/elinsoft-site: its file src/pages/dino/privacy.astro, the live page the stores link (https://elinsoft.co.uk/dino/privacy), with the same words. Open now in the same files: Slice 826 part H adds lines to site/dino/privacy.html; neither waits.

`PRIVACY.md` is titled for Read The Stupid Text and also holds the Dino sections; only Dino text is changed. "Your text ... never transmitted" (line 93) is about reading aloud and scans and is right; it stays.

- [x] **1.** `PRIVACY.md`, *Anonymous usage counts*: replace "On Android it also gets the campaign name (`installCampaign`) on every count, while Cloudflare holds that name only on the one `install_source` count." with "On Android, iPhone and iPad it also gets the campaign name (`installCampaign`; on iPhone and iPad the Apple ad answer) on every count, while Cloudflare holds that name only on the one `install_source` count."
- [x] **2.** `PRIVACY.md`: add the server's own request records (the paragraph "Besides Cloudflare's log, the server itself records ..." of `site/dino/privacy.html:209`, word for word) and that Dino on Windows also sends crash reports (`site/dino/privacy.html` already says so).
- [x] **3.** All three texts, the reminder: "to set it again after the phone was restarted" becomes "to set it again after the phone was restarted or its clock or time zone was changed".
- [x] **4.** All three, *On Sonos*: add to the list behind "only these things": "a one-way hash of a random claim the Dino app made when linking, and, after a refresh or renewal, a one-way hash of the code or proof key just replaced, with the time of the replacement" (`worker/schema/sonos-homes.sql`).
- [x] **5.** All three: "A family that uses the optional Sonos link or the Alexa skill also has a few records" becomes "A family that links Sonos, saves Alexa favourites or has heard the Alexa skill's weekly reminder also has a few records".
- [x] **6.** All three, deletion: "or, for Sonos or Alexa, which account link it is and roughly when you set it up" becomes "or, for Sonos, roughly when you linked it and the story language; for Alexa, the books in your favourites and roughly when you saved them" (Alexa has no account linking).
- [x] **7.** All three, the gate sentences: add "a book's paperback page on Amazon" to the links behind the grown-ups gate, and to the exception for the one-time store tour. The "Settings, the playlists ..." list of places a count names (`site/dino/privacy.html:111`) becomes "(the lock, or elsewhere)", which is all the app sends. Moved from Slice 794.

**Verification:** each claim read again in the code; `node` tests of `worker/` that read the privacy page; after the site's deploy, fetch https://elinsoft.co.uk/dino/privacy and find the new sentences.

*Live check (2027-01-02):* https://elinsoft.co.uk/dino/privacy was fetched, `check-elinsoft-privacy.mjs` says in step (56 paragraphs), and the new sentences are on it. A second elinsoft-site PR added the sentence Slice 806 part D had put in `site/dino/privacy.html` while this slice was open; without it the page was out of step.

**Read in the code before the build (2027-01-02); these win over the item they name:**

- **Item 2, the paragraph is not copied word for word.** `worker/api-timing.ts` (`bookFieldsOf`, `rowFields`) also records the reader number sent (`schema`), for a book file the book and language and whether the newest or an older copy was sent (`copy`), and for a Sonos error its code (`fault`). So "no book" in that paragraph of `site/dino/privacy.html` is wrong and is corrected in all three texts. The middle of the paragraph becomes: "... and whether the app is a store build, a test build or not known. A request for the book list or for a book's files can also hold the reader version number the app sent; a request for a book's files also holds the book's code, the language asked for and whether the newest or an older copy was sent; a Sonos request answered with an error also holds the error's code. These records hold no IP address, no device or install identifier, no session number and no text. They are sent to Ninjalog ..." (the rest unchanged). In `PRIVACY.md` the paragraph starts "For Dino: Kids Books & Stories only: besides Cloudflare's log, its server itself records ..." (only the Dino host writes these rows).
- **Item 4:** the texts already list the claim hash and both replaced hashes. Only the replaced code has a stored time (`prev_token_at`); the replaced proof key has none. The one change: "(and of the code Sonos has just replaced, which still plays for one hour)" becomes "(and, after a refresh, of the code Sonos has just replaced, which still plays for one hour, with the time it was replaced)".
- **Item 7:** "(the lock, the store, the settings, the playlists, the end of a preview, or elsewhere)" stands in `PRIVACY.md` too and changes there as well. The app only sends `lock` and `other` (`GrownUpGate.RequestAsync` callers).
- The newest words of PR #3083 (Sonos) stay. The elinsoft-site page (`src/pages/dino/privacy.astro`) is changed on the PC, not in a cloud run.

**Built (2027-01-02):** items 1 to 7 in one cloud run (PR #3090), two `medium` reviews, and the same words in elinsoft-site. Changed from the items after the review: item 6 drops "and roughly when you saved them" for Alexa (`alexa_favourites` holds no time); the new request-record sentence says "book-reading format number" and "for some requests, the language asked for".

**Small findings** (from the reviews). Fixed 2027-01-02, merged as PR #3122 (9370a4231) and elinsoft-site PR #41 (4d3cc2e), with the live page check saying in step (56 paragraphs): the "Today it counts" list names the `paperback_shown` and `paperback_opened` counts; the deletion text says what a family with only the Alexa weekly-reminder row can name; the header comment of `worker/api-timing.ts` no longer says "no book id"; "from fixed lists);whether" no longer lacks its space.

**Small finding, not fixed** (`s833-site-medium.md`): builds up to dino-v1.152.10 still send `preview_end` from the gate, which "or elsewhere" covers only loosely.

*From review:* (written at the index pass from the three findings files)

- Applied #1, #2, #3 and the wording part of #4 of `reviews/s833-medium.md`; the check pass `reviews/s833-medium-2.md` found nothing.
- Skipped #4, the header comment only (`reviews/s833-medium.md`): "is now stale" - the slice touches only the privacy texts, not `worker/api-timing.ts`; fixed afterwards in PR #3122.
- Skipped #1 (`reviews/s833-site-medium.md`): "a family with only the weekly-reminder row gets no detail" - small, so not fixed in this slice; fixed afterwards in PR #3122.
- Skipped #2 (`reviews/s833-site-medium.md`): "the counts list does not name the paperback row" - small and older than this slice; fixed afterwards in PR #3122.
- Skipped #3 (`reviews/s833-site-medium.md`): "is looser than what older builds send" - small, so not fixed in this slice.
