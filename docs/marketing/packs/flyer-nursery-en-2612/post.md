# flyer-nursery-en-2612

- Slug: `flyer-nursery-en-2612`
- Link (in the QR code): https://go.elinsoft.co.uk/dino/flyer-nursery-en-2612?q=1
- Channel: printed flyer, A5 (148 x 210 mm trim, 3 mm bleed: page 154 x 216 mm)
- Audience: nursery; language: en (ltr)
- Picture: `content/dino/three-little-pigs/cover.jpg` (the book cover; its `high-res/` copy was only a Git LFS pointer, so the 896 x 1200 cover is used)
- Store badges: none (the repo has no store badge images); the QR code carries the link.
- Made by: ChatGPT (picture) from the prompt in `prompt.md` (raw output `chatgpt.png`, flags sheet `flags.png`); no HTML source any more (owner, 2026-12-07).

## Copy (as printed)

**Dino tells classic stories to children aged 1 to 9!**

Beautiful picture books where every character has their own voice. Record your own voice for any character: it never leaves your phone!

Meet Dino! Scan to get started. Discover stories and bring your favourite characters to life.

## Layout (the owner's mock docs/design/marketing/flyer-mock-owner-2026-12-07.png)

- Badge: 4 BOOKS FREE
- Price card (the only one, centred under the picture; no subscription, owner 2026-12-08): £0.99, per extra book
- Heading: Stories in 15 languages (flag and code grid, English first)

## Review

English: no extra read needed.

## Printing notes

- A5 (148 x 210 mm) plus 3 mm bleed: the PDF page box is 154 x 216 mm. The whole picture (154.0 x 213.9 mm) sits on that page uncropped; the thin strip left at the sides is filled with the paper colour from the picture's edge. ChatGPT draws no bleed, so no art is guaranteed to reach the trim. Print `flyer.pdf` at 100% (no "fit to page").
- `flyer.jpg` is the ChatGPT picture (1064 x 1478 px) enlarged 4x with Real-ESRGAN (`realesrgan-x4plus`) to 4256 x 5912 px (about 702 dpi at A5), with the real QR put in the empty white square afterwards and decoded to the link above (JPEG quality 95); `flyer.pdf` embeds the same JPEG. The printed QR (dark area) is 28.7 mm wide (minimum 25 mm), measured by `place-qr.mjs` on the written JPEG decoded again. Quiet zone used: 4 modules (the full zone). `chatgpt.png` stays ChatGPT's original (redone 2026-12-08).
- Status: not printed or handed out yet (campaigns.md says "not posted yet, pack ready").

## How it was made, and known flaws

- Redone 2026-12-08 after the owner's decision (no subscription): the offer is the badge "4 books free" and one price card; the Grandma/wolf line became the record-your-own-voice line (store listing: "the recording stays on your device"). Slug, link, `qr.svg`, `qr.png` and `flags.png` unchanged.
- ChatGPT drew the whole flyer from `prompt.md` (the owner mock as style, the cover, `flags.png`) in a new chat; the QR was never given to it. The empty white square was filled with the real `qr.png` afterwards and the flyer decoded with jsqr to the exact link.
- Flags: 15 flags from `flags.png`; the FA flag is the pre-1980 civil tricolour (green, white, red, no emblem), not the current flag.
- Known text flaws: none found. Checked 2026-12-08 on the final picture at full size, word by word against the copy above: headline, subline, badge, the single price card, languages heading, panel title, scan line and note; 15 flags in the order EN ZH ES AR FR / PT RU DE JA FA / NL SV DA FI NB, FA at zoom. FA drawn without an emblem after one fix round (the first draw had a faint ornament in the white stripe). One price card only, centred under the picture; no subscription card. The QR square is on the left, as the left-to-right layout asks.
