# Read The Stupid Text: parked `[phone]` checks

**Dropped 2026-12-18** (owner: "w the fuck the lines are parked?! the fucking project is dead! I might even delete it! drop any work relevant to RTST part! I only care about dino!"). Nothing here is to be run; the text below is history only.

Moved verbatim from `docs/plan/unverified.md`, section *Read The Stupid Text*, by Slice 551 on 2026-12-09. Read The Stupid Text is in maintenance mode (Slice 507, owner 2026-12-05): no device test runs RTST, so these checks are parked, not chased. The heading of each group is the slice's heading in `unverified.md`.

### Slice 342: Farsi ezafe override ([slice](../slices/342-farsi-voice-pack.md), [343](../slices/343-four-farsi-voices.md))
- [phone] **Device:** the ezafe on a device (Android, iOS, Windows) needs a flow that installs `piper-fa` and synthesises a Farsi page with no audio pack; the 2026-11-13 device run did not reach it (no RTST Farsi read flow; Dino flows play premade clips). (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))
- [phone] **Device (follow-up bug):** the Dino flows `farsi-speaker-first-join` and `premade-audio-past-roar` fail on main, unrelated to the ezafe (stuck on onboarding after skip-first-run lang=fa; a real fa audio pack replaced `fixture-13.m4a` after `pm clear`). (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 373: RTST voice rows RT1 and RT2 ([slice](../slices/373-rtst-voice-rows-rt1-rt2.md))
- [phone] VM check `rtst-language-rows` not run: free memory 7 GB was under the 8 GB the VM needs, so the VM was not started. (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))
- [phone] The Windows failed row (not downloaded line, error line, Retry): the VM has no forced-failure hook on Windows. (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))
- [phone] Layout check: no `layout-check ok` line was produced. (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))
- [phone] A real failed download on the S21. (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 341: Listening page: Farsi short words never dropped ([slice](../slices/341-farsi-short-words-never-dropped.md))
- [phone] **Device:** a phone run of short Farsi lines in Read The Stupid Text (mana with the ganji rescue, e.g. «سلام.», «آه.») is not done. (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 345: RTST: the Debug stall hook must block the reader's first-chunk wait ([slice](../slices/345-rtst-stall-hook-blocks-reader.md))
- [phone] **Device:** `stall-return-overlay` on iOS (**You**, no Mac; the iOS reader edit is not compiled or run) and on the Windows head (VM); only the Android emulator ran, twice, 2026-11-09. (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 314: Restore the stall overlay when the person returns to the reader ([slice](../slices/314-reader-stall-overlay-after-return.md))
- [phone] **Device:** Start a stalled read on Android, open Settings, come back: overlay and Cancel shown. (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 304: Slice 202 re-review and the InitWait order test ([slice](../slices/304-slice-202-rereview-and-initwait-test.md))
- [phone] **Device:** Importing the same text keeps the language (device). (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))
- [phone] **Device:** Language-change rebuild shows a loading state when it takes over 500 ms (review 9; caller in Settings/AppShell, not read by this slice). (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 217: rtst forced update ([slice](../slices/217-rtst-forced-update.md))
- [phone] **Device:** Slice 217 (PR #640): Windows forced and soft update on the VM (`rtst-update-forced` / `rtst-update-soft`); store button tap on the phone; iOS compile in CI and TestFlight hand check ([slice](slices/217-rtst-forced-update.md)). Harness gap (2026-11-13 VM run): the `rtst-update-forced` / `rtst-update-soft` VM checks do not exist and the Release MSIX has no test hooks. (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 214: rtst phone cold first audio ([slice](../slices/214-rtst-phone-cold-first-audio.md))
- [phone] **Device:** Slice 214 (PR #647): piece 2 timing against piece 1 at 1x and 2x (run `tools/phone/audio-timing.ps1 -App rtst -Aot` on the S21; it flags gaps); a truly cold run after a fresh install or reboot; iOS TestFlight first-audio timing by hand ([slice](slices/214-rtst-phone-cold-first-audio.md)). (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 211: play before detection waits for it ([slice](../slices/211-play-before-detection-waits-for-it.md))
- [phone] **Device:** Slice 211 (PR #633): S21 rerun of the Slice 139 race (tap ~0.4 s after typing, against the 1456 ms baseline); iOS TestFlight hand check; back-during-wait scripted check not run; `translation-wait-cancel` not run; Debug iOS compile of the final code (incl. the hold-detection hook) not done ([slice](slices/211-play-before-detection-waits-for-it.md)). (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 190: rtst phone sentence highlight ([slice](../slices/190-rtst-phone-sentence-highlight.md))
- [phone] **Device:** Slice 190 (PR #573): on-screen sentence highlight PASS on the S21 (2026-10-30); pause/resume mid-chunk; iOS TestFlight read of a 3-sentence ... [full text](2026-10-30-outstanding-detail.md#o007) ([slice](slices/190-rtst-phone-sentence-highlight.md)) (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 170: tray panel controls row fits ([slice](../slices/170-tray-panel-controls-row-fits.md))
- [phone] **Device:** Device check at 100% and 150% scale, idle and reading, in English (all five toggles and the wait flyout fully visible). (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 142: rtst windows early start ([slice](../slices/142-rtst-windows-early-start.md))
- [phone] **Device:** Slice 142: packaged desktop run done 2026-10-26 on a CPU-saturated host; re-check first-audio timing on a quiet machine; prompt tray exit not verified ([slice](slices/142-rtst-windows-early-start.md)). (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 141: rtst windows wait indicator ([slice](../slices/141-rtst-windows-wait-indicator.md))
- [phone] **Device:** The panel ring (Play becomes the ring with Cancel) re-check on the desktop (native read dropped). (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 139: rtst phone early start ([slice](../slices/139-rtst-phone-early-start.md))
- [phone] **Device:** Slice 139: emulator 2026-10-26 (swapping AVD): early work finished gives first audio in 396-749 ms with a cache hit on sentence 1, but in-flight ... [full text](2026-10-30-outstanding-detail.md#o040) ([slice](slices/139-rtst-phone-early-start.md)) (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 138: rtst phone wait indicator ([slice](../slices/138-rtst-phone-wait-indicator.md))
- [phone] **Device:** Slice 138: emulator PASS 2026-10-26; sub-500 ms play start PASS on the S21 (61-140 ms); not seen: an ML Kit progress % (Slice 139 downloads the ... [full text](2026-10-30-outstanding-detail.md#o035) ([slice](slices/138-rtst-phone-wait-indicator.md)) (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

### Slice 99: rtst mobile minimal main page ([slice](../slices/99-rtst-mobile-minimal-main-page.md))
- [phone] **Device:** Slice 99: full TalkBack walk-through; iOS device run; Settings voice name refresh PASS on the S21 ([S21 night runs](2026-10-29-s21-night-runs.md)) ([slice](slices/99-rtst-mobile-minimal-main-page.md)). (live check 2026-12-08: unreachable: RTST is parked in maintenance mode and no device test runs RTST (Slice 507))

## RTST-only lines that sat under the Dino Reader and Shared headings

### Slice 364: Slice 357 design pass ([slice](../slices/364-server-errors-design-pass.md))
- [phone] **Device:** RTST App x64 voice error text (`Error_Server` / `Error_VoiceGone`) on the VM. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run))
- [phone] **Device:** RTST Android pack-failure text on a device. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run))

### Slice 379: Everything to the latest stable, .NET 11 ([slice](../slices/379-everything-to-latest-stable.md))
- [phone] **Device:** Windows tray read in the Hyper-V VM. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run))
- [phone] **Device:** RTST Scan flow. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run))

### Slice 372: S21 check fixes ([slice](../slices/372-s21-check-fixes-2026-11-13.md))
- [phone] **Device:** left on the phone by the runner: `/sdcard/Download/rtst-packs-aside/uk.sirous.readthestupidtext.dbg/packs-20261113172728.tar` (the dev app's own pack backup). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run))

### Slice 357: Server errors the user can see: standard messages per status ([slice](../slices/357-server-error-messages.md))
- [phone] **Device:** RTST pack-failure text on a device: no scripted hook for a pack server error. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run))

### Slice 295: Bump MauiVersion for dotnet/maui PR 38662 ([slice](../slices/295-bump-maui-version-for-pr-38662.md))
- [phone] **Device:** RTST emulator flows on MAUI 10.0.130: not reached in the one emulator run (Dino only). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run))

### Slice 320: Device-check fixes and missing test hooks from the 2026-11-08 run ([slice](../slices/320-device-check-tooling-from-2026-11-08-run.md))
- [phone] **Device:** RTST `stall-return-overlay` failed twice (the hook does not block the reader); moved to [Slice 345](../slices/345-rtst-stall-hook-blocks-reader.md). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run))

### Slice 225: Device-test tooling leftovers, night 2026-10-31-1301 ([slice](../slices/225-device-tooling-leftovers-night-2026-10-31-1301.md))
- [phone] **Device:** Paused-notification checks on the S21 (needs `run-checks.ps1 -Build -App rtst` first; cache miss). Passed 2026-11-13: `paused-notification-network` in 57 s (title "Download paused. Tap to finish.", text "English voice (124 MB) · 0% done"; tap resumed `PACKDL start pack=supertonic-3 offset=990290`; notice cleared). Still open: the other text variants, the repost flags check (Slice 372). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run))
