# flyer-expats-en-2612

- Slug: `flyer-expats-en-2612`
- Link (in the QR code): https://go.elinsoft.co.uk/dino/flyer-expats-en-2612?q=1
- Channel: printed flyer, **A4** (210 x 297 mm trim, 3 mm bleed: page 216 x 303 mm). Not A5: ChatGPT's white square only gave a 23.0 mm QR at A5 (minimum 25 mm); at A4 it is 30.6 mm.
- Audience: expat families in Copenhagen: parents raising bilingual children, and grown-ups learning Danish; language: en (ltr)
- Picture: `content/dino/lion-and-mouse/cover.jpg`
- Made by: ChatGPT (picture) from `prompt.md`, with style mock, cover and flag sheet sent as one combined reference picture (three separate uploads hit ChatGPT's attachment limit on both Free accounts, 2026-12-10). Raw output `chatgpt.png`, flags sheet `flags.png`.

## Copy (as printed)

**Dino tells classic stories to children aged 1 to 9!**

Raising little ones in two languages? Hear each story in your home language and in Danish, and switch while you read.
Learning Danish yourself? Read along and learn with your kids.
Record your own voice for any character: it never leaves your phone!

Meet Dino! Scan to get started. Discover stories and bring your favourite characters to life.

Backed by the store listings: 15 story languages and switching between them while reading (`docs/store-listings/dino/play-subscription.md`), recording your own voice for any character, "the recording stays on your device" (`appstore.md`).

## Layout (the owner's mock docs/design/marketing/flyer-mock-owner-2026-12-07.png)

- Badge: 4 BOOKS FREE
- Price card (the only one, no subscription): 9 kr. | per extra book
- Heading: Stories in 15 languages (flag and code grid, English first)

## Price

9,00 kr per book: read live 2026-12-10 from the public Danish App Store page (apps.apple.com/dk/app/id6825053435, "In-App Purchases": every book 9,00 kr). The Google Play Danish price was not read (the Play API read was blocked by a permission check this session); Play converts the same 0.99 USD base price per region, so check it in the Play Console before printing if it matters.

## Printing notes

- Print `flyer.pdf` at 100% on A4 (no "fit to page"). The whole picture (202.0 x 303.0 mm) sits on the 216 x 303 mm page uncropped; the side strips are filled with the paper colour from the picture's edge.
- `flyer.jpg`: the ChatGPT picture (1024 x 1536 px) enlarged 4x with Real-ESRGAN (`realesrgan-x4plus`) to 4096 x 6144 px (about 515 dpi at A4), real QR put in the empty white square and decoded to the link above by `place-qr.mjs` (JPEG quality 95). Printed QR 30.6 mm wide, 4-module quiet zone. `flyer.pdf`: one page, 612.28 x 858.90 pt.
- Status: not printed or handed out yet.

## Known flaws

- Text: none found. Checked 2026-12-10 at full size, word by word against `prompt.md`: headline, the three sublines, badge, the single price card, languages heading, panel title, scan line and note. Flags: 15, order EN ZH ES AR FR / PT RU DE JA FA / NL SV DA FI NB, FA plain tricolour without emblem.
- Characters: lion (crown) and mouse match the cover; the mouse is a little browner than on the cover. Cosmetic.
