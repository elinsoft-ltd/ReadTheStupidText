<#
.SYNOPSIS
  Self-test for the emulator lease in tools/lease-common.ps1 (Slice 207): take, held, expiry, a dead owner process, the same owner name in two
  processes, release, the wait with a timeout. The phone kind is covered by tools/phone/test-phone-lib.ps1.
  Run it in both `powershell` (5.1) and `pwsh`. Needs no device; the lease files go to a temp folder.
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\lease-common.ps1')
$script:EmulatorLeaseDir = Join-Path ([IO.Path]::GetTempPath()) ('rtst-emu-lease-test-' + [guid]::NewGuid().ToString('N'))
$script:LeaseNoticeSeconds = 1
$savedStateDir = $env:RTST_EMULATOR_STATE_DIR
$env:RTST_EMULATOR_STATE_DIR = ''   # so the last-used stamps go to the temp lease folder, never the real one

$failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ($Expected -ne $Actual) { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

function Start-LeaseHolder([string]$Key, [string]$Owner, [int]$Seconds) {
    $engine = (Get-Process -Id $PID).Path
    $command = ". '$PSScriptRoot\..\lease-common.ps1'; `$script:EmulatorLeaseDir='$($script:EmulatorLeaseDir)'; if (Request-Lease '$Key' '$Owner' 30 0 'emulator') { Start-Sleep -Seconds $Seconds }"
    return Start-Process $engine -ArgumentList '-NoProfile', '-Command', $command -PassThru -WindowStyle Hidden
}

function Wait-ForLeaseFile([string]$Key) {
    $deadline = (Get-Date).AddSeconds(30)
    while (-not (Test-Path (Get-LeasePath $Key 'emulator')) -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 200 }
}

try {
    $key = 'emulator-5554'
    $now = Get-UnixNow
    Assert-Equal 'no lease is free' $null (Read-Lease $key $now 'emulator')
    Assert-Equal 'take' $true (Request-Lease $key 'agent-a' 30 $now 'emulator')
    Assert-Equal 'owner recorded' 'agent-a' (Read-Lease $key ($now + 1) 'emulator').Owner
    Assert-Equal 'owner process recorded' $PID (Read-Lease $key ($now + 1) 'emulator').OwnerPid
    Assert-Equal 'file is under the emulator folder' $true ((Get-LeasePath $key 'emulator').StartsWith($script:EmulatorLeaseDir))
    Assert-Equal 'another owner is refused' $false (Request-Lease $key 'agent-b' 30 ($now + 5) 'emulator')
    Assert-Equal 'same owner in the same process renews' $true (Request-Lease $key 'agent-a' 30 ($now + 10) 'emulator')
    Assert-Equal 'renewed expiry' ($now + 10 + 1800) (Read-Lease $key ($now + 11) 'emulator').Expires
    Assert-Equal 'renew by another owner' 'Other' (Update-Lease $key 'agent-b' 30 ($now + 12) 'emulator')
    Assert-Equal 'renew by the owner' 'Renewed' (Update-Lease $key 'agent-a' 30 ($now + 13) 'emulator')
    Assert-Equal 'another owner cannot release' $false (Remove-Lease $key 'agent-b' ($now + 14) 'emulator')
    Assert-Equal 'expired lease is free' $null (Read-Lease $key ($now + 13 + 1800) 'emulator')
    Assert-Equal 'expired: another owner takes it' $true (Request-Lease $key 'agent-b' 30 ($now + 13 + 1800) 'emulator')
    Assert-Equal 'release by the owner' $true (Remove-Lease $key 'agent-b' ($now + 13 + 1801) 'emulator')
    Assert-Equal 'released is free' $null (Read-Lease $key ($now + 13 + 1802) 'emulator')
    Assert-Equal 'a second emulator is a separate lease' $true (Request-Lease 'emulator-5556' 'agent-c' 30 0 'emulator')
    Remove-Lease 'emulator-5556' 'agent-c' 0 'emulator' | Out-Null

    # An owner process that is gone no longer holds the lease; the same owner name in another live process does.
    $holder = Start-LeaseHolder $key 'shared-name' 120
    try {
        Wait-ForLeaseFile $key
        Assert-Equal 'a live holder process blocks another owner' $false (Request-Lease $key 'agent-a' 30 0 'emulator')
        Assert-Equal 'a live holder blocks the same owner name in another process' $false (Request-Lease $key 'shared-name' 30 0 'emulator')
        Assert-Equal 'a renewal by the same name in another process is refused' 'Other' (Update-Lease $key 'shared-name' 30 0 'emulator')
        $heldBy = Wait-ForLease $key 'agent-a' 30 0.03 'emulator' 1
        Assert-Equal 'the wait gives up naming the holder' $true ([bool]($heldBy -and $heldBy.Contains('shared-name')))
    } finally { Stop-Process -Id $holder.Id -Force -ErrorAction SilentlyContinue; $holder.WaitForExit(10000) | Out-Null }
    Assert-Equal 'a dead owner process frees the lease at once' $null (Read-Lease $key 0 'emulator')
    Assert-Equal 'taking over a dead owner works' $true (Request-Lease $key 'agent-a' 30 0 'emulator')
    Assert-Equal 'the wait takes a free lease at once' $null (Wait-ForLease $key 'agent-a' 30 0.03 'emulator' 1)
    Remove-Lease $key 'agent-a' 0 'emulator' | Out-Null

    # The wait: starts when the holder ends.
    $holder = Start-LeaseHolder $key 'short-run' 4
    Wait-ForLeaseFile $key
    $heldBy = Wait-ForLease $key 'agent-a' 30 1 'emulator' 1
    Assert-Equal 'the wait ends once the holder ends' $null $heldBy
    Remove-Lease $key 'agent-a' 0 'emulator' | Out-Null
    $holder.WaitForExit(10000) | Out-Null

    # Owner names: RTST_DEVICE_OWNER, else RTST_PHONE_OWNER, else <default>-<pid>.
    $savedDevice = $env:RTST_DEVICE_OWNER; $savedPhone = $env:RTST_PHONE_OWNER
    try {
        $env:RTST_DEVICE_OWNER = ''; $env:RTST_PHONE_OWNER = ''
        Assert-Equal 'owner defaults to name-pid' "run-flows-$PID" (Get-DeviceLeaseOwner 'run-flows')
        $env:RTST_PHONE_OWNER = 'phone-owner'
        Assert-Equal 'owner falls back to the phone owner' 'phone-owner' (Get-DeviceLeaseOwner 'run-flows')
        $env:RTST_DEVICE_OWNER = 'device-owner'
        Assert-Equal 'device owner wins' 'device-owner' (Get-DeviceLeaseOwner 'run-flows')
    } finally { $env:RTST_DEVICE_OWNER = $savedDevice; $env:RTST_PHONE_OWNER = $savedPhone }

    # Slice 760 item 11: the last-used stamp. A lease take, renewal and release write it; idle is now minus the stamp; no stamp is $null (keep).
    function Test-JustUsed([string]$Serial) { $idle = Get-EmulatorIdleMinutes $Serial; return ($null -ne $idle -and $idle -lt 1) }
    $stampKey = 'emulator-5590'
    $stamp = Get-EmulatorLastUsedFile $stampKey
    function Set-OldStamp { Set-EmulatorLastUsed $stampKey; (Get-Item $stamp).LastWriteTimeUtc = [datetime]::UtcNow.AddMinutes(-90) }
    Assert-Equal 'stamp: none means no idle time' $true ($null -eq (Get-EmulatorIdleMinutes $stampKey))
    Assert-Equal 'stamp: one per emulator, beside the leases' (Join-Path $script:EmulatorLeaseDir "last-used-$stampKey.stamp") $stamp
    $null = Request-Lease $stampKey 'agent-s' 30 0 'emulator'
    Assert-Equal 'stamp: taking a lease writes it' $true (Test-JustUsed $stampKey)
    Set-OldStamp
    Assert-Equal 'stamp: idle counts from the stamp' $true ((Get-EmulatorIdleMinutes $stampKey) -gt 89)
    $null = Update-Lease $stampKey 'agent-s' 30 0 'emulator'
    Assert-Equal 'stamp: renewing a lease writes it' $true (Test-JustUsed $stampKey)
    Set-OldStamp
    $null = Remove-Lease $stampKey 'agent-s' 0 'emulator'
    Assert-Equal 'stamp: releasing a lease writes it' $true (Test-JustUsed $stampKey)
    Set-EmulatorLastUsed 'R3CR30FQT0V'
    Assert-Equal 'stamp: a phone serial writes none' $false (Test-Path (Get-EmulatorLastUsedFile 'R3CR30FQT0V'))

    # The idle check reads the activity files without deleting a dead one.
    $savedActivityDir = $script:ActivityDir
    $script:ActivityDir = Join-Path $script:EmulatorLeaseDir 'activity'
    $null = New-Item -ItemType Directory -Force $script:ActivityDir
    $deadFile = Join-Path $script:ActivityDir 'flows-x-0.json'
    Set-Content $deadFile '{"pid":0,"kind":"flows-x"}'
    Assert-Equal 'activity read-only: a dead job is not listed' 0 @(Get-LiveActivities -ReadOnly).Count
    Assert-Equal 'activity read-only: the file stays' $true (Test-Path $deadFile)
    $script:ActivityDir = $savedActivityDir

    # The recorded process: pid and start time, so a reused pid is never taken for the emulator.
    $myStart = Get-ProcessStartStamp (Get-Process -Id $PID)
    Assert-Equal 'process: a live process has a start stamp' $true ($myStart -gt 0)
    Assert-Equal 'process: same' 'same' (Get-RecordedProcessMatch $myStart $true $myStart)
    Assert-Equal 'process: reused pid' 'reused' (Get-RecordedProcessMatch $myStart $true ($myStart + 1))
    Assert-Equal 'process: gone' 'gone' (Get-RecordedProcessMatch $myStart $false 0)
    Assert-Equal 'process: an old state file has no start time' 'unknown' (Get-RecordedProcessMatch $null $true $myStart)
    Assert-Equal 'process: an unreadable start time' 'unknown' (Get-RecordedProcessMatch $myStart $true 0)
    Assert-Equal 'recorded process: found' $PID (Get-RecordedProcess ([pscustomobject]@{ pid = $PID; procStart = $myStart })).Id
    Assert-Equal 'recorded process: another start time is not it' $true ($null -eq (Get-RecordedProcess ([pscustomobject]@{ pid = $PID; procStart = $myStart + 1 })))
    Assert-Equal 'recorded process: an old state file goes by pid (explicit stop)' $PID (Get-RecordedProcess ([pscustomobject]@{ pid = $PID })).Id
    Assert-Equal 'port owner: the recorded process' $true (Test-PortOwnedByRecorded 10 1 500 10 500)
    Assert-Equal 'port owner: its child (qemu)' $true (Test-PortOwnedByRecorded 11 10 600 10 500)
    Assert-Equal 'port owner: a child older than it carries a reused parent id' $false (Test-PortOwnedByRecorded 11 10 400 10 500)
    Assert-Equal 'port owner: another process' $false (Test-PortOwnedByRecorded 11 12 600 10 500)
    Assert-Equal 'port owner: nobody listens' $false (Test-PortOwnedByRecorded 0 0 0 10 500)

    # Functions of start-warm.ps1 and stop.ps1 (scripts that start or stop an emulator when run), loaded alone with a stubbed port owner and adb.
    function Get-ScriptFunctionText([string]$File, [string]$Name) {
        $ast = [System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot $File), [ref]$null, [ref]$null)
        return $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $Name }, $true).Extent.Text
    }
    . ([scriptblock]::Create((Get-ScriptFunctionText 'start-warm.ps1' 'Save-StateIfMissing')))
    . ([scriptblock]::Create((Get-ScriptFunctionText 'stop.ps1' 'Stop-RecordedEmulator')))
    function Get-EmulatorPortOwnerPid { return $script:FakeOwner }
    $script:StateDir = Join-Path $script:EmulatorLeaseDir 'state'
    $script:StateFile = Join-Path $script:StateDir 'state.json'
    $script:Port = 5590; $script:Serial = $stampKey; $script:Adb = { }
    $null = New-Item -ItemType Directory -Force $script:StateDir
    $script:FakeOwner = $PID
    @{ pid = $PID; procStart = $myStart; startedBy = 'start-warm' } | ConvertTo-Json | Set-Content $script:StateFile
    Save-StateIfMissing
    Assert-Equal 'state: the recorded emulator keeps its state' 'start-warm' (Get-Content $script:StateFile -Raw | ConvertFrom-Json).startedBy
    Assert-Equal 'recorded emulator: owns the port' $true (Test-RecordedEmulator (Get-Content $script:StateFile -Raw | ConvertFrom-Json) $PID)
    @{ pid = $PID; procStart = $myStart + 1; startedBy = 'start-warm' } | ConvertTo-Json | Set-Content $script:StateFile
    Assert-Equal 'recorded emulator: a reused pid does not own the port' $false (Test-RecordedEmulator (Get-Content $script:StateFile -Raw | ConvertFrom-Json) $PID)
    Save-StateIfMissing
    $adopted = Get-Content $script:StateFile -Raw | ConvertFrom-Json
    Assert-Equal 'state: a left-over start-warm state becomes adopted' 'adopted' $adopted.startedBy
    Assert-Equal 'state: adopted records the start time' $myStart ([int64]$adopted.procStart)

    $child = Start-Process (Get-Process -Id $PID).Path -ArgumentList '-NoProfile', '-Command', 'Start-Sleep -Seconds 120' -PassThru -WindowStyle Hidden
    try {
        $childStart = Get-ProcessStartStamp $child
        Assert-Equal 'recorded emulator: a child that owns the port counts' $true (Test-RecordedEmulator ([pscustomobject]@{ pid = $PID; procStart = $myStart }) $child.Id)
        $script:FakeOwner = $null
        $null = Stop-RecordedEmulator ([pscustomobject]@{ pid = $child.Id; procStart = $childStart + 1; serial = $stampKey })
        Assert-Equal 'stop: a pid with another start time is never killed' $false $child.HasExited
    } finally { Stop-Process -Id $child.Id -Force -ErrorAction SilentlyContinue }

    # stop-idle.ps1 -DryRun on a temp state folder: the state names this process, which owns no emulator port. It only reads.
    if ($env:ANDROID_HOME -or $env:ANDROID_SDK_ROOT) {
        @{ pid = $PID; procStart = $myStart; port = 5554; serial = 'emulator-5554'; startedBy = 'start-warm' } | ConvertTo-Json | Set-Content $script:StateFile
        $env:RTST_EMULATOR_STATE_DIR = $script:StateDir
        $said = "$(& (Get-Process -Id $PID).Path -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'stop-idle.ps1') -DryRun 2>&1 | Out-String)"
        $env:RTST_EMULATOR_STATE_DIR = ''
        Assert-Equal 'stop-idle dry run: a process that owns no emulator port is kept' $true ($said -match 'keep-port-not-owned')
        Assert-Equal 'stop-idle dry run: changes nothing' 'state.json' ((Get-ChildItem $script:StateDir | ForEach-Object Name) -join ',')
    }
} finally {
    $env:RTST_EMULATOR_STATE_DIR = $savedStateDir
    Remove-Item $script:EmulatorLeaseDir -Recurse -Force -ErrorAction SilentlyContinue
}

