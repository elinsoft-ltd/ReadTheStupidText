# Slice 716 — Dino: the new logo on Sonos, and Sonos opens the link page by itself

**Product:** Dino

*Built 2026-12-24, PR #2494; the portal upload (item 2b) waits for the owner's sign-in.*

**Touches:** `docs/design/dino-reader/sonos/*.{svg,png}`, `tools/dino/icon/{make-sonos-logos.mjs,sonos-logos.test.mjs,package.json,package-lock.json,README.md}`

**Analytics:** none: logo files only, no screen or button changed.

**Untried:** Sonos opening the link page by itself

## Why
Moved out of Slice 479 (items C1 logos and C2). Owner, 2026-12-18: "it has still the old name and old logo! it should be fixed!". The name is fixed; the portal logos still show the dinosaur on flat pink, not the Slice 498 icon.
A link completed on 2026-12-22 (`sonos_link` `app_link`, `confirm_ok` from Dino 1.147.0, `token_ok`) with the Worker unchanged; it is not known whether Sonos opened the page by itself (on 2026-12-18 it opened nothing).

## Work
1. [x] probe: `[phone]` S21, Sonos app, add the service: record whether the Dino Link screen or the browser opens with no help, plus the `sonos_link` rows.
   - 2026-12-24 (UTC), S21 R3CR30FQT0V, Sonos 92.01.7, released Dino 1.149.13. Sonos app > Dino service > "Add a new account" > Authorise at 20:30:13: Sonos sent a VIEW intent for `https://dino.elinsoft.co.uk/...` straight to Dino. The Link screen ("opened by Sonos") showed with no help and no browser, and was still there after 40 s. Cancelled before Connect; the existing link was left alone.
   - Server rows: `sonos_link` `app_link` 1 (20:30:05); `token_retry` 15, paired with 15 `sonos_fault` `Client.NOT_LINKED_RETRY:getDeviceAuthToken` (20:30:10-20:31:25). No `confirm` or `token_ok`, which fits the cancel.
   - Limit: this added a second account to a home that already had Dino. It does not cover a first-time add, which would mean removing the owner's linked service.
