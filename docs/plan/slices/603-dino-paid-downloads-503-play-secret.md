### Slice 603 — Paid book downloads answered 503 on Android: the secret upload script put a file path on the Worker instead of the Play key
**Product:** Dino

*Built 2026-12-10 by a cloud run (cse_012UYzYUbBeKNLEmDm5anHM7), items 1-3, 5, 6 merged as PR #1855 (c7aa30f); item 4 is built and unit-tested but unticked until the live `--apply`/`--verify` run. No device test: node-only slice.*

*Plan cleanup 2026-12-10: verdict close. Items 1-6 done; item 4's live probe ran and passed (403). The Not yet verified lines (Worker deploy of the log line, owner's S21 retry, Apple/Microsoft probe, 503 alarm) stay in unverified.md and are not this slice's open work.*

**Touches:** `.github/scripts/upload-worker-secrets.mjs`, `.github/scripts/upload-worker-secrets.test.mjs`, `worker/entitlements/google.ts`, `worker/entitlements.test.mjs`, `worker/CLAUDE.md`

**Why.** Owner, 2026-12-10, on the S21 (app 1.138.3): "I cannot get any of the non free apps even though I bought a subscription" and "it is definitly the download part! not the play store". He was right.

**What was found (2026-12-10, three sources).**
- Phone log (S21, 21:05:27 UTC): `[Purchases] subscription Active ends=2026-12-10 grants=True`, then `buy test check: Unverified` and `subscription end: no Worker answer, the kept record stands`. The purchase went through.
- App logs (`dino_usage`, GB, Android): `store:store_http_5xx` and `store:store_unreachable` on the S21 (21:05:56) and on the owner's Pixel (Android 17, app 1.138.2, about ten rows 15:51-18:26 and one at 21:07:12).
- Live probe before the fix: free download 200; paid download with no proof 402; paid download with a made-up `android:uk.sirous.dinoreader.sub:<token>` proof **503**. In the code a made-up token is Google 400/404, which the gate answers 403; 503 is `CannotVerify` (`worker/entitlements/gate.ts`, `google.ts`).
- The stored service account (`D:\secrets\readthestupidtext\readthestupidtext-play-service-account.json`) works: Google issued a token and answered the made-up token with 400.
- Cause: in `D:\secrets\dinoreader\secrets.env` the key `DINOREADER_PLAY_SERVICE_ACCOUNT_JSON` holds a **path** to that JSON file (64 characters; `store-products-local.mjs` reads it as a path). `upload-worker-secrets.mjs` treats only keys ending in `_FILE` as paths, so `--apply` uploaded the path text as the Worker secret `PLAY_SERVICE_ACCOUNT_JSON`. `serviceAccountOf` could not parse it, every Play check became `CannotVerify`, every paid file 503. Which `--apply` run did it is not known (the Worker's logs could not be read: the Cloudflare connection has no `workers-observability` scope); the Pixel's first failure row is 15:51 UTC on 2026-12-10.
- Fixed live, on the owner's "yes! fuckign fix it" (2026-12-10): `wrangler secret put PLAY_SERVICE_ACCOUNT_JSON` with the JSON file's text. The same probes afterwards: made-up proof **403** (twice), no proof 402, free 200.

**Decisions.**
- Decided by this plan: the script must never upload a Play value that is not a service account JSON; it reads a path-valued entry as the file it names (the store keeps the path form, because `store-products-local.mjs` depends on it).
- Decided by this plan: the Worker says in its log why a Play check could not be asked, without the key.

**Work.**
- [x] 1. `upload-worker-secrets.mjs`: for `PLAY_SERVICE_ACCOUNT_JSON`, a source value that does not parse as JSON is read as a path under the secrets root (relative to the `dinoreader` folder, then to the root; `isInsideRoot` applies) and the file's text is the value. After resolving, the value must parse as JSON with string `client_email` and `private_key`; otherwise it is a missing source (`NO SOURCE: PLAY_SERVICE_ACCOUNT_JSON (not a service account JSON)`) and, as today, nothing at all is put.
- [x] 2. A general shape check before any put, one rule per secret in `WANTED` (JSON with the two fields for Play; a PEM header for `APPLE_IAP_KEY_P8`; non-empty for the rest), so a wrong-shaped value of any wanted secret stops the run with its name, never its value.
- [x] 3. Tests in `upload-worker-secrets.test.mjs`: the 2026-12-10 case (a path-valued `DINOREADER_PLAY_SERVICE_ACCOUNT_JSON` resolves to the file's JSON), a path to a missing file, a path outside the root, a value that is neither JSON nor a file, and a JSON without `private_key`.
- [x] 4. (ticked 2026-12-10 plan-cleanup: `node .github/scripts/upload-worker-secrets.mjs --verify` on origin/main 43f46991f printed `PROBE OK: a made-up Play proof is answered 403: the Worker can ask Google`; its `wrangler secret list` part could not run in that shell, npx had no wrangler) After `--apply`, the script proves the Play secret works, not only that its name is listed: one GET of a paid book's `downloadUrl` (read from the live `/api/stories`) with a made-up `android:uk.sirous.dinoreader.sub:<token>` proof must answer 403; 503 fails the run with `the Worker cannot ask Google`. `--verify` runs the same probe.
- [x] 5. `worker/entitlements/google.ts`: when the check ends `CannotVerify`, one `console.warn` names the step that failed (`no service account`, `service account not JSON`, `token refused <status>`, `purchases api <status>`, `threw <error name>`), never the key, token or proof. Tests in `worker/entitlements.test.mjs` for each.
- [x] 6. `worker/CLAUDE.md`: one rule line: after any change of a Worker secret, run `upload-worker-secrets.mjs --verify`; a paid download answering 503 for a made-up proof means the Worker cannot ask the store.

**Changed while building:** the probe proof gets a random suffix per run (the Worker caches "owns nothing" for 30 s, keyed on the proof); the probe treats 429 as inconclusive, has a 15 s timeout per fetch and skips (does not fail) when the live list has no paid book; the token-reply-without-`access_token` case logs its own step; the test for the path case is Windows-path-safe.

**From review:**
- review read: `reviews/slice-603-review-high.md` findings 7/7 "The probe sends the same fixed made-up token (`made-up-probe-token`) on every run."
- review read: `reviews/slice-603-review-medium.md` findings 7/7 "Any status except 403 counts as failure, including 429 (store rate limit) and 200 (gate off)"
- High #1 (random probe token suffix) and #4 (`worker/CLAUDE.md` line 72 contradicted the new `--verify` probe) applied. Medium #1 (429 inconclusive), #2 (15 s timeout), #3 (no paid book skips), #5 (token reply without `access_token` logs its own step) applied.
- Skipped #2 (`reviews/slice-603-review-high.md`): "The probe runs once, right after `wrangler secret put`, with no retry." - speculative, a failed probe is rerun by hand with `--verify`.
- Skipped #3 (`reviews/slice-603-review-high.md`): "`--verify` used to be a pure `wrangler secret list` check" - optional, each failing part already prints its own line.
- Skipped #5 (`reviews/slice-603-review-high.md`): "The probe covers only the Play path." - optional and outside this slice's items; the Apple and Microsoft probe stays under *Not yet verified*.
- Skipped #6 (`reviews/slice-603-review-high.md`): "The step texts (`purchases api <status>` three times" - optional style, the log contract is pinned by the tests.
- Skipped #7 (`reviews/slice-603-review-high.md`): "One `console.warn` per failed check" - speculative, every failure staying visible is the point of item 5.
- Skipped #4 (`reviews/slice-603-review-medium.md`): "Probe runs right after `wrangler secret put`" - speculative, a stale token is a retry by hand.
- Skipped #6 (`reviews/slice-603-review-medium.md`): "passes even if the Play or PEM rule is removed" - optional test tightening; the per-rule cases above it already pin Play and PEM.
- Skipped #7 (`reviews/slice-603-review-medium.md`): "Every CannotVerify writes one console.warn" - optional, accepted noise.

**Checks:** `npm run typecheck` clean; `.github/scripts` tests 623 pass; worker tests 901 pass.

## Review

- `D:\ReadTheStupidText-worktrees\reviews\slice-603-review-high.md`
- `D:\ReadTheStupidText-worktrees\reviews\slice-603-review-medium.md`
- `D:\ReadTheStupidText-worktrees\reviews\slice-603-review-medium-fix2.md` (fixed: stories list 429/HTML inconclusive, directory path is NO SOURCE; skipped: 403 may come before a Google call (unconfirmed), timeout exit 0, per-request warn, no 503 retry)
- `D:\ReadTheStupidText-worktrees\reviews\slice-603-review-medium-final.md` (no important findings; 4 nits left: non-array stories list, non-200/403 statuses fail the probe hard, JSON scalar not tried as a path, `readFileEntry` has no try/catch (pre-existing))

**Not yet verified.**
- [session] Item 4 (and 6): the probe code is written and unit-tested against a fake fetcher. After merge, run `node .github/scripts/upload-worker-secrets.mjs --apply`, then `--verify`; `--verify` must print a `PROBE OK` line (a made-up Play proof answered 403). Neither has run against the live Worker; tick item 4 after that.
- [session] Item 5 deployed: the new `console.warn` lines are tested but the Worker is not deployed.
- [owner] **You:** on the S21, open a paid book again (Store tab). It should download now; the live probe answers 403 for a made-up proof since the fix, which is the server side only.
- [session] Whether the Apple and Microsoft checks were also hurt by the same `--apply` run: probe a paid download with a made-up `ios:` and `windows:` proof after item 4 exists (expected 403).
- [session] An alarm for a run of paid-gate 503s is not in this slice (the Worker logs cannot be read by the session today); item 5's log line is what such an alarm would read.
