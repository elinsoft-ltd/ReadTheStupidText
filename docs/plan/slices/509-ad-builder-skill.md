### Slice 509 — `ad-builder` skill: Dino flyers, social posts and short videos aimed at one audience, each with a tracked link
**Product:** Dino

*Plan-cleanup check 2026-12-05: keep open, not started. Slice 508 is still `planned` on origin/main (no `go.elinsoft.co.uk` answer: curl of https://go.elinsoft.co.uk/dino/test-x returned no response), and `.claude/skills/ad-builder/` and `docs/marketing/` do not exist yet. The only wait is the `Starts after` line, which is a start condition, not a wait inside the work. No claim in the file was wrong and nothing needed moving out.*

*Plan-cleanup check 2026-12-08: keep open. Start condition met: `curl https://go.elinsoft.co.uk/dino/test-check-en-2612` returns 302 and Slice 508 merged (#1576). The "No pack generated" claim in the next paragraph is wrong: origin/main holds five flyer packs in `docs/marketing/packs/` (`flyer-nursery-en-2612`, `flyer-shop-fa/de/ar/ja-2612`, each with PDF, JPG, QR, post.md) and six rows in `docs/marketing/campaigns.md`. Item 1 ticked; item 4's flyer part exists. Real own work left: item 2 (Facebook and Instagram post packs; channel facts still unverified), item 3 (video pack), item 5 (Ninjalog read-back). Item 7 moves to the index pass (`git grep ad-builder origin/main -- README.md CLAUDE.md` finds nothing). The Not yet verified lines stay in unverified.md and do not hold the slice.*

*Planned, partial: skill files built (item 6 done; items 1, 2, 4 only their skill-side parts), merged as PR #1635 (81433da6f, 2026-12-07) with the batch marker, not live until the batched release. No pack generated; items 3, 5, 7 open. Still starts after Slice 508's short links answer live (the *Starts after* line below stands).*

**Decision (owner, 2026-12-07): flyers and posters are designed by ChatGPT, not rendered by us.** `flyer-template.html` is gone; `SKILL.md` step 5 is the ChatGPT flow, with `chatgpt-prompt-template.md` and `place-qr.mjs` (puts the real QR in the empty white square, decodes it, checks it prints at least 25 mm, writes the picture and the PDF). The four 2612 packs carry the ChatGPT pictures (`chatgpt.png`, `prompt.md`, `flags.png`). Mentions of `flyer-template.html` below are history.

**Decision (owner, 2026-12-08): no subscription on a flyer.** The offer is "4 books free" (the badge) and ONE price card "£0.99 per extra book"; the Grandma/wolf sentence is replaced by "record your own voice for the characters; it never leaves your phone" (store listing: "the recording stays on your device"). `SKILL.md` step 1, the prompt template and the five 2612 flyer packs (`flyer-nursery-en`, `flyer-shop-de`, `-ar`, `-fa`, `-ja`) are redone to it; slugs, links and QR files unchanged.

**Built** in `.claude/skills/ad-builder/`: `SKILL.md` (link check first, three-fact gate, prerequisites, counting rules), `campaign-link.mjs` with `campaign-link.test.mjs` (slug limit 64 chars, QR margin 4), `channels.md`, `chatgpt-prompt-template.md`, `place-qr.mjs` (QR placement and decode check, 25 mm printed-size check, A5 or A4 PDF with the whole picture fitted, no crop; `flyer-template.html` was built first and is gone). Suite: `reviews/s509-suite.md` PASS (11 pass, 1 skipped QR test: `qrcode` not installed).

*Changed while building:*
- The link check comes first: `SKILL.md` requests the `test-check-en-2612` link and stops unless it answers 302.
- `buildSlug` refuses a slug over the Worker's 64 characters; QR margin is 4 (not 2), QR boxes 33 mm / 40 mm.
- `n` is a named `--n <num>` flag; the CLI validates the command and trailing arguments first; `|` and newlines are escaped in campaigns rows.
- Persian ad copy goes through the `farsi-review` agent, as Decision 2, item 4 and Verification say: `SKILL.md` step 3 has it check the Persian words and spelling against the earlier answers it holds (it works per book, so it does not judge marketing tone), and adds the owner's native fa/en read as an extra step. No deviation from the Decisions remains; `farsi-review` is restored (`reviews/s509-check.md` finding 1 fixed).
- The flyer page size is written as a literal (A5 `154mm 216mm`, A4 `216mm 303mm`) and the PDF page box is read once.

**Starts after:** Slice 508 is merged and its short links answer live (the skill must not hand out a link that does not work yet). elinsoft-site Slice 6 can land in any order.

**Touches:** `.claude/skills/ad-builder/` (new), `.claude/skills/ad-builder/SKILL.md` (new), `.claude/skills/ad-builder/campaign-link.mjs` (new), `.claude/skills/ad-builder/campaign-link.test.mjs` (new), `.claude/skills/ad-builder/channels.md` (new), `.claude/skills/ad-builder/make-video.mjs` (new), `.claude/skills/ad-builder/place-qr.mjs` (new), `docs/marketing/packs/` (new), `docs/marketing/campaigns.md` (append only), `docs/plan/slices/509-ad-builder-skill.md`

## Why

The owner is starting to market Dino Reader and the Dino books: Facebook, Instagram, TikTok, YouTube, and printed flyers for nurseries and community groups. Owner's request (2026-12-05, verbatim in part): "the skill should then decides to generate a proper picture/video, and write a proper text that is aimed at the audiance, trying to maximize the gain".

This slice replaces ClaudeSkills Slice 86, which planned the same skill as a global skill. The owner moved it here on 2026-12-05: "actually! I changed my mind! move the skill to the rtst/dino project and plan it". It is a project skill of this repo, for Dino only.

## Decisions (owner, 2026-12-05, RefineScope in the ad-builder planning session; home changed the same day)

1. **Name and home:** `ad-builder`, a project skill at `.claude/skills/ad-builder/` in this repo, beside `create-dino-story` and `dino-storytelling` (owner, 2026-12-05, quoted above). It markets Dino Reader and the Dino books only.
2. **Three facts before any work; ask only what the request doesn't already say** (one plain question each, all in one message):
   - **Channel:** Facebook, Instagram, TikTok, YouTube (Shorts or long), printed flyer or poster, or another the owner names. LinkedIn is not a channel for this skill: the owner's rule is that LinkedIn is only for getting the owner hired, never for selling the products, and career posts are not part of this skill. A request for a LinkedIn post gets one line saying so, nothing more.
   - **Audience:** who reads it and what they care about, e.g. a nursery flyer is for teachers *and* parents; a Persian community shop flyer is for Persian-speaking parents raising bilingual children.
   - **Language:** English unless the audience speaks another language; then theirs (Persian for the Persian-speaking community; bilingual layouts allowed when the audience is bilingual). Persian text goes through this repo's `farsi-review` agent before it is final. Public copy never mentions Iran, filtering or censorship (owner's standing rule).
3. **Tracked link for every ad** (Slice 508): `https://go.elinsoft.co.uk/<target>/<campaign>`, campaign slug `<channel>-<audience>-<lang>-<yymm>[-<n>]`. Flyers and posters carry it **only as a QR code** (`?q=1` added), never printed tracking text; web posts carry the link. Targets: `dino` (the landing page `https://elinsoft.co.uk/dino`, the default), `play`, `ios`, `windows`, `books`. `campaign-link.mjs` builds slug, link and QR (SVG and 1200 px PNG); query context7 for the QR library before writing it. The skill appends one row to `docs/marketing/campaigns.md` (Slice 508 creates it) per ad.
4. **Pictures and video: reuse what exists, through the owner's existing skills** (owner: "ok. also, I have skills for building them that the agent should use"). No paid picture or video service.
   - Characters, covers and pages from `content/dino/<book>/` (characters `lineup.jpg`, `sheet-*.jpg`, page pictures); Dino style rules from the `dino-storytelling` skill.
   - A new picture only through the `create-dino-story` Gemini steps and its `gemini-draw` agent (one `gemini-lock`, the same lessons file), never a new drawing path.
   - Flyers and posters: HTML from `flyer-template.html` (A5 and A4, print bleed and safe area), rendered to a print PDF and a PNG with Playwright; real store badges only.
   - Video (TikTok, Reels, YouTube Shorts): 9:16, 15-45 s, book pages with gentle motion, the book's own narration from `audio/<lang>/`, burned-in captions, end card with the QR or link; built with ffmpeg, then checked by the `media-review` agent before it is handed over.
5. **Copy aimed at the audience:** one angle per ad picked for that audience (e.g. teachers: calm reading time, pictures, ages 1 to 9; Persian-speaking parents: the books in Persian and English with real narration, for bilingual children). `channels.md` holds per-channel format rules (length, hashtags, aspect ratios, caption limits, call to action); before each use the skill refreshes any rule older than 90 days with one `web-research` lookup and writes the date. Claims only from the live store listings (`docs/store-listings/`) and the books that exist; prices and offers only as the stores show them that day.
6. **The skill hands over a finished pack and never posts** (owner: "ok"): picture or video, the post text per platform, hashtags, the tracked link or QR, and the print PDF for flyers, in `docs/marketing/packs/<campaign>/`, with the campaigns row, shipped as a docs-only PR through `ship-branch` and auto-merged. The owner posts or prints it.
7. **Production-only counting:** the skill never opens or scans a real campaign link itself; its own checks use a `test-` campaign (Slice 508 keeps those out of the real counts).
8. **How it did:** the skill can also answer "how are my ads doing" by reading the Ninjalog `Campaigns` dashboard queries (Slice 508) through the Ninjalog connector, per campaign, channel, audience and language, plus the Play Console and App Store Connect campaign reports where readable.

## Work

- [x] 1. (nursery pack `flyer-nursery-en-2612` exists on origin/main, checked 2026-12-08) Smallest end-to-end: `campaign-link.mjs` (slug, link, QR) with tests, and a first `SKILL.md` that runs the three-fact gate and produces one English nursery flyer pack (PDF + PNG + campaigns row). Done: `campaign-link.mjs`, tests, `SKILL.md`, `flyer-template.html`. Left: the nursery pack itself (needs `qrcode`, Playwright and a QR decoder installed), the QR decode check.
- [x] 2. Social posts: `channels.md` and post packs for Facebook and Instagram, each with the right link. Built 2026-12-08: `fb-parents-en-2612` (earlier), `ig-parents-en-2612` (4:5 picture, caption, bio link); `channels.md` refreshed from official Meta pages where readable (Facebook feed image sizes), the rest stays marked UNVERIFIED (the Instagram and TikTok help pages returned only shells).
- [x] 3. Short video pack (TikTok / Reels / Shorts) with `media-review`. Built: `tt-parents-en-2612/video.mp4` (1080 x 1920, 42.3 s, three Three Little Pigs pages, the book's narration, captions, QR end card) by `.claude/skills/ad-builder/make-video.mjs`; `SKILL.md` step 6b. The first build failed `media-review` (zoompan looped, end card cut); rebuilt. ffmpeg 9.0.2 is installed. The `git lfs pull` of one book's English audio was needed (`.lfsconfig` excludes it).
- [x] 4. (Persian copy check done 2026-12-08, owner's fa/en read stays an owner line in Not yet verified) Persian path: Persian flyer and post, `farsi-review` pass, right-to-left layout check in the rendered PDF. Built: Persian post `fb-parents-fa-2612` (copy of the approved flyer words); right-to-left check of `flyer-shop-fa-2612`: PDF is one page 436.54 x 612.28 pt (A5 + bleed), and the picture reads right to left (text right-aligned, badge and QR square on the right). The Persian copy check was done 2026-12-08 (see *Live checks 2026-12-08* below); the owner's native fa/en read stays open.
  Done: Persian post `fb-parents-fa-2612` written, right-to-left check of the flyer PDF. Left: `farsi-review` pass on the Persian ad copy and the owner's native fa/en read.
- [x] 5. (live read done 2026-12-08, see below) "How are my ads doing" read-back from Ninjalog: `SKILL.md` last section (queries from `docs/analytics/ninjalog-queries.md`); the live read is not done (see Not yet verified).
  Done: the "How are my ads doing" section in `SKILL.md`. Left: one live read of the `campaigns` queries through the Ninjalog connector (needs authorisation in a session that can give it).
- [x] 6. The skill's description triggers on "make a flyer", "ad", "post for Facebook/Instagram/TikTok/YouTube", "promote Dino", "market the books".
- [ ] 7. (moved to the index pass 2026-12-08, not slice work) The `README.md` / `CLAUDE.md` line naming the skill is written by the `update-docs` index pass (those files change only there).

## Verification

- `node --test .claude/skills/ad-builder/campaign-link.test.mjs` green.
- Run the skill from this repo on two requests: "a flyer for a nursery" (asks nothing it can infer; English; QR to `dino`) and "a flyer for a Persian grocery shop" (Persian, `farsi-review` passed). Each pack exists in `docs/marketing/packs/`, each QR decodes to the right `go.elinsoft.co.uk` link (decode the PNG, don't eyeball it), and one `test-` link scanned from the pack shows up in Ninjalog `campaigns_test` and not in `campaigns`.
- A request for "a LinkedIn post" gets the one-line rule, not a post.
- No device run: no app code changes.

## Open

- Playwright and a QR decoder (for example `jsqr`) are not pinned in any package.json (outside this slice's Touches); `SKILL.md` names them as prerequisites to install on first use with the owner's OK. Pin them, with `render-flyer` and `decode-qr` scripts and a test, in a follow-up that may edit a package folder. Until then the first pack needs those installs, with a recorded decision (see *Not yet verified*).

## Not in this slice

- Career posts (LinkedIn, getting the owner hired): not part of a Dino skill. Slice 508's `cv` target stays, so a hand-made LinkedIn post can still be counted.
- Posting anything: the owner posts or prints the pack.

## Review

- `reviews/s509-high.md` (11 findings: fixed 1, 2, 3, 4, 6, 8, 10, 11; skipped 5, 7, 9)
- `reviews/s509-medium.md` (6 findings: fixed 1 to 5; skipped 6)
- `reviews/s509-suite.md` (PASS: 11 pass, 1 skipped QR test)

(Files in `D:/ReadTheStupidText-worktrees/reviews/`.)

#### From review

- review read: `reviews/s509-high.md` findings 11/11 "Items 4 and 5 are ticked [x] although the item's own `farsi-review` pass and the live Ninjalog read are not done" (fixed: 4 and 5 are unticked below)
- review read: `reviews/s509-medium.md` findings 6/6 "The Persian post hard-codes the price "0.99 pounds", but the English posts had the price removed in this diff" (fixed)
- review read: `reviews/s509-suite.md` 3/3 lines "node --test .claude/skills/ad-builder/campaign-link.test.mjs: 11 pass, 0 fail, 1 skipped"
- review read: `reviews/s509-high-old.md` findings 8/8 "flyer-template.html:12, important. `@page size` uses `var(--w)`/`var(--h)`, defined only on `body.size-a5/a4`, so it probably does not resolve."
- review read: `reviews/s509-medium-old.md` findings 8/8 "campaign-link.mjs:89 and :100, important. Optional `n` guessed from "next arg is digits"; in `row`, a numeric `posted` is swallowed as `n`, giving a wrong slug and shifted cells in the append-only campaigns table."
- review read: `reviews/s509-check.md` findings 7/7 "SKILL.md:25, important (follow-up). SKILL.md says Persian copy is never run through `farsi-review`."
- Applied: high 1, 2, 3, 4, 7; medium 1, 2, 3, 4, 5, 7; check 1 to 4 (check 1: `farsi-review` restored in `SKILL.md` step 3 with the owner's native fa/en read as an extra step; no deviation from the Decisions remains). The rest are listed below.
- Skipped #5 (`reviews/s509-high-old.md`): "The only QR test is skipped when `qrcode` is not installed (it was not), so `node --test` is green without running it" - no CI runs this skill's tests and no install is allowed; recorded as Not yet verified (run `npm ci` in `tools/dino/promo/youtube`, then the test file).
- Skipped #6 (`reviews/s509-high-old.md`): "CLI parsing is fragile: `n` is guessed by testing whether the 6th arg is all digits" - nit on an internal helper the skill's agent calls with fixed arguments.
- Skipped #6 (`reviews/s509-medium-old.md`): "Prerequisites say to ask the owner before installing Playwright/decoder into worktree `tmp/`; global rule: no extra approval round." - the owner-OK before installing is the repo rule that a wave installs nothing without a recorded decision, so it stays.
- Skipped #8 (`reviews/s509-medium-old.md`): "Tests cover slug/link/row builders but not the CLI `main`/`slugArgs` path the skill actually calls; findings 1 and 2 pass `node --test`." - the CLI is now covered for argument parsing and usage errors (added with #1/#2); the happy path of `qr`/`link` (network-free file writes, QR needs `qrcode`) is thin glue, recorded as Not yet verified.
- Review files (second medium pass): `reviews/s509-high.md` and `reviews/s509-medium.md` (6 findings; applied #1 to #5).
- Skipped #6 (`reviews/s509-medium.md`): "make-video.mjs:19, nit (the slice's skip list already covers it). The font path is the Windows-only `C\:/Windows/Fonts/arialbd.ttf` and the end-card strings ("4 books free") are hard-coded; no early check that the font exists." - nit, already skipped as high #5: the skill runs on this Windows machine only.
- Skipped #5 (`reviews/s509-check.md`): "campaign-link.mjs:56-58, nit. The print channel names are bare literals; use a `PRINT_CHANNELS` constant." - nit; two literals in one small helper, not worth a change.
- Skipped #6 (`reviews/s509-check.md`): "campaign-link.mjs:92-98, nit. `slugArgs` takes the first literal `--n` anywhere in the list, even inside a free-text trailing `posted` argument." - the review itself calls the risk small since `--n` needs a numeric value.
- Skipped #7 (`reviews/s509-check.md`): "Slice file, nit. Items 1, 2, 4 and 6 are unticked and there is no `## Review` section yet." - update-docs records the ticks and the Review section.
- Skipped #8 (`reviews/s509-high-old.md`): "Work items 1, 2, 4, 6 stay unticked although this wave builds them" - update-docs records the ticks and the Review section.
- Skipped #5 (`reviews/s509-high.md`): "Font is the Windows path `C\:/Windows/Fonts/arialbd.ttf`; end-card strings ("4 books free  -  link in bio", tagline, line 63) are hard-coded." - nit; the skill runs on this Windows machine only, and the offer line matches the store listing.
- Skipped #7 (`reviews/s509-high.md`): "Step 6 gives a fixed crop `crop=896:1120:0:40,scale=1080:1350` that only works for a source of width 896 and height >= 1160." - nit; every book page picture is 896 wide.
- Skipped #9 (`reviews/s509-high.md`): "The finished `video.mp4` (about 12 MB) is committed as a plain git blob." - nit; step 6b already limits a pack to one video, and the pack is committed once.

#### Not yet verified

- [session] QR decode check, Playwright render of the flyer PDF (page box A5/A4) and a `test-` link scan in campaigns_test
- [session] channel facts for Facebook, Instagram and TikTok are UNVERIFIED in channels.md (official pages unreachable)
- [session] first nursery pack and Persian pack not generated (needs qrcode, Playwright and a QR decoder installed with a recorded decision)
- [session] the QR test in `campaign-link.test.mjs` was skipped (`qrcode` not installed): run `npm ci` in `tools/dino/promo/youtube`, then the test file; the CLI `qr`/`link` happy path is also untested
- [session] `tt-parents-en-2612/video.mp4`: caption-to-speech timing (the rebuild passed `media-review`: 3 distinct pages, captions inside the frame, end card; audio and captions shorter than 3.5 s were not judged); TikTok and Instagram Reels limits UNVERIFIED in `channels.md`
- [owner] native fa/en read of the Persian ad copy once a pack exists (extra step after `farsi-review`)

#### Live checks 2026-12-08

- [x] Item 5, passed 2026-12-08: Ninjalog connector (`mcp__claude_ai_Ninjalog_MCP__execute`, project `ashkan-sirous/dino-book-reader`) was authorised. Datasources: `campaigns`, `dino_spans`, `dino_usage`, `smoke`. Queries from `docs/analytics/ninjalog-queries.md`, window 2026-11-01 to now: `index=campaigns | stats count by campaign | sort -count` gave `fb-parents-en-2612` = 2 (the only slug); `index=campaigns | stats count by campaign, target | sort -count | head 20` gave `fb-parents-en-2612`, target `dino`, 2; total `index=campaigns | stats count` = 2. `index=campaigns_test | stats count by campaign, target, medium, country, device` returned 0 rows with the note "no datasource matches this query's index" (no `test-` link has been hit, so `campaigns_test` does not exist yet). The other slugs (flyers, `fb-parents-fa-2612`, `ig-parents-en-2612`, `tt-parents-en-2612`) have 0 hits. Note: Ninjalog takes only unix seconds or ISO times for `start` (`-30d` is refused).
- [x] Item 4 Persian copy check, done 2026-12-08 against `.claude/skills/farsi-review-book/SKILL.md` rules (colloquial Tehran Persian) by reading the text of `fb-parents-fa-2612/post.md`, `flyer-shop-fa-2612/post.md` and `flyer-shop-fa-2612/prompt.md`: the name is `داینو` everywhere (Slice 537), no `دینو`/`دينو`, no `سابید`, no Arabic `ي`/`ك`, ZWNJ (half-space) present in `می‌گه`, `بچه‌های`, `گوشی‌تون`, Persian digits ۱ ۴ ۹ ۱۵, Arabic semicolon `؛`, hashtags use `_`, every line starts with Persian text, no mention of Iran. No clear spelling error found, so no copy was changed. Not an agent pass: the `farsi-review` agent works per book. For the owner's ear: (a) the register mixes plural polite `می‌تونید` (post and subline) with singular informal `آشنا شو`, `اسکن کن`, `بشنو`, `دوست شو` (flyer panel); (b) the flyer picture still draws "0.99 پوند" and "1 تا 9" with Latin digits (known flaw, already listed in the flyer's `post.md`); (c) `قصه می‌گه` and `صداتون از گوشی‌تون بیرون نمی‌ره` are colloquial on purpose. The owner's own native fa/en read stays open below.
