### Slice 603 — Paid book downloads answered 503 on Android: the secret upload script put a file path on the Worker instead of the Play key
**Product:** Dino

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
- [ ] 4. After `--apply`, the script proves the Play secret works, not only that its name is listed: one GET of a paid book's `downloadUrl` (read from the live `/api/stories`) with a made-up `android:uk.sirous.dinoreader.sub:<token>` proof must answer 403; 503 fails the run with `the Worker cannot ask Google`. `--verify` runs the same probe.
- [x] 5. `worker/entitlements/google.ts`: when the check ends `CannotVerify`, one `console.warn` names the step that failed (`no service account`, `service account not JSON`, `token refused <status>`, `purchases api <status>`, `threw <error name>`), never the key, token or proof. Tests in `worker/entitlements.test.mjs` for each.
- [x] 6. `worker/CLAUDE.md`: one rule line: after any change of a Worker secret, run `upload-worker-secrets.mjs --verify`; a paid download answering 503 for a made-up proof means the Worker cannot ask the store.

**Not yet verified.**
- Item 4 (and 6): the probe code is written and unit-tested against a fake fetcher; `--apply` / `--verify` and the live probe of the Worker have not been run.
- Item 5 deployed: the new `console.warn` lines are tested but the Worker is not deployed.
- [owner] **You:** on the S21, open a paid book again (Store tab). It should download now; the live probe answers 403 for a made-up proof since the fix, which is the server side only.
- Whether the Apple and Microsoft checks were also hurt by the same `--apply` run: probe a paid download with a made-up `ios:` and `windows:` proof after item 4 exists (expected 403).
- An alarm for a run of paid-gate 503s is not in this slice (the Worker logs cannot be read by the session today); item 5's log line is what such an alarm would read.