# Slice 760 item 11: an idle emulator is stopped only when start-warm started it, it is still that process on that port, nothing leases or uses it, and its last use is old enough.
Assert-Equal 'idle verdict: stop' 'stop' (Get-IdleEmulatorVerdict 'start-warm' 'same' $true $false $false 60 45)
Assert-Equal 'idle verdict: adopted from a person' 'keep-not-started-by-tools' (Get-IdleEmulatorVerdict 'adopted' 'same' $true $false $false 600 45)
Assert-Equal 'idle verdict: an old state file without startedBy' 'keep-not-started-by-tools' (Get-IdleEmulatorVerdict '' 'same' $true $false $false 600 45)
Assert-Equal 'idle verdict: not running' 'keep-not-running' (Get-IdleEmulatorVerdict 'start-warm' 'gone' $false $false $false 60 45)
Assert-Equal 'idle verdict: reused pid' 'keep-pid-reused' (Get-IdleEmulatorVerdict 'start-warm' 'reused' $false $false $false 600 45)
Assert-Equal 'idle verdict: no recorded start time' 'keep-no-start-time' (Get-IdleEmulatorVerdict 'start-warm' 'unknown' $false $false $false 600 45)
Assert-Equal 'idle verdict: another process has the port' 'keep-port-not-owned' (Get-IdleEmulatorVerdict 'start-warm' 'same' $false $false $false 600 45)
Assert-Equal 'idle verdict: a live lease holds it' 'keep-leased' (Get-IdleEmulatorVerdict 'start-warm' 'same' $true $true $false 600 45)
Assert-Equal 'idle verdict: a flows run holds it' 'keep-flows-running' (Get-IdleEmulatorVerdict 'start-warm' 'same' $true $false $true 600 45)
Assert-Equal 'idle verdict: no last-use stamp' 'keep-no-last-use' (Get-IdleEmulatorVerdict 'start-warm' 'same' $true $false $false $null 45)
Assert-Equal 'idle verdict: not idle long enough' 'keep-not-idle-long-enough' (Get-IdleEmulatorVerdict 'start-warm' 'same' $true $false $false 44.9 45)

