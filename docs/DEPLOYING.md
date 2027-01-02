# Deploying the landing site

`https://readthestupidtext.sirous.uk/` is a Cloudflare Worker (`readthestupidtext`)
that serves the static files in `site/` (Slice 68). The Windows and Android apps are
unaffected: the landing page and the privacy page live here. APKs are not served from here; they stay on GitHub Releases, and `/download` redirects to the platforms section.

| URL | Served from |
| --- | --- |
| `/`, `/index.html` | `site/index.html` |
| `/privacy`, `/privacy.html` | `site/privacy.html` |
| `/download`, `/download/*` | 302 to `/#platforms` (the Play, TestFlight and Store links) |
| anything else | plain 404 |

`/privacy.html` stays a real, non-redirecting URL because the Store listings link it.

## Two hosts, one Worker (Slice 74)

The same Worker also serves `https://dinoreader.sirous.uk/` (a second custom domain in
`wrangler.jsonc`). The `Host` header picks the site: `dinoreader.sirous.uk` serves
`site/dino/`, anything else serves the Read The Stupid Text files above. The host names
are constants (`Host` in `worker/downloads.ts`, routing in `resolveSite`).

**Third host (Slice 467):** `https://dino.elinsoft.co.uk/` is a third custom domain in `wrangler.jsonc` (`elinsoft.co.uk` is already a Cloudflare zone on this account, so the release pipeline creates the DNS record; never a shell deploy) and serves the same Dino site as `dinoreader.sirous.uk`: `DINO_HOSTS`/`isDinoHost` in `worker/download-keys.mjs` are the one list, and `check-configs` fails when either custom domain is missing. The Sonos integration's host. Its Reporting Endpoint is `https://dino.elinsoft.co.uk/sonos/v2` (Sonos portal, an owner step): `POST /sonos/v2/timePlayed` and `/sonos/v2.0/timePlayed` count plays, and `GET`/`HEAD` on `/sonos/v2` or `/sonos/v2.0` (with or without a trailing slash) answer 200 with an empty body for the portal's reachability check.

**Campaign short links (Slice 508):** `https://go.elinsoft.co.uk/<target>/<campaign>` is a fourth custom domain in `wrangler.jsonc` (created by the Workers Builds deploy, like the others; `check-configs` fails when it is missing). `worker/index.ts` answers this host first, before every Dino and RTST rule (for every path that is not a `site/` file), from `worker/campaign-links.ts`: a 302 to the target and one Ninjalog document (index `campaigns`, or `campaigns_test` for a `test-` campaign). No `run_worker_first` entry is added: Cloudflare hands the Worker every request that is not a file in `site/`, and a campaign slug never has a file's name. Files in `site/` (for example `/dino/icon.png`, `/dino/shot-*.webp`, `/img/*`) are still served by the assets layer on this host without the Worker, so they get no host check and no security headers; they are never counted. Nothing to set up beyond the existing `NINJALOG_ENABLED` var and `NINJALOG_TOKEN` secret; without them the links still redirect and count nothing. **To add a target:** add one entry to `TARGETS` in `worker/campaign-links.ts` (url, `product` or `career`, and the style its store reads: `utm`, `play`, `apple` or `bare`), a row to the redirect test in `worker/campaign-links.test.mjs`, and the name to the target list in `docs/marketing/campaigns.md` (in the private marketing repo `D:\DinoMarketing`, Slice 694); a new ad needs no deploy, only a row in that `campaigns.md`. The App Store provider token (`pt=`) is `APPLE_PROVIDER_TOKEN` in the same file (`129596048`, read in App Store Connect 2026-12-06; empty would mean `ct=` only).

| URL on `dinoreader.sirous.uk` | Served from |
| --- | --- |
| `/`, `/index.html` | `site/dino/index.html` |
| `/privacy`, `/privacy.html` | `site/dino/privacy.html` (the Play Console privacy policy URL) |
| `/download`, `/download/*` | 302 to `/#platforms` |
| `/dino/icon.png` | `site/dino/icon.png` (the new Dino icon, made from `src/Dino/Branding/dino-icon-full.png` by `node tools/dino/icon/make-icons.mjs`; Slice 498) |
| `/img/control-panel.webp` (on `readthestupidtext.sirous.uk`) | `site/img/control-panel.webp` (the hero screenshot of the Windows control panel) |
| `/dino/shot-reading.webp` (on `dinoreader.sirous.uk`) | `site/dino/shot-reading.webp` (the hero screenshot of the reading screen) |

