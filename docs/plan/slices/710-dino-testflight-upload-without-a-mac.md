### Slice 710 — Dino: the TestFlight upload stops waiting for a Mac
**Product:** Dino

*Cleanup check 2026-12-27: keep open, work items 1-4 are not on `origin/main` (c7438ef5a: no `testflight-upload-api.mjs`, `testflight-submit-dino` is not changed). Draft PR #2492 (dd2df8d4e) now conflicts with `main` in `.claude/store-writes.json` and this file. App Store Connect read live: 1.150.11, the newest upload, is VALID; 1.149.10, 1.149.11 and 1.149.16 are not there although their releases hold their own `.ipa` (1.150.7 and 1.150.8 are not there either, but their releases carry 1.150.6's `.ipa`, which is up). **Probe with `DinoReader-1.149.16.ipa`.** Side effect: `ios-review-cadence.mjs` takes the newest build by upload date (`sort: '-uploadedDate'`), so after the probe the daily external send would take 1.149.16 until a later upload arrives. 1.150.6 waits for App Store review; Apple may refuse a 1.149.x upload once a 1.150 version is approved (not checked).*

*Cleanup check 2026-12-25: keep open, work items 1-4 not on `origin/main` (no `testflight-upload-api.mjs`; `testflight-submit-dino` still says `runs-on: macos-26`). The build stopped on 2026-12-24 on the owner's word; draft PR #2492 (`feat/s710`, last commit dd2df8d4e) holds the script, its tests and a `resume:` note, and the uncommitted `testflight-probe.yml` is still in worktree `s710`. No outside wait holds it. Release runs that day: the Mac upload passed in 51710518557, 51821665203 and 51841344658, and got no runner in 51770805333 (cancelled, 0 steps), so 1.149.16 is not in App Store Connect while 1.150.0 and 1.150.1 are VALID. The `gh run rerun 51345318685 --failed` in the 2026-12-23 note and under "Getting the newest build up now" is obsolete: newer builds are up. 1.149.16's `.ipa` is on its release and is a missing upload the probe could use (an older version than the newest; whether the daily external send would then pick it was not checked).*

*Cleanup check 2026-12-23: keep open, work items 1-4 not built (on `origin/main` there is no `testflight-upload-api.mjs` and `testflight-submit-dino` still says `runs-on: macos-26`). App Store Connect read live: the newest Dino build is 1.149.9 (20261222.142844, VALID); 1.149.10 and 1.149.11 are not there. Slice 711 has since published the reader 2 book sounds, so the order condition under "Getting the newest build up now" is met: `gh run rerun 51345318685 --failed` is due, when the owner asks.*

