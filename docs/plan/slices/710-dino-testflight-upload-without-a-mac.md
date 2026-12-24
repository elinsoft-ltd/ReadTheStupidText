### Slice 710 — Dino: the TestFlight upload stops waiting for a Mac
**Product:** Dino

*Cleanup check 2026-12-23: keep open, work items 1-4 not built (on `origin/main` there is no `testflight-upload-api.mjs` and `testflight-submit-dino` still says `runs-on: macos-26`). App Store Connect read live: the newest Dino build is 1.149.9 (20261222.142844, VALID); 1.149.10 and 1.149.11 are not there. Slice 711 has since published the reader 2 book sounds, so the order condition under "Getting the newest build up now" is met: `gh run rerun 51345318685 --failed` is due, when the owner asks.*

*In progress, stopped by the owner 2026-12-24 (not failed, not done; priority 5).* Relayed by another session: "yeah stop it and gieve it priority 5".

**resume:** nothing was uploaded to Apple; the probe never ran. Branch `feat/s710`, draft PR #2492, worktree `s710`.
- Written, not reviewed: `testflight-upload-api.mjs` and its 18 tests (`scripts-node` passed locally, 882 cases), its entries in `.claude/test-map.json` and `.claude/store-writes.json`, and the temporary `.github/workflows/testflight-probe.yml`. **The probe file is not committed:** it exists only in the worktree `D:\ReadTheStupidText-worktrees\s710` (keep that worktree), because it still has its push trigger. Until it is committed, the entries that name it in `store-writes.json` and `store-writes-list.test.mjs` point at a file the branch lacks.
- Next: run the probe (item 1) by committing that file. **Pushing it to `feat/s710` is the upload** of the newest published `.ipa`, so never add it with "all files" by accident. It proves nothing when that build is already in App Store Connect (1.149.13 went up through the Mac job on 2026-12-24), so do it for a release whose upload is missing.
- Guesses the probe settles: the MD5 goes as hex, `sourceFileChecksums.file` is enough without `composite`, no `ASSET_DESCRIPTION` file, the key's role may upload. If Apple refuses the checksum, leave that optional field out first.
- Then items 3 and 4. `testflight-submit-dino` also needs `tools/dino/music` in its sparse checkout (the script imports `music-lib.mjs`). Before the merge delete the probe and its entries in `store-writes.json` and `store-writes-list.test.mjs`, then review.

**Unparked 2026-12-23** (owner: "unpark 710 and 711"). It was parked the same day for the freeze on new work in the night run. Ready to start.

**Untried:** uploading an `.ipa` with the App Store Connect API "build uploads" resources from an `ubuntu-latest` runner with this repo's API key. The repo has only uploaded with `altool` on a Mac.

**Touches:** `.github/workflows/release-dino.yml` (over 20 lines), `.github/scripts/testflight-upload-api.mjs` (new) (over 20 lines), `.github/scripts/testflight-upload-api.test.mjs` (new) (over 20 lines), `.github/scripts/asc-confirm-build.mjs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.claude/store-writes.json` (under 20 lines), `.github/scripts/store-writes-list.test.mjs` (under 20 lines), `.github/scripts/ship-targets.mjs` (under 20 lines), `.github/scripts/ship-targets.test.mjs` (under 20 lines), `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/workflows/dinoreader.yml` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)

**Owner, 2026-12-24:** "I dont really care that it gets to test flight. its a fire and forget for me"; "I only care about app store itself. Failing to upload to test flight is not important. I just need to have an update every now and then on test flight".

**Waits for:** nothing.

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

**Getting the newest build up now (no code).** `gh run rerun <release run of the newest Dino release> --failed` (today run 51345318685) reruns only the upload, with the `.ipa` already on the release. It waits for a `macos-26` Mac as before; repeat it if none comes. It is the owner's call when. Older builds are not uploaded. **Order:** 1.149.11 can download book sound only after Slice 711 has published the new packs, so upload it after that, or testers (the daily `testflight-external.yml` sends the newest build on) get a build without book sound.

**Work items**
1. [ ] The probe: a first version of `testflight-upload-api.mjs`, run from an `ubuntu-latest` job of this branch's workflow, uploads the newest published Dino `.ipa`; the build shows in App Store Connect as VALID. Write here what the API asked for. If it cannot work, stop, record why and take the `xcode-27` option.
2. [ ] Finish the script (parts, checksum, clear errors, a build already there counts as success) with tests.
3. [ ] `testflight-submit-dino` runs on `ubuntu-latest`, uses the script, reads the build number without `plutil`, keeps the confirm step.
4. [ ] `.github/CLAUDE.md`: the Dino upload no longer uses `altool`. RTST's job and `testflight-upload.sh` stay as they are.

**Verification**
- `node --test ".github/scripts/*.test.mjs"` passes, including the new test.
- Moved 2026-12-23 to a *Watch* line in `plan.md` *Outstanding work* (it waits for a release, so it does not hold the slice): the next release run that builds iOS ends `testflight-submit-dino` `success` on `ubuntu-latest`, and `asc-confirm-build.mjs` finds the build.

**Not this slice's work (found 2026-12-23).** Run 51164736929 failed because `build-dinoios` got no `xcode-27` runner in either attempt, so nothing of that release was published (the next run published 1.149.10). The upload change does not remove that wait; recorded as a *Watch* line in `plan.md`.
