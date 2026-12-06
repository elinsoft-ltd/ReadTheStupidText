### Slice 508 — Campaign short links: count every ad scan and click, then show them in a Ninjalog "Campaigns" dashboard
**Product:** Dino

*Built (merged 2026-12-06, PR #1576, 665b60eae; not live until the driver's batched release, since every merge that night used a [skip ci] subject); worker tests, typecheck and dashboard tests green, live checks and the dashboard upload not yet run (see Not yet verified).* All 7 items are its own work; no outside wait (Slice 509 starts after this, not the reverse).

**Touches:** `worker/campaign-links.ts` (new), `worker/campaign-links.test.mjs` (new), `worker/index.ts`, `worker/ninjalog.ts`, `worker/check-configs.mjs`, `wrangler.jsonc`, `wrangler.workers-dev.jsonc`, `docs/analytics/ninjalog-dashboards/campaigns.json` (new), `docs/analytics/ninjalog-queries.md`, `docs/marketing/` (new), `docs/marketing/campaigns.md` (new), `docs/DEPLOYING.md`, `worker/CLAUDE.md`, `tools/dino/ninjalog-dashboards.mjs` (allow-list line for the hand-written `campaigns.json`), worker test script list and `Env` type, `docs/plan/slices/508-campaign-short-links.md`

## Why

The owner is starting to market Dino Reader and the Dino books (Facebook, TikTok, YouTube, Instagram, printed flyers for nurseries and community shops) and themselves for a job (LinkedIn only). Each ad must be measurable: which flyer, post or channel brought people. Today nothing records where a visitor came from (checked 2026-12-05: no `utm_`/campaign reading in `site/`, `worker/` or the apps; store links are bare). The ads themselves are made by the new ClaudeSkills `ad-builder` skill (ClaudeSkills Slice 86); the Dino landing page passing the campaign on to the stores is elinsoft-site Slice 6.

## Decisions (owner, 2026-12-05, RefineScope in the ad-builder planning session)

1. **One short link per ad**, counted on the server, then redirected. Flyers carry it only as a QR code (no printed tracking text); web posts carry it as the link.
2. **Link host `go.elinsoft.co.uk`** (decided by the planning session on the owner's "suggestion is ok"): a new custom domain on this Worker, beside `dino.elinsoft.co.uk`. Neutral host, so LinkedIn (career) links and Dino links share one counter. `dinoreader.sirous.uk` is not used for anything new (owner: "dinoreader.sirous.uk is no good. I moved on to elinsoft.co.uk").
3. **Link shape** `https://go.elinsoft.co.uk/<target>/<campaign>`. No per-ad deploy: the Worker has a fixed list of targets and accepts any campaign that matches the slug pattern.
   - Targets: `dino` -> `https://elinsoft.co.uk/dino` (the Dino page since Slice 501), `play` -> Google Play, `ios` -> App Store, `windows` -> Microsoft Store, `books` -> the books (paperbacks on Amazon) section of `https://elinsoft.co.uk/dino` (read its anchor id from elinsoft-site `src/pages/dino.astro`), `cv` -> `https://ashkan.sirous.uk`. Exact URLs live in one constant table in `campaign-links.ts`; each target says whether it is `product` or `career`.
   - Campaign slug: `<channel>-<audience>-<lang>-<yymm>[-<n>]`, lower-case `a-z0-9`, e.g. `flyer-nursery-en-2612`, `fb-persianparents-fa-2612-2`, `linkedin-recruiters-en-2612`. The Worker splits it into `channel`, `audience`, `lang`, `month`, `n`; a slug that does not match is still redirected and counted with `campaign=other`.
   - Redirect status 302 (never cached as permanent, so a target can change later).
   - Pass-through: `dino` and `books` get `?utm_source=<channel>&utm_medium=<qr|link>&utm_campaign=<slug>` (the Elinsoft site's Google Analytics reads these with consent, and elinsoft-site Slice 6 forwards the campaign to the store buttons). `play` gets `&referrer=` with the same utm values URL-encoded (Play Console's acquisition report reads it). `ios` gets Apple's campaign link form `https://apps.apple.com/app/apple-store/id6825053435?pt=<provider token>&ct=<slug>&mt=8`. The builder reads the provider token in App Store Connect's campaign link generator (Analytics > Acquisition) through the API or the owner's account; if it cannot, it ships `ct=` without `pt=` and records the gap in *Outstanding work* instead of blocking. `cv` gets the utm query only.
   - `qr` vs `link`: QR codes add `?q=1` to the short link; the Worker removes it and sets `medium=qr`.
4. **What is counted, and where.** One Ninjalog event per real hit, index `campaigns` (fields: `campaign`, `channel`, `audience`, `lang`, `month`, `n`, `target`, `purpose` (`product`|`career`), `medium`, `country` (from `request.cf.country`), `device` (`mobile`|`desktop`|`other`, from the user agent, nothing finer)). No IP, no cookie, no user-agent string stored. Uses the existing Ninjalog switch and token (`NINJALOG_ENABLED`, `worker/ninjalog.ts`), posted after the answer (`ctx.waitUntil`), 3 s timeout, never throws, like the Slice 419 tee. No Analytics Engine dataset for now (the owner asked for the panel in Ninjalog).
5. **Production users only** (`~/.claude/CLAUDE.md`, *Analytics count only real production users*):
   - Link-preview robots are redirected but never counted: Facebook (`facebookexternalhit`, `Facebot`), `LinkedInBot`, `Twitterbot`, `Slackbot`, `WhatsApp`, `TelegramBot`, `Discordbot`, `Googlebot`, `bingbot`, TikTok and Instagram preview agents, and any UA with `bot`/`crawler`/`spider`/`preview`, plus `HEAD` requests.
   - Only the production host `go.elinsoft.co.uk` counts; workers.dev and local runs never post.
   - A campaign starting `test-` is a test link: redirected, and written to the separate index `campaigns_test`, never to `campaigns` (so live checks prove the pipe without counting as an ad).
6. **The campaign list** lives in `docs/marketing/campaigns.md` (one row per ad: slug, short link, target, purpose, channel, audience, language, where it was posted or handed out, date, the pack folder). The `ad-builder` skill appends rows; this slice creates the file with the header and one `test-` row.
7. **Dashboard** `docs/analytics/ninjalog-dashboards/campaigns.json`, made live in Ninjalog the way Slices 429 and 430 made theirs: hits per day by campaign; totals by channel, by audience, by language, by purpose; QR vs link; top campaigns this month; country. The career (LinkedIn) rows are one filter value (`purpose=career`), so one dashboard covers both.

## Work

- [x] 1. Smallest end-to-end: `campaign-links.ts` with the target table, slug parse, robot test and redirect; wired in `worker/index.ts` by host (`go.elinsoft.co.uk`), before the Dino and RTST site routing; unit tests in `campaign-links.test.mjs` (each target's redirect URL and query, slug split, `other`, `test-`, every robot UA, `HEAD`, `?q=1`).
- [x] 2. Custom domain `go.elinsoft.co.uk` in `wrangler.jsonc` and `wrangler.workers-dev.jsonc` (kept in sync; `npm run typecheck` checks it), `check-configs.mjs` knows the new host. Query context7 (wrangler `routes`/`custom_domain`, `run_worker_first`) first: every path on the new host must reach the Worker, never the `site/` assets; pick the narrowest setting that does this and say which in the slice.
- [x] 3. Ninjalog post to index `campaigns` / `campaigns_test` (reuse the client in `worker/ninjalog.ts`; add a small exported function, don't fork the HTTP code).
- [x] 4. `docs/marketing/campaigns.md` with the header and the `test-` row.
- [~] 5. (file and queries written; live step is under *Not yet verified*) `campaigns.json` dashboard plus its queries in `ninjalog-queries.md`; make it live in Ninjalog (Ninjalog connector `execute`, or the method Slices 429/430 used).
- [x] 6. `docs/DEPLOYING.md`: the new custom domain and how to add a target.
- [x] 7. Privacy: the counter keeps no personal data (no IP, no cookie); say so in one line in the slice and check that `PRIVACY.md` / `site/privacy.html` need no change (they cover the app; the link counter is a web visit). The Dino privacy page on elinsoft.co.uk is elinsoft-site Slice 6's.
  - Privacy line: the counter stores only campaign, channel, audience, language, month, target, purpose, medium, country and a mobile/desktop/other bucket per hit; no IP, no cookie, no user-agent string. `PRIVACY.md` and `site/privacy.html` cover the apps, so no change.

## Built (2026-12-06)

- `worker/campaign-links.ts` (targets table, slug parse, robot and device tests, redirect builder, handler), wired first in `serveAsset` by host; `ninjalog.ts` gains `postDocumentToIndex` (same HTTP code as the Dino counts, index passed in the document's `#index`).
- Custom domain `go.elinsoft.co.uk` in `wrangler.jsonc` only (`wrangler.workers-dev.jsonc` keeps no routes by design; workers.dev never counts). **`run_worker_first` setting chosen: none added.** Cloudflare invokes the Worker for every request that matches no file in `site/` (context7, Workers static assets "Worker script"), and a slug (`a-z0-9-`) never equals a file name in `site/` (all carry an extension or are folders); `/`, `/index.html`, `/privacy*` already run first and the handler answers the host before any site rule. `check-configs.mjs` requires the custom domain. So "every path reaches the Worker" holds for every path that is not a file in `site/`; files such as `/dino/icon.png` or `/img/*` are still served by the assets layer on this host (no host check, no security headers, never counted), which is accepted.
- Windows target: bare Microsoft Store URL, no campaign parameter (the decision lists none). `books` anchors to `#paper-h`, the Paperbacks heading id in elinsoft-site `src/pages/dino.astro` (the section has no id of its own). No user agent counts as a robot. An unknown target or the host root answers 404 and is not counted; `/<target>` alone is redirected and counted as `other`.
- Tests: `worker/campaign-links.test.mjs` (25 after review fixes). Worker suite 788 pass, `npm run typecheck` clean, `tools/dino/ninjalog-dashboards.test.mjs` 9 pass (`reviews/s508-suite.md`).

*Changed while building (from review):* scripts and headless browsers are not counted as visitors; the `test-` check is case- and encoding-insensitive; a `test-` plus a real slug now keeps its parsed fields; `bytedance` is not a robot token (real TikTok ad clicks count); the robot `bot` pattern is `(?<!cu)bot` so Cubot phones count while camel-case crawlers are still dropped; the `wrangler.jsonc` and slice wording no longer claims every path on the host reaches the Worker (files in `site/` bypass it).

## Not yet verified

- [agent-later] Ninjalog dashboard live: upload `docs/analytics/ninjalog-dashboards/campaigns.json` through the Ninjalog connector's `execute` (the way Slices 429/430 did, `NINJALOG_MCP_TOKEN` from `D:\secrets\dinoreader\secrets.env`), run every widget query on `campaigns` once to prove the syntax (none could be run here: no Ninjalog connector in the build session), read the dashboard back.
- [agent-later] After the Workers Builds deploy of the merge: the curl and Ninjalog checks of *Verification* (302 per target, robot 302, `campaigns_test` rows with the split fields, none in `campaigns`). Needs the Ninjalog connector for the row check.
- [owner] iOS provider token: `APPLE_PROVIDER_TOKEN` in `worker/campaign-links.ts` is empty, so `ios` links carry `ct=` without `pt=` until it is filled (see the **You:** line under *Outstanding work*).

## Outstanding work

- Apple `pt=` provider token: not readable here (App Store Connect's campaign link generator needs the owner's signed-in account; no API endpoint). `ios` ships `ct=` only; set `APPLE_PROVIDER_TOKEN` in `worker/campaign-links.ts` when read. 
- **You:** Copy the App Store `pt=` provider token | App Store Connect, [Analytics > Acquisition > campaign link generator](https://appstoreconnect.apple.com/analytics/), copy the `pt=` value of the Dino Reader link and tell the session, which sets `APPLE_PROVIDER_TOKEN` in `worker/campaign-links.ts`.
- Follow-up: the dashboard's "Top campaigns this month" table uses a rolling `30d` range (month-to-date is not an option of the first dashboard) and counts `campaign=other` rows; retitle or filter `campaign!=other` once real data shows how noisy `other` is.

## Verification

- `npm ci && npm run typecheck` and the worker tests green.
- After the Workers Builds deploy of the merge (never a shell deploy): `curl -sI https://go.elinsoft.co.uk/dino/test-check-en-2612` answers 302 with the utm `Location`; the same for `play`, `ios`, `windows`, `books`, `cv`; `curl -sI -A "facebookexternalhit/1.1" ...` also 302.
- Live data: the `test-` hits appear in Ninjalog index `campaigns_test` with the split fields, and **none** in `campaigns`; the robot hit appears in neither (query through the Ninjalog connector, quote the rows in the slice).
- The `Campaigns` dashboard exists in Ninjalog (read it back) and its queries run without error on `campaigns`.
- No device run: no app code changes.

## Not in this slice

- Reading the install source inside the apps (Play Install Referrer, iOS): would need Android and iOS work in the same slice; the stores' own campaign reports cover installs for now (owner accepted, 2026-12-05).
- Making the ads (Slice 509, the `ad-builder` skill in this repo) and the landing page passing the campaign to its store buttons (elinsoft-site Slice 6).

#### From review

- review read: `reviews/s508-campaign-links-high.md` findings 6/6 "worker/campaign-links.ts:86 (ROBOT_AGENT), important, scripts and headless browsers count as real visitors in `campaigns`." Fixed: 1, 2, 4, 6; the other two are listed below.
- review read: `reviews/s508-campaign-links-medium.md` findings 2/2 "worker/campaign-links.ts:101, important, `bytedance` in the robot list drops real TikTok ad clicks." Both applied.
- review read: `reviews/s508-campaign-links-check.md` findings 6/6 "worker/campaign-links.ts:107, important, narrowed `bot` pattern lets camel-case crawlers count as visits (regression from the Cubot fix)." Fixed: 1 and 6; the other four are listed below.
- review read: `reviews/s508-campaign-links-check2.md` findings 3/3 "The lookbehind exempts "bot" after any "cu", not only the Cubot phone." No blocking findings; all 3 nits skipped below.
- Skipped #1 (`reviews/s508-campaign-links-check2.md`): "The lookbehind exempts "bot" after any "cu", not only the Cubot phone." - harmless: a UA ending "...cu" plus "bot" that is a real robot is not known to exist, and the regex stays simple.
- Skipped #2 (`reviews/s508-campaign-links-check2.md`): "Any other phone or in-app browser whose UA carries "bot"" - dropping UAs such as "Robot..." is wanted: the rule is to undercount rather than count a robot.
- Skipped #3 (`reviews/s508-campaign-links-check2.md`): "The test covers one Cubot UA only." - a `CUBOT_X30` test would be extra coverage of the same regex, no new behaviour.
- Skipped #3 (`reviews/s508-campaign-links-high.md`): "worker/campaign-links.ts:189 (with :183), nit, every unmatched slug counts as a real hit in the production index." - Decision 3 says an unmatched slug is still counted as campaign=other.
- Skipped #5 (`reviews/s508-campaign-links-high.md`): "docs/analytics/ninjalog-dashboards/campaigns.json:83, nit, "Top campaigns this month" uses a rolling 30d range." - a rolling 30 days is an acceptable reading of "this month" for a first dashboard; recorded as a follow-up line in Outstanding work.
- Skipped #2 (`reviews/s508-campaign-links-check.md`): "wrangler.jsonc:17 (worker/campaign-links.ts:94), nit, shared `run_worker_first` paths reach the campaign handler and are counted as `other`." - harmless: counting them as `other` is the intended unmatched-slug behaviour.
- Skipped #3 (`reviews/s508-campaign-links-check.md`): "worker/campaign-links.ts:72, nit, `parseTestCampaign` fills fields by a guess and `campaign` can exceed the 64-char limit." - the test-campaign slug is a convenience format whose field guess is intended, and a longer `campaign` value only affects a test label.
- Skipped #4 (`reviews/s508-campaign-links-check.md`): "worker/campaign-links.ts:98, nit, slug is percent-decoded but the target segment is only lower-cased." - the target segment is a fixed list, so no decoding is needed.
- Skipped #5 (`reviews/s508-campaign-links-check.md`): "worker/campaign-links.ts:207, nit, QR medium detected only by lower-case `q`." - our QR codes never produce an upper-case `?Q=1`.

#### For CLAUDE.md (lifted 2026-12-06; already in `worker/CLAUDE.md` line 13 from the build PR)

- `worker/CLAUDE.md`: `go.elinsoft.co.uk` is handled first in `serveAsset` by `worker/campaign-links.ts`; a new target is a row in its one targets table (plus a `docs/DEPLOYING.md` line). Only that host counts (never workers.dev), robots and `HEAD` are redirected but not counted, and a `test-` campaign goes to index `campaigns_test`. Never store IP, cookie or user-agent. (Slice 508: docs/plan/slices/508-campaign-short-links.md)
