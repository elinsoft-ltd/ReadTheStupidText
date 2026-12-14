# Slice 644 — crash-logs agent (Haiku) and skill: phone crash reports, installed version, TestFlight state
**Product:** Shared

Planned 2026-12-14. The owner asked: "Do we use a skill and sub agents to read and check the app logs?" They then answered "yes, plan and implement it right away".

**Touches:** `.claude/agents/crash-logs.md` (new), `.claude/skills/crash-logs/SKILL.md` (new), `tools/crashes/pull-iphone.ps1`, `tools/crashes/pull-iphone.test.ps1`, `tools/crashes/setup-imd.ps1` (new), `tools/crashes/pull-android.ps1` (new), `tools/crashes/pull-android.test.ps1` (new), `tools/crashes/testflight-state.py` (new), `tools/crashes/testflight-state.test.py` (new), `docs/plan/slices/644-crash-logs-agent.md`

## Why

During the Slice 642 crash hunt, the main thread (Opus) did this work by hand:
- Pulled the iPhone's crash reports with `pull-iphone.ps1`, using a libimobiledevice copy in its own scratchpad.
- Read the `.ips` files and ran `ideviceinstaller -l` to see which build was installed.
- Wrote one-off App Store Connect scripts to list the TestFlight builds and which tester group gets which build.

None of that needs judgement. The second "it crashed again" turned out to be the old 1.139.6 still installed, and the 1.139.7 fix was in the internal group only. A cheap agent can read both facts.

`analytics-query` (Haiku) already reads the app's own logs. Nothing covered the phone's own crash reports or the TestFlight state.

## Decisions

- One repo agent, `crash-logs`, pinned to **haiku**, with tools Bash, Read, Grep and Skill. It follows one skill, `crash-logs`, and is read-only on phones, stores and the repo. It never installs, deletes or clears anything on a phone, and never writes to App Store Connect or Play.
- Its reply is at most 12 lines, verdict first. Per platform it gives:
  - the installed version and build;
  - the newest crash for that app: time, version, exception and top frames, symbolicated when the release has dSYMs;
  - whether that crash's version is the installed one;
  - the server-side crash summary (`report.mjs`);
  - for iOS, the TestFlight builds and which group has which build.
- The main thread still makes the diagnosis. The agent reports facts and never names a cause.
- Android and iOS are covered in the same slice (the two apps are the same app).
- libimobiledevice is the Windows build `libimobiledevice.1.2.1-r1122-win-x64.zip`. It comes from https://github.com/libimobiledevice-win32/imobiledevice-net/releases/download/v1.3.17/libimobiledevice.1.2.1-r1122-win-x64.zip, pinned by SHA-256 `d7cb57a71270848c35c3f01006701535aadf6dfb52325863ea368c94a34a2cab`.
  - It is unpacked into `<worktrees folder>/.tools/libimobiledevice-1.3.17/`, the sibling `ReadTheStupidText-worktrees` folder, shared by every worktree as `.phone/` already is.
  - `pull-iphone.ps1` looks there after `-ToolPath` and PATH.

## Work

- [ ] 1. `tools/crashes/setup-imd.ps1`:
  - Downloads the zip above once and checks the SHA-256 (on a mismatch it stops with exit 4 and keeps nothing). It then unpacks into `<worktrees folder>/.tools/libimobiledevice-1.3.17/` and prints the folder.
  - Already there: exit 0 with no download.
  - It finds the worktrees folder the way `tools/phone` finds `.phone/` (read that code and reuse it, never a second copy).
- [ ] 2. `pull-iphone.ps1`:
  - (a) Default tool lookup in this order: `-ToolPath`, then PATH, then the `.tools` folder from item 1. When the tool is missing, the message names `setup-imd.ps1`.
  - (b) After the pull, read the installed apps with `ideviceinstaller -l` (same folder) and print `installed: <bundle id> <version> (<build>)` for Dino and RTST.
    - Get the version from `CFBundleShortVersionString`, through `-o xml` or whatever the tool supports; check its `--help` before writing code.
    - When the newest crash's `app_version` or `build_version` differs from the installed one, print `newest crash is from <ver> (<build>), installed is <ver> (<build>)`.
  - (c) Today 32 of 78 reports are skipped as "could not be read". That includes Dino hang reports (`UIKit-runloop-DinoReader.App-*.ips`), whose second part is plain text, not JSON.
    - Parse the first line (JSON header) separately from the body. When the body is not JSON, still list the report with its header fields (name, version, build, time, `bug_type`).
    - Print Dino and RTST hang (`UIKit-runloop-*`) reports as their own line `hangs: <count>, newest <time> <version>`.
  - (d) Also search the `Retired/` folder that `idevicecrashreport` writes, if the current code does not.
  - Self-tests in `pull-iphone.test.ps1` cover:
    - the lookup order;
    - the installed-vs-crash line from a saved `ideviceinstaller` output;
    - a header-only hang report fixture;
    - a `Retired/` fixture.
