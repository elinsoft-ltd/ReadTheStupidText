# Slice 729 — Dino: build the iOS app with Xcode 27.3
**Product:** Dino

*Plan-cleanup check 2026-12-25: keep open, items 1-3 are not started (no `*729*` branch or PR; `origin/main` still pins SDK and workload set 11.0.100 and Xcode 27.2). Read live: the .NET release (2026-12-18, workload set 11.0.101.2, SDK 11.0.101), Xcode 27.3 build 27C47 (released 2026-12-14) and the image readme 20261216.0451.1 are as written below. Probe note: runner-images [#15553](https://github.com/actions/runner-images/issues/15553) (open) reports that a booted simulator can keep an `xcode-27` runner overloaded on image 20261216.0451; GitHub's comment of 2026-12-25 says the fix comes with the next rollout, so read the image version in "Set up job" if the simulator run of item 1 hangs.*

*Plan-cleanup check 2026-12-26: keep open, items 1-3 still not started (no 729 branch or PR; `origin/main` still pins 11.0.100 and Xcode 27.2; this PC has SDK 11.0.100, not 11.0.101). Read live: [#15534](https://github.com/actions/runner-images/issues/15534), [#15553](https://github.com/actions/runner-images/issues/15553) and [#15291](https://github.com/actions/runner-images/issues/15291) are open and the image readme is still 20261216.0451.1. The `.github/CLAUDE.md` line on local builds also names SDK 11.0.100 and says this PC has no system-wide .NET 11 SDK, which is wrong (`dotnet --list-sdks` shows it in `C:\Program Files\dotnet`); fix it with item 3.*

*Plan-cleanup check 2026-12-27: keep open, items 1-3 still not started (no 729 or Xcode branch or PR; `origin/main` still pins SDK and workload set 11.0.100 and Xcode 27.2; this PC has SDK 11.0.100 only). Read live: the .NET iOS release for Xcode 27.3 (27.3.11109) is still the latest, SDK 11.0.101 is out, the image release is still 20261216.0451 with Xcode 27.3 build 27C47, and #15534 and #15553 are open with no newer comment about a new image. Nothing holds the start; the picker leaves it out only for its place in the order. #15291 (no free `macos-15` runners) is about runner supply, not this Xcode, so it left the Watch line in `plan.md`.*

*In progress (wave slice-729, 2026-12-29), draft PR.* Planned 2026-12-24. Owner, 2026-12-24: "should we not requst Xcode 27.3", then "add if you need new slice". No other slice covers it ([Slice 379](379-everything-to-latest-stable.md) moved to 27.2).

**Why.** Xcode 27.3 is Apple's newest release and .NET supports it since 18 December: iOS SDK 27.3.11109 in workload set 11.0.101.2, which needs SDK 11.0.101 ([release](https://github.com/dotnet/macios/releases/tag/dotnet-11.0.1xx-xcode27.3-11109)). There is nothing to request from GitHub: image 20261216.0451.1 already holds Xcode 27.3 build 27C47 at `/Applications/Xcode_27.3.app`, the same build Apple released on 14 December (Xcode Cloud lists 27C47 as its latest release), although the image's [readme](https://github.com/actions/runner-images/blob/main/images/macos/xcode-27-arm64-Readme.md) names it "Release Candidate". GitHub keeps [#15534](https://github.com/actions/runner-images/issues/15534) open for CoreSimulator bugs that this Xcode brought to the image; that is a *Watch* line in `plan.md`, not part of this slice. The move does nothing for jobs that get no Mac.

**Untried:** an `iossimulator-arm64` and a device build of Dino with SDK 11.0.101, workload set 11.0.101.2 and Xcode 27.3 on the `xcode-27` image, and the upload of that build.

**Analytics:** none: build toolchain only, nothing a user sees changes.

**Touches:** `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `.github/workflows/store-screenshots.yml` (under 20 lines), `.github/workflows/dinoreader-android.yml` (under 20 lines), `.github/workflows/dinoreader-windows.yml` (under 20 lines), `src/Shared/AndroidRelease.props` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/StoreKit2/build-xcframework.sh` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines)

**Waits for:** nothing.

2026-12-25: the note to merge after Slice 444's branch is over: its last branch `feat/s444-4` merged as PR #2500 and no 444 branch is on `origin`; its `dinoreader-ios-sim.yml` change is on `main`.

**Migrations:** none

split-ok: two unrelated asks (a second Mac service; an Xcode version move), each useful alone.

## Work

SDK, workload set and Xcode move together, as in Slice 379.

1. [ ] The probe: on this branch, one run of `dinoreader-ios` (device build) and one of `dinoreader-ios-sim` with SDK 11.0.101, workload set 11.0.101.2 and `/Applications/Xcode_27.3.app`; write here whether both build, the simulator boots, and the flow passes. If not, stop and record why.
   *Batch 1 (cloud): the pins this probe needs are on the branch (release page read: iOS 27.3.11109, Xcode 27.3, SDK 11.0.101, workload set 11.0.101.2). Left: the two runs on the PC.*
2. [ ] The same pins everywhere Dino builds: the iOS, simulator, screenshot, Android and Windows workflows, `global.json`, the cloud script and its test. Install SDK 11.0.101 and the workload set on the PC and run the Dino tests and an Android Debug build.
   *Batch 1 (cloud): file changes done in all of those, plus `AndroidRelease.props` and a comment in `build-xcframework.sh`. Left: the PC install, the Dino tests, the Android Debug build and the S21 flow.*
   *Deviation (coordinator, 2026-12-29): `global.json`, the cloud script and its test stay at 11.0.100, as does the floor named in `.github/CLAUDE.md`, because this PC has only SDK 11.0.100 and a system-wide install needs the owner's click on the Windows permission prompt; `rollForward: latestPatch` accepts 11.0.101, and every Dino app workflow pins 11.0.101 itself.*
3. [ ] `.github/CLAUDE.md`: the toolchain pin paragraphs (iOS, Android, Dino Windows) name the new versions. (2026-12-25: the iOS paragraph already says the `xcode-27` image is generally available since 2026-10-15, [#15397](https://github.com/actions/runner-images/issues/15397), added in cd39b0e14; "public preview" is left only in the `runs-on` comment of `dinoreader-ios.yml` and of RTST's `ios.yml`, so fix the Dino one with item 2.)
   *Batch 1 (cloud): done in the file (iOS, Android, Dino Windows paragraphs and the local-build line, now saying SDK 11.0.101 installed system-wide); the `dinoreader-ios.yml` runs-on comment is corrected. Left: the verification runs.*

**Android and iOS.** The workload set carries both: the S21 gets a launch and one reading flow on the new build.

**Verification.** The Dino checks green on the pull request (quote the run ids), the S21 flow, and the next release's TestFlight build VALID (a *Watch* line, it does not hold the slice).
