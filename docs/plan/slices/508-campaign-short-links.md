### Slice 508 — Campaign short links: count every ad scan and click, then show them in a Ninjalog "Campaigns" dashboard
**Product:** Dino

*In progress (wave 2026-12-06), draft PR.* Plan-cleanup check 2026-12-05: keep open, nothing built (no campaign file on origin/main, no `go.elinsoft` in `worker/` or `wrangler.jsonc`; only plan PR 1558 touched it). All 7 items are its own work; no outside wait (Slice 509 starts after this, not the reverse).

**Touches:** `worker/campaign-links.ts` (new), `worker/campaign-links.test.mjs` (new), `worker/index.ts`, `worker/ninjalog.ts`, `worker/check-configs.mjs`, `wrangler.jsonc`, `wrangler.workers-dev.jsonc`, `docs/analytics/ninjalog-dashboards/campaigns.json` (new), `docs/analytics/ninjalog-queries.md`, `docs/marketing/` (new), `docs/marketing/campaigns.md` (new), `docs/DEPLOYING.md`, `worker/CLAUDE.md`, worker test script list and `Env` type, `docs/plan/slices/508-campaign-short-links.md`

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

- [ ] 1. Smallest end-to-end: `campaign-links.ts` with the target table, slug parse, robot test and redirect; wired in `worker/index.ts` by host (`go.elinsoft.co.uk`), before the Dino and RTST site routing; unit tests in `campaign-links.test.mjs` (each target's redirect URL and query, slug split, `other`, `test-`, every robot UA, `HEAD`, `?q=1`).
- [ ] 2. Custom domain `go.elinsoft.co.uk` in `wrangler.jsonc` and `wrangler.workers-dev.jsonc` (kept in sync; `npm run typecheck` checks it), `check-configs.mjs` knows the new host. Query context7 (wrangler `routes`/`custom_domain`, `run_worker_first`) first: every path on the new host must reach the Worker, never the `site/` assets; pick the narrowest setting that does this and say which in the slice.
- [ ] 3. Ninjalog post to index `campaigns` / `campaigns_test` (reuse the client in `worker/ninjalog.ts`; add a small exported function, don't fork the HTTP code).
- [ ] 4. `docs/marketing/campaigns.md` with the header and the `test-` row.
- [ ] 5. `campaigns.json` dashboard plus its queries in `ninjalog-queries.md`; make it live in Ninjalog (Ninjalog connector `execute`, or the method Slices 429/430 used).
- [ ] 6. `docs/DEPLOYING.md`: the new custom domain and how to add a target.
- [ ] 7. Privacy: the counter keeps no personal data (no IP, no cookie); say so in one line in the slice and check that `PRIVACY.md` / `site/privacy.html` need no change (they cover the app; the link counter is a web visit). The Dino privacy page on elinsoft.co.uk is elinsoft-site Slice 6's.

## Verification

- `npm ci && npm run typecheck` and the worker tests green.
- After the Workers Builds deploy of the merge (never a shell deploy): `curl -sI https://go.elinsoft.co.uk/dino/test-check-en-2612` answers 302 with the utm `Location`; the same for `play`, `ios`, `windows`, `books`, `cv`; `curl -sI -A "facebookexternalhit/1.1" ...` also 302.
- Live data: the `test-` hits appear in Ninjalog index `campaigns_test` with the split fields, and **none** in `campaigns`; the robot hit appears in neither (query through the Ninjalog connector, quote the rows in the slice).
- The `Campaigns` dashboard exists in Ninjalog (read it back) and its queries run without error on `campaigns`.
- No device run: no app code changes.

## Not in this slice

- Reading the install source inside the apps (Play Install Referrer, iOS): would need Android and iOS work in the same slice; the stores' own campaign reports cover installs for now (owner accepted, 2026-12-05).
- Making the ads (Slice 509, the `ad-builder` skill in this repo) and the landing page passing the campaign to its store buttons (elinsoft-site Slice 6).
