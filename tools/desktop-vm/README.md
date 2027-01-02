# Desktop acceptance tests in a headless Hyper-V VM (Slice 163)

Windows desktop checks (the RTST tray app, the Dino Reader Windows head) run inside a Windows 11 VM that has no
window and no network adapter (once built), are reset to a `clean` checkpoint before and after every run, and never touch the host
desktop, tray, clipboard or installed packages. Decision 165, `docs/plan/slices/163-desktop-tests-in-hyperv-vm.md`.

## Use

```powershell
# 1. Build the unsigned dev MSIX once per build key (Slice 180). Invoke-DesktopTest.ps1 does this itself when none exists; run it by hand to build ahead:
tools\desktop-vm\Build-TestPackage.ps1 -App rtst        # or -App dino; prints the MSIX path; a finished build of the same inputs is reused
#    What it runs (same commands as CI; output goes to <worktrees>\_builds\<app>-windows-<key>\, not the repo):
msbuild src/Rtst/ReadTheStupidText.App/ReadTheStupidText.App.csproj -restore -p:Configuration=Release -p:Platform=x64 -p:RuntimeIdentifier=win-x64 `
  -p:GenerateAppxPackageOnBuild=true "-p:AppxPackageDir=D:\ReadTheStupidText-worktrees\_desktop-vm\pkgs\rtst\\" `
  -p:UapAppxPackageBuildMode=SideloadOnly -p:AppxBundle=Never -p:AppxPackageSigningEnabled=false
dotnet publish src/Dino/DinoReader.App -f net11.0-windows10.0.19041.0 -c Release -p:IncludeAndroid=false -p:Platform=x64 -p:AppxPackageSigningEnabled=false
#    (Dino writes to src/Dino/DinoReader.App/AppPackages/; copy that folder to ...\_desktop-vm\pkgs\dino\)
#    Slice 266: Build-TestPackage.ps1 also passes --artifacts-path <worktree>\.artifacts\win-<app> (msbuild: -p:ArtifactsPath=... -p:UseArtifactsOutput=true), so an Android build
#    in the same worktree (.artifacts\emu-<app>) shares no obj folder and neither prints "Waiting for another build". A fixer's Windows fast check is this script, not a separate
#    `dotnet publish -c Release`: the VM run then finds that package by its build key and prints "Reusing the <app> MSIX built for key ...".

# 2. Run (exit code 0 = every check passed; prints one PASS/FAIL line per check)
tools\desktop-vm\Invoke-DesktopTest.ps1 -App rtst          # or  -App dino   [-Package <msix>]
tools\desktop-vm\Invoke-DesktopTest.ps1 -App auto          # only the apps the change touches (tools\test-targets.ps1 -Platform windows); skipped ones are listed
tools\desktop-vm\Invoke-DesktopTest.ps1 -App rtst -Sabotage KillApp   # must FAIL: proves a check can fail
```

