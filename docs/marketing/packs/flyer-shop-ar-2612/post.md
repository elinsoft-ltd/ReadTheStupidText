# flyer-shop-ar-2612

- Slug: `flyer-shop-ar-2612`
- Link (in the QR code): https://go.elinsoft.co.uk/dino/flyer-shop-ar-2612?q=1
- Channel: printed flyer, A5 (148 x 210 mm trim, 3 mm bleed: page 154 x 216 mm)
- Audience: shop; language: ar (rtl)
- Picture: `content/dino/lion-and-mouse/cover.jpg` (the book cover; its `high-res/` copy was only a Git LFS pointer, so the 896 x 1200 cover is used)
- Store badges: none (the repo has no store badge images); the QR code carries the link.
- Made by: ChatGPT (picture) from the prompt in `prompt.md` (raw output `chatgpt.png`, flags sheet `flags.png`); no HTML source any more (owner, 2026-12-07).

## Copy (as printed)

**داينو يحكي لأطفالكم من ١ إلى ٩ سنوات أجمل الحكايات!**

كتب مصوّرة جميلة، لكل شخصية فيها صوتها الخاص. سجّل صوتك للشخصيات، والتسجيل يبقى على هاتفك فقط!

تعرّف على داينو! امسح الرمز وابدأ. اكتشف الحكايات وأحيِ شخصياتك المفضلة.

## Layout (the owner's mock docs/design/marketing/flyer-mock-owner-2026-12-07.png)

- Badge: ٤ كتب مجانًا
- Price card (the only one, centred under the picture; no subscription, owner 2026-12-08): £0.99، لكل كتاب إضافي
- Heading: القصص بـ١٥ لغة (flag and code grid with the Saudi flag for Arabic, Arabic first)

## Review

Arabic: machine-written copy, not read by a native speaker (not an owner step: the owner reads only fa and en). The name is written "داينو", read "Dai-no".

## Printing notes

- A5 (148 x 210 mm) plus 3 mm bleed: the PDF page box is 154 x 216 mm. The whole picture (154.0 x 213.9 mm) sits on that page uncropped; the thin strip left at the sides is filled with the paper colour from the picture's edge. ChatGPT draws no bleed, so no art is guaranteed to reach the trim. Print `flyer.pdf` at 100% (no "fit to page").
- `flyer.jpg` is the ChatGPT picture (1064 x 1478 px) enlarged 4x with Real-ESRGAN (`realesrgan-x4plus`) to 4256 x 5912 px (about 702 dpi at A5), with the real QR put in the empty white square afterwards and decoded to the link above (JPEG quality 95); `flyer.pdf` embeds the same JPEG. The printed QR (dark area) is 26.1 mm wide (minimum 25 mm), measured by `place-qr.mjs` on the written JPEG decoded again. Quiet zone used: 4 modules (the full zone). `chatgpt.png` stays ChatGPT's original (redone 2026-12-08).
- Status: not printed or handed out yet (campaigns.md says "not posted yet, pack ready").

## How it was made, and known flaws

- Redone 2026-12-08 after the owner's decision (no subscription): the offer is the badge "4 books free" and one price card; the Grandma/wolf line became the record-your-own-voice line (store listing: "the recording stays on your device"). Slug, link, `qr.svg`, `qr.png` and `flags.png` unchanged.
- ChatGPT drew the whole flyer from `prompt.md` (the owner mock as style, the cover, `flags.png`) in a new chat; the QR was never given to it. The empty white square was filled with the real `qr.png` afterwards and the flyer decoded with jsqr to the exact link.
- Flags: 15 flags from `flags.png`; the FA flag is the pre-1980 civil tricolour (green, white, red, no emblem), not the current flag.
- Fix rounds used: 2 of 2 (round 1: mirrored layout, badge digit; round 2: badge digit again, the note word). The first draw had a pound sign instead of ٤ in the badge and the QR square on the left; both are fixed in the kept picture (badge ٤, QR square on the right, text on the left, mirrored as asked).
- Known text flaws in the ChatGPT picture (left as drawn): in the note line the word وأحيِ is drawn "وأجي" (the ح looks like ج); the badge word مجانًا looks like "مجائا"; the headline digits are drawn "1 إلى 9" (a Latin-looking 1) and the languages heading "١٥" with the 5 in the Latin-looking shape; the FA flag has a very faint small mark in its white stripe at zoom (not a clear emblem). Everything else matches word for word: subline, the single price card, panel title, scan line; 15 flags in the order AR EN ZH ES FR / PT RU DE JA FA / NL SV DA FI NB. One price card only; no subscription card.
