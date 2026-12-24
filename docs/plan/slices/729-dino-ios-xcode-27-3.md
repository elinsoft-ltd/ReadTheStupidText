# Slice 729 — Dino: build the iOS app with Xcode 27.3
**Product:** Dino

*Planned (new 2026-12-24).* Owner, 2026-12-24: "should we not requst Xcode 27.3", then "add if you need new slice". No other slice covers it ([Slice 379](379-everything-to-latest-stable.md) moved to 27.2).

**Why.** Xcode 27.3 is Apple's newest release and .NET supports it since 18 December: iOS SDK 27.3.11109 in workload set 11.0.101.2, which needs SDK 11.0.101 ([release](https://github.com/dotnet/macios/releases/tag/dotnet-11.0.1xx-xcode27.3-11109)). There is nothing to request from GitHub: image 20261216.0451.1 already holds Xcode 27.3 build 27C47 at `/Applications/Xcode_27.3.app`, the same build Apple released on 14 December (Xcode Cloud lists 27C47 as its latest release), although the image's [readme](https://github.com/actions/runner-images/blob/main/images/macos/xcode-27-arm64-Readme.md) names it "Release Candidate". GitHub keeps [#15534](https://github.com/actions/runner-images/issues/15534) open for CoreSimulator bugs that this Xcode brought to the image; that is a *Watch* line in `plan.md`, not part of this slice. The move does nothing for jobs that get no Mac.

**Untried:** an `iossimulator-arm64` and a device build of Dino with SDK 11.0.101, workload set 11.0.101.2 and Xcode 27.3 on the `xcode-27` image, and the upload of that build.

**Analytics:** none: build toolchain only, nothing a user sees changes.

**Touches:** `global.json` (under 20 lines), `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `.github/workflows/store-screenshots.yml` (under 20 lines), `.github/workflows/dinoreader-android.yml` (under 20 lines), `.github/workflows/dinoreader-windows.yml` (under 20 lines), `tools/cloud/ensure-dotnet.sh` (under 20 lines), `tools/cloud/ensure-dotnet.test.mjs` (under 20 lines), `src/Shared/AndroidRelease.props` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)

**Waits for:** nothing. Slice 444's branch edits `dinoreader-ios-sim.yml`: merge after it or take its change.

**Migrations:** none

split-ok: two unrelated asks (a second Mac service; an Xcode version move), each useful alone.

## Work

SDK, workload set and Xcode move together, as in Slice 379.

1. [ ] The probe: on this branch, one run of `dinoreader-ios` (device build) and one of `dinoreader-ios-sim` with SDK 11.0.101, workload set 11.0.101.2 and `/Applications/Xcode_27.3.app`; write here whether both build, the simulator boots, and the flow passes. If not, stop and record why.
2. [ ] The same pins everywhere Dino builds: the iOS, simulator, screenshot, Android and Windows workflows, `global.json`, the cloud script and its test. Install SDK 11.0.101 and the workload set on the PC and run the Dino tests and an Android Debug build.
3. [ ] `.github/CLAUDE.md`: the toolchain pin paragraph names the new versions and says the `xcode-27` image is generally available since 2026-10-15 ([#15397](https://github.com/actions/runner-images/issues/15397)), not "public preview".

**Android and iOS.** The workload set carries both: the S21 gets a launch and one reading flow on the new build.

**Verification.** The Dino checks green on the pull request (quote the run ids), the S21 flow, and the next release's TestFlight build VALID (a *Watch* line, it does not hold the slice).