**Check it on `workers.dev` first.** There the Dino site is under a `/dino/` prefix:
`https://readthestupidtext.<account-subdomain>.workers.dev/dino/`, `/dino/privacy` and
`/dino/download` (only on `*.workers.dev`; on the real hosts the prefix is not
special). `/dino/download` redirects to `/dino/#platforms`. Locally, `npm run dev` and `curl -H "Host: dinoreader.sirous.uk" localhost:8787/`
shows the Dino pages. Both `wrangler*.jsonc` files list the `/dino/...` paths in
`assets.run_worker_first`; `npm run typecheck` fails if either lacks them.

**Attaching the domain.** `sirous.uk` is already a zone on the account, so the deploy
creates the DNS record. If a record named `dinoreader` already exists, Cloudflare refuses
(error 100117, as in the cut-over below): delete it first. On 2026-10-21 `dinoreader.sirous.uk`
returned NXDOMAIN from 1.1.1.1 and 8.8.8.8, so there is none to remove. The Workers Builds
watch paths already cover `worker/**`, `site/**` and `wrangler.jsonc`.

**After the first deploy** the user pastes `https://elinsoft.co.uk/dino/privacy` into Play
Console (Dino Reader, App content, Privacy policy). Fetch `/` and `/privacy` first and check
the three security headers.

## How it deploys

Until Workers Builds is connected (step 5 of the cut-over below), the site deploys from
the desk with `npm run deploy` (needs `wrangler login`). Once it is connected, Cloudflare
**Workers Builds** runs `npx wrangler deploy` on every push to `main`. There is no GitHub
Actions deploy.

Dashboard settings for Workers Builds (Workers & Pages -> `readthestupidtext` ->
Settings -> Builds):

- Git repository: `ashkansirous/ReadTheStupidText`, production branch `main`.
- Build command: empty. Deploy command: `npx wrangler deploy`. Root directory: `/`. The CRLF check on `site/`
  (`node worker/check-site-eol.mjs`) still runs on every `wrangler deploy`, Workers Builds included, because both
  wrangler configs carry it as `build.command` (Slice 501), followed by `node worker/apply-d1-schema.mjs` (Slice 518): that applies
  `worker/schema/*.sql` to D1 before the deploy, only when the build variable `D1_SCHEMA_GATE=1` is set on a `main` build and the
  Workers Builds token has D1 edit permission; unset the variable to bypass it. A failure blocks the deploy.
- **Build watch paths** (include): `worker/**`, `site/**`, `wrangler.jsonc`,
  `package.json`, `package-lock.json`. A push that only touches `src/**` or the
  other docs does not trigger a build.

Local commands: `npm install`, `npm run dev` (local preview), `npm run typecheck`,
`npm run types` (regenerate `worker-configuration.d.ts` after editing `wrangler.jsonc`;
the file is generated but committed so typecheck works without a Cloudflare login),
`npm run deploy` (deploy with the real config), `npm run deploy:workers-dev` (deploy
without the custom domain, see below).

Every response the Worker returns carries `X-Content-Type-Options: nosniff`,
`Referrer-Policy: strict-origin-when-cross-origin` and `X-Frame-Options: DENY`. The
Worker runs for the paths in `assets.run_worker_first` (`/`, `/index.html`, `/privacy`,
`/privacy/`, `/privacy.html`, `/download`, `/download/*`), which are every page that exists. Unlisted paths such as
`/nope` are answered by the assets layer as a plain 404 without those headers; that does
not matter because a 404 carries no content.

## The downloads bucket

The private R2 bucket `readthestupidtext-downloads` (binding `DOWNLOADS`) holds the Dino story
store, the remote config files and the usage-count flag (`worker/stories.ts`, `appconfig.ts`,
`events.ts`; key layout in `worker/download-keys.mjs`). It is no longer written with APKs: CI does not copy
them and the Worker answers `/download` and
`/download/*` with a 302 to `#platforms`. Release APKs are on the GitHub Release. Old `android/` and `dinoreader/android/` APKs and `manifests/android/*.json` remain in the bucket, but nothing serves them. `wrangler deploy`
refuses a binding to a bucket that does not exist, so create it before the deploy that adds the
binding: `npx wrangler r2 bucket create readthestupidtext-downloads` (needs `wrangler login`; leave
public access off). The `publish-store` job in `dino-store.yml` writes to it with the GitHub secrets
`CLOUDFLARE_API_TOKEN` (Account > Workers R2 Storage > Edit) and `CLOUDFLARE_ACCOUNT_ID`.
Tests: `node --test .github/scripts/*.test.mjs` runs in `release-scripts.yml` and
`node --test worker/*.test.mjs` in `site-checks.yml`.