# Slice 760 item 12: writes through raw adb are refused on a device another owner has leased; reads are free.
$heldByOther = [pscustomobject]@{ Owner = 'run-a'; Taken = 0; Expires = 1; OwnerPid = 0 }
Assert-Equal 'adb write: pm clear is a write' $true (Test-AdbWriteArguments @('shell', 'pm', 'clear', 'pkg'))
Assert-Equal 'adb write: input tap with a serial is a write' $true (Test-AdbWriteArguments @('-s', 'emulator-5554', 'shell', 'input', 'tap', '1', '2'))
Assert-Equal 'adb write: pm list is a read' $false (Test-AdbWriteArguments @('shell', 'pm', 'list', 'packages'))
Assert-Equal 'adb write: dumpsys is a read' $false (Test-AdbWriteArguments @('shell', 'dumpsys', 'window'))
Assert-Equal 'adb write: settings get is a read' $false (Test-AdbWriteArguments @('shell', 'settings', 'get', 'global', 'x'))
Assert-Equal 'adb write: settings put is a write' $true (Test-AdbWriteArguments @('shell', 'settings', 'put', 'global', 'x', '1'))
Assert-Equal 'adb write: run-as cat is a read' $false (Test-AdbWriteArguments @('shell', 'run-as', 'pkg', 'cat', 'f'))
Assert-Equal 'adb write: refused for another owner' 'refuse' (Get-AdbWriteVerdict @('shell', 'pm', 'clear', 'pkg') $heldByOther 'run-b')
Assert-Equal 'adb write: allowed for the holder' 'allow' (Get-AdbWriteVerdict @('shell', 'pm', 'clear', 'pkg') $heldByOther 'run-a')
Assert-Equal 'adb write: allowed when nothing is leased' 'allow' (Get-AdbWriteVerdict @('shell', 'pm', 'clear', 'pkg') $null 'run-b')
Assert-Equal 'adb read: allowed on a leased device' 'allow' (Get-AdbWriteVerdict @('shell', 'dumpsys', 'window') $heldByOther 'run-b')
Assert-Equal 'adb write: allowed for a caller with no owner name' 'allow' (Get-AdbWriteVerdict @('shell', 'pm', 'clear', 'pkg') $heldByOther '')

