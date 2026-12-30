# Slice 729 — Dino: build the iOS app with Xcode 27.3
**Product:** Dino

*Plan-cleanup check 2026-12-25: keep open, items 1-3 are not started (no `*729*` branch or PR; `origin/main` still pins SDK and workload set 11.0.100 and Xcode 27.2). Read live: the .NET release (2026-12-18, workload set 11.0.101.2, SDK 11.0.101), Xcode 27.3 build 27C47 (released 2026-12-14) and the image readme 20261216.0451.1 are as written below. Probe note: runner-images [#15553](https://github.com/actions/runner-images/issues/15553) (open) reports that a booted simulator can keep an `xcode-27` runner overloaded on image 20261216.0451; GitHub's comment of 2026-12-25 says the fix comes with the next rollout, so read the image version in "Set up job" if the simulator run of item 1 hangs.*

*Plan-cleanup check 2026-12-26: keep open, items 1-3 still not started (no 729 branch or PR; `origin/main` still pins 11.0.100 and Xcode 27.2; this PC has SDK 11.0.100, not 11.0.101). Read live: [#15534](https://github.com/actions/runner-images/issues/15534), [#15553](https://github.com/actions/runner-images/issues/15553) and [#15291](https://github.com/actions/runner-images/issues/15291) are open and the image readme is still 20261216.0451.1. The `.github/CLAUDE.md` line on local builds also names SDK 11.0.100 and says this PC has no system-wide .NET 11 SDK, which is wrong (`dotnet --list-sdks` shows it in `C:\Program Files\dotnet`); fix it with item 3.*

*Plan-cleanup check 2026-12-27: keep open, items 1-3 still not started (no 729 or Xcode branch or PR; `origin/main` still pins SDK and workload set 11.0.100 and Xcode 27.2; this PC has SDK 11.0.100 only). Read live: the .NET iOS release for Xcode 27.3 (27.3.11109) is still the latest, SDK 11.0.101 is out, the image release is still 20261216.0451 with Xcode 27.3 build 27C47, and #15534 and #15553 are open with no newer comment about a new image. Nothing holds the start; the picker leaves it out only for its place in the order. #15291 (no free `macos-15` runners) is about runner supply, not this Xcode, so it left the Watch line in `plan.md`.*

*Built 2026-12-30 (wave slice-729), draft PR; the signed device build, its TestFlight upload and light and dark on the iOS simulator are not yet verified.* Planned 2026-12-24. Owner, 2026-12-24: "should we not requst Xcode 27.3", then "add if you need new slice". No other slice covers it ([Slice 379](379-everything-to-latest-stable.md) moved to 27.2).

**Why.** Xcode 27.3 is Apple's newest release and .NET supports it since 18 December: iOS SDK 27.3.11109 in workload set 11.0.101.2, which needs SDK 11.0.101 ([release](https://github.com/dotnet/macios/releases/tag/dotnet-11.0.1xx-xcode27.3-11109)). There is nothing to request from GitHub: image 20261216.0451.1 already holds Xcode 27.3 build 27C47 at `/Applications/Xcode_27.3.app`, the same build Apple released on 14 December (Xcode Cloud lists 27C47 as its latest release), although the image's [readme](https://github.com/actions/runner-images/blob/main/images/macos/xcode-27-arm64-Readme.md) names it "Release Candidate". GitHub keeps [#15534](https://github.com/actions/runner-images/issues/15534) open for CoreSimulator bugs that this Xcode brought to the image; that is a *Watch* line in `plan.md`, not part of this slice. The move does nothing for jobs that get no Mac.

**Untried:** an `iossimulator-arm64` and a device build of Dino with SDK 11.0.101, workload set 11.0.101.2 and Xcode 27.3 on the `xcode-27` image, and the upload of that build.

**Analytics:** none: build toolchain only, nothing a user sees changes.

**Touches:** `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `.github/workflows/store-screenshots.yml` (under 20 lines), `.github/workflows/dinoreader-android.yml` (under 20 lines), `.github/workflows/dinoreader-windows.yml` (under 20 lines), `src/Shared/AndroidRelease.props` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/StoreKit2/build-xcframework.sh` (under 20 lines), `.maestro/dino/usage-playback-events.yaml` (under 20 lines), `global.json` (under 20 lines), `tools/cloud/ensure-dotnet.sh` (under 20 lines), `tools/cloud/ensure-dotnet.test.mjs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/IosSystemTheme.cs` (under 20 lines)

**Waits for:** nothing.

2026-12-25: the note to merge after Slice 444's branch is over: its last branch `feat/s444-4` merged as PR #2500 and no 444 branch is on `origin`; its `dinoreader-ios-sim.yml` change is on `main`.

**Migrations:** none

split-ok: two unrelated asks (a second Mac service; an Xcode version move), each useful alone.

## Work

SDK, workload set and Xcode move together, as in Slice 379.

1. [x] The probe: on this branch, one run of `dinoreader-ios` (device build) and one of `dinoreader-ios-sim` with SDK 11.0.101, workload set 11.0.101.2 and `/Applications/Xcode_27.3.app`; write here whether both build, the simulator boots, and the flow passes. If not, stop and record why.
   *Batch 1 (cloud): the pins this probe needs are on the branch (release page read: iOS 27.3.11109, Xcode 27.3, SDK 11.0.101, workload set 11.0.101.2). The two runs are recorded below.*
   *Probe result (2026-12-29, head 8463529f1, image `xcode-27-arm64` 20261216.0451.1, Xcode 27.3 build 27C47, iOS workload 27.3.11109): both runs FAILED TO BUILD on the same single error, after the SDK, workload and Xcode selection steps passed.*
   - [`dinoreader-ios`](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52500952660): job `build`, step "Compile check (unsigned, simulator)"; the signed device build was never reached.
   - [`dinoreader-ios-sim`](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52500959726): job `simulator`, step "Build the simulator app"; the simulator was not booted and the flow `ios-read-back-reread-background.yaml` was not run.
   - Error: `src/Dino/DinoReader.App/Platforms/iOS/IosSystemTheme.cs(25,77): error CA1422`, `'UIScreen.MainScreen' is obsoleted on: 'ios' 26.0 and later`. It stops the build because `Directory.Build.props` lists CA1422 in `WarningsAsErrors`, with the rule "fix the code, never suppress". The line came with Slice 646.
   - Stopped as this item says; no app code was changed then.
   - *Fix (batch 3, cloud):* `ReadIsDark()` no longer uses the main screen: it returns the connected `UIWindowScene`'s own style, and `_lastDark` (false until a scene was read) when there is no scene yet; `WillConnect` then calls `Check()`. Readers (`ReadingPage`, `RatePopupPage`) open after a scene exists. A source-reading test that no file under the Dino iOS platform folder uses `UIScreen.MainScreen` was not added: it needs a line in `.claude/test-map.json` (`dino-scanners`), which PR #2844 holds (state read 2026-12-30: OPEN); add it after that merges.
   *Probe rerun (2026-12-30, head ed788b6bc):*
   - [`dinoreader-ios`](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52807300356): success, Xcode 27.3 (27C47). It is the unsigned simulator compile. The signed device (`.ipa`) steps were skipped: the workflow signs only when `release-dino.yml` calls it, so the device build and its upload are first proven by the next release.
   - [`dinoreader-ios-sim`](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52807309631): attempt 5 passed. The app built, the simulator booted (boot step 4 min 13 s), the app was alive after 20 s and the flow `ios-read-back-reread-background.yaml` passed. Image `xcode-27-arm64` 20261216.0451.1, simulator runtime iOS 27.2.
   - Attempt 4 of the same run failed at the flow's first step: `Simulator device failed to open dino-test://skip-first-run?lang=en`, "Operation timed out" (code 60), with the app alive and no crash report. The same code passed on attempt 5 and the same message is on record on `main` before this change, so a runner fault is likely, not proven.
   - Commits after ed788b6bc change only one Maestro Android flow and this slice file (`git diff --stat ed788b6bc HEAD`), so both runs cover the code being merged.
2. [x] The same pins everywhere Dino builds: the iOS, simulator, screenshot, Android and Windows workflows, `global.json`, the cloud script and its test. Install SDK 11.0.101 and the workload set on the PC and run the Dino tests and an Android Debug build.
   *Batch 1 (cloud): file changes done in all of those, plus `AndroidRelease.props` and a comment in `build-xcframework.sh`. The PC steps are recorded below.*
   *Run on the PC (2026-12-29 and 2026-12-30):*
   - Dino and shared tests passed locally on SDK 11.0.101 from a private copy, except two cases: `test-map run` at 8463529f1 ran 13 groups and 14747 test cases, and 12 groups passed. `scripts-node` failed on 2 `test-map-selftests` cases, caused by a stale `READERS` line number already on `main`. The fix is on `main` as b71c8cd75, and `scripts-node` is green since (it passed on 51a97a7, its files are unchanged).
   - `test-map run` at aee890c2e: exit 0, no failures (4 groups run on the PC, 10 counted from green GitHub jobs, 2 already passed earlier). `tools-node` is green on GitHub in [run 52822832955](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52822832955); four of its files failed only on the cloud Linux machine. Flow lint with `-CheckSource`: 313 flows, 0 findings.
   - The Android Debug build passed on the same SDK with Android pack 37.2.65.
   - Android Debug build on the system-wide SDK 11.0.101, workload set 11.0.101.2: passed, 0 errors, no CA1422; installed on the S21 2026-12-30 18:18:01.
   - S21 launch and reading flow (`usage-playback-events.yaml`): failed twice at its second book: opening `good-enough` gave `HOOK open-book failed no reading screen`, because that book is locked without a subscription (log: shelf total=4 shown=2 lapsed=2); `gingerbread-man` and `three-little-pigs` stay free (Slice 773). The flow now opens `gingerbread-man` as its second book (batch 3-2).
   - S21 `usage-playback-events` at aee890c2e: passed on its retry (41.7 s, exit 0, ended 19:37Z). The first attempt failed on `StoryTile is visible` because the phone's notification shade lay over the app (why it opened is unknown). Both books logged `book_opened`, `read_started`, `read_voice` and `spoken_line`. Logs: `D:/ReadTheStupidText-worktrees/reviews/s729-device-s21/` (files with `run3` in the name).
   - The system-wide PC install is done (2026-12-30).
   - Finding, not run: `.maestro/dino/leave-book-stops-read.yaml`, `.maestro/dino/default-view-per-book.yaml` and `.maestro/dino/ios-leave-book-stops-read.yaml` also open `good-enough` and may be out of date the same way; not touched.
   *Pins (batch 3, cloud): the PC now has SDK 11.0.101 and workload set 11.0.101.2 system-wide (owner, 2026-12-30), so `global.json`, `tools/cloud/ensure-dotnet.sh` and its test moved to 11.0.101 (`rollForward: latestPatch` kept); the installed-SDK check in the script counts only a 11.0.1xx at or above the floor, and two new tests pin that an installed 11.0.100 does not count and 11.0.102 does.*
3. [x] `.github/CLAUDE.md`: the toolchain pin paragraphs (iOS, Android, Dino Windows) name the new versions. (2026-12-25: the iOS paragraph already says the `xcode-27` image is generally available since 2026-10-15, [#15397](https://github.com/actions/runner-images/issues/15397), added in cd39b0e14; "public preview" is left only in the `runs-on` comment of `dinoreader-ios.yml` and of RTST's `ios.yml`, so fix the Dino one with item 2.)
   *Batch 1 and 3 (cloud): done in the file (iOS, Android, Dino Windows paragraphs; the SDK-pin paragraph now says the floor is 11.0.101 and that only the Dino app workflows pin it themselves; the local-build line says this PC has SDK 11.0.101 and workload set 11.0.101.2 in `C:\Program Files\dotnet`); the `dinoreader-ios.yml` runs-on comment is corrected.*

**Android and iOS.** The workload set carries both: the S21 gets a launch and one reading flow on the new build.

**Verification.** The Dino checks green on the pull request (quote the run ids), the S21 flow, and the next release's TestFlight build VALID (a *Watch* line, it does not hold the slice).

### Not yet verified

- [session] Light and dark on the iOS simulator, including a dark cold launch (neither the `dinoreader-ios-sim` workflow nor its flow switches the appearance).
- [session] The signed device build and its TestFlight upload (next release; a *Watch* line, it does not hold the slice).

Lines of the root `CLAUDE.md` to lift later (still name 11.0.100): line 63 (`.NET 11 (SDK 11.0.100, MAUI 11; Slice 379)`) and line 89 (`installed system-wide since 2026-11-18 (11.0.100 in C:\Program Files\dotnet ...`, `global.json`'s 11.0.100).

## Review

Findings files, all five with 0 important findings: `D:/ReadTheStupidText-worktrees/reviews/s729-high.md` (the whole diff at `high`, since the code change is 133 lines), `D:/ReadTheStupidText-worktrees/reviews/729-medium.md`, `D:/ReadTheStupidText-worktrees/reviews/729-check.md`, `D:/ReadTheStupidText-worktrees/reviews/s729-b3-medium.md` and `D:/ReadTheStupidText-worktrees/reviews/s729-b3-2-medium-2.md`.

*From review:*
- review read: `D:/ReadTheStupidText-worktrees/reviews/s729-high.md` findings 3/3 "The unchanged comment says"
- review read: `D:/ReadTheStupidText-worktrees/reviews/729-medium.md` findings 3/3 "The Windows NuGet cache key does not change with the SDK pin"
- review read: `D:/ReadTheStupidText-worktrees/reviews/729-check.md` findings 2/2 "The item 3 batch note still says"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s729-b3-medium.md` findings 5/5 "sdk_version keeps the last list entry that passes the floor"
- review read: `D:/ReadTheStupidText-worktrees/reviews/s729-b3-2-medium-2.md` findings 5/5 "The batch 1 note still says"

#### Small review findings (not fixed)

- `.maestro/dino/leave-book-stops-read.yaml:50` This flow, `default-view-per-book.yaml` and `ios-leave-book-stops-read.yaml` still open the locked `good-enough` (`reviews/s729-high.md` #1). Same as the finding bullet under item 2.
- `.github/workflows/dinoreader-windows.yml:300` The NuGet cache key holds neither the SDK version nor the workload set (`reviews/s729-high.md` #2). Same as `729-medium.md` #1 below.
- `.github/workflows/dinoreader-windows.yml:186` The comment says `SDK_VERSION` and `WORKLOAD_SET` "must match each other", but they are now 11.0.101 and 11.0.101.2 (`reviews/s729-high.md` #3)
- `.github/workflows/dinoreader-windows.yml:300` The Windows NuGet cache key does not change with the SDK pin, so the new runtime packs are never saved (`reviews/729-medium.md` #1)
- `CLAUDE.md:89` Root project notes still name SDK 11.0.100, lines 63 and 89 (`reviews/729-medium.md` #2). Still open: the root file is not edited here (the index pass lifts it).
- `tools/cloud/ensure-dotnet.sh:41` The installed-SDK check matches any 11.0.1xx and ignores the 11.0.101 patch floor (`reviews/729-medium.md` #3). Fixed: the floor is 11.0.101 in `global.json` and `ensure-dotnet.sh`, and the check counts only versions at or above it.
- `docs/plan/slices/729-dino-ios-xcode-27-3.md:38` The item 3 batch note said the `.github/CLAUDE.md` local-build line says SDK 11.0.101 is installed system-wide (`reviews/729-check.md` #1). No longer true: the note is corrected.
- `.github/CLAUDE.md:100` "the Dino workflows pin 11.0.101 themselves" is too wide: only the Dino app workflows pin it (`reviews/729-check.md` #2)
- `docs/plan/slices/729-dino-ios-xcode-27-3.md:43` The note on the stale `READERS` line did not say the fix is on `main` (`reviews/s729-b3-2-medium-2.md` #1). Fixed by this docs pass.
- `.maestro/dino/leave-book-stops-read.yaml:50` Other flows still open `good-enough`, which is locked without a subscription (`reviews/s729-b3-2-medium-2.md` #2). Recorded in the finding bullet under item 2.
- `.maestro/dino/usage-playback-events.yaml:53` The `gingerbread-man` change was not yet run on the phone (`reviews/s729-b3-2-medium-2.md` #3). Closed by the S21 pass under item 2.
- `docs/plan/slices/729-dino-ios-xcode-27-3.md:41` The batch 1 note still listed the PC install as open (`reviews/s729-b3-2-medium-2.md` #4). Fixed by this docs pass.
- `reviews/s729-b3-2-medium-2.md` #5: dropped, it concerns only RTST workflows.

Small findings of the s729-b3 review (`D:/ReadTheStupidText-worktrees/reviews/s729-b3-medium.md`); only #3 is corrected:
1. `IosSystemTheme.cs:28` the value is light until a scene connects, so a dark cold launch is to be confirmed on a device.
2. `IosSystemTheme.cs:28` the cached style is used after the last scene is gone.
3. The slice file contradicted the code (SDK floor, READERS line, PC install): corrected in batch 3-2.
4. `tools/cloud/ensure-dotnet.sh:57` relies on the ascending order of `--list-sdks`; an image below the floor gives a misleading error.
