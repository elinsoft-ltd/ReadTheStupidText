# flyer-shop-de-2612

- Slug: `flyer-shop-de-2612`
- Link (in the QR code): https://go.elinsoft.co.uk/dino/flyer-shop-de-2612?q=1
- Channel: printed flyer, A5 (148 x 210 mm trim, 3 mm bleed: page 154 x 216 mm)
- Audience: shop; language: de (ltr)
- Picture: `content/dino/gingerbread-man/cover.jpg` (the book cover; its `high-res/` copy was only a Git LFS pointer, so the 896 x 1200 cover is used)
- Store badges: none (the repo has no store badge images); the QR code carries the link.
- Made by: ChatGPT (picture) from the prompt in `prompt.md` (raw output `chatgpt.png`, flags sheet `flags.png`); no HTML source any more (owner, 2026-12-07).

## Copy (as printed)

**Dino erzählt Kindern von 1 bis 9 die schönsten Märchen!**

Wunderschöne Bilderbücher, in denen jede Figur ihre eigene Stimme hat. Sprechen Sie die Figuren selbst ein: Die Aufnahme bleibt auf Ihrem Handy!

Lerne Dino kennen! Scannen und loslegen. Entdecke Geschichten und erwecke deine Lieblingsfiguren zum Leben.

## Layout (the owner's mock docs/design/marketing/flyer-mock-owner-2026-12-07.png)

- Badge: 4 BÜCHER GRATIS
- Price card (the only one, centred under the picture; no subscription, owner 2026-12-08): £0,99, pro weiteres Buch
- Heading: Geschichten in 15 Sprachen (flag and code grid, German first)

## Review

German: machine-written copy, not read by a native speaker (not an owner step: the owner reads only fa and en).

## Printing notes

- A5 (148 x 210 mm) plus 3 mm bleed: the PDF page box is 154 x 216 mm. The whole picture (144.0 x 216.0 mm) sits on that page uncropped; the thin strip left at the sides is filled with the paper colour from the picture's edge. ChatGPT draws no bleed, so no art is guaranteed to reach the trim. Print `flyer.pdf` at 100% (no "fit to page").
- `flyer.jpg` is the ChatGPT picture (1024 x 1536 px) enlarged 4x with Real-ESRGAN (`realesrgan-x4plus`) to 4096 x 6144 px (about 722 dpi at A5), with the real QR put in the empty white square afterwards and decoded to the link above (JPEG quality 95); `flyer.pdf` embeds the same JPEG. The printed QR (dark area) is 26.1 mm wide (minimum 25 mm), measured by `place-qr.mjs` on the written JPEG decoded again. Quiet zone used: 4 modules (the full zone). `chatgpt.png` stays ChatGPT's original (redone 2026-12-08).
- Status: not printed or handed out yet (campaigns.md says "not posted yet, pack ready").

## How it was made, and known flaws

- Redone 2026-12-08 after the owner's decision (no subscription): the offer is the badge "4 books free" and one price card; the Grandma/wolf line became the record-your-own-voice line (store listing: "the recording stays on your device"). Slug, link, `qr.svg`, `qr.png` and `flags.png` unchanged.
- ChatGPT drew the whole flyer from `prompt.md` (the owner mock as style, the cover, `flags.png`) in a new chat; the QR was never given to it. The empty white square was filled with the real `qr.png` afterwards and the flyer decoded with jsqr to the exact link.
- Flags: 15 flags from `flags.png`; the FA flag is the pre-1980 civil tricolour (green, white, red, no emblem), not the current flag.
- Known text flaws: none found. Checked 2026-12-08 on the final picture at full size, word by word against the copy above: headline, subline, badge, the single price card, languages heading, panel title, scan line and note; 15 flags in the order DE EN ZH ES AR / FR PT RU JA FA / NL SV DA FI NB, FA at zoom. FA without an emblem. One price card (£0,99 with the German comma), centred; no subscription card. The QR square is on the left, as the left-to-right layout asks. Cosmetic: the headline has a slightly wider gap in "1 bis  9".