# Slice 760 item 12: the shell command as callers pass it, one joined string, split at ; && || | and newlines, with sh -c looked into.
$writes = @(
    "input text 'x'", 'rm -f /sdcard/a', 'date +%s; am broadcast -a x --es cmd y', "run-as p sh -c 'rm -rf X; mkdir -p X; ls X | wc -l'",
    'cmd uimode night yes', 'setprop a b', 'sync; echo 3 > /proc/sys/vm/drop_caches; echo RC=$?', "su -c 'echo 1 > /x'", "su 0 sh -c 'echo 1 > /x'",
    'echo 1 >/data/local/tmp/m', 'ls >> /sdcard/out', 'cat a | run-as p tar -xf -', 'run-as p sed -i s/a/b/ f', 'mkdir -p $d && touch $m',
    'if [ -f F ]; then p=$(cat F); kill $p 2>/dev/null; else echo none; fi', "nohup sh -c 'sleep 1; input keyevent 4' >/dev/null 2>&1 &", 'echo "$(rm x)"',
    'wm size 1080x1920', 'wm density 480', 'wm size reset', 'settings --user 0 put global a 1', 'pm clear p', 'am force-stop p', 'device_config delete a b',
    'am compat reset X p', 'cmd netpolicy add restrict-background-blacklist 1', 'cmd package clear p', 'find files -name x -delete', 'dumpsys battery | tee /sdcard/x',
    'dumpsys battery unplug', 'dumpsys battery set level 5', 'dumpsys battery reset', 'dumpsys deviceidle force-idle', 'dumpsys deviceidle unforce',
    'dumpsys battery ac 0', 'dumpsys battery level 5', 'dumpsys deviceidle whitelist +uk.sirous.x', 'dumpsys deviceidle tempwhitelist uk.sirous.x',
    'sleep 0.5; input motionevent MOVE 1 2', "echo a`nrm b")
