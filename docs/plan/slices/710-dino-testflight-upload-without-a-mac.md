### Slice 710 — Dino: the TestFlight upload stops waiting for a Mac
**Product:** Dino

*Cleanup check 2026-12-27: keep open, work items 1-4 are not on `origin/main` (c7438ef5a: no `testflight-upload-api.mjs`, `testflight-submit-dino` is not changed). Draft PR #2492 (dd2df8d4e) now conflicts with `main` in `.claude/store-writes.json` and this file. App Store Connect read live: 1.150.11, the newest upload, is VALID; 1.149.10, 1.149.11 and 1.149.16 are not there although their releases hold their own `.ipa` (1.150.7 and 1.150.8 are not there either, but their releases carry 1.150.6's `.ipa`, which is up). **Probe with `DinoReader-1.149.16.ipa`.** Side effect: `ios-review-cadence.mjs` takes the newest build by upload date (`sort: '-uploadedDate'`), so after the probe the daily external send would take 1.149.16 until a later upload arrives. 1.150.6 waits for App Store review; Apple may refuse a 1.149.x upload once a 1.150 version is approved (not checked).*

*Cleanup check 2026-12-25: keep open, work items 1-4 not on `origin/main` (no `testflight-upload-api.mjs`; `testflight-submit-dino` still says `runs-on: macos-26`). The build stopped on 2026-12-24 on the owner's word; draft PR #2492 (`feat/s710`, last commit dd2df8d4e) holds the script, its tests and a `resume:` note, and the uncommitted `testflight-probe.yml` is still in worktree `s710`. No outside wait holds it. Release runs that day: the Mac upload passed in 51710518557, 51821665203 and 51841344658, and got no runner in 51770805333 (cancelled, 0 steps), so 1.149.16 is not in App Store Connect while 1.150.0 and 1.150.1 are VALID. The `gh run rerun 51345318685 --failed` in the 2026-12-23 note and under "Getting the newest build up now" is obsolete: newer builds are up. 1.149.16's `.ipa` is on its release and is a missing upload the probe could use (an older version than the newest; whether the daily external send would then pick it was not checked).*

*Cleanup check 2026-12-23: keep open, work items 1-4 not built (on `origin/main` there is no `testflight-upload-api.mjs` and `testflight-submit-dino` still says `runs-on: macos-26`). App Store Connect read live: the newest Dino build is 1.149.9 (20261222.142844, VALID); 1.149.10 and 1.149.11 are not there. Slice 711 has since published the reader 2 book sounds, so the order condition under "Getting the newest build up now" is met: `gh run rerun 51345318685 --failed` is due, when the owner asks.*

*In progress (planned 2026-12-23): stopped by the owner 2026-12-24, resumed by the owner 2026-12-26; draft PR #2492 open, not merged.*

**Decision (owner, 2026-12-26):** asked whether the night should resume this slice after the 2026-12-24 stop: "resume it." The stop is lifted and the night resumes it.

**resume:** start at work item 1 (the probe). Branch `feat/s710` (last commit dd2df8d4e, 2026-12-24), draft PR #2492, holds the upload script, its tests and the branch's own resume note in this file. The probe workflow `.github/workflows/testflight-probe.yml` was never committed, and on 2026-12-26 the worktree `s710` no longer exists and no other worktree under `D:\ReadTheStupidText-worktrees` holds the file: write it again. **Pushing it to `feat/s710` with its push trigger is the upload** to TestFlight.

**Unparked 2026-12-23** (owner: "unpark 710 and 711"). It was parked the same day for the freeze on new work in the night run. Ready to start.

**Untried:** uploading an `.ipa` with the App Store Connect API "build uploads" resources from an `ubuntu-latest` runner with this repo's API key. The repo has only uploaded with `altool` on a Mac.

**Touches:** `.github/workflows/release-dino.yml` (over 20 lines), `.github/scripts/testflight-upload-api.mjs` (new) (over 20 lines), `.github/scripts/testflight-upload-api.test.mjs` (new) (over 20 lines), `.github/scripts/asc-confirm-build.mjs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `.claude/store-writes.json` (under 20 lines), `.github/scripts/store-writes-list.test.mjs` (under 20 lines), `.github/workflows/testflight-probe.yml` (new, temporary)

**Owner, 2026-12-24:** "I dont really care that it gets to test flight. its a fire and forget for me"; "I only care about app store itself. Failing to upload to test flight is not important. I just need to have an update every now and then on test flight".

**Waits for:** nothing.

*Cleanup check 2026-12-26 (night): keep open. Work items 1-4 are not on `origin/main` (`testflight-submit-dino` still says `runs-on: macos-26`, no `testflight-upload-api.mjs`); draft PR #2492 is at dd2df8d4e. For the probe: the newest release, dino-v1.150.9, was already uploaded by the Mac job (run 52000223661, `testflight-submit-dino` success), so probing with that `.ipa` proves nothing. Use a release whose upload is missing (1.149.16 was on 2026-12-25; App Store Connect not re-read).*

**Migrations:** none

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
1. [ ] The probe: a first version of `testflight-upload-api.mjs`, run from an `ubuntu-latest` job of this branch's workflow, uploads the newest published Dino `.ipa` that is missing from App Store Connect (2026-12-27: `DinoReader-1.149.16.ipa`); the build shows in App Store Connect as VALID. Write here what the API asked for. If it cannot work, stop, record why and take the `xcode-27` option.
2. [ ] Finish the script (parts, checksum, clear errors, a build already there counts as success) with tests.
3. [ ] `testflight-submit-dino` runs on `ubuntu-latest`, uses the script, reads the build number without `plutil`, keeps the confirm step.
4. [ ] `.github/CLAUDE.md`: the Dino upload no longer uses `altool`. RTST's job and `testflight-upload.sh` stay as they are.

**Verification**
- `node --test ".github/scripts/*.test.mjs"` passes, including the new test.
- Moved 2026-12-23 to a *Watch* line in `plan.md` *Outstanding work* (it waits for a release, so it does not hold the slice): the next release run that builds iOS ends `testflight-submit-dino` `success` on `ubuntu-latest`, and `asc-confirm-build.mjs` finds the build.

**Not this slice's work (found 2026-12-23).** Run 51164736929 failed because `build-dinoios` got no `xcode-27` runner in either attempt, so nothing of that release was published (the next run published 1.149.10). The upload change does not remove that wait; recorded as a *Watch* line in `plan.md`.
