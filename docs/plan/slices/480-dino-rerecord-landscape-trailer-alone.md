### Slice 480 — Dino: record the landscape trailer again, alone on the machine, and make every video recording run alone
**Product:** Dino

*Built 2026-12-06: items 1 and 2 (the recording lock and the choppy-clip failure) are built and pass the self-tests, merged as PR #1595 (2026-12-06, `[skip ci]`, not live until the next release without the marker). Items 3-5 are live VM or owner steps, not run; item 6 waits on item 5's ids. See Not yet verified.*

*Plan cleanup 2026-12-05: keep open, not started. Read on origin/main: no recording lock under `tools/`, `Save-Clip` still only counts late frames (`dino-store-shots.ps1:198-209`, `$slow++`), only the rule line in `tools/CLAUDE.md` exists. Items 1-4 are this slice's own work and all open. Item 5's push after the owner's go and the YouTube takedown moved to an Outstanding work line (outside wait on the owner's ask). Draft PR #1430 (Slice 403, open) overlaps this slice's Touches, which is why waves have not claimed it.*

*Plan cleanup 2026-12-08: keep open; items 1-2 verified on origin/main (`tools/recording-lock.ps1`, `tools/test-recording-lock.ps1`, `Assert-ClipSmooth` in `dino-store-shots.ps1`; PR #1595 MERGED 2026-12-06). The 2026-12-05 note's "draft PR #1430 overlaps, so waves have not claimed it" is stale: #1430 is MERGED, no longer a block. Own work left: item 3 (live VM re-recording alone), item 4 (render, `store-size-check.ps1`), item 5's YouTube upload (Slice 435's script) and read-only store-state read, item 6 (ids into Slice 291). The Play and Microsoft Store pushes stay a Watch/Outstanding line (owner's own ask that turn). No owner report on the trailer since 2026-11-29 14:45 (user-says).*

*Plan cleanup 2026-12-09: keep open. Read on origin/main: `recording-lock.ps1` is wired in `Invoke-DesktopTest.ps1:45`; no commit since #1595 touches `dino-store-shots.ps1` or `tools/dino/promo/store-landscape`, so items 3, 4 and 6 are untouched and are this slice's own work (live VM run alone, render, ids into Slice 291). Item 5's YouTube upload is own work through Slice 435's script (its upload loop is on main, a5f6838ab); the Play and Microsoft Store pushes stay a Watch line (owner's own ask). The Watch line's submission 1152921505702529774 is old: the pending Microsoft submission read 2026-12-08 is 1152921505702640925 (Certification); the Watch line is corrected in the index block. No owner report on the trailer after 2026-11-29 14:45 (user-says).*

*Plan cleanup 2026-12-09 (22:12 check): keep open. Read live: draft claim PR #1759 (`feat/s480-2`, OPEN, only the slice file changed, updated 2026-12-09 17:55 UTC) records item 3 attempted twice and failed (lock held, every clip over the 2% limit because unregistered MSBuild, qemu and node ran on the host). Worktree `s480-2` holds one uncommitted, unreviewed change: `Enter-QuietMachine` in `tools/emulator/activity.ps1` (`[math]::Max([long]0, ...)`, fixes an Int32 overflow on Windows PowerShell 5.1); `origin/main` still has `Max(0, ...)` (`git grep`, line 132), so the fix is not on main and not in any PR. `_shelf-s480` has no changes of its own (only untracked files shared with the primary). Items 3, 4, 5 (upload plus a small trailer mode in `tools/dino/promo/youtube/upload.mjs`, which takes only `--book --lang`) and 6 are still own work and open; the lock fix is own work (item 1's follow-up) and needs the two review passes before it ships with PR #1759.*

*Plan cleanup 2026-12-10 (22:39 check): keep open, unchanged since 2026-12-09. Read live: PR #1759 still OPEN (updated 2026-12-09 17:55 UTC); no commit on main since 2026-12-09 touches `activity.ps1`, `dino-store-shots.ps1`, `tools/dino/promo/youtube` or `store-landscape`; `activity.ps1:135` still has `Max(0, ...)` (Int32 fix not on main). Items 3, 4, 6, the Int32 fix and the small trailer mode in `upload.mjs` (item 5's upload) are own work and open. The store pushes stay an Outstanding work line (owner's ask that turn).*

**Touches:** `tools/desktop-vm/checks/dino-store-shots.ps1` (`Save-Clip`), `tools/desktop-vm/Invoke-DesktopTest.ps1`, `tools/desktop-vm/checks/dino-record.ps1`, `tools/dino/promo/store-landscape/README.md`, `tools/dino/promo/store-landscape/index.html`, `tools/dino/promo/store-landscape/meta.json`, `tools/dino/promo/store-landscape/assets/` (the re-recorded clips, items 3-4), the YouTube upload script of Slice 435 (item 5; `tools/dino/promo/youtube/`),  `tools/emulator/store-size-check.ps1`, `tools/recording-lock.ps1`, `tools/test-recording-lock.ps1`, `tools/emulator/activity.ps1` (wait message only), `.github/workflows/tools-selftests.yml` (one self-test step), `tools/CLAUDE.md`, `docs/plan/slices/291-store-listings-and-screenshots.md` (its Dino Microsoft Store media and Play video block).

**Starts after:** none.

## Why

The owner watched the trailer on YouTube (unlisted `5-XsKgwvaA4`, the Play preview video; the same render is the Microsoft Store trailer in submission 1152921505702529774) on 2026-11-29: "the recording is very bad. it breaks from point to point probably because at the same time the other tasks were doing other work."

The footage came from Slice 434's VM run 13 (`dino-store-shots`), taken while other sessions were building and testing on the same PC. `Save-Clip` (`tools/desktop-vm/checks/dino-store-shots.ps1:190-209`) grabs a PNG every 1/10 s; when a grab is late it copies the previous frame and only counts it (`$slow`), so a loaded host turns into frozen frames and jumps, and the check still passes.

## Decisions (owner, 2026-11-29)

1. Record the trailer again.
2. Every video recording (VM, emulator, phone, any promo footage) runs alone on the machine and the VM: no builds, tests, emulators or other VM runs at the same time.

## Work

- [x] 1. **A recording lock.** *(Built 2026-12-06: `tools/recording-lock.ps1` wraps the Slice 180 quiet-machine mutex in `tools/emulator/activity.ps1`, which already makes every `Start-Activity` (builds, flows runs, VM runs) wait while it is held; `Invoke-DesktopTest.ps1` takes it for any run with `dino-store-shots`, before its own `Start-Activity`. The only video recorder on this PC is that VM check: no `screenrecord` or ffmpeg capture exists under `tools/phone`, `tools/emulator` or `tools/dino/promo` (the promo scripts render, not capture; the iOS simulator `startRecording` clips in `.maestro/dino/` and `ios-sim-store-shots.sh` run on a Mac, outside this PC). Self-test `tools/test-recording-lock.ps1`, pwsh and powershell.)* Original text: One machine-wide lock that a recording takes, which waits until no build lock, device lock, emulator or other VM run is held, and which every build, flow run and VM run waits on while a recording holds it. Every script that records video takes it (`dino-store-shots` footage, any `screenrecord`/ffmpeg capture under `tools/`). Self-test in the tools self-tests.
- [x] 2. **A choppy recording fails.** *(Built 2026-12-06: `Assert-ClipSmooth` in `dino-store-shots.ps1`, limit `$MaxRepeatedFrameFraction = 0.02`, prints `CLIP <clip> <n> frames (<k> repeated for speed)` and throws naming the clip. No other footage recorder pads late frames.)* Original text: `Save-Clip` fails the check (non-zero, naming the clip) when more than 2% of a clip's frames were repeated for speed, instead of only counting them; the count is printed per clip. Same check for any other footage recorder that pads late frames.
- [ ] 2a. *(Feedback loop 2026-12-10-0255.)* The `Enter-QuietMachine` fix in `tools/emulator/activity.ps1` (`Max(0,...)` changed to `Max([long]0,...)`, an Int32 overflow) exists only uncommitted in worktree `s480-2`; draft PR #1759 does not hold it. Commit it to the claim branch and take it through both review passes with items 3-4, before the next recording try.
- [ ] 3. Re-record the landscape footage with `Invoke-DesktopTest.ps1 -App dino -Check dino-store-shots` alone on the machine (item 1's lock held), every clip at 0 repeated frames or within item 2's limit; then `media-review` checks the clips and the render for jumps across the whole recording.
- [ ] 4. Render the 1920 x 1080 trailer and thumbnail again from `tools/dino/promo/store-landscape/` and pass `store-size-check.ps1` (`windows-trailer`, `windows-thumbnail`).
- [ ] 5. Upload the new render to YouTube (unlisted, made for kids, through Slice 435's script). Prepare, but do not send, the Play preview-video change and the Microsoft Store trailer replacement: both are store writes that go only on the owner's own ask that turn (`home/rules/store-publishing.md`). Read first whether Microsoft Store submission 1152921505702529774 is still in certification and whether Play has a change in review, and tell the owner in one line what would be sent, where, and what it would replace, with the console links. *(Moved 2026-12-05 to Outstanding work: after the owner's go, push through the `store-listing` agent, read back, then take the old YouTube video `5-XsKgwvaA4` down only once Play shows the new one.)*
- [ ] 6. Record the new video id, the Play edit and the Microsoft Store submission in Slice 291's file.

## Verification

- Item 1's self-test: a build or flow run started while the recording lock is held waits; a recording started while a build runs waits.
- `media-review` on the new clips and render finds no frozen or jumping stretch; the run log shows each clip's repeated-frame count within the limit.
- Play's video field and the Microsoft Store trailer read back as the new video (after the owner's go).

#### Changed while building

- The lock reuses the Slice 180 quiet-machine mutex in `tools/emulator/activity.ps1` instead of a new mechanism; `Enter-QuietMachine` now uses one deadline for the mutex wait and the busy wait (high #2), and its timeout message names a recording or timing run.
- Only `dino-store-shots` takes the lock (`$script:RecordingChecks` in `tools/recording-lock.ps1`). `tools/CLAUDE.md` now says that unregistered builds and tests are not held off and must be stopped by hand (high #3).
- `Save-Clip` records every clip, collects the choppy ones and fails once at the end, naming each clip (high #1). `Exit-RecordingLock` never throws; a release failure only warns (high #5).

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/s480-recording-lock-high.md findings 6/6 "The 2% limit is a zero limit for every real clip"
- High pass: all 6 findings applied (3 important, 3 nit; its Outcome block reads Fixed 1-6).
- review read: D:/ReadTheStupidText-worktrees/reviews/s480-recording-lock-medium.md findings 7/7 "Any single late frame in a 30-40 frame clip exceeds the 2% limit"
- Skipped #1 (`reviews/s480-recording-lock-medium.md`): "Any single late frame in a 30-40 frame clip exceeds the 2% limit" - the slice's own bar (item 3: "every clip at 0 repeated frames or within item 2's limit"), so one late frame in a short clip failing is the intended strictness on a quiet machine.
- Skipped #2 (`reviews/s480-recording-lock-medium.md`): "The choppy-clip list is thrown only after every clip" - nit; the choppy list is thrown once at the end since the fix of high finding 1 (high pass Outcome: Fixed); an earlier exception is its own failure.
- Skipped #3 (`reviews/s480-recording-lock-medium.md`): "The mutex is never disposed" - nit; the process exits right after and the OS frees the mutex.
- Skipped #4 (`reviews/s480-recording-lock-medium.md`): "turns a ReleaseMutex failure into Write-Warning" - nit; a release failure only warns by high finding 5, and the extra try/catch is harmless.
- Skipped #5 (`reviews/s480-recording-lock-medium.md`): "The child calls the real Start-Activity" - nit; the child test uses its own Local mutex, the Global admit mutex is the real one only when a real job runs, and the flake risk is bounded by the activity wait.
- Skipped #6 (`reviews/s480-recording-lock-medium.md`): "The wiring check uses text IndexOf" - nit; the AST check is a test-hardening nicety, and the finally-release assertion already fails when the release is deleted.
- Skipped #7 (`reviews/s480-recording-lock-medium.md`): "The lock is taken after Build-TestPackage and preflight" - nit; the lock is taken before recording starts, and the package build is not a recording.

#### Checks run

- Suite file `reviews/s480-suite.md`: `tools/test-run-selftests-ci-form.ps1` (pwsh) exit 0; `tools/test-recording-lock.ps1` (Windows PowerShell 5.1) exit 0; `tools/emulator/test-activity.ps1` (5.1) exit 0; parse check of the 5 changed `.ps1` files exit 0 in pwsh and 5.1. `run-checks` did not run `line-endings.mjs` or `control-chars.mjs` (no such scripts in the tree); the builder and fixer ran them, exit 0.

#### For CLAUDE.md

- None beyond `tools/CLAUDE.md`, already edited by this slice (the recording-lock rule, with the lock's name and how to take it).

#### Resume (2026-12-09)

resume: item 3 failed twice in the night run: the recording lock was held but every clip broke the 2% limit (run 2: shelf 14/30, page 7/30, voices 5/30, record 12/40), because unregistered builds (MSBuild), an Android emulator and node ran on the host at the same time. Try next: rerun `powershell.exe -File tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check dino-store-shots` (not from Git Bash: PSModulePath) only when nothing else runs (the first wave-free window, or the end of a night, after the batched release); if the shelf clip still fails on an idle host, lower the capture size or frame rate for that clip. Item 5 needs a small trailer mode in `tools/dino/promo/youtube/upload.mjs` (it takes only `--book <stem> --lang`). The lock fix `[long]0` in `Enter-QuietMachine` (`tools/emulator/activity.ps1`, Windows PowerShell 5.1 Int32 overflow) sits uncommitted in worktree `s480-2`: review it and ship it with the rest. Empty folder `D:\ReadTheStupidText-worktrees\_shelf-s480` may be deleted.

resume (2026-12-11, third failed try, redesign needed): the `[long]0` fix passed both review passes (`reviews/s480-2-high.md`, `s480-2-medium.md`, no blocking findings; it is in the working tree, to be committed with this note). Third live run 2026-12-11 14:33-14:36 UTC, run under `pwsh -NoProfile -File` (Windows PowerShell 5.1 dies in `ConvertTo-SecureString` after the MSIX build; see `tools/desktop-vm/CLAUDE.md`), lock held, host quiet at the start (no dotnet, MSBuild or qemu), FAILED the 2% limit: shelf 12/30 (40%), page 7/30 (23%), voices 3/30 (10%), record 1/40 (2.5%); log `reviews/s480-item3-run3.log`. Another session's MSBuild started at 14:35:46, inside the window, so the last clips may be spoiled by load, but shelf and page failed on every try (three runs), so the 1920 x 1080 capture is probably too slow on its own. Next, do both: (a) make the recording lock also wait for unregistered MSBuild, qemu and node jobs (or have the driver run item 3 alone at the end of the night after the batched release); (b) redesign `Save-Clip` in `dino-store-shots.ps1` so a clip's frame rate matches what the capture can do (capture at a lower fps, or record in the guest with ffmpeg) instead of padding late frames. Then rerun item 3 alone. Items 4-6 unchanged (upload needs a trailer mode in `upload.mjs`).

#### Not yet verified

- [session] Item 3 attempt 2026-12-09 (worktree s480-2, PR #1759), NOT passed: the live run `Invoke-DesktopTest.ps1 -App dino -Check dino-store-shots -WithShelfPackages _shelf-s434` first failed in `Enter-QuietMachine` (`[math]::Max(0, <long>)` overflowed Int32 on Windows PowerShell 5.1: fixed to `[long]0` in `tools/emulator/activity.ps1`). Then two full runs, lock held both times (`RECORDING LOCK: held`), both failed the 2% limit: run 1 shelf 12/30, page 4/30, voices 1/30, record 2/40 repeated; run 2 shelf 14/30, page 7/30, voices 5/30, record 12/40. During run 2 the host still had 4 MSBuild processes, an Android emulator (qemu) and 7 node processes that are not registered activities, so the lock does not hold them off (known gap: only registered jobs wait). No footage was copied into `assets/footage/`; item 3 stays open: stop those processes (or run when the PC is idle), rerun, then `media-review`. (The shelf clip is choppy even at 1 late frame in 3: the capture may also be too slow at 1920 x 1080 on this host: unproven, check after an idle-machine run.)
- [session] Item 4 (render the 1920 x 1080 trailer and thumbnail, pass `store-size-check.ps1` `windows-trailer` and `windows-thumbnail`): not run 2026-12-09, no smooth footage from item 3 to render.
- [session] Item 5's YouTube upload not run 2026-12-09: `tools/dino/promo/youtube/upload.mjs` takes `--book <stem> --lang` and uploads rendered read-aloud books (`<out>/<book>/<lang>/video.mp4`), it has no path for a trailer file, and no trailer render exists yet. The OAuth files exist in `D:\secrets\dinoreader`. Needs a small trailer mode (or a manual-id path) added to the script, in this slice's Touches, once item 4 has a render.
- [session] Item 6 (ids into Slice 291): no new ids exist (no upload, no store write).
- [owner] Item 5 (YouTube upload through Slice 435's script, Play preview-video and Microsoft Store trailer pushes): the `store-listing` agent, only on the owner's own ask that turn; no console was touched by an agent.
- [session] Item 6 (the new video id, Play edit and Microsoft Store submission in Slice 291's file): after item 5 gives the ids.
- [session] The lock's live behaviour with a real VM run (a real `Invoke-DesktopTest.ps1 -Check dino-store-shots` printing `RECORDING LOCK: held`) is first seen in item 3's run; the self-test covers the lock and the clip limit on a fake load only. `tools/test-recording-lock.ps1` is listed in `.github/workflows/tools-selftests.yml` (first CI run of that step is on the PR).

#### Follow-ups
