# flyer-shop-fa-2612

- Slug: `flyer-shop-fa-2612`
- Link (in the QR code): https://go.elinsoft.co.uk/dino/flyer-shop-fa-2612?q=1
- Channel: printed flyer, A5 (148 x 210 mm trim, 3 mm bleed: page 154 x 216 mm)
- Audience: shop; language: fa (rtl)
- Picture: `content/dino/gol-baghali-cat/cover.jpg` (the book cover; its `high-res/` copy was only a Git LFS pointer, so the 896 x 1200 cover is used)
- Store badges: none (the repo has no store badge images); the QR code carries the link.
- Made by: ChatGPT (picture) from the prompt in `prompt.md` (raw output `chatgpt.png`, flags sheet `flags.png`); no HTML source any more (owner, 2026-12-07).

## Copy (as printed)

**داینو برای بچه‌های ۱ تا ۹ ساله قصه می‌گه!**

کتاب‌های تصویری قشنگ که هر شخصیتش صدای خودشو داره. می‌تونید صدای خودتونو برای شخصیت‌ها ضبط کنید؛ صداتون از گوشی‌تون بیرون نمی‌ره!

با داینو آشنا شو! کد رو اسکن کن و شروع کن. قصه‌ها رو بشنو و با شخصیت‌هاشون دوست شو!

## Layout (the owner's mock docs/design/marketing/flyer-mock-owner-2026-12-07.png)

- Badge: ۴ کتاب رایگان
- Price card (the only one, centred under the picture; no subscription, owner 2026-12-08): ۰٫۹۹ پوند، هر کتاب اضافه
- Heading: قصه‌ها به ۱۵ زبان (flag and code grid, Farsi first)

## Review

Persian: spelling and word check done 2026-12-08 (no change needed); the owner still has to read it (written in warm colloquial Persian; the name is written "داینو", read "Dai-no").

## Printing notes

- A5 (148 x 210 mm) plus 3 mm bleed: the PDF page box is 154 x 216 mm. The whole picture (154.0 x 213.9 mm) sits on that page uncropped; the thin strip left at the sides is filled with the paper colour from the picture's edge. ChatGPT draws no bleed, so no art is guaranteed to reach the trim. Print `flyer.pdf` at 100% (no "fit to page").
- `flyer.jpg` is the ChatGPT picture (1064 x 1478 px) enlarged 4x with Real-ESRGAN (`realesrgan-x4plus`) to 4256 x 5912 px (about 702 dpi at A5), with the real QR put in the empty white square afterwards and decoded to the link above (JPEG quality 95); `flyer.pdf` embeds the same JPEG. The printed QR (dark area) is 25.1 mm wide (minimum 25 mm), measured by `place-qr.mjs` on the written JPEG decoded again. Quiet zone used: 4 modules (the full zone). `chatgpt.png` stays ChatGPT's original (redone 2026-12-08).
- Status: not printed or handed out yet (campaigns.md says "not posted yet, pack ready").

## How it was made, and known flaws

- Redone 2026-12-08 after the owner's decision (no subscription): the offer is the badge "4 books free" and one price card; the Grandma/wolf line became the record-your-own-voice line (store listing: "the recording stays on your device"). Slug, link, `qr.svg`, `qr.png` and `flags.png` unchanged.
- ChatGPT drew the whole flyer from `prompt.md` (the owner mock as style, the cover, `flags.png`) in a new chat; the QR was never given to it. The empty white square was filled with the real `qr.png` afterwards and the flyer decoded with jsqr to the exact link.
- Flags: 15 flags from `flags.png`; the FA flag is the pre-1980 civil tricolour (green, white, red, no emblem), not the current flag.
- Fix rounds used: 2 of 2 (round 1: FA flag emblem removed, price card put on two lines without the "|" bar the first draw printed; round 2 asked for Persian digits and changed nothing). The layout is mirrored as asked (QR square on the right, text on the left).
- Known text flaws in the ChatGPT picture (left as drawn, not owner-approved yet): the price is drawn "0.99 پوند" with Latin-looking nines and a dot instead of ۰٫۹۹; the headline is drawn "1 تا 9" with Latin digits (the copy says ۱ تا ۹); the badge ۴ and the languages heading ۱۵ are Persian. Everything else matches: subline, badge, price card text, panel title, scan line, note; 15 flags in the order FA EN ZH ES AR / FR PT RU DE JA / NL SV DA FI NB, FA without an emblem (checked at zoom). One price card only; no subscription card.