## Two configs

- `wrangler.jsonc`: the real config, with the `readthestupidtext.sirous.uk` and
  `dinoreader.sirous.uk` custom-domain routes.
- `wrangler.workers-dev.jsonc`: the same Worker with **no `routes`**. Deploying it
  (`npm run deploy:workers-dev`) publishes the Worker on `workers.dev` and never touches
  the hostname. Keep the two files identical apart from the route; it exists only for
  the first step of the cut-over. `npm run typecheck` runs `worker/check-configs.mjs`,
  which fails if the two files differ in anything but `routes`.

`workers_dev` is `true` in both, so
`https://readthestupidtext.<account-subdomain>.workers.dev` always answers, even if the
custom domain is misconfigured. Use it to check a deploy.

## Cut-over from GitHub Pages (once, from the desk, before merging)

**Note (verified 2026-10-20):** Cloudflare will **not** attach a Worker custom domain
while the hostname has an externally managed DNS record. `wrangler deploy` (even
non-interactive, despite its `override_existing_dns_record` flag) and the Workers Domains
API both fail with error 100117. So the old CNAME to `ashkansirous.github.io` must be
deleted in the dashboard (DNS → Records) first. The wrangler OAuth login has no DNS
scope, so it can't do that step. Deleting it takes the site offline until the next
deploy attaches the domain, which takes seconds; HTTPS answered within ~10 s.

1. **Deploy without the domain.** On this branch run `npm ci`, then
   `npm run deploy:workers-dev` (= `npx wrangler deploy --config wrangler.workers-dev.jsonc`).
   If the account has no `workers.dev` subdomain yet, wrangler prompts for one: run this
   first deploy in an interactive terminal, or register the subdomain in the dashboard
   first (Workers & Pages -> Account details).
   Verify `https://readthestupidtext.<account-subdomain>.workers.dev`: `/`, `/index.html`,
   `/privacy`, `/privacy.html` return 200 with the security headers; `/nope` returns 404.
2. **Switch the hostname.** Delete the `readthestupidtext` CNAME in the Cloudflare
   dashboard (DNS → Records), then immediately run `npm run deploy` (= the CRLF check +
   `npx wrangler deploy`, real config; wrangler runs the same check again through `build.command`), which attaches the custom domain. Verify
   `https://readthestupidtext.sirous.uk/` and `/privacy.html`: the response has a
   `cf-ray` header and no `server: GitHub.com`, and the bodies are byte-identical to the
   Pages copies. Compare against the committed LF blobs on `origin/main`, **not** the
   working-tree files (on Windows those are CRLF and hash differently):
   ```bash
   curl -s https://readthestupidtext.sirous.uk/ | sha256sum
   git show origin/main:docs/index.html | sha256sum
   curl -s https://readthestupidtext.sirous.uk/privacy.html | sha256sum
   git show origin/main:docs/privacy.html | sha256sum
   ```
   Each pair of hashes must match. Expect a short gap while the TLS certificate is issued.
3. **Disable GitHub Pages** (the hostname already points at the Worker, so nothing
   visible changes). Do this *before* the merge, otherwise deleting `docs/.nojekyll` and
   `docs/index.html` on `main` triggers a junk Jekyll build:
   `gh api -X DELETE repos/ashkansirous/ReadTheStupidText/pages`
4. **Merge the Slice 68 PR.** It removes `docs/index.html`, `docs/privacy.html`,
   `docs/CNAME` and `docs/.nojekyll`.
5. **Connect Workers Builds** (settings above) for future deploys. From then on a push to
   `main` that touches the watch paths deploys the site.

## Rollback (in this order)

0. **Stop CI from re-attaching the domain**, before touching DNS. Workers Builds runs
   `wrangler deploy` on every push and would re-take the hostname. Either disconnect it
   (dashboard: Workers & Pages -> `readthestupidtext` -> Settings -> Builds ->
   Disconnect) or first commit and merge the removal of the `routes` entry from
   `wrangler.jsonc` (the config check ignores `routes`, so the two files stay valid).
