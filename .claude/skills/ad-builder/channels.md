# Channel rules for Dino ads

Each rule has a `checked` date and a source. **A rule marked UNVERIFIED, or older than 90 days, is refreshed with one `web-research` lookup before the ad is written; write the new date.** Built 2026-12-07: the first lookup reached few official pages, so most numbers below are UNVERIFIED and the first real run must refresh them.

Not a channel: LinkedIn. The owner's rule: LinkedIn is only for getting the owner hired, never for selling the products. A request for a LinkedIn post gets one line saying so, nothing else.

## Every channel

- Link: the tracked link from `campaign-link.mjs` (`link` command), one per ad, never a bare store link. Web posts carry the link; printed flyers and posters carry only the QR code (`?q=1`), no tracking text.
- Claims only from the live store listings (`docs/store-listings/dino/`) and the books in `content/dino/`. Prices and offers only as the stores show them that day. Never mention Iran, filtering or censorship.
- One angle per ad, picked for the audience (see `SKILL.md`). One call to action.
- Real store badges only (Google Play, App Store, Microsoft Store), unaltered.

## Facebook (page post)

- Text: short; lead with the angle in the first line. Image 1:1 or 4:5 for feed; link allowed in the text. UNVERIFIED: caption limit, image sizes, hashtags (use at most 3).
- Kids: the audience is parents, not children. UNVERIFIED: Meta's rules for ads aimed at minors; the pack is for the owner's own page posts.

## Instagram (feed post, Reel)

- Feed: 4:5 (1080x1350) or 1:1; Reel: 9:16 (1080x1920). UNVERIFIED (secondary sources only): caption cap 2,200 characters; hashtag cap and Reel length disagree between sources.
- A link in a caption is not clickable: say "link in bio" and put the tracked link in the pack for the owner's bio. Hashtags: 5 to 10 relevant ones, at the end.

## TikTok

- Video 9:16, 1080x1920, 15 to 45 s for this skill (Slice 509 item 3). UNVERIFIED: length limit, caption limit, hashtag advice, clickable links (assume not clickable: "link in bio").
- UNVERIFIED: TikTok rules for under-18 audiences. Aim at parents.

## YouTube (Shorts or long)

- Shorts: vertical, up to 3 minutes (checked 2026-12-07, https://support.google.com/youtube/answer/10059070), maximum 1080p. UNVERIFIED: description limit, hashtags, clickable links (put the tracked link in the first line of the description).
- Made for kids (checked 2026-12-07, https://support.google.com/youtube/answer/9527654): choosing "made for kids" turns off personalised ads, comments and the notification bell. A video that promotes the app to parents is "not made for kids"; a read-aloud of a book aimed at children is "made for kids". The pack says which one and why; the owner sets it.

## Printed flyer or poster

- A5 (148 x 210 mm) and A4 (210 x 297 mm), 3 mm bleed, safe area 8 mm inside the trim; print PDF at the trim size plus bleed, PNG preview at 150 dpi. See `flyer-template.html`.
- QR code: the dark area at least 25 x 25 mm, dark on white, quiet zone 4 modules (the spec's, the generator's default); the template's box is 33 mm (A5) and 40 mm (A4) so the dark area stays over 25 mm for a link up to QR version 4. With one line of words beside it ("Scan to get the app"), no printed link text.
- Right-to-left (Persian) flyers: `dir="rtl"` on the text blocks, the QR and badges keep their own direction.