- [ ] 3. `tools/crashes/pull-android.ps1` (new; uses `tools/phone` `Find-Phone` / `common.ps1` for the device, USB first then wireless, never an emulator unless named):
  - Prints `installed: <package> <versionName> (<versionCode>)` for `uk.sirous.dinoreader` and `uk.sirous.dinoreader.dbg`, from `dumpsys package`.
  - Reads the phone's own crash and ANR records for those packages, which works for a Play build:
    - `adb shell dumpsys dropbox --print data_app_crash` and `data_app_anr`, filtered to the package;
    - `adb logcat -b crash -d`.
  - Saves the raw text under `-OutDir` (default `<worktree>/tmp/android-crashes`) and prints the newest crash per package: time, version, exception line and the top 8 `at` frames.
  - Same newest-crash-vs-installed line as item 2b.
  - Read-only: no `pm clear`, no uninstall, never cuts the device's network.
  - Before writing code, check the dropbox output on the S21 (serial `R3CR30FQT0V`) and design the parser on that real output.
  - Self-test `pull-android.test.ps1` runs on saved fixtures, with no device.
- [ ] 4. `tools/crashes/testflight-state.py` (new; reuses `pull-apple.py`'s `AppStoreConnect` client and its key lookup, never a second auth path):
  - For an app id (default Dino `6825053435`; `--app rtst` for RTST) it prints the newest N builds (default 5): version, build number, upload time, processing state, expired, internal and external beta state.
  - Then each beta group: name, internal or external, tester count, and its newest 3 build numbers.
  - Then the App Store versions' states (`appStoreVersions`, version, state, build).
  - Read-only GET calls only. The three reads to copy are what `asc_builds.py`, `asc_groups.py` and `asc_versions.py` did in the Slice 642 session, as written above.
  - `testflight-state.test.py` runs on saved JSON fixtures, with no network.
- [ ] 5. Skill `.claude/skills/crash-logs/SKILL.md`, the steps the agent follows. Each step that cannot run prints `NOT RUN: <step>: <why>`, and the next step still runs.
  - (1) Which phone: iPhone if `idevice_id -l` lists one, Android if adb lists one, both if both.
  - (2) Run `setup-imd.ps1` if needed, then `pull-iphone.ps1`, and/or `pull-android.ps1`.
  - (3) `node tools/crashes/symbolicate.mjs <newest Dino .ips>` when it is a crash, not a hang.
  - (4) `node tools/crashes/report.mjs -App dino -Since <date>` for the app's own and the stores' crash reports.
  - (5) For iOS, `python -I tools/crashes/testflight-state.py`.
  - (6) The reply format from the Decisions, with one line per fact and the file path of every saved report.
  - Rules in the skill:
    - Never advise delete, reinstall or clear data. Point at `pull-app-records.ps1` for a dev build.
    - Never say what caused the crash; report what the logs show.
    - Never put the owner's name, email or device id in any output.
- [ ] 6. Agent `.claude/agents/crash-logs.md` (`model: haiku`). Its description says to use it PROACTIVELY on every bug report about a released app, alongside `analytics-query` and `ground-in-code`, and when the owner says "it crashed" or "it does not open".
- [ ] 7. Prove it on the real phones.
  - Run the `crash-logs` agent itself (Haiku), with the iPhone 8 on USB.
    - Its reply must show the installed Dino version and build, as `ideviceinstaller -l` reads them.
    - It must show the newest Dino crash's version, the hang count, and the TestFlight groups with their builds. The live answer is 2026-12-14: Family has 1.139.8, Rofagha has 1.139.6.
  - Then run it with the S21 on USB, and it must show the installed Dino version.
  - Record both replies here.

## Lines to lift (index pass)

- Root `CLAUDE.md`, *Where the rules live*: `` `.claude/skills/crash-logs/SKILL.md` `` — on any crash or "it does not open" report, repo agent `crash-logs` (Haiku) reads the phone's crash and hang reports, the installed version, the server crash summary and the TestFlight builds and groups. It runs next to `analytics-query`; the main thread only diagnoses. (Slice 644)
- `tools/phone/README.md`: change the iPhone crash logs line to name `setup-imd.ps1`, the installed-version line and the hang line. Drop "Not yet run against a real iPhone" (it ran on the iPhone 8 on 2026-12-14). Add a `pull-android.ps1` line.
