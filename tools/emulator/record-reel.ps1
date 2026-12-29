param([Parameter(Mandatory)][string]$Flows, [int]$LockWaitMinutes = 4, [int]$FlowRunMinutes = 6, [int]$MaxMinutes = 10, [string]$PushFrom = '', [string]$Gpu = '', [switch]$NoNineSixteen)
# Slice 671 part C: one recording run for a reel, alone on the machine (tools/recording-lock.ps1), Debug build only, run-flows -NoBuild.
# The emulator screen is set to 1080x1920 at 480 dpi (the app keeps its 360 dp width) for the run and ALWAYS put back, also when a flow fails
# (the reset is in `finally`): a shared emulator left at 9:16 makes every later device test run on the wrong screen.
# Save what it records with tools/dino/promo/recordings/recordings.mjs (check first, add after): see tools/dino/promo/reels/README.md in the private marketing repo (D:\DinoMarketing, Slice 694; the recordings go into its tools/dino/promo/recordings/).
#   powershell -NoProfile -File tools/emulator/record-reel.ps1 -Flows .maestro/dino/reel-shelf.yaml [-PushFrom <folder of <id>/story-v<n>.dino>] [-Gpu <mode>] [-NoNineSixteen]
# -PushFrom copies the paid books' packages in as tools/emulator/store-screenshots.ps1 does (pm clear first).
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
. (Join-Path $root 'tools\recording-lock.ps1')
. (Join-Path $root 'tools\lease-common.ps1')   # Slice 760 item 12: Assert-AdbWriteAllowed
$adb = Join-Path $env:ANDROID_HOME 'platform-tools\adb.exe'
$serial = 'emulator-5554'
$pkg = 'uk.sirous.dinoreader.dbg'
# The flow run stops at $FlowRunMinutes (the hard 10-minute rule for device and emulator runs; the lock wait is capped separately at 4 minutes, so lock and run together stay under 10 minutes by default).
# run-flows runs IN this process (a child process would wait for the recording lock this script holds); a watchdog process stops the children that run-flows started after the cap, which makes run-flows fail.
# The watchdog never stops the children that already existed when it began (the emulator), never itself, never a process named emulator or qemu, and never the adb SERVER (an adb whose command line has fork-server or start-server): the `finally` below needs a live device for `wm size reset`.
# An adb CLIENT child (`adb logcat -d` on a dead emulator hung 2026-12-18 and ran past the old cap) IS stopped.
# A run past the cap has the flow's children stopped and the script exits 124; the `finally` below still resets the screen and releases the lock.
# Slice 671 D2: the 10-minute stop stops the CHILD processes of the WHOLE script (lock wait, start, install, push, flows and what follows) and ends the script at its next check, not only the flow run: a second watchdog of $MaxMinutes minutes starts before the lock wait; it stops children and sets a marker each step checks (a step that loops inside this process ends only at its own timeout), and the reset steps in `finally` go through Invoke-AdbCapped (20 s each), so a dead emulator cannot hold the script.
function Start-CapWatchdog([int]$Minutes, [string]$Marker) {
    $known = (@(Get-CimInstance Win32_Process -Filter "ParentProcessId=$PID") | ForEach-Object { $_.ProcessId }) -join ','
    $watch = "Start-Sleep -Seconds $($Minutes * 60); Set-Content -Path '$Marker' -Value stopped; `$known = @($known); Get-CimInstance Win32_Process -Filter 'ParentProcessId=$PID' | Where-Object { `$_.ProcessId -ne `$PID -and `$known -notcontains `$_.ProcessId -and `$_.Name -notmatch 'emulator|qemu' -and -not (`$_.Name -match 'adb' -and `$_.CommandLine -match 'fork-server|start-server') } | ForEach-Object { & taskkill /T /F /PID `$_.ProcessId }"
    return Start-Process -FilePath (Get-Process -Id $PID).Path -ArgumentList @('-NoProfile', '-Command', $watch) -PassThru -WindowStyle Hidden
}
function Invoke-FlowRunCapped([string]$Root, [string]$FlowList, [int]$Minutes) {
    $marker = Join-Path ([IO.Path]::GetTempPath()) ("record-reel-{0}.timeout" -f [guid]::NewGuid())
    $dog = Start-CapWatchdog $Minutes $marker
    try {
        & (Join-Path $Root 'tools\emulator\run-flows.ps1') -App dino -NoBuild -Flow $FlowList | Out-Host
        $code = $LASTEXITCODE
    } finally {
        if (-not $dog.HasExited) { Stop-Process -Id $dog.Id -Force }
    }
    if (Test-Path $marker) { Remove-Item $marker -Force; Write-Host "FLOW RUN stopped: it ran past $Minutes minutes."; return 124 }
    return $code
}
# One adb call that gives up after $Seconds (a dead emulator makes `adb shell` wait for the device for ever). Returns the output text, or $null when adb did not answer in time (its process tree is stopped).
function Invoke-AdbCapped([string[]]$AdbArgs, [int]$Seconds = 20) {
    $out = Join-Path ([IO.Path]::GetTempPath()) ("record-reel-adb-{0}.txt" -f [guid]::NewGuid())
    try {
        $p = Start-Process -FilePath $adb -ArgumentList (@('-s', $serial) + $AdbArgs) -PassThru -WindowStyle Hidden -RedirectStandardOutput $out -RedirectStandardError "$out.err"
        if (-not $p.WaitForExit($Seconds * 1000)) { & taskkill /T /F /PID $p.Id | Out-Null; return $null }
        if (Test-Path $out) { return ((Get-Content $out -Raw) + '') }
        return ''
    } finally { Remove-Item $out, "$out.err" -Force -ErrorAction SilentlyContinue }
}
# Pure. The one report line for the `wm size` read-back after the reset: $null text means adb did not answer ("not reached"), an "Override size" line means the reset did not take.
function Get-WmSizeReport($Text) {
    if ($null -eq $Text) { return 'WM SIZE NOT REACHED: adb did not answer within 20 s after the reset (the emulator may be dead); the screen size is unknown.' }
    $line = ($Text -split "`r?`n" | Where-Object { $_ -match 'size' } | ForEach-Object { $_.Trim() }) -join ' | '
    if ($Text -match 'Override size') { return "WM SIZE STILL OVERRIDDEN after the reset: $line" }
    return "WM SIZE read back after the reset: $line"
}
$capMarker = Join-Path ([IO.Path]::GetTempPath()) ("record-reel-script-{0}.timeout" -f [guid]::NewGuid())
$scriptDog = Start-CapWatchdog $MaxMinutes $capMarker
function Test-ScriptCapped { return (Test-Path $capMarker) }
$code = 7
$stop = $false
# The lock is taken outside the try: a lock that was never won must not reset a screen another recording is using.
try { $lock = Enter-RecordingLock $LockWaitMinutes } catch { Stop-Process -Id $scriptDog.Id -Force -ErrorAction SilentlyContinue; throw }
try {
    if ($Gpu) {
        & (Join-Path $root 'tools\emulator\stop.ps1') | Out-Host
        & (Join-Path $root 'tools\emulator\start-warm.ps1') -Gpu $Gpu -ColdBoot | Out-Host
    } else {
        & (Join-Path $root 'tools\emulator\start-warm.ps1') | Out-Host
    }
    if ($PushFrom) {
        # The app must be installed before `run-as` and `pm clear` can touch it (the 2026-12-18 run pushed into "unknown package" and every package was lost); run-flows then finds the install key matching and does not reinstall (which would clear the data).
        & (Join-Path $root 'tools\emulator\install-debug.ps1') -App dino -NoBuild | Out-Host
        if ($LASTEXITCODE -ne 0) { $code = $LASTEXITCODE; $stop = $true; Write-Host "INSTALL failed (install-debug.ps1 -NoBuild exited $code): nothing pushed, no flow run." }
    }
    if ($PushFrom -and -not $stop) {
        Assert-AdbWriteAllowed $serial @('shell', 'pm', 'clear', $pkg) 'emulator'   # Slice 760 item 12: never wipe the app of a run that holds the emulator lease
        & $adb -s $serial shell pm clear $pkg | Out-Host
        & $adb -s $serial shell rm -rf /data/local/tmp/full-shelf | Out-Host
        & $adb -s $serial shell mkdir -p /data/local/tmp/full-shelf | Out-Host
        & $adb -s $serial shell run-as $pkg mkdir -p files/full-shelf | Out-Host
        foreach ($folder in Get-ChildItem $PushFrom -Directory) {
            $newest = Get-ChildItem $folder.FullName -Filter 'story-v*.dino' -File | Sort-Object { [int]($_.BaseName -replace '^story-v', '') } -Descending | Select-Object -First 1
            if (-not $newest) { continue }
            & $adb -s $serial push $newest.FullName "/data/local/tmp/full-shelf/$($folder.Name).dino" | Out-Host
            & $adb -s $serial shell run-as $pkg cp "/data/local/tmp/full-shelf/$($folder.Name).dino" "files/full-shelf/$($folder.Name).dino" | Out-Host
        }
        & $adb -s $serial shell rm -rf /data/local/tmp/full-shelf | Out-Host
        # Slice 671 D1: the push is read back, so a run whose packages did not reach the app (reel-prep waited 300 s for a book that was never there) stops here with a line saying so.
        $pushed = Invoke-AdbCapped @('shell', 'run-as', $pkg, 'ls', 'files/full-shelf')
        $have = @(($pushed + '') -split "`r?`n" | Where-Object { $_ -match '\.dino$' }).Count
        $want = @(Get-ChildItem $PushFrom -Directory | Where-Object { Get-ChildItem $_.FullName -Filter 'story-v*.dino' -File }).Count
        Write-Host "PUSH read back: $have of $want package(s) in files/full-shelf."
        if ($have -lt $want) { $code = 9; $stop = $true; Write-Host "PUSH FAILED: $have of $want packages reached the app; no flow run." }
    }
    if (Test-ScriptCapped) { $stop = $true; $code = 124; Write-Host "SCRIPT stopped: it ran past $MaxMinutes minutes before the flows." }
    if (-not $stop -and -not $NoNineSixteen) {
        Invoke-AdbCapped @('shell', 'wm', 'size', '1080x1920') | Out-Host
        Invoke-AdbCapped @('shell', 'wm', 'density', '480') | Out-Host
        Start-Sleep -Seconds 3
        Invoke-AdbCapped @('shell', 'wm', 'size') | Out-Host
    }
    if (-not $stop) { $code = Invoke-FlowRunCapped $root $Flows $FlowRunMinutes }
} finally {
    Invoke-AdbCapped @('shell', 'wm', 'size', 'reset') | Out-Host
    Invoke-AdbCapped @('shell', 'wm', 'density', 'reset') | Out-Host
    Set-EmulatorLastUsed $serial   # stop-idle.ps1: a recording takes no emulator lease, so its end is stamped here
    $sizeText = Invoke-AdbCapped @('shell', 'wm', 'size')
    Write-Host (Get-WmSizeReport $sizeText)
    $screenCapped = Test-ScriptCapped
    if (-not $scriptDog.HasExited) { Stop-Process -Id $scriptDog.Id -Force }
    if (Test-Path $capMarker) { Remove-Item $capMarker -Force }
    Exit-RecordingLock $lock
}
if ($screenCapped -and $code -ne 124) { Write-Host "SCRIPT ran past $MaxMinutes minutes; exit 124."; $code = 124 }
if ($null -eq $sizeText -and $code -eq 0) { Write-Host 'WM SIZE NOT REACHED: exit 8 (the screen size could not be confirmed).'; $code = 8 }
if (($sizeText + '') -match 'Override size' -and $code -eq 0) { Write-Host 'WM SIZE STILL OVERRIDDEN: exit 8 (the emulator is left at the recording size).'; $code = 8 }
exit $code
