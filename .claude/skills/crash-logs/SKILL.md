---
name: crash-logs
description: Read the phone's own crash and hang reports, the installed Dino Reader version and build, the server-side crash summary and the TestFlight builds and groups, and report the facts (never a cause). Use on any bug report about a released app, "it crashed", "it does not open", or "which build is installed". Run it through the `crash-logs` agent (Haiku), read-only. Slice 644.
---

# Crash logs: what the phone and the stores say

Run from the repo root (`export MSYS_NO_PATHCONV=1` in Git Bash). Read-only on phones, stores and the repo: never install, delete, clear data, change the network or write to App Store Connect or Play.

Each step that cannot run prints `NOT RUN: <step>: <why>` in the reply, and the next step still runs.

1. **Pull, both phones.** Never run `idevice_id` or `adb devices` (they print device ids); run both scripts and decide which phone there is from their exit codes and `NOT RUN` lines. Say in the first line which phones answered (both, one, none).
   - iPhone: `pwsh -NoProfile -File tools/crashes/pull-iphone.ps1`. Exit 2 means the tool is missing: run `pwsh -NoProfile -File tools/crashes/setup-imd.ps1` once (it downloads the pinned libimobiledevice into `<worktrees folder>/.tools/` after a SHA-256 check; this is allowed, it changes nothing on the phone), then run `pull-iphone.ps1` again. Exit 3 means the pull failed (no phone, locked or untrusted): `NOT RUN: iphone: <the script's line>`; do not try to pair or unlock. It prints `installed: <bundle> <version> (<build>)`, the newest crash with its full file path and its unsymbolicated frames (report the symbolicated ones from step 3 instead), whether it is from the installed build, and `hangs: <count>, newest <time> <version>`. Reports are saved under `tmp/iphone-crashes/<time>/`.
   - Android: `pwsh -NoProfile -File tools/crashes/pull-android.ps1`. Exit 2 means no phone over adb: `NOT RUN: android: <the script's line>`. It picks USB first, then wireless; the reply need not say which. It prints the installed version for `uk.sirous.dinoreader` and the `.dbg` build, and the newest crash, ANR and native crash (time, version, exception or signal, top 8 frames). Raw text is saved under `tmp/android-crashes/<time>/`.
2. **Symbolicate prerequisite.** Keep the full `.ips` path that `pull-iphone.ps1` printed on the newest crash line; step 3 and the reply use it.
3. **Symbolicate** the newest Dino iPhone report when it is a crash, not a hang: `node tools/crashes/symbolicate.mjs <that .ips path>`. Hangs (`UIKit-runloop-*`) have no frames to symbolicate.
4. **Server side.** `node tools/crashes/report.mjs -App dino -Since <date>` (the date of the bug report; with none given, today minus 7 days, and say so in the reply): the app's own reports plus the stores' crash data.
5. **TestFlight (iOS).** `python -I tools/crashes/testflight-state.py` (`--app rtst` for RTST): newest builds with their beta state, each beta group with its tester count and newest builds, and the App Store versions.
6. **Reply**, at most 12 lines, verdict first, one line per fact, with the file path of every saved report (symbolicated frames are printed, not saved: quote them, no path):
   - per platform: installed version and build;
   - newest crash: time, version, exception, top frames (symbolicated when step 3 could);
   - whether that crash's version is the installed one;
   - hangs count and newest (iPhone);
   - the `report.mjs` summary in one or two lines;
   - iOS: TestFlight builds and which group has which build.

Rules:
- Never advise deleting, reinstalling or clearing data. For a dev build's app records point at `tools/crashes/pull-app-records.ps1`.
- Never say what caused a crash: report what the logs show. The main thread diagnoses.
- Never put the owner's name, email or a device id in any output.
- Run next to `analytics-query` and `ground-in-code` on every bug report about a released app.
