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

کتاب‌های تصویری قشنگ که هر شخصیتش صدای خودشو داره. مامان‌بزرگ هم می‌تونه خودش صدای گرگ قصه رو ضبط کنه!

با داینو آشنا شو! کد رو اسکن کن و شروع کن. قصه‌ها رو بشنو و با شخصیت‌هاشون دوست شو!

## Layout (the owner's mock docs/design/marketing/flyer-mock-owner-2026-12-07.png)

- Badge: ۴ کتاب رایگان
- Card 1: ۰٫۹۹ پوند، هر کتاب اضافه
- Card 2: ۱٫۹۹ پوند، ماهی، همه‌ی کتاب‌ها
- Heading: قصه‌ها به ۱۵ زبان (flag and code grid, Farsi first)

## Review

Persian: the owner still has to read it (written in warm colloquial Persian; the name is written "داینو", read "Dai-no").

## Printing notes

- A5 (148 x 210 mm) plus 3 mm bleed: the PDF page box is 154 x 216 mm. The whole picture (144 x 216 mm) sits on that page uncropped; the 5 mm strips at the sides are filled with the paper colour taken from the picture's edge. ChatGPT draws no bleed, so no art is guaranteed to reach the trim. Print `flyer.pdf` at 100% (no "fit to page").
- `flyer.jpg` is the ChatGPT picture (1024 x 1536 px) enlarged 4x with Real-ESRGAN (`realesrgan-x4plus`) to 4096 x 6144 px (about 700 dpi at A5), with the real QR put in the empty white square afterwards and decoded to the link above (JPEG quality 95, because the PNG was 24 MB); `flyer.pdf` embeds the same JPEG. The printed QR (dark area) is 26.5 mm wide (minimum 25 mm), measured by `place-qr.mjs` on the written JPEG decoded again. Quiet zone used: 4 modules (the full zone). `chatgpt.png` stays ChatGPT's original.
- Status: not printed or handed out yet (campaigns.md says "not posted yet, pack ready").

## How it was made, and known flaws

- ChatGPT drew the whole flyer from `prompt.md` (the owner mock as style, the cover, `flags.png`); the QR was never given to it (it redraws it and it stops scanning). The empty white square was filled with the real `qr.png` afterwards and the flyer decoded with jsqr to the exact link.
- `prompt.md` was updated after the picture was drawn with the three prompt lessons (layout only from style.png, labels are notes, named flag list with "none missing"); the picture came from the shorter earlier wording.
- Flags: 15 flags from `flags.png`; the FA flag is the pre-1980 civil tricolour (green, white, red, no emblem), not the current flag.
- Known text flaws in the ChatGPT picture (left as drawn, not owner-approved yet): the price digits "0,99" and "1,99" are drawn with a comma and Latin-looking digits; the headline is drawn "1 تا 9" and the languages heading "15" with Latin digits (the copy says ۱ تا ۹ and ۱۵); the layout is not mirrored as the prompt asked: the QR square is on the left and the text on the right.