1. **Detach the custom domain from the Worker.** (Dino Reader's `dinoreader.sirous.uk` is
   detached the same way, independently.) Dashboard: Workers & Pages ->
   `readthestupidtext` -> Settings -> Domains & Routes -> the `readthestupidtext.sirous.uk`
   custom domain -> Remove. Deleting the `routes` entry and redeploying is **not**
   enough: wrangler warns that previously deployed routes "have not been deleted" and
   leaves them, so the domain must be detached explicitly. Via the API instead: list with
   `GET /accounts/<account-id>/workers/domains?hostname=readthestupidtext.sirous.uk`, then
   `DELETE /accounts/<account-id>/workers/domains/<domain-id>`. Removing it also removes
   the DNS record Cloudflare created for it.
2. **Re-add the DNS-only CNAME** in the `sirous.uk` zone: name `readthestupidtext`,
   target `ashkansirous.github.io`, proxy status **DNS only** (grey cloud).
3. **Restore the Pages files** from the commit before the Slice 68 merge (replace
   `<merge-sha>` with the merge commit of the Slice 68 PR):
   ```bash
   git checkout <merge-sha>^ -- docs/index.html docs/privacy.html docs/CNAME docs/.nojekyll
   git commit -m "revert: restore GitHub Pages site"
   ```
   Open it as a PR against `main` as usual.
4. **Re-enable Pages** from `main:/docs` with the custom domain:
   ```bash
   gh api -X POST repos/ashkansirous/ReadTheStupidText/pages      -f "source[branch]=main" -f "source[path]=/docs"
   gh api -X PUT repos/ashkansirous/ReadTheStupidText/pages      -f cname=readthestupidtext.sirous.uk
   ```
   Step 4 needs the restored files on `main`, so merge the PR from step 3 first; wait for
   the certificate, then re-enable "Enforce HTTPS" in repo Settings -> Pages.

## The Dino usage dashboard: D1 database and secret (Slice 287)

`/stats` (public, no sign-in) reads the D1 table `daily_stats`, which the hourly cron (`worker/stats-rollup.ts`,
`triggers.crons` in both wrangler configs) fills from Analytics Engine. With no
`STATS` binding the page's API answers 503 `data_unavailable` and the cron logs `stats rollup skipped` and returns.

