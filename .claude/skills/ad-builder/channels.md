# Channel rules for Dino ads

Each rule has a `checked` date and a source. **A rule marked UNVERIFIED, or older than 90 days, is refreshed with one `web-research` lookup before the ad is written; write the new date.** Built 2026-12-07: the first lookup reached few official pages, so most numbers below are UNVERIFIED and the first real run must refresh them.

Not a channel: LinkedIn. The owner's rule: LinkedIn is only for getting the owner hired, never for selling the products. A request for a LinkedIn post gets one line saying so, nothing else.

## Every channel

- Link: the tracked link from `campaign-link.mjs` (`link` command), one per ad, never a bare store link. Web posts carry the link; printed flyers and posters carry only the QR code (`?q=1`), no tracking text.
- Claims only from the live store listings (`docs/store-listings/dino/`) and the books in `content/dino/`. Prices and offers only as the stores show them that day. Never mention Iran, filtering or censorship.
- One angle per ad, picked for the audience (see `SKILL.md`). One call to action.
- Real store badges only (Google Play, App Store, Microsoft Store), unaltered.

## Facebook (page post)

- Text: short; lead with the angle in the first line. Image 1:1 or 4:5 for feed; link allowed in the text. UNVERIFIED: caption limit, hashtags (use at most 3).
- Checked 2026-12-08 (https://www.facebook.com/business/ads-guide/update/image): feed image ad 4:5, 1440 x 1800 px, min width 600 px, max 30 MB. Link-share image about 1.91:1, at least 1200 x 630 px (https://developers.facebook.com/documentation/sharing/webmasters/images). Plain page-post sizes: still UNVERIFIED (no official page read).
- Kids: the audience is parents, not children. UNVERIFIED: Meta's rules for ads aimed at minors; the pack is for the owner's own page posts.

## Instagram (feed post, Reel)

- Feed: 4:5 (1080x1350) or 1:1; Reel: 9:16 (1080x1920). UNVERIFIED (secondary sources only): caption cap 2,200 characters; hashtag cap and Reel length disagree between sources.
- Checked 2026-12-08, from search snippets of help.instagram.com only (the pages returned shells, so not a full read): feed photo at least 1080 px wide, ratio between 1.91:1 and 4:5 (outside it is cropped); up to 30 hashtags per post. Caption limit, Reels length and clickable links: still UNVERIFIED.
- Checked 2026-12-17 (Slice 669 item 2; search results from help.instagram.com, whose pages return only a title shell to a fetch, so snippets only): Reels up to 20 minutes (newer Help Center page https://help.instagram.com/2720958398006062/ ; an older page still says 3 minutes); reels over 3 minutes are not recommended to new audiences; Reel specs page https://help.instagram.com/1038071743007909/ (snippet): aspect ratio between 1.91:1 and 9:16, at least 720 px, minimum 30 fps; up to 30 hashtags per post, a comment with more does not post (https://help.instagram.com/351460621611097/). The teaser videos are built at 30 fps for that reason. Caption character limit: UNVERIFIED (not in any result, tried 2026-12-17). File size limit: UNVERIFIED (tried 2026-12-17).
- A link in a caption is not clickable: say "link in bio" and put the tracked link in the pack for the owner's bio. Hashtags: 5 to 10 relevant ones, at the end.

## TikTok

- Video 9:16, 1080x1920, 15 to 45 s for this skill (Slice 509 item 3). UNVERIFIED: length limit, caption limit, hashtag advice, clickable links (assume not clickable: "link in bio").
- Checked 2026-12-08: no official organic-upload page was readable. Ad specs (snippet only): 9:16 preferred; Spark Ad caption 150 characters. Everything else stays UNVERIFIED.
- Checked 2026-12-17 (Slice 669 item 2; https://support.tiktok.com/en/using-tiktok/creating-videos/making-a-post redirects to a page that returns only a title shell to a fetch, so search-result text only): an uploaded video can be up to 30 minutes (creator tools page) or 60 minutes (camera tools page, newer; the two disagree); a 20 to 30 s teaser is far inside either. The posting flow adds a description and hashtags on the "Next" screen. Caption character limit, hashtag count and file size: UNVERIFIED (no official page gave a number, tried 2026-12-17). Teaser packs keep captions under 150 characters and 3 to 5 hashtags to stay under any plausible limit.
- UNVERIFIED: TikTok rules for under-18 audiences. Aim at parents.

## YouTube (Shorts or long)

- Shorts: vertical, up to 3 minutes (checked 2026-12-07, https://support.google.com/youtube/answer/10059070), maximum 1080p. UNVERIFIED: description limit, hashtags, clickable links (put the tracked link in the first line of the description).
- Made for kids (checked 2026-12-07, https://support.google.com/youtube/answer/9527654): choosing "made for kids" turns off personalised ads, comments and the notification bell. A video that promotes the app to parents is "not made for kids"; a read-aloud of a book aimed at children is "made for kids". The pack says which one and why; the owner sets it.

## Printed flyer or poster

- A5 (148 x 210 mm) and A4 (210 x 297 mm) are both built by `place-qr.mjs --page A5|A4`; the PDF page is the trim plus 3 mm bleed (154 x 216 mm, 216 x 303 mm). ChatGPT draws 2:3 art with no bleed or safe area, so the whole picture is fitted inside the page (never cropped) and the side strips are filled with the picture's edge colour; no bleed or safe-area promise is made for the art. The picture is the ChatGPT image enlarged 4x (4096 x 6144 px, about 700 dpi at A5). ChatGPT designs the flyer (SKILL.md step 5) and `place-qr.mjs` adds the QR. A poster larger than A4 is not supported.
- QR code: the dark area at least 25 x 25 mm, dark on white, quiet zone 4 modules (the spec's, the generator's default; 3 is allowed only when 4 prints under 25 mm, with a warning and a line in the pack's `post.md`; never fewer); ChatGPT leaves a white square of about 22% of the page width (about 34 mm on A5) so the dark area stays over 25 mm for a link up to QR version 4. With one line of words beside it ("Scan to get the app"), no printed link text.
- Right-to-left (Persian, Arabic) flyers: the prompt asks ChatGPT to mirror the whole picture (text aligned right, white square and badge laid out right to left); check the result (SKILL.md step 5c) and record a layout that was not mirrored in `post.md`.
