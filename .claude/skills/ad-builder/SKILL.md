---
name: ad-builder
description: Make a finished ad pack for Dino Reader or the Dino books, aimed at one audience, each with a tracked short link - a printed flyer or poster (PDF + PNG with a QR code), or a Facebook or Instagram post (text, hashtags, picture, link), in English or Persian. Use on "make a flyer", "ad", "post for Facebook/Instagram/TikTok/YouTube", "promote Dino", "market the books", "poster for a nursery". Never posts; hands the owner a pack in docs/marketing/packs/. Slice 509.
---

# ad-builder: Dino ads with a counted link

Dino Reader and the Dino books only. The owner posts or prints; this skill never posts anything. Slice: `docs/plan/slices/509-ad-builder-skill.md` (the slice file wins over this page). Not built yet: short video packs (TikTok, Reels, Shorts), the "how are my ads doing" read-back from Ninjalog.

## Before anything: the link host answers

Run `curl -s -o /dev/null -w "%{http_code}" https://go.elinsoft.co.uk/dino/test-check-en-2612` (a `test-` link, counted only in `campaigns_test`). Anything but 302: stop and tell the owner the link host is down; never hand out a link that does not answer.

## Prerequisites (install on first use, with the owner's OK; nothing here is pinned in the repo)

- `qrcode` for the QR files: `npm ci` in `tools/dino/promo/youtube` (pinned there). Without it `node --test .claude/skills/ad-builder/campaign-link.test.mjs` skips its QR test, so run that install first.
- Playwright (step 5, PDF and PNG) and a QR decoder such as `jsqr` (step 7, decode `qr.png`): not in any package.json. Ask the owner, install them in a scratch folder inside the worktree (`tmp/`), never into the machine. Without a decoder the pack is not done: report it, never eyeball the QR.

## Gate: three facts first

Ask only what the request does not already say, all in one message, one plain question each:

1. **Channel:** Facebook, Instagram, printed flyer or poster (TikTok and YouTube video packs are not built yet: say so). **LinkedIn is not a channel here** (the owner's rule: LinkedIn is only for getting the owner hired). A LinkedIn request gets that one line and nothing else.
2. **Audience:** who reads it and what they care about (a nursery flyer is for teachers and parents; a Persian community shop flyer is for Persian-speaking parents raising bilingual children).
3. **Language:** English unless the audience speaks another; then theirs. Persian copy goes through the `farsi-review` agent before it is final (slice item 4). That agent works per book (pronunciation words, spoken options), so for ad copy it checks the Persian words and spelling in the copy against the earlier answers it holds; it does not judge marketing tone. As an extra step, hand the owner the fa text and its English meaning for the native fa/en read. Public copy never mentions Iran, filtering or censorship.

## Steps

1. **Angle.** One per ad, for that audience: teachers (calm reading time, a picture on every page, ages 1 to 9); parents (every character has its own voice, record your own, no ads, no account); Persian-speaking parents (the books in Persian and English with real narration, for bilingual children). Claims only from `docs/store-listings/dino/` (read the live text that day) and the books in `content/dino/`. Prices and offers only as the stores show them that day.
2. **Channel rules.** Read `channels.md`; refresh any rule that is UNVERIFIED or older than 90 days with one `web-research` lookup and write the date.
3. **Slug and link.** `node .claude/skills/ad-builder/campaign-link.mjs link <target> <channel> <audience> <lang> <yymm> [--n 2]` (target `dino` by default; `play`, `ios`, `windows`, `books` when the ad is for one store; `cv` is never used here). Channel names: `flyer`, `poster`, `fb`, `ig`. A taken slug gets `-2`, `-3` (never rename a printed slug). Flyers and posters: QR only (`qr` command writes `qr.svg` and a 1200 px `qr.png` into the pack folder); web posts carry the link text. QR needs `qrcode` from `tools/dino/promo/youtube` (`npm ci` there).
4. **Picture.** Reuse: `content/dino/<book>/characters/lineup.jpg`, `cover.jpg`, `pictures/`. A new picture only through the `create-dino-story` Gemini steps and the `gemini-draw` agent, never another drawing path. No paid picture service.
5. **Flyer or poster.** Fill `flyer-template.html` (A5 and A4, 3 mm bleed, 8 mm safe area; write the literal `{{pageSize}}`: A5 `154mm 216mm`, A4 `216mm 303mm`), write the filled HTML into the pack folder and `page.goto` its `file://` URL (`pathToFileURL`); `setContent` has no base URL, so a bare path for `{{heroImage}}` or `{{qrPng}}` renders blank: pass both as `file://` URLs or `data:` URIs. Render with Playwright to a print PDF (`page.pdf`) and a PNG from a context with `deviceScaleFactor` 150/96 (150 dpi), then check the PNG's pixel size equals the page size in inches times 150, within 1 px (154 mm is 909.4 px). Read the PDF's page box once and confirm it equals the literal size. Look at the render: the hero picture must still show (not collapsed) and the text must not run past the safe area; shorten the copy if it does. Real store badges only. Placeholders: `{{pageSize}}`, `{{sizeClass}}` (`size-a5` or `size-a4`), `{{lang}}` (`en` or `fa`), `{{dir}}` (`ltr` or `rtl`), `{{heroImage}}`, `{{heroAlt}}`, `{{headline}}`, `{{body}}`, `{{qrPng}}`, `{{scanLine}}` (the visible "scan to ..." line, also the QR alt text), `{{badgesHtml}}` (the store badge images for the target, as `file://` or `data:` URLs from the store-listing assets). After filling, check no `{{` remains in the filled HTML (a leftover is a failed fill: stop). Persian: `dir="rtl"` on the copy, then look at the rendered PDF to check the right-to-left layout.
6. **Social post.** Text per platform from `channels.md`, hashtags, the picture, the tracked link (Instagram: "link in bio" and the link in the pack).
7. **Pack.** `docs/marketing/packs/<slug>/`: picture or PDF + PNG, `post.md` (text per platform, hashtags, link), `qr.svg`/`qr.png` for print. Check: decode `qr.png` and confirm it equals the link (don't eyeball it).
8. **Campaigns row.** Before choosing `-n` in step 3, grep `docs/marketing/campaigns.md` for the slug (a taken one needs the next number). Append one row (append only): `campaign-link.mjs row ...` prints it. The `posted` column holds `not posted yet, pack ready` until the owner posts or prints it (the owner or a later pass updates the cell; the slug never changes).
9. **Ship** as a docs-only PR through `ship-branch`, auto-merged. Hand the owner the pack path.

## Counting rules

- The skill never opens or scans a real campaign link. Its own checks use a `test-` slug (channel `test`, e.g. `test-check-en-2612`): Slice 508 counts those in `campaigns_test`, never `campaigns`.
- Never put a real campaign link in a test, a preview or a screenshot job.