**Done 2026-11-08** (PR #950): database `dino-stats` (id `e7fe3a48-af07-4331-ab1c-15882b802599`) created and its schema
applied, secret `CF_ANALYTICS_READ_TOKEN` set, the `STATS` binding and the `ANALYTICS_ACCOUNT_ID` var are in both configs,
and the Worker is deployed. The steps below are only for rebuilding it (a new account or a deleted database). Keep the
account id as the var; don't also set it as a secret (a secret and a var with one name clash). Setup,
once, from the desk (`wrangler login` needs `d1 (write)` and `workers_scripts (write)`):

1. `npx wrangler d1 create dino-stats` (prints the `database_id`).
2. `npx wrangler d1 execute dino-stats --remote --file worker/schema/stats.sql`
3. Add this block to **both** `wrangler.jsonc` and `wrangler.workers-dev.jsonc` (the same text in each; `check-configs` fails otherwise), next to `r2_buckets`, with the real id:
   `"d1_databases": [{ "binding": "STATS", "database_name": "dino-stats", "database_id": "<id from step 1>" }],`
4. `npx wrangler secret put CF_ANALYTICS_READ_TOKEN` (the read-only Analytics Engine token, `D:\secrets`, `manage-secrets`).
5. The account id: add `"ANALYTICS_ACCOUNT_ID": "<account id>"` to `vars` in both configs (the id is not secret).
6. Deploy (`npm run deploy`, or merge: Workers Builds). The first cron run (minute 7 of the hour) backfills every day Analytics Engine still holds; wait for it (`wrangler dev --test-scheduled` runs against a local, empty D1 with no token, so it does not fill the live table).
7. Check: `https://dinoreader.sirous.uk/api/stats?from=2026-11-01&to=2026-11-08` answers 200 with `updatedAt` set, and `/stats` shows the page.

### The "Staying with you" table (Slice 500)

`worker/schema/stats.sql` gained a new table, `retention_stats` (a new table, not new columns on `daily_stats`, so there is no `ALTER`). Apply it **before the merge deploys the Worker** (safe to run twice; `wrangler login` needs `d1 (write)`):

`npx wrangler d1 execute dino-stats --remote --file worker/schema/stats.sql`

`retention_stats` is **not backfilled**: the step above that backfills every day Analytics Engine holds covers `daily_stats` only. The retention rows are written for the days each hourly run covers (today, yesterday and any day the daily rollup has not finished yet), so "Staying with you" history starts at the first run after the deploy and grows by a day each day.

Until it exists the hourly rollup logs `stats retention rollup failed` (the daily rollup is not affected), and the stats page leaves out the "Staying with you" view. Check after the first hourly run (minute 7): `npx wrangler d1 execute dino-stats --remote --command "SELECT COUNT(*) FROM retention_stats"` is above 0.

## The Sonos home link (Slice 438)

**"Sonos needs Plus" and the reconnect limit (Slice 771 B):** two plain vars in both wrangler files, changed only by a pull request: `SONOS_NEEDS_PLUS` (`"true"` turns the rule on; the committed value is `"true"` since 2027-01-02, Slice 771 D4; with `"false"` every answer is as before the rule) and `SONOS_RELINK_MONTHS` (whole calendar months from a home's last Connect to its reconnect, default 3; shorten it for a device test, never leave a test value in `main`). They need no database column and no hand-run database step: the date is the row's `created_at`, which a Connect by the app now sets again. The Connect answer carries `nextReconnectAt` always and `planEndsAt` only when the store gave a plan end.

Every Sonos home links once through the Dino app (`worker/sonos-link.ts`); the homes live in the `STATS` D1 database, tables `sonos_homes` and `sonos_pending_links`
(`worker/schema/sonos-homes.sql`, applied by hand like `stats.sql`). With no `STATS` binding, or while the tables are missing, every Sonos call faults (`Server.ServiceUnavailable`): the service
fails closed. In this order, once:

1. **Before the merge deploys the Worker:** run `npx wrangler d1 execute dino-stats --remote --file worker/schema/sonos-homes.sql` (safe to run twice; `wrangler login` needs `d1 (write)`).
2. Merge (Workers Builds deploys). From then on the anonymous Slice 283 calls (no login token) fault with `Client.AuthTokenExpired`, so the sandbox integration must be switched at once.
3. In the Sonos developer portal, set the sandbox integration's Authentication Method to **OAuth** (the portal has no option named AppLink) with the Redirect `https://dino.elinsoft.co.uk/dino/sonos-link.html`, SMAPI endpoint `https://dino.elinsoft.co.uk/sonos`, then Service Configuration > Send (the Worker answers `getAppLink` with the Dino link page and the app link; as of 2026-12-18 the Sonos Android app still opened nothing, see Slice 479 item C2). Then rerun the Sonos Self Test.
4. Ship the Dino app build that carries the Link screen (the app link `dinoreader://sonos-link?code=...` is handled from that build on); a phone without it is sent to its store page.
5. Check from the S21: add the service in the Sonos app, the Dino app opens on the Link screen, Connect, back in Sonos the root shows "Story language: ...".

The page Sonos opens is `https://dinoreader.sirous.uk/dino/sonos-link.html` (a static file; no Worker route and no `run_worker_first` entry). No secret and no new binding are needed.

**The kept logins table `sonos_logins` (Slice 837):** a household signed in with a second Sonos account sends the same household id and no account id, so each link used to replace the other account's login. The replaced login is now kept (hashes only, at most 4 per home) in `sonos_logins`, created by `CREATE TABLE IF NOT EXISTS` in `worker/schema/sonos-homes.sql`. **No hand step and no ALTER:** the deploy applies every `worker/schema/*.sql` before the Worker goes live (`worker/apply-d1-schema.mjs`, build variable `D1_SCHEMA_GATE=1`). A database without the table behaves as before (the newest login alone works; log line `fallback=no-logins-table`). Deleting a home deletes its kept logins.

### The subscription proof column and the spoken message (Slice 439)

A linked home that holds a Dino subscription plays the paid books; the Worker asks the store with the proof the app sent, so the row keeps it in a `proof` column. In this order, once:

1. **Before the merge deploys the Worker, on the database where the Slice 438 tables already exist** (a fresh database gets the column from `worker/schema/sonos-homes.sql`): run both lines, each once (a second run says "duplicate column name", which is fine):
   `npx wrangler d1 execute dino-stats --remote --command "ALTER TABLE sonos_homes ADD COLUMN proof TEXT"` and
   `npx wrangler d1 execute dino-stats --remote --command "ALTER TABLE sonos_pending_links ADD COLUMN proof TEXT"`.
   The Worker reads a home without the column too (the home then has no proof and its paid books play the message, logged as `fallback=no-proof-column`), so a deploy that runs first breaks nothing, but linking a home with a subscription needs the column: apply it first.
   Optional, once: `npx wrangler d1 execute dino-stats --remote --command "CREATE INDEX IF NOT EXISTS sonos_homes_token ON sonos_homes (token_hash)"` (the paid-book media route looks a home up by its token hash; without the index it scans the table).
2. Make the 22 spoken "you need Dino Plus, you can get it in the Dino app" clips, in this order: with `GEMINI_API_KEY` set and ffmpeg on PATH run `python tools/dino/sonos-subscribe/subscribe_clips.py render` (22 Gemini requests; an existing clip is kept, so after a text fix delete that language's file first); listen to a sample; then `... upload` (writes production R2); then read `/sonos/subscribe/en.m4a` back and expect 200 `audio/mp4` (`--dry-run` lists the steps; `--lang <code>` does one). The clips go to R2 as `dinoreader/sonos/subscribe-<language>.m4a` (languages: `en ar da de es fa fi fr hi it ja ko nb nl pl pt ro ru sv tr uk zh`; AAC in an `.m4a`, the apps' narrator voice, text in `SUBSCRIBE_MESSAGES` in `worker/sonos-labels.ts`). A language with no clip in R2 answers 502 `story-unavailable` on the direct URL `/sonos/subscribe/<language>.m4a`; on the media route (`serveSubscribeForMedia`) a home of that language hears the English clip instead (503 only when the English clip is missing too), so upload all 22 and do not rely on silence for a missing one.
3. Homes linked before this slice have no proof: their paid books play the message until the grown-up links again.
4. **Proof sealing (Slice 469 item 14):** add `SONOS_PROOF_KEY=<32 random bytes as base64>` to `D:\secrets\dinoreader\secrets.env` (`manage-secrets`), then run `node .github/scripts/upload-worker-secrets.mjs --apply` (it lists the Worker's secret names to prove it arrived). Until the secret is set, proofs are stored plain. A key that is set but not 32 bytes of base64 leaves rows plain and logs `[proof-seal] problem=key-not-32-bytes` or `key-not-base64`; changing the key later makes sealed rows read as "no subscription" (logged `sealed-row-cannot-be-decrypted`) until each home relinks, so do not rotate it casually. Because plain rows are re-sealed on their first read once the key is set, losing or changing the key afterwards also strands those rows until each home relinks.
5. **Alexa paid-book urls (Slice 415):** add `ALEXA_MEDIA_KEY=<32 random bytes as base64>` to `D:\secrets\dinoreader\secrets.env` (`manage-secrets`), then run `node .github/scripts/upload-worker-secrets.mjs --apply`. Without it the paid books of the Alexa skill stay locked (fail closed) and the secrets check now reports it missing.

### Slice 466 columns (claim and previous token)

A home linked without a subscription gets one later through a claim the app made at the link (`claim_hash`), and a token refresh keeps the replaced token for an hour on the media route (`prev_token_hash`, `prev_token_at`). Before the merge deploys the Worker, on the database where the tables already exist (a fresh database gets them from `worker/schema/sonos-homes.sql`), run each line once (a second run says "duplicate column name", which is fine):

- `npx wrangler d1 execute dino-stats --remote --command "ALTER TABLE sonos_homes ADD COLUMN claim_hash TEXT"`
- `npx wrangler d1 execute dino-stats --remote --command "ALTER TABLE sonos_homes ADD COLUMN prev_token_hash TEXT"`
- `npx wrangler d1 execute dino-stats --remote --command "ALTER TABLE sonos_homes ADD COLUMN prev_token_at INTEGER"`
- `npx wrangler d1 execute dino-stats --remote --command "ALTER TABLE sonos_pending_links ADD COLUMN claim_hash TEXT"`
- `npx wrangler d1 execute dino-stats --remote --command "ALTER TABLE sonos_homes ADD COLUMN prev_proof_hash TEXT"` (the hash of the proof a renew replaced: a repeated renew is answered "already renewed" only when the home holding the new proof recorded the old one here; without the column the swap works and a repeated renew answers 404 `unknown_home`, logged `fallback=no-prev-proof-column`; a relink clears it, so run this line with the others)

A Worker deployed first still works: without `prev_token_*` the media route takes only the current token (logged `fallback=no-previous-token-column`); without `claim_hash` the link keeps the proof and stores no claim (logged `fallback=no-claim-column`) and a renew by claim falls back to the old proof (503, which the app retries, when it sent none). Run all five lines: a relink clears the previous token, so with `claim_hash` but not `prev_token_*` a link is kept with the proof and no claim. Homes linked before this have no claim: they keep the old-proof renew path, or are linked again.

### The Sonos link page as an app link (Slice 479)

`https://dino.elinsoft.co.uk/dino/sonos-link*` and `https://dinoreader.sirous.uk/dino/sonos-link*` open the Dino app directly (Android App Links, iOS Universal Links). Two files in `site/.well-known/` prove it, and `site/_headers` serves both as `application/json` (the Apple file has no extension):

- `assetlinks.json` lists the SHA-256 fingerprints of the certificates that sign `uk.sirous.dinoreader`. The upload certificate: `keytool -list -v -keystore D:\secrets\dinoreader\dinoreader-upload.jks` (the passwords are in the secrets store; read one key at a time). The Play app signing certificate is the one users' installs carry: Play Console > the app > Test and release > App signing > "App signing key certificate" SHA-256 (or `androidpublisher` `generatedapks` `certificateSha256Hash`). Both go in the `sha256_cert_fingerprints` list; without the Play one a Play-installed app does not verify.
- `apple-app-site-association` names the app id `J4TBWA5379.uk.sirous.dinoreader`. The App ID must have the Associated Domains capability and the provisioning profile must be regenerated with it before the empty marker file `src/Dino/DinoReader.App/Platforms/iOS/AppLinks.enabled` is added; with the marker the build uses `Entitlements.AppLinks.plist` (`com.apple.developer.associated-domains`), without it the entitlement is not asked for. A signed build with the marker but no capability fails codesigning.

Check live after the deploy: `curl -sI https://dino.elinsoft.co.uk/.well-known/assetlinks.json` and `curl -sI https://dino.elinsoft.co.uk/.well-known/apple-app-site-association` (200, `content-type: application/json`; the same for `dinoreader.sirous.uk`). On the S21: `adb shell pm get-app-links uk.sirous.dinoreader` shows both hosts `verified`.

## Deploying from Windows

A Windows checkout with `core.autocrlf=true` writes `site/` with CRLF line endings, which would upload different bytes than git (and than Workers Builds on Linux). `npm run deploy` runs `worker/check-site-eol.mjs` first and refuses, and every plain `wrangler deploy` (Workers Builds included) runs it too through `build.command` in both wrangler configs; fix with `git -c core.autocrlf=false checkout -- site/`.

## The Dino book tables (Slice 786 part A)

The Worker keeps the Dino books in tables of `dino-stats` (`worker/schema/books.sql`, applied by `apply-d1-schema.mjs` before each deploy; the file never alters a table and may run any number of times). `worker/book-sync.ts` fills them every hour (the hourly cron, beside the rollup) and when `dino-store.yml` calls `POST /api/stories/sync` after an upload or a delisting.

The call is refused without the key `BOOK_SYNC_TOKEN`, which must be set in two places, with the same value (name only here; the value lives in `D:\secrets`, `manage-secrets`):

1. the GitHub Actions secret `BOOK_SYNC_TOKEN` (read only by the step "Tell the Worker to update its book tables" of `dino-store.yml`);
2. the Worker secret `BOOK_SYNC_TOKEN` (`wrangler secret put`, or `upload-worker-secrets.mjs`).

Until the Worker has it the route answers 401 and that step fails the publish job; the hourly update does not need it. A check by hand: the last run is in the `meta` table, keys `book_sync_last_run` and `book_sync_last_result`.

Prices (Slice 786 part E): `dino-book-prices.yml` runs once a day (and by hand), reads Apple, Google Play and Microsoft (GET only) and posts each store's per-country prices to `/api/stories/prices` with the same key, which fills `store_countries` and `product_prices`; besides `BOOK_SYNC_TOKEN` it uses only the store keys and variable (`DINOREADER_PLAY_SERVICE_ACCOUNT_JSON`, `ASC_API_*`, the `AZURE_AD_*` secrets, `MICROSOFT_ADDON_IDS`). A failed store keeps its old rows and the run ends red naming it.
