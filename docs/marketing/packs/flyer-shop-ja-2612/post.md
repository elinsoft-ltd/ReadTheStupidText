# flyer-shop-ja-2612

- Slug: `flyer-shop-ja-2612`
- Link (in the QR code): https://go.elinsoft.co.uk/dino/flyer-shop-ja-2612?q=1
- Channel: printed flyer, A5 (148 x 210 mm trim, 3 mm bleed: page 154 x 216 mm)
- Audience: shop (Japanese-speaking parents in the UK); language: ja (ltr)
- Picture: `content/dino/gingerbread-man/cover.jpg` (the book cover, 896 x 1200)
- Store badges: none (the repo has no store badge images); the QR code carries the link.
- Made by: ChatGPT (picture) from the prompt in `prompt.md` (raw output `chatgpt.png`, flags sheet `flags.png`, built from the other packs' flag tiles with JA first); no HTML source (owner, 2026-12-07).

## Copy (as printed)

**ダイノが1歳から9歳の子どもたちに、名作のお話を聞かせます！**
(Dino tells classic stories to children aged 1 to 9!)

子どもたちが大好きなかわいい絵本。登場人物ごとに声が違います。あなたの声で録音することもでき、録音はスマホの中だけに残ります！
(Beautiful picture books kids adore. Every character has a different voice. You can record your own voice too, and the recording stays only on your phone!)

ダイノに会いにきて！ QRコードを読み取ってスタート。 お話を見つけて、お気に入りのキャラクターに会いに行こう。
(Come and meet Dino! Scan the QR code to get started. Find stories and go meet your favourite characters.)

## Layout (the owner's mock docs/design/marketing/flyer-mock-owner-2026-12-07.png)

- Badge: 4冊 / 無料 (4 books / free)
- Price card (the only one, centred under the picture; no subscription, owner 2026-12-08): £0.99, 1冊追加ごと (per extra book)
- Heading: 15の言語でお話を (Stories in 15 languages); flag and code grid, Japanese first

## Review

Japanese: machine-written copy, not read by a native speaker (not an owner step: the owner reads only fa and en).

## Printing notes

- A5 (148 x 210 mm) plus 3 mm bleed: the PDF page box is 154 x 216 mm. The whole picture (154.0 x 213.9 mm) sits on that page uncropped; the thin strip left at the sides is filled with the paper colour from the picture's edge. ChatGPT draws no bleed, so no art is guaranteed to reach the trim. Print `flyer.pdf` at 100% (no "fit to page").
- `flyer.jpg` is the ChatGPT picture (1064 x 1478 px) enlarged 4x with Real-ESRGAN (`realesrgan-x4plus`) to 4256 x 5912 px (about 702 dpi at A5), with the real QR put in the empty white square afterwards and decoded to the link above (JPEG quality 95); `flyer.pdf` embeds the same JPEG. The printed QR (dark area) is 25.9 mm wide (minimum 25 mm), measured by `place-qr.mjs` on the written JPEG decoded again. Quiet zone used: **3 modules, not the full 4** (4 modules would print under 25 mm); some scanners are less reliable with it, so test-scan a printed copy. `chatgpt.png` stays ChatGPT's original (redone 2026-12-08).
- Status: not printed or handed out yet.

## How it was made, and known flaws

- Redone 2026-12-08 after the owner's decision (no subscription): the offer is the badge "4 books free" and one price card; the Grandma/wolf line became the record-your-own-voice line (store listing: "the recording stays on your device"). Slug, link, `qr.svg`, `qr.png` and `flags.png` unchanged.
- ChatGPT drew the whole flyer from `prompt.md` (the owner mock as style, the cover, `flags.png`) in a new chat; the QR was never given to it. The empty white square was filled with the real `qr.png` afterwards and the flyer decoded with jsqr to the exact link.
- Flags: 15 flags from `flags.png`; the FA flag is the pre-1980 civil tricolour (green, white, red, no emblem), not the current flag.
- Fix rounds used: 1 of 2 (the first draw printed a "|" bar and put the price on one line; now two lines, no bar).
- Known text flaws: none found. Checked 2026-12-08 on the final picture at full size, word by word against the copy above: headline, subline, badge, the single price card, languages heading, panel title, scan line and note; 15 flags in the order JA EN ZH ES AR / FR PT RU DE FA / NL SV DA FI NB, FA at zoom. FA without an emblem. One price card only, centred under the picture; no subscription card. The QR square is on the left, as the left-to-right layout asks. The 冊 in the badge is drawn smaller than the 4 (style choice, not an error).
