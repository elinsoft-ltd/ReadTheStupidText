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

子どもたちが大好きなかわいい絵本。登場人物ごとに声が違い、おばあちゃんが自分でオオカミの声を録音することもできます！
(Cute picture books kids adore. Every character has a different voice, and Grandma can even record the wolf's voice herself!)

ダイノに会いにきて！ QRコードを読み取ってスタート。 お話を見つけて、お気に入りのキャラクターに会いに行こう。
(Come and meet Dino! Scan the QR code to get started. Find stories and go meet your favourite characters.)

## Layout (the owner's mock docs/design/marketing/flyer-mock-owner-2026-12-07.png)

- Badge: 4冊 / 無料 (4 books / free)
- Card 1: £0.99, 1冊追加ごと (per extra book)
- Card 2: £1.99, 月額・本が読み放題 (a month, all the books you like)
- Heading: 15の言語でお話を (Stories in 15 languages); flag and code grid, Japanese first

## Review

Japanese: machine-written copy, not read by a native speaker (not an owner step: the owner reads only fa and en).

## Printing notes

- A5 plus 3 mm bleed: page 154 x 216 mm. The whole picture (154.0 x 213.9 mm) sits on the page uncropped; the thin strip left is filled with the picture's edge colour. ChatGPT draws no bleed. Print `flyer.pdf` at 100% (no "fit to page").
- `flyer.jpg` is the ChatGPT picture (1064 x 1478 px) enlarged 4x with Real-ESRGAN (`realesrgan-x4plus`) to 4256 x 5912 px, with the real QR put in the empty white square afterwards and decoded to the link above (JPEG quality 95). The printed QR (dark area) is 26.1 mm wide (minimum 25 mm), measured by `place-qr.mjs`. **Quiet zone used: 3 modules, not the full 4** (the first square gave only 24.8 mm; one fix round asked for a bigger square and it still needed 3 modules): some scanners are less reliable with it, so test-scan a printed copy.
- Status: not printed or handed out yet.

## How it was made, and known flaws

- ChatGPT drew the flyer from `prompt.md` (owner mock as style, cover, `flags.png`); the QR was never given to it. Fix round 1 (of 2 allowed): a bigger white square.
- Flags: 15 in the order JA EN ZH ES AR / FR PT RU DE FA / NL SV DA FI NB; FA is the emblem-free tricolour.
- Known text flaws: none found. Compared word by word on the final picture against the copy above: headline, subline, badge, both price cards (£0.99, £1.99), languages heading, panel title, scan line and note all match; all 15 flags present in that order, FA without an emblem; QR square on the left as the left-to-right layout asks. The 冊 in the badge is drawn smaller than 4 (style choice, not an error). PDF written by place-qr.mjs (page box checked in review: one page, 154 x 216 mm). The bottom panel sits about 3-4 mm from the page edge: print without trimming, or check a cut copy.