`Invoke-DesktopTest.ps1` uses the MSIX built for the current **build key** (a hash of `src/` and the root build files as they are on
disk, committed or not; `tools/emulator/build-cache.ps1`) from `<worktrees folder>\_builds\<app>-windows-<key>\`, running
`Build-TestPackage.ps1` first (outside the VM lock) when none exists, unless `-Package` is given. It never takes "the newest file", so a stale
package is not tested by accident; the newest 3 builds per app and worktree are kept. It restores
`clean`, starts the VM, signs a **copy** of the MSIX with a throw-away certificate (subject = the manifest publisher; the
CI MSIX is unsigned and a Store publisher is not in the "unsigned namespace", so `-AllowUnsigned` refuses it), trusts
that certificate inside the VM only, installs the package with its `Dependencies\x64` framework MSIX, runs the checks,
and restores `clean` again (the VM is left in the `Saved` state; nothing keeps running). On the host the throw-away
certificate lives in `Cert:\CurrentUser\My` for a moment and is removed with its private key in the same call; the
signed copy sits in `<VmRoot>\sign` and is deleted in a `finally`. Runs take a host-wide lock (a second run prints
"VM busy" and waits). Every long wait prints a progress line; Ctrl+C stops any script.

## Files

- `New-TestVm.ps1` builds the VM from nothing (`-Force` rebuilds, `-UpdateOnly` refreshes). `Reset-TestVm.ps1 [-Start]` restores `clean`.
- `Register-ElevatedRunner.ps1` (owner, in an elevated PowerShell 7 shell, from the primary checkout) registers the on-demand scheduled task `Rtst-DesktopVm-Refresh` (highest privileges, runs only `New-TestVm.ps1 -UpdateOnly`, log and `result.txt` in `%ProgramData%\RtstDesktopVm\logs`). The task runs an admin-only copy of `New-TestVm.ps1`, `_common.ps1` and `autounattend.template.xml` in `%ProgramData%\RtstDesktopVm\runner`, so a session cannot edit what runs elevated: **re-run the register script after those files change** (and after a PowerShell update, which moves the baked-in `pwsh.exe`). It runs only while the owner is logged on. A session then runs `pwsh -NoProfile -File tools/desktop-vm/Start-ElevatedRefresh.ps1`: it starts the task, polls, prints the log tail and exits 0 only on `EXIT 0` (exit 2 = task not registered, 5 = timeout). `-DryRun` on the register script prints the task definition without elevation. (Slice 600)
- `Invoke-DesktopTest.ps1` is the runner; `_common.ps1` holds the shared code; `autounattend.template.xml` is the answer file.
- `checks/*.ps1` run inside the VM in the signed-in desktop session (a PowerShell Direct session is a separate,
  non-interactive logon, so each check runs as a one-shot scheduled task). Each writes `{pass,message}`; `_lib.ps1` has
  the helpers (UIA lookups, tray icon, mouse and keys, log readers). Order matters: later checks use the running app.
  RTST: `rtst-language-rows` (Slice 373: the first-run language window's templated rows, no Retry or error line on an idle row; runs first, before `rtst-launch` answers that window), `rtst-launch`, `rtst-tray-icon`, `rtst-hotkey-read` (clipboard path), `rtst-selection-hotkey` (Notepad selection beats a clipboard decoy), `rtst-panel-speed`, `rtst-startup-task`.
  Dino: `dino-launch`, `dino-open-book`, `dino-page-turn`, `dino-settings` (Slice 189 flow: "For grown-ups" button, the real grown-up gate held 3.5 s with a mouse press via `Invoke-PressAndHold`, sum, grown-up mode, its gear, Settings with its groups, Back, Done to the kids' shelf; no test bypass). Add a check = add the file and its name to `$Apps` in the runner.
  Opt-in `rtst-panel-screenshot` (Slice 194, not in the default list) retakes the landing-page control panel picture: it raises the guest to 1920x1080, reads sample text, opens the panel from the tray and saves only the panel window as `results\control-panel.png` in the guest work dir. Run `Invoke-DesktopTest.ps1 -App rtst -Check rtst-panel-screenshot -CopyOut <folder in the worktree>` (launch check first, then only this one; the PNG is copied out before the VM is restored); convert to WebP and replace `site/img/control-panel.webp`.
  Opt-in `dino-animal-sound` (Slice 760, not in the default list) reads The Three Little Pigs past the pig's recording on page 5 and passes when the recording's file is in the app's cache folder and stays there (the app deletes it when the player fails) and the read goes on to page 6 by itself. Nobody hears it, and the VM has no sound device: a failure saying the file was deleted there says nothing about the app. Run `Invoke-DesktopTest.ps1 -App dino -Check dino-animal-sound`.
  Opt-in `dino-left-back` (Slices 769 item A7 and 814, not in the default list) presses Left up to 8 times on the third page of The Three Little Pigs and passes when page 1 shows (paused: after exactly two presses, one page each), in four cases: reading with presses 1.3 s apart, reading with presses 0.3 s apart, paused, and just opened. Each case has its own PASS or FAIL line, and a failure lists every press with its time, the page and the play button. Run `Invoke-DesktopTest.ps1 -App dino -Check dino-left-back`.
  Opt-in `dino-lock-chip-repeat` (Slice 769 item A5, not in the default list) unlocks the shelf once and then repeats 20 times the step of `dino-keyboard` where `LockChip` is read after `StoryTile` shows (Settings tab, Esc, wait for `LockChip`), prints how many of 20 passed and the time of each wait, and fails on the first miss; it unlocks again when the 30-second lock has run out. Run `Invoke-DesktopTest.ps1 -App dino -Check dino-lock-chip-repeat`.
  Opt-in `dino-store-search` (Slice 776 part A, not in the default list) searches the store with real keys: opening from the home and from All books, a title typed key by key, Clear, "Nothing found", Farsi typed as Unicode input, and Esc closing the language list first and the search second. Run `Invoke-DesktopTest.ps1 -App dino -Check dino-store-search -CopyOut <host folder>`.
  Opt-in `dino-store-rows-filters` (Slice 776 part C, not in the default list) covers the On offer and Paperbacks rows, the 1-5 and 6-9 age filters and the author list behind the Author row (with the pretend store's `offer=`).
  Opt-in `dino-store-author` (Slice 776 part B, not in the default list) checks a writer's page in the store: opening it from the search, its count line and two books, Newest and A-Z, Esc closing the language list first and the page second, and "More by" with "See all" on a book's page. It restarts Dino Reader and uses the pretend store with `books=rich`, which names the writers. Run `Invoke-DesktopTest.ps1 -App dino -Check dino-store-author -CopyOut <host folder>`.
  **Preflight** (Slice 207): the VM is offline by design (no network adapter), so `network` is for a check that truly needs the internet and no current check declares it; a check that only needs the voice pack declares `# needs: voice-pack`. A check may start with a header line `# needs: network, voice-pack`; the network probe runs only when a selected check declares `network`, every declared probe runs before the decision, and all missing items print in one NO-GO line. `Invoke-DesktopTest.ps1` tests the guest's network (an HTTPS request to `https://readthestupidtext.sirous.uk/`, 10 s; any HTTP answer counts) once the guest answers, before the package is copied, and the app's voice pack folder, (`<package>\LocalCache\packs\<id>`, `supertonic-3` for RTST, `kokoro-en` for Dino, as `PackFolders.PacksRoot()` and `PackConstants` define them) right after the MSIX install and before the first check (the folder exists only once the package is installed), for the checks about to run. A missing item prints `VM PREFLIGHT NO-GO: <items>`, restores `clean` and exits 3 with no check run. `-SkipPreflight` bypasses it. `rtst-panel-screenshot` declares both; the `clean` checkpoint has no pack and a fresh install has none, so it prints NO-GO unless something puts the pack in the guest first (not built yet: the Slice 194 follow-up) or `-SkipPreflight` is passed. With `-App auto`, a failed check (exit 1) outranks a NO-GO (exit 3) from another app.

## Where things live

Everything big is under `D:\ReadTheStupidText-worktrees\_desktop-vm\` (`-VmRoot`): `media\` (evaluation ISO, about 8 GB,
deleted after a build unless `-KeepIso`; the next build downloads it again), `screens\` (stall and failure screenshots), `pkgs\`
(built MSIX). **The VM's own files (VHDX and checkpoints) are not there:** they live in `C:\RtstDesktopVm\vm` (Slice 673 item 6; the owner moved the VM to C: on 2026-12-18 because D: ran full). A full build creates them in `-VmStorageDir` (default `C:\RtstDesktopVm\vm`) and `-Force` deletes no folder: it deletes only the old VM's own disk files (its VHDX and checkpoint disks, read from Hyper-V before `Remove-VM`, wherever they live) and stops with one line if `disk.vhdx` is still in the way; `-VmStorageDir` must be an absolute path with a drive letter and not a drive root; `-UpdateOnly`, the shrink and the tests read the path from Hyper-V. The VM account is `Administrator` (signed in automatically); its password is generated and stored as
`DESKTOP_VM_PASSWORD` in `D:\secrets\readthestupidtext\secrets.env` (manage-secrets), or set `RTST_VM_PASSWORD`.
Needs Hyper-V on and your user in *Hyper-V Administrators*; no elevation, and no `vmconnect` or Manager window is ever opened.

## Rebuild: when and how

**Monthly refresh: `New-TestVm.ps1 -UpdateOnly`** (about 15 minutes, no ISO, VM kept). It restores `clean`, lifts the Windows
Update freeze for that run, installs the pending updates exactly like a full build, freezes again, takes `clean-new` and
only then swaps the names (`clean` to `clean-prev`, `clean-new` to `clean`, both instant) and deletes `clean-prev` last, so a usable
`clean` always exists; any failure or Ctrl+C before the swap restores the old `clean`, and it refuses to publish when the guest
got no network or `-UpdateTimeoutMin` ran out. A guest that stops answering during an update round is read as restarting by itself (Slice 661): after 4 silent polls the stall limit becomes the reboot one (25 min), and a guest that answers again with a newer boot time and no result file ends the round as "reboot required" (the loop restarts it gracefully and searches again); every minute the note also prints which parts the poll returned (status, result, task state, bytes received, CPU, boot). `test-update-poll.ps1` checks the rule with no VM. The wait for the desktop after an update reboot is 90 min (Slice 673: on 2026-12-17 the guest sat on "Updates are underway. Please keep your computer on." for over 32 min while Windows finished the December cumulative update at boot, and the old 30 min limit threw `desktop did not come up`); a dead guest still ends earlier through the 25 min stall watch. A failed update or exhausted rounds still publish (the image is better than the old one) but print a warning in the final summary. The free-memory check (Slice 673) runs only where a run makes its own first, planned VM start, and never on a recovery path: in `-UpdateOnly` after the checkpoint-name repair and any shrink recovery, right before the refresh's own restore of `clean` (it needs the VM's configured startup memory plus 512 MB free); in a full build before the old VM is deleted (it needs the build's 6 GB plus 512 MB, whatever the old VM was set to); and once in the disk shrink, before its first change. If the host is short it ends (the shrink: is skipped with a warning and `clean` stays as it is) with one line naming the needed and the free MB and the largest memory users, instead of Hyper-V's `0x800705AA` at start. A VM that is not Off or Saved (Running, Paused, ...) holds its memory, so the check is skipped with a log line. The repairs, the shrink recovery, the shutdown helper and the restore helper (`Restore-CleanCheckpoint`) never run it. `test-refresh-memory.ps1` checks the decision, the sizes and the wiring with no VM. The free-disk check (Slice 673 item 6) sits beside it, with the same rule (only where a run makes its own first, planned VM start): the refresh needs 30 GB free on the drive that holds the VM's disk (the update child disk reached 22.2 GB on 2026-12-18), a full build 30 GB on the `-VmStorageDir` drive (the VHDX was 25 GB after a build, plus 5 GB), counting what deleting the old VM gives back; if short it ends with one line naming the drive, the needed and the free GB, "the VM was not started and nothing was changed". Every wait also stops at once, with a screenshot and one plain line naming the drive and its free GB, when Hyper-V pauses the VM for a full disk (state `PausedCritical`), instead of 25 minutes of "guest not answering"; the refresh then restores the old `clean` as for any stall. `test-refresh-disk.ps1` checks both with no VM. An interrupted swap is repaired by the next run of `-UpdateOnly`; until then `Reset-TestVm.ps1` and the tests say so when `clean` is missing.
It does not extend the 90-day evaluation (the licence days are printed at the end), and cannot be combined with `-Force`, `-IsoPath`
or `-SkipUpdates`; `-KeepIso` and `-InstallTimeoutMin` have no effect with it. Use `-Force` only when the licence runs out or the VM is damaged.
The refresh (and a full build) also **cleans and shrinks** (Slice 493): before the checkpoint the guest runs DISM `/StartComponentCleanup /ResetBase`, empties the update download and Delivery Optimization caches, temp and CBS logs, turns hibernation off and trims the free space (each step best effort, a warning if one fails; the guest's used space is printed before and after). After `clean` is published it merges every checkpoint into `disk.vhdx`, compacts it (`Optimize-VHD -Mode Pretrimmed`, the mode that works on an unmounted disk; it reclaims what the guest trim freed, and the size gain is not yet verified on the real VM), boots once, checks Windows Update is still off and takes `clean` again, printing the file size before and after. This needs an **elevated** PowerShell (the run stops at once without one) and room for a copy of the disk kept until the new `clean` passes: the disk chain's size plus 5 GB free on the disk's own drive, and the copy goes beside the disk. When that drive is short (Slice 673 item 6d) the copy may go to the one other place, `<VmRoot>\shrink-backup\` (same file names; the folder is made only when used and left empty afterwards), when that is another drive with the same room (chain size plus 5 GB) and the disk's own drive still has room for the merge (an estimate: the largest checkpoint disk plus 5 GB, since the Hyper-V docs do not say how much the merge needs). The choice is made once before anything changes; the marker records the place (`<state> beside|alternative`, written before the first byte is copied; a marker with no place word is the old format and means beside), recovery looks for the copy there, a copy that cannot be read (drive missing) while the state needs it stops the run with one plain line and changes nothing, and two copies stop the run with a line naming both files. The beside check reads only the disk's own drive, as before; the other drive and the checkpoint disk sizes are read only when beside does not fit. A rollback across drives marks `backup-made` first, prints what it copies, copies to `disk.vhdx.restore-partial` and renames it over the disk (an in-place copy when there is no room for a second one), marks `rolled-back`, and deletes the copy last (retried like the old VM files); a copy that will not delete is reported as such (the disk was restored) and the next run carries on and removes it. Without room anywhere only the shrink is skipped, with a warning naming both drives' need and free GB; the shrink is one ordered state machine (`started`, `merged`, `backup-made`, `optimized`, `clean-retaken`, `verified`) whose current state is written to `disk.vhdx.shrink-state`: a failed step rolls back (the copy goes back, `clean` is retaken), an interrupted one is finished or rolled back by the next `-UpdateOnly` (`backup-made` rolls back, every later state finishes), and the final summary names the real outcome: a failed rollback or a missing `clean` fails the run loudly, never "Done". A guest cleanup step that fails or times out is a warning and keeps the installed updates. `-SkipCompact` leaves the disk file alone (no elevation needed).

The VM runs the Windows 11 Enterprise **evaluation** (90 days; the host fetches the current ISO from the Microsoft Evaluation
Center page). `Invoke-DesktopTest.ps1` prints the days left and warns under 14 days, or when the licence is not counting, with the rebuild command. Rebuild with `New-TestVm.ps1 -Force` (about 55 minutes, unattended) only when: the evaluation lapses (Windows shows
"license expired"; short runs still work, but it begins shutting the VM down hourly), Windows asks for something the
checks cannot answer, or the VM is damaged.

The build has one online step (a network adapter named `BuildOnly` on `Default Switch`, removed before the checkpoint): it
activates the evaluation, then installs **every pending Windows update on purpose** with the Windows Update Agent API (run in
the guest as a SYSTEM task, rebooting and searching again, at most 6 rounds, `-UpdateTimeoutMin` 120 in all; `-SkipUpdates`
skips it), then **turns Windows Update off for good** (policies, services, scheduled tasks, the "finish setting up your
device" screen and tips). So the image is current as of its build date and frozen afterwards: UI positions stay stable and no
"install updates" prompt can appear. Before the checkpoint the build **reads the freeze back** from the rebooted guest (update
policies set, `wuauserv` disabled, no network adapter; `UsoSvc` still enabled is only a warning; 3 tries, 20 s apart) and
refuses to checkpoint otherwise. The update search is software only (no drivers; feature updates are included). If
`-UpdateTimeoutMin` runs out the build warns and carries on to the freeze. The checkpoint and every run stay offline. The script prints the guest's Windows version
after the updates and in its final "Done." line. A rebuild with updates took about 55 minutes on 2026-10-28 (Setup about
13, activation and 3 update rounds about 40). After the checkpoint the downloaded ISO is deleted (`-KeepIso` keeps it; an
`-IsoPath` file is never deleted). A full rebuild with `-Force` deletes only the old VM's disk files that lie inside its own Hyper-V folder and are named `disk.vhdx` or `disk_*.avhdx`; any other file in its chain (a shared base disk) is kept and named in a warning, and no other VM is ever read.

Every reboot during the build is a **Windows restart from inside the guest** (`Restart-Computer`), never `Restart-VM`: a
cumulative update finishes while Windows shuts down, and a hard reset skipped that, so the update reported "installed" twice
and the build number never moved. The "Press any key to boot from CD or DVD" prompt is answered with **X**, not Space: late
keys reach Setup's window, where Space pressed the focused Cancel button and Setup sat on "Are you sure you want to quit?".

**Stalls fail fast with a picture.** Every wait (first-logon provisioning, the rebooted desktop, the update rounds, opening a
session) watches for progress (power state, heartbeat, the disk growing, the update status, a new boot). No change for
`-StallMin` minutes (default 10) saves the VM screen as `<VmRoot>\screens\<time>-<reason>.png` from the host (no guest session
needed) and throws `stalled: <what it waited for>; screen: <png path>`. `Invoke-DesktopTest.ps1` does the same when a check
returns no result or the harness throws: the screenshot path is printed in the FAIL line, before `clean` is restored.

## Gotchas found while building it

- The new built-in-user route is `Administrator`: a `LocalAccount` created by the answer file ended up a standard user,
  so the first-logon commands (Developer Mode, policies) could not write HKLM.
- The Win11 taskbar is invisible to UI Automation here. The tray check therefore asks Windows for the notification-icon
  record (`HKCU\Control Panel\NotifyIconSettings`), promotes the icon onto the taskbar, and finds it by its own blue in a
  screenshot of the tray strip; the panel check clicks that spot. A tray icon that moves or changes colour fails the check.
- No audio device exists, so the hotkey check asserts that a Hotkey row carrying the sentinel text reaches the input log (and reports the states seen), not that the read ends.
- First run of each app shows a language page; the launch checks answer it (English, no network, phone/Windows voice).
- A killed app leaves a ghost tray icon, so each tray check also requires the process to be alive.

## Running next to emulators (Slice 180)

Measured on the 32 GB / 16-thread dev PC: the VM passes next to **one** emulator running flows, but with **two** emulators running flows at once the VM failed 0/3 (the Dino window did not open in 30 s; CPU 100%, RAM 30.7 GB). `Invoke-DesktopTest.ps1` therefore waits, printing why, while two emulators run flows (the activity registry in `tools/emulator/activity.ps1`); a second emulator's flows wait while the VM runs. `Build-TestPackage.ps1` builds at BelowNormal priority so a package build does not starve a VM or flows run.