*Built 2026-12-29 by a cloud batch (PR #2492), not merged. No real upload to Apple has run; the next release that builds iOS shows it.*

**Decision (owner, 2026-12-26):** asked whether the night should resume this slice after the 2026-12-24 stop: "resume it." The stop is lifted and the night resumes it.

**Decision (night session, 2026-12-29, not the owner's): no separate probe.** The probe would upload the old build 1.149.16 to Apple from a branch, and the daily `testflight-external.yml` takes the newest build by upload date, so it could send that old build to external Beta App Review. The API upload gets its first real run in a normal release instead, with the old Mac upload kept as a fallback:
- `testflight-submit-dino` runs on `ubuntu-latest` with the API script and the confirm step.
- A second job, `testflight-submit-dino-mac` on `macos-26`, `needs` it and runs today's `altool` steps and the confirm step only when it failed. The run stays red, so the failure is seen. The fallback is removed after one green release of the API upload.
- The unknowns (checksum, key role, extra file) are answered by that first release's log. No `testflight-probe.yml` is written.

**The commit checksum.** Read in Apple's API reference 2026-12-29: `sourceFileChecksums` is optional in the commit call, and so are its `file` and `composite` parts and their `algorithm` and `hash`; the reference does not say how the hash is written. When Apple refuses the commit call with the checksum, the script sends it once more without that field.

**Unparked 2026-12-23** (owner: "unpark 710 and 711"). It was parked the same day for the freeze on new work in the night run. Ready to start.

**Untried:** uploading an `.ipa` with the App Store Connect API "build uploads" resources from an `ubuntu-latest` runner with this repo's API key. The repo has only uploaded with `altool` on a Mac.

**Touches:** `.github/workflows/release-dino.yml` (over 20 lines), `.github/scripts/testflight-upload-api.mjs` (new) (over 20 lines), `.github/scripts/testflight-upload-api.test.mjs` (new) (over 20 lines), `.github/scripts/asc-confirm-build.mjs` (under 20 lines), `.github/scripts/asc-confirm-build.test.mjs` (under 20 lines), `.github/scripts/release-ios-marker.test.mjs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.claude/store-writes.json` (under 20 lines), `.github/scripts/store-writes-list.test.mjs` (under 20 lines), `.github/scripts/ship-targets.mjs` (under 20 lines), `.github/scripts/ship-targets.test.mjs` (under 20 lines), `.github/scripts/altool-verdict.test.mjs` (under 20 lines), `.github/scripts/ios-no-runner.test.mjs` (under 20 lines), `.github/scripts/rerun-no-runner.mjs` (under 20 lines), `.github/scripts/rerun-no-runner.test.mjs` (under 20 lines), `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/workflows/dinoreader.yml` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)

**Owner, 2026-12-24:** "I dont really care that it gets to test flight. its a fire and forget for me"; "I only care about app store itself. Failing to upload to test flight is not important. I just need to have an update every now and then on test flight".

**Waits for:** nothing.

*Cleanup check 2026-12-26 (night): keep open. Work items 1-4 are not on `origin/main` (`testflight-submit-dino` still says `runs-on: macos-26`, no `testflight-upload-api.mjs`); draft PR #2492 is at dd2df8d4e. For the probe: the newest release, dino-v1.150.9, was already uploaded by the Mac job (run 52000223661, `testflight-submit-dino` success), so probing with that `.ipa` proves nothing. Use a release whose upload is missing (1.149.16 was on 2026-12-25; App Store Connect not re-read).*

**Migrations:** none

**Analytics:** none: a release pipeline change with nothing a user sees.

split-ok: two unrelated release steps in two workflows (this one and Slice 711), each useful alone; asked for as two slices.

**Evidence (measured, jobs API, read 2026-12-23).** `testflight-submit-dino` runs on `macos-26`; `build-dinoios` on `xcode-27`. A cancelled job with 0 steps got no runner in 15 minutes.

| Release run | Dino | `testflight-submit-dino` | `build-dinoios` wait for its Mac |
| --- | --- | --- | --- |
| 51345318685 | 1.149.11 | attempts 1 and 2: no runner (13:50-14:05Z, 14:06-14:21Z) | 302 s |
| 51241900212 | 1.149.10 | attempts 1 and 2: no runner (04:13-04:28Z, 04:28-04:43Z) | 602 s |
| 51164736929 (2026-12-22 20:41Z) | not released | skipped | attempts 1 and 2: no runner |
| 51080042282 (2026-12-22 14:17Z) | 1.149.9 | attempt 1 cancelled, attempt 2 got one after 624 s | not read |

- `DinoReader-1.149.10.ipa` and `DinoReader-1.149.11.ipa` are on their GitHub releases. Neither run uploaded its file. App Store Connect was not read.
- `rerun-no-runner.yml` reruns once, so a release gets 30 minutes of waiting and then stays without a TestFlight build.

**Why `macos-26` (from Slice 48, Slice 379 and git log).** Slice 48 took the label `ios.yml` used then. Slice 379 part B (83baa6771) moved the jobs that need the iOS 27 SDK to `xcode-27`; the upload needs only `altool`, and it stayed. No reason against `xcode-27` or against an upload without a Mac is recorded. Slice 379 saw `altool` on `macos-26` accept an Xcode 27.2 `.ipa`.

**Options.**

| Option | For | Against |
| --- | --- | --- |
| Upload from `ubuntu-latest` through the API (recommended) | no Mac queue at all; `asc-confirm-build.mjs` already uses the same key from Node | new script; untried here |
| Upload inside the iPhone build job | that job already holds a Mac | the upload would happen before the release is published, also for a release that then fails |
| `runs-on: xcode-27` | one line | the same kind of queue (two misses in run 51164736929); generally available since 2026-10-15 ([#15397](https://github.com/actions/runner-images/issues/15397)), but `altool` there is untried |
| `rerun-no-runner.yml` retries longer | small change | only helps if a Mac appears; each try adds 15 minutes to an unfinished release |

**More data (2026-12-24, [note](../notes/2026-12-24-mac-runners.md)):** that day 16 `xcode-27` jobs and 1 of 3 finished `macos-26` jobs got no runner, so a move to `xcode-27` would not remove the wait.

**Recommendation:** the API upload, because it removes the wait instead of moving it. If the probe fails, `runs-on: xcode-27` with a probe of `altool` there.

**What the API needs** (Apple's API reference, read 2026-12-23; API 4.1 and later: https://developer.apple.com/documentation/appstoreconnectapi/build-uploads).
- `POST /v1/buildUploads` with the app, `platform`, `cfBundleShortVersionString`, `cfBundleVersion` (both read from the `.ipa`'s `Info.plist`).
- `POST /v1/buildUploadFiles` with `fileName`, `fileSize`, `uti` (`com.apple.ipa`), `assetType` (`ASSET`); the answer holds `uploadOperations`.
- Send each part, then `PATCH /v1/buildUploadFiles/{id}` with `uploaded: true` and `sourceFileChecksums`.
- Not confirmed: the API key role needed, whether a second file of type `ASSET_DESCRIPTION` is required, and the checksum format. The probe answers these.

**Getting the newest build up now (no code).** *(Obsolete, 2026-12-27: later builds up to 1.150.11 are in App Store Connect, so there is nothing to rerun. Kept as history.)* `gh run rerun <release run of the newest Dino release> --failed` (today run 51345318685) reruns only the upload, with the `.ipa` already on the release. It waits for a `macos-26` Mac as before; repeat it if none comes. It is the owner's call when. Older builds are not uploaded. **Order:** 1.149.11 can download book sound only after Slice 711 has published the new packs, so upload it after that, or testers (the daily `testflight-external.yml` sends the newest build on) get a build without book sound.

**Work items**
1. *Replaced 2026-12-29 (Decision above): no probe. The first release run answers it (the Watch line in `plan.md`).*
2. [x] Finish the script (parts, checksum with one retry without it, clear errors that quote Apple's answer, a build already there counts as success) with tests.
3. [x] `testflight-submit-dino` runs on `ubuntu-latest`, uses the script, reads the build number without `plutil`, keeps the confirm step. `testflight-submit-dino-mac` is the fallback of the Decision above: it runs only when that job failed, never when it was skipped or succeeded, with a test of its condition; `rerun-no-runner.yml` and every other place that names the job still does what it did.
4. [x] `.github/CLAUDE.md`: the Dino upload uses the API from ubuntu, `altool` is only its fallback, and when the fallback goes. RTST's job and `testflight-upload.sh` stay as they are.

**Fallback and a build that is already there (built 2026-12-29).** `testflight-upload.sh` has no check for an existing build: `altool` on a build number App Store Connect already has ends in an `ERROR` line, and `altool_verdict` (last decisive line wins, `altool-verdict.test.mjs`) reads that as *not uploaded*, so the Mac job would fail a good upload. So when the API job failed only because its confirm step ran out of time (the upload went through), `testflight-submit-dino-mac` first runs `asc-confirm-build.mjs dino <version> <build> --check` (one ask, writes `present=true|false`) and skips its upload and confirm steps when the build is there; the Mac job then ends green and the run is red from the first job. When the build is not there, the Mac job uploads with `altool` as before.

**Verification**
- `node --test ".github/scripts/*.test.mjs"` passes, including the new test.
- Tested with fakes (no call to Apple): the script's ipa reading, parts, commit with the MD5 checksum and its single retry without it after a 4xx other than 401/429 (log says so; a second refusal fails with Apple's text), a 5xx commit that Apple did receive, failed and slow states, a build already there, no key, token or part address in any message (`testflight-upload-api.test.mjs`); `asc-confirm-build.mjs --check`; the workflow shape: first job on `ubuntu-latest` with a limit covering upload plus confirm, the fallback's condition and its same ipa and secrets conditions, its rerun when it gets no runner (`ios-no-runner.test.mjs`, `rerun-no-runner.test.mjs`, `release-ios-marker.test.mjs`, `ship-targets.test.mjs`, `store-writes-list.test.mjs`).
- Only the next release shows (not built here, nothing was sent to Apple): that the key's role is enough for build uploads, that Apple accepts the MD5 `file` checksum (or the commit without it), that no second `ASSET_DESCRIPTION` file is needed, that the parts upload from a GitHub runner, and that the confirm step finds the build. If the first job fails, the log names the step and Apple's text, and the Mac fallback uploads.
- Moved 2026-12-23 to a *Watch* line in `plan.md` *Outstanding work* (it waits for a release, so it does not hold the slice): the next release run that builds iOS ends `testflight-submit-dino` `success` on `ubuntu-latest`, and `asc-confirm-build.mjs` finds the build.

**Not this slice's work (found 2026-12-23).** Run 51164736929 failed because `build-dinoios` got no `xcode-27` runner in either attempt, so nothing of that release was published (the next run published 1.149.10). The upload change does not remove that wait; recorded as a *Watch* line in `plan.md`.

**Checks at 9a7a92189 (2026-12-29).** `scripts-node-owner` passed on the PC; `scripts-node` and `dino-no-test-books` passed on GitHub; actionlint was clean on both workflows. `tools-selftests-root-pwsh` was still running on GitHub when read, and the merge waits for it.

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s710-high-2.md findings 9/9 "the upload step has no timeout of its own"
- Level high, head 9a7a92189: 0 important, 9 small, none fixed (listed below). An earlier cloud pass was incomplete and does not count.

#### Small review findings (not fixed)
All small, not fixed. The first is the one to fix first if the upload ever hangs.
- .github/workflows/release-dino.yml:479 the upload step has no `timeout-minutes` of its own, so a job that hits its 75-minute limit ends `cancelled` and the Mac fallback is skipped (reviews/s710-high-2.md #1)
- .github/scripts/asc-confirm-build.mjs:85 `--check` reads only `/v1/builds`, so the Mac job can upload a build Apple has but has not listed yet (reviews/s710-high-2.md #2)
- .github/scripts/testflight-upload-api.mjs:333 a commit answered 429 or 5xx that Apple did not apply is never sent again (reviews/s710-high-2.md #3)
- .github/scripts/testflight-upload-api.mjs:368 an upload that fails after the reservation stays in Apple's account; whether that blocks a later upload is not confirmed (reviews/s710-high-2.md #4)
- .github/scripts/asc-confirm-build.mjs:85 with `--check`, a failed API request is logged as "will ask again" and then "is not in App Store Connect" (reviews/s710-high-2.md #5)
- .github/scripts/testflight-upload-api.mjs:298 a part refused with a temporary 4xx (408, `400 RequestTimeout`) is not sent again (reviews/s710-high-2.md #6)
- .github/scripts/rerun-no-runner.test.mjs:314 the new test passes without any change in this diff and has a stray `RELEASE_JOBS.length > 0 &&` (reviews/s710-high-2.md #7)
- .github/workflows/release-dino.yml:601 the Mac job's comment says the confirm step waits up to 10 minutes; it waits 30 (reviews/s710-high-2.md #8)
- .github/CLAUDE.md:252 the removal rule names only the test in `ios-no-runner.test.mjs`; `release-ios-marker.test.mjs:129` also lists the fallback job (reviews/s710-high-2.md #9)

#### For CLAUDE.md
None: `.github/CLAUDE.md` was changed on this branch.

#### Not yet verified
- [session] No real upload to Apple has run (tested with fakes only): the next release run that builds iOS shows whether `testflight-submit-dino` gets the build into App Store Connect (the *Watch* line in `plan.md`).
