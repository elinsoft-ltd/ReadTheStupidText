param([Parameter(Mandatory)][string]$Flows, [int]$LockWaitMinutes = 4, [int]$FlowRunMinutes = 6,[string]$PushFrom = '', [string]$Gpu = '', [switch]$NoNineSixteen)
# Slice 671 part C: one recording run for a reel, alone on the machine (tools/recording-lock.ps1), Debug build only, run-flows -NoBuild.
# The emulator screen is set to 1080x1920 at 480 dpi (the app keeps its 360 dp width) for the run and ALWAYS put back, also when a flow fails
# (the reset is in `finally`): a shared emulator left at 9:16 makes every later device test run on the wrong screen.
# Save what it records with tools/dino/promo/recordings/recordings.mjs (check first, add after): see tools/dino/promo/reels/README.md.
#   powershell -NoProfile -File tools/emulator/record-reel.ps1 -Flows .maestro/dino/reel-shelf.yaml [-PushFrom <folder of <id>/story-v<n>.dino>] [-Gpu <mode>] [-NoNineSixteen]
# -PushFrom copies the paid books' packages in as tools/emulator/store-screenshots.ps1 does (pm clear first).
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
. (Join-Path $root 'tools\recording-lock.ps1')
$adb = Join-Path $env:ANDROID_HOME 'platform-tools\adb.exe'
$serial = 'emulator-5554'
$pkg = 'uk.sirous.dinoreader.dbg'
# The flow run stops at $FlowRunMinutes (the hard 10-minute rule for device and emulator runs; the lock wait is capped separately at 4 minutes, so lock and run together stay under 10 minutes by default).
# run-flows runs IN this process (a child process would wait for the recording lock this script holds); a watchdog process stops the children that run-flows started after the cap, which makes run-flows fail.
# The watchdog never stops the children that already existed when the run began (the emulator, the adb server), never itself, and never a process named emulator, qemu or adb: the `finally` below needs a live device for `wm size reset`.
# A run past the cap has the flow's children stopped and the script exits 124; the `finally` below still resets the screen and releases the lock.
function Invoke-FlowRunCapped([string]$Root, [string]$FlowList, [int]$Minutes) {
    $marker = Join-Path ([IO.Path]::GetTempPath()) ("record-reel-{0}.timeout" -f [guid]::NewGuid())
    $known = (@(Get-CimInstance Win32_Process -Filter "ParentProcessId=$PID") | ForEach-Object { $_.ProcessId }) -join ','
    $watch = "Start-Sleep -Seconds $($Minutes * 60); Set-Content -Path '$marker' -Value stopped; `$known = @($known); Get-CimInstance Win32_Process -Filter 'ParentProcessId=$PID' | Where-Object { `$_.ProcessId -ne `$PID -and `$known -notcontains `$_.ProcessId -and `$_.Name -notmatch 'emulator|qemu|adb' } | ForEach-Object { & taskkill /T /F /PID `$_.ProcessId }"
    $dog = Start-Process -FilePath (Get-Process -Id $PID).Path -ArgumentList @('-NoProfile', '-Command', $watch) -PassThru -WindowStyle Hidden
    try {
        & (Join-Path $Root 'tools\emulator\run-flows.ps1') -App dino -NoBuild -Flow $FlowList | Out-Host
        $code = $LASTEXITCODE
    } finally {
        if (-not $dog.HasExited) { Stop-Process -Id $dog.Id -Force }
    }
    if (Test-Path $marker) { Remove-Item $marker -Force; Write-Host "FLOW RUN stopped: it ran past $Minutes minutes."; return 124 }
    return $code
}
$lock = Enter-RecordingLock $LockWaitMinutes
$code = 7
$stop = $false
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
        & $adb -s $serial shell run-as $pkg ls files/full-shelf | Out-Host
    }
    if (-not $stop -and -not $NoNineSixteen) {
        & $adb -s $serial shell wm size 1080x1920 | Out-Host
        & $adb -s $serial shell wm density 480 | Out-Host
        Start-Sleep -Seconds 3
        & $adb -s $serial shell wm size | Out-Host
    }
    if (-not $stop) { $code = Invoke-FlowRunCapped $root $Flows $FlowRunMinutes }
} finally {
    & $adb -s $serial shell wm size reset | Out-Host
    & $adb -s $serial shell wm density reset | Out-Host
    & $adb -s $serial shell wm size | Out-Host
    Exit-RecordingLock $lock
}
exit $code