foreach ($line in $writes) { Assert-Equal "adb write: shell [$line]" $true (Test-AdbWriteArguments @('shell', $line)) }
$reads = @(
    "date +'%m-%d %H:%M:%S.000'", 'run-as p find files -type f 2>&1', 'run-as p wc -c', "run-as p sh -c 'stat -c %s files/packs/*.partial 2>/dev/null'",
    'dumpsys notification --noredact', 'dumpsys power | grep mWakefulness=', 'dumpsys activity activities | grep -E "topResumedActivity|mResumedActivity"',
    "run-as p sh -c 'cat shared_prefs/*.xml'", 'ls -l /sdcard', 'run-as p tar -tf a.tar', 'run-as p tar -cf - files', 'run-as p du -sk', 'cmd lock_settings get-disabled',
    'cmd netpolicy list restrict-background-blacklist', 'cmd package query-services -a x', 'cmd package resolve-activity --brief p', 'device_config get a b',
    'logcat -d -v epoch --pid=1 -T 5', 'getprop ro.serialno', 'pm list packages -U p', 'pm path p', 'uiautomator dump /sdcard/x.xml', 'settings get global a',
    'wm size', 'wm density', 'cmd uimode night', 'dumpsys battery', 'dumpsys battery | grep level', 'dumpsys deviceidle', 'dumpsys deviceidle get light', 'dumpsys deviceidle whitelist', 'dumpsys deviceidle tempwhitelist','cmd wifi status',
    "run-as p sh -c 'for p in a b; do echo M `$p `$(cat d/`$p/ACTIVE 2>/dev/null); find d/`$p -maxdepth 2 -name m 2>/dev/null; done'",
    "run-as p sh -c 'test -e x'", 'grep "a > b" f', 'echo hi', 'cat /proc/1/status < /dev/null', 'command -v rm', '[ -f x ] && echo yes >/dev/null')
foreach ($line in $reads) { Assert-Equal "adb read: shell [$line]" $false (Test-AdbWriteArguments @('shell', $line)) }
Assert-Equal 'adb write: split cmd uimode night yes' $true (Test-AdbWriteArguments @('shell', 'cmd', 'uimode', 'night', 'yes'))
Assert-Equal 'adb write: split setprop' $true (Test-AdbWriteArguments @('shell', 'setprop', 'a', 'b'))
Assert-Equal 'adb read: split wm size' $false (Test-AdbWriteArguments @('shell', 'wm', 'size'))

if ($failed) { Write-Host "$failed check(s) failed."; exit 1 }
Write-Host "All emulator-lease checks pass (PowerShell $($PSVersionTable.PSVersion))."
exit 0