2. Sonos logo files (split into 2a and 2b):
   - [x] **2a.** Make the Sonos logo files from the Slice 498 app icon (`docs/design/dino-reader/sonos/`).
     - 2026-12-24: the 12 files are made from the new icon by `tools/dino/icon/make-sonos-logos.mjs`: the dinosaur with night hat, glasses and book on flat violet `#7872DE` (Sonos wants a solid ground with no gradient, [add logos](https://docs.sonos.com/docs/add-logos)). The 20 and 40 px files show the head only, the badge and full logo are a one-colour white drawing, the banner is on white. Name paths are unchanged. The SVGs are plain traced shapes (imagetracerjs 1.2.6, Unlicense, dev only).
     - Weakest: the character in the full logo at its real 20 px height is small.
   - [ ] **2b.** Upload `service-logo-400.svg`, `full-logo.svg`, `support-banner.svg` and `badge-40.svg` in the portal and Send to the sandbox ([portal editor](https://developer.sonos.com/s/new-sandbox-content-integration?applicationId=a6BPs000000qWNBMA2&page=brandAssets); a session does it in the owner's signed-in Chrome), then look at the logo in the S21's Sonos app.
     - Not done: the owner's Chrome is signed out (developer.sonos.com redirected to login.sonos.com "Sign in to Sonos", read 2026-12-24 about 20:28 and again about 20:57 UTC).
3. [x] Only if nothing opens in item 1: Slice 479 item C2 as written there (custom scheme as `appUrl`, else no `appUrl`), with Worker tests, then repeat item 1.
   - Not needed: item 1 opened the Link screen. No Worker change.

*Changed while building:*
- No Worker file changed, so `worker/sonos-link.ts` and `worker/sonos*.test.mjs` left the Touches line.
- The logo generator and its test were added under `tools/dino/icon/`.

## Checks

- PR #2494 at `e43552409`: `all-checks` passed; Dino Linux tests 7316 passed, 8 skipped, 0 failed; Windows 189 passed.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s716-high.md`: high, 0 important, 6 small, no second review.

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s716-high.md findings 6/6 "a rename of the app leaves the support banner's dino at the old x"
- Applied #6 in this docs pass: the Touches line now lists the `tools/dino/icon/` files. `.claude/test-map.json` is not on it, because this branch leaves that file unchanged (see #2).
- Skipped #1 (`reviews/s716-high.md`): "a rename of the app leaves the support banner's dino at the old x" - small, and the gate fixes only important findings.
- Skipped #2 (`reviews/s716-high.md`): "the new sonos-logos.test.mjs is not picked for this change" - small, and the gate fixes only important findings. The test passed 16/16 when run alone by the implementer and by the reviewer, but no CI job runs it for this change; the fix is one line in `.claude/test-map.json` sending `tools/dino/icon/*sonos-logos*.mjs` to `tools-node`.
- Skipped #3 (`reviews/s716-high.md`): "full-logo.svg is pinned at exactly 180 x 20" - small, and the gate fixes only important findings.
- Skipped #4 (`reviews/s716-high.md`): "looks only at explicit" - small, and the gate fixes only important findings.
- Skipped #5 (`reviews/s716-high.md`): "writes all 12 files, then throws from" - small, and the gate fixes only important findings.

#### Small review findings (not fixed)

- tools/dino/icon/make-sonos-logos.mjs:266 a rename of the app leaves the support banner's dino at the old x (reviews/s716-high.md #1)
- .claude/test-map.json:274 `sonos-logos.test.mjs` is not picked for this change, so no CI job runs it; fix: send `tools/dino/icon/*sonos-logos*.mjs` to `tools-node` (reviews/s716-high.md #2)
- tools/dino/icon/sonos-logos.test.mjs:12 `full-logo.svg` is pinned at 180 x 20, but `make-wordmarks.mjs` computes the width from the app name (reviews/s716-high.md #3)
- tools/dino/icon/sonos-logos.test.mjs:52 the solid-white test reads only explicit `fill=` attributes, so a path with no fill passes (reviews/s716-high.md #4)
- tools/dino/icon/make-sonos-logos.mjs:317 `--sheet` with no file name writes all 12 files, then throws (reviews/s716-high.md #5)

#### Not yet verified

- [owner] **You:** sign in to the Sonos developer portal in Chrome (read 2026-12-24: signed out) | open https://developer.sonos.com/s/detail/a6BPs000000qWNBMA2 and sign in; a session then uploads the four files at https://developer.sonos.com/s/new-sandbox-content-integration?applicationId=a6BPs000000qWNBMA2&page=brandAssets and presses Send on Service Configuration (Slice 716 item 2b).
- [chrome] Item 2b's upload and Send, once signed in.
- [phone] After the Send: the Sonos app on the S21 shows the new logo.

#### For plan.md (index pass)

- New *Outstanding work* line (Shared, CI), a gap left by Slice 728 part C: `.github/scripts/pr-gate.mjs` ignores a cancelled run that a newer one replaced, but still counts that old run's cancelled check runs as failures. Seen on PR #2494 at `8ee658c6f`, 2026-12-24: the push and "ready for review" came 10 seconds apart, run 51667242071 was cancelled, and `all-checks` in run 51667267571 failed after 10 minutes on `reader-schema`, `no-tracked-books` and `test-map-check`, all three green in that same run. Likely fix: of several check runs with one name, count only the newest, with a test. Until then, let the draft's `pr-gate` finish before `gh pr ready`.
- Watch line on `Server.ServiceUnknownError:unparsed`: the rows keep coming (5 on 2026-12-22, 2 on 12-23, 4 on 12-24, newest 16:24:37) and a row cannot name the method, since `worker/sonos-fault-usage.ts` writes `unparsed` for any method that is not one of the service's own. Workers logs were not read. Keep it on the Watch line, no longer pointing to this slice.
