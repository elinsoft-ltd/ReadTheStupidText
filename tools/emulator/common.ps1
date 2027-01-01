# Shared helpers for the warm headless emulator scripts (Slice 161). Dot-sourced, not run.
. (Join-Path $PSScriptRoot 'activity.ps1')
. (Join-Path $PSScriptRoot 'speed.ps1')  # Slice 241: snapshot boot, detached boot, crash lines, flow split
. (Join-Path $PSScriptRoot '..\lease-common.ps1')  # Slice 207: the emulator lease helpers run-flows.ps1 needs
# Slice 180: two emulator instances. Instance 1 is the original (AVD RTST_Test, port 5554); instance 2 is RTST_Test2 on port 5556.
# (The chosen number lives in $script:EmuInstance, never $script:Instance: dot-sourced, that name is the caller's own -Instance parameter.)
# A script calls Set-EmulatorInstance with its -Instance parameter right after dot-sourcing this file; everything below
# (serial, port, AVD, state file, lock) follows the chosen instance, so two agents never address the same emulator.
$script:InstanceBasePort = 5554
$script:InstanceCount = 2
$script:EmuInstance = 1
$script:Serial = 'emulator-5554'
$script:Port = 5554
$script:AvdName = 'RTST_Test'
$script:SdkRoot = if ($env:ANDROID_HOME) { $env:ANDROID_HOME } else { $env:ANDROID_SDK_ROOT }
if (-not $script:SdkRoot) { throw 'ANDROID_HOME (or ANDROID_SDK_ROOT) is not set.' }
$script:Adb = Join-Path $script:SdkRoot 'platform-tools\adb.exe'
$script:EmulatorExe = Join-Path $script:SdkRoot 'emulator\emulator.exe'
$script:RepoRoot = Resolve-Path (Join-Path $PSScriptRoot '..\..')

# The emulator is one shared instance, so its state lives in the shared worktrees folder, not in any one worktree.
function Get-SharedEmulatorDir {
    if ($env:RTST_EMULATOR_STATE_DIR) { return $env:RTST_EMULATOR_STATE_DIR }   # self-test seam: an isolated state folder, so the real installed-app keys and leases are never read
    $parent = Split-Path $script:RepoRoot -Parent
    if ((Split-Path $parent -Leaf) -like '*-worktrees') { return Join-Path $parent '.emulator' }
    return Join-Path $parent ((Split-Path $script:RepoRoot -Leaf) + '-worktrees\.emulator')
}
$script:StateDir = Get-SharedEmulatorDir

# Slice 242 item 5: instance 3 is the tablet AVD RTST_Tablet (port 5558; create it with new-avd.ps1 -Tablet). It is never picked by `-Instance any` (that stays 1..InstanceCount).
$script:TabletInstance = 3
$script:TabletAvdName = 'RTST_Tablet'
$script:TabletAlias = 'tablet'

# '1', '2', '3' or 'tablet' (what -Instance accepts) -> the instance number.
function Resolve-EmulatorInstance([string]$Instance) {
    if ($Instance -eq $script:TabletAlias) { return $script:TabletInstance }
    return [int]$Instance
}

function Set-EmulatorInstance([int]$Instance) {
    if ($Instance -lt 1 -or $Instance -gt $script:TabletInstance) { throw "Instance must be 1 to $($script:InstanceCount), or $($script:TabletInstance) ('$($script:TabletAlias)'), not $Instance." }
    $script:EmuInstance = $Instance
    $script:Port = $script:InstanceBasePort + 2 * ($Instance - 1)
    $script:Serial = "emulator-$($script:Port)"
    $suffix = if ($Instance -eq 1) { '' } else { "$Instance" }
    $script:AvdName = if ($Instance -eq $script:TabletInstance) { $script:TabletAvdName } else { "RTST_Test$suffix" }
    $script:StateFile = Join-Path $script:StateDir "state$suffix.json"
    $script:MutexName = "Global\RTST_WarmEmulator$suffix"
}
Set-EmulatorInstance 1

# The build key of the app installed on this instance (written by install-debug.ps1), so a flows run can tell a stale install from the current build.
function Get-InstalledKeyFile([string]$App) {
    return Join-Path $script:StateDir "installed-$App-i$($script:EmuInstance).key"
}

# Slice 752: the record is three lines: the key (first, so Get-InstalledKey keeps its meaning), "worktree=<path>", "identity=versionCode=N lastUpdateTime=T".
function Save-InstalledKey([string]$App, [string]$Key, [string]$Worktree = '', [string]$Identity = '') {
    $null = New-Item -ItemType Directory -Force $script:StateDir
    Set-Content (Get-InstalledKeyFile $App) @($Key, "worktree=$Worktree", "identity=$Identity")
}

# The whole record, or $null when none; Worktree and Identity are '' in an old one-line record.
function Read-InstalledRecord([string]$App) {
    $file = Get-InstalledKeyFile $App
    if (-not (Test-Path $file)) { return $null }
    $lines = @(Get-Content $file -ErrorAction SilentlyContinue)
    $key = if ($lines.Count -gt 0) { "$($lines[0])".Trim() } else { '' }
    $tree = ($lines | Where-Object { "$_" -like 'worktree=*' } | Select-Object -First 1)
    $identity = ($lines | Where-Object { "$_" -like 'identity=*' } | Select-Object -First 1)
    return [pscustomobject]@{ Key = $key; Worktree = $(if ($tree) { "$tree".Substring(9).Trim() } else { '' }); Identity = $(if ($identity) { "$identity".Substring(9).Trim() } else { '' }) }
}

# Slice 752: the identity (versionCode, lastUpdateTime) the device shows for a package now; '' when it cannot be read (an adb error never counts as a match).
function Get-DeviceBuildIdentity([string]$Package) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { $dump = (& $script:Adb -s $script:Serial shell dumpsys package $Package 2>&1 | Out-String) } catch { $dump = '' } finally { $ErrorActionPreference = $previous }
    return (Get-InstalledBuildIdentity $dump)
}

# Pure: the installed side of a refusal: key and worktree from the record (or "unknown, installed outside install-debug"), then what the device shows.
function Format-InstalledBuildText($Record, [string]$DeviceIdentity) {
    $seen = if ($DeviceIdentity) { $DeviceIdentity } else { 'identity unreadable' }
    if (-not $Record) { return "unknown, installed outside install-debug; device shows $seen" }
    if ($Record.Identity -and $DeviceIdentity -and $Record.Identity -cne $DeviceIdentity) { return "unknown, installed outside install-debug; device shows $seen" }   # the record no longer describes what is installed
    $tree = if ($Record.Worktree) { $Record.Worktree } else { 'unknown worktree' }
    $key = if ($Record.Key) { $Record.Key } else { 'unknown key' }
    return "key $key, worktree $tree; device shows $seen"
}

# Pure: $null when the installed build is the one under test (record key = $CurrentKey and the device still shows the identity install-debug recorded), else the refusal naming both builds.
function Get-InstalledBuildProblem($Record, [string]$CurrentKey, [string]$Worktree, [string]$DeviceIdentity) {
    $same = $Record -and $Record.Key -ceq $CurrentKey -and $Record.Identity -and $DeviceIdentity -and $Record.Identity -ceq $DeviceIdentity
    if ($same) { return $null }
    return "BUILD MISMATCH: the installed build is not the one under test. Under test: key $CurrentKey, worktree $Worktree. Installed: $(Format-InstalledBuildText $Record $DeviceIdentity)."
}

function Remove-InstalledKey([string]$App) {
    Remove-Item (Get-InstalledKeyFile $App) -Force -ErrorAction SilentlyContinue
}

function Get-InstalledKey([string]$App) {
    $file = Get-InstalledKeyFile $App
    if (-not (Test-Path $file)) { return $null }
    $first = @(Get-Content $file -ErrorAction SilentlyContinue) | Select-Object -First 1   # the key is the first line only (Slice 752)
    if ($null -eq $first) { return '' }
    return "$first".Trim()
}

# Asks the PC lock first (Slice 713), except when the emulator already runs: then nothing new starts, and stopping it must not wait for a holder who waits for it to go quiet.
# -Stopping (stop.ps1): stopping an emulator never asks, whether or not adb shows one. The wait ends after $TimeoutSeconds like the mutex wait: past it nothing starts (Slice 750 part B).
function Lock-Emulator([int]$TimeoutSeconds, [switch]$Stopping) {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)   # one budget for the PC-lock wait and the mutex wait together
    $cleaningUp = $global:RtstRunBudget -and $global:RtstRunBudget.CleaningUp   # a run-flows.ps1 -Budget run that ends only stops emulators: no wait for the PC lock then
    if (-not $Stopping -and -not $cleaningUp -and -not (Test-EmulatorPresent) -and -not (Wait-PcLockFreeUntil "the emulator $($script:Serial)" $deadline)) {
        throw "The PC lock was not free within $TimeoutSeconds s for the emulator $($script:Serial): $($script:PcLockLastHold)."
    }
    $mutex = New-Object System.Threading.Mutex($false, $script:MutexName)
    $left = [Math]::Max(0, ($deadline - (Get-Date)).TotalSeconds)
    try { $got = if ($global:RtstRunBudget) { Wait-BudgetMutex $mutex $left 'another start or stop of the emulator ran' } else { $mutex.WaitOne([TimeSpan]::FromSeconds($left)) } } catch [System.Threading.AbandonedMutexException] { $got = $true }
    if (-not $got) { throw 'Another start/stop of the warm emulator is still running.' }
    return $mutex
}

function Test-EmulatorOnline {
    $ErrorActionPreference = 'Continue'
    $state = & $script:Adb -s $script:Serial get-state 2>$null
    return ($state -eq 'device')
}

# adb reports `offline` while an emulator is still starting; that counts as present (starting), not absent.
function Test-EmulatorPresent {
    $ErrorActionPreference = 'Continue'
    $state = & $script:Adb -s $script:Serial get-state 2>$null
    return ($state -eq 'device' -or $state -eq 'offline')
}

# The qemu process that owns the emulator's console port (the launcher pid may exit while it lives on).
function Get-EmulatorPortOwnerPid {
    $c = Get-NetTCPConnection -LocalPort $script:Port -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($c) { return $c.OwningProcess }
    return $null
}

function Test-BootCompleted {
    $ErrorActionPreference = 'Continue'
    $v = & $script:Adb -s $script:Serial shell getprop sys.boot_completed 2>$null
    return ("$v".Trim() -eq '1')
}

function Get-RunningAvdName {
    $ErrorActionPreference = 'Continue'
    $out = & $script:Adb -s $script:Serial emu avd name 2>$null
    return ("$(@($out)[0])").Trim()
}

# Returns $true once booted; $false on timeout or when $Process (if given) exits first.
function Wait-BootCompleted([int]$TimeoutSeconds, $Process = $null) {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if ((Test-EmulatorOnline) -and (Test-BootCompleted)) { return $true }
        if ($global:RtstRunBudget) { Assert-RunBudget 'the emulator booted' }   # a throw, not $false: a caller takes $false as a bad snapshot and deletes it
        if ($Process -and $Process.HasExited) { return $false }
        Start-Sleep -Milliseconds 500
    }
    return $false
}

# ---- Slice 215: emulator health. On 2026-10-30 (11:32) the emulator's system_server died after hours of runs: `pm` was gone, sys.boot_completed still read 1,
# and the next flow failed at its first step, which an agent read as an app failure. run-flows.ps1 checks this before every flow and after a failed one.
$script:ExitEmulatorUnhealthy = 5
$script:ExitJdkNotFound = 7   # Slice 389: a host tooling problem (no usable JDK for Maestro), not a dead emulator; run-flows.ps1's header lists it
$script:BootCompletedValue = '1'
$script:PmPathPattern = '(?m)^package:'  # a line of `pm path` output; an error text that merely contains the word does not match

# Pure: the problem the two probe answers show, or $null when the emulator is healthy. $PmOutput is `pm path android`, $BootValue is `getprop sys.boot_completed`.
function Resolve-HealthProblem([string]$PmOutput, [string]$BootValue) {
    if ("$PmOutput" -notmatch $script:PmPathPattern) { return "pm path android did not answer (system_server is gone): [$("$PmOutput".Trim())]" }
    if ("$BootValue".Trim() -ne $script:BootCompletedValue) { return "sys.boot_completed is [$("$BootValue".Trim())], not 1" }
    return $null
}

# Slice 221 item 2: one Dino dev package id on the emulator, the same one the phone scripts use (tools/phone/common.ps1). The csproj id stays the store id; the dev build overrides it
# with -p:ApplicationId. The plain store id is removed from an EMULATOR only (emulator-<port>): on a real phone it would be the user's store install, which is never uninstalled.
$script:DinoDevPackage = 'uk.sirous.dinoreader.dbg'
$script:DinoStorePackage = 'uk.sirous.dinoreader'
$script:EmulatorPackages = @{ rtst = 'uk.sirous.readthestupidtext'; dino = $script:DinoDevPackage }
$script:EmulatorSerialPattern = '^emulator-\d+$'

# The cache platform name of the emulator APK: Dino's carries the .dbg id, so an APK cached before the id change (plain id) is never installed.
function Get-EmulatorBuildPlatform([string]$App) {
    if ($App -eq 'dino') { return 'android-dbg' }
    return 'android'
}

# Pure: the packages to uninstall before installing the dev build: the plain Dino store id when `pm list packages` shows it exactly AND the serial is an emulator; nothing on any other serial.
function Get-StalePackagesToRemove([string]$App, [string]$Serial, [string]$PmListOutput) {
    if ($App -ne 'dino' -or $Serial -cnotmatch $script:EmulatorSerialPattern) { return @() }
    if ("$PmListOutput" -match ('(?m)^package:' + [regex]::Escape($script:DinoStorePackage) + '\s*$')) { return @($script:DinoStorePackage) }
    return @()
}

# Pure: every Dino package `pm list packages` shows (the store id and the dev id both match the prefix, nothing else does).
function Get-DinoPackagesListed([string]$PmListOutput) {
    return @([regex]::Matches("$PmListOutput", '(?m)^package:(uk\.sirous\.dinoreader(?:\.dbg)?)\s*$') | ForEach-Object { $_.Groups[1].Value })
}

# Pure: $null when exactly the dev package is installed, else what is wrong (the check install-debug.ps1 runs after an install). On a serial that is not an emulator
# the plain store id is the user's own app and is never removed (Get-StalePackagesToRemove), so it is ignored there: exactly one dev package is the whole check.
function Resolve-DinoPackageProblem([string]$PmListOutput, [string]$Serial = '') {
    $listed = @(Get-DinoPackagesListed $PmListOutput)
    if ($Serial -and $Serial -cnotmatch $script:EmulatorSerialPattern) { $listed = @($listed | Where-Object { $_ -ceq $script:DinoDevPackage }) }
    if ($listed.Count -eq 1 -and $listed[0] -ceq $script:DinoDevPackage) { return $null }
    return "expected exactly $($script:DinoDevPackage) after the install, pm list packages shows: [$($listed -join ', ')]"
}

# Uninstalls the stale packages from the emulator (adb uninstall wipes only that package's data on the emulator). Says what it removed.
function Remove-StaleDevPackages([string]$App) {
    $pm = "$(& $script:Adb -s $script:Serial shell pm list packages 2>&1 | Out-String)"
    foreach ($stale in @(Get-StalePackagesToRemove $App $script:Serial $pm)) {
        Write-Host "Removing the stale $stale from $($script:Serial) (the Dino dev install is $($script:DinoDevPackage))."
        $result = "$(& $script:Adb -s $script:Serial uninstall $stale 2>&1 | Out-String)".Trim()
        if ($LASTEXITCODE -ne 0 -or $result -notmatch 'Success') { Write-Warning "Could not remove the stale $stale from $($script:Serial) ($result). The install goes on; the Dino package check after it will say if two dinoreader packages remain." }
        else { Write-Host $result }
    }
}

# Pure: the problem shown by the answer to `pm list packages <package>`, or $null when the package is listed. A package-service failure (no `package:` line and an
# error from the service itself) is an unhealthy emulator, not a missing install: run-flows must restart it, not tell the user to reinstall.
function Resolve-InstallProblem([string]$PmListOutput, [string]$PackageName) {
    if ("$PmListOutput" -match ('(?m)^package:' + [regex]::Escape($PackageName) + '\s*$')) { return $null }
    if ("$PmListOutput" -notmatch '(?m)^package:' -and "$PmListOutput" -match "Can't find service|Failure calling service|Broken pipe|device offline") { return "EMULATOR UNHEALTHY: the package service did not answer: [$("$PmListOutput".Trim())]" }
    return "$PackageName is not installed"
}

# Slice 225 item 4: `pm list packages <package>` prints one `package:` line per match (the store id and the .dbg id both match a prefix). Joined with a space the lines run together and the
# per-line match above cannot see them, so the caller joins them with newlines.
function Join-PmLines($PmLines) { return (@($PmLines) | ForEach-Object { "$_".TrimEnd() }) -join "`n" }

# Slice 225 item 19: -Flow takes a flow name (record-page-shows-words); a path to the yaml (.maestro/dino/record-page-shows-words.yaml) is reduced to its name.
function Get-FlowName([string]$Flow) {
    if (-not $Flow) { return '' }
    return [IO.Path]::GetFileNameWithoutExtension($Flow.Trim())
}

# Slice 225 item 4: the flows a run takes. Without -Flow: .maestro/<app>/*.yaml (flows under needs-file/ need a pushed file and are skipped). With -Flow <name>: the flow of that name in the app's folder,
# else the one in needs-file/ (the caller has pushed its file by hand, so naming it is the request to run it).
function Find-FlowFiles([string]$FlowDir, [string]$Flow) {
    $name = Get-FlowName $Flow
    $own = @(Get-ChildItem $FlowDir -Filter '*.yaml' -File -ErrorAction SilentlyContinue)
    # Slice 291: a store-shot-* flow (the iOS ones sit beside the other flows; the Android ones in needs-file/) runs by name only, never in a whole-folder run.
    # Slice 703 C4: the same for reel-* (recording flows) and ios-* (the callers are the Android runners; dino-test:// links are registered on iOS only).
    if (-not $name) { return @($own | Where-Object { $_.BaseName -notmatch '^(store-shot|reel|ios)-' } | Sort-Object Name) }
    $hit = @($own | Where-Object { $_.BaseName -eq $name })
    if ($hit.Count -eq 0) { $hit = @(Get-ChildItem (Join-Path $FlowDir 'needs-file') -Filter '*.yaml' -File -ErrorAction SilentlyContinue | Where-Object { $_.BaseName -eq $name }) }
    return $hit
}

# Slice 225 item 12: a Maestro driver (dev.mobile.maestro) left running from an earlier flow made `uiautomator dump` print "Killed" on the emulator. It is force-stopped before every dump;
# Maestro installs and starts its driver again when the next flow needs it. $AdbCall takes the adb arguments (a self-test passes a recorder).
$script:MaestroDriverPackage = 'dev.mobile.maestro'
function Invoke-EmulatorAdbText([string[]]$AdbArgs) { Assert-AdbWriteAllowed $script:Serial $AdbArgs 'emulator'; Set-EmulatorLastUsed $script:Serial; return (& $script:Adb -s $script:Serial @AdbArgs 2>&1 | Out-String) }   # Slice 760 items 12 and 11: a write on a leased emulator is refused; the call is a use

# Pure: run-flows' end-of-run line. Takes the results as an array (pass $list.ToArray()): `@($list).Count` on a List[object] throws "Argument types do not match" in pwsh 7.6.
function Format-FlowsSummary([string]$App, [object[]]$Results, [double]$Seconds) {
    $failed = @($Results | Where-Object { $_.Problem }).Count
    $notRun = @($Results | Where-Object { $_.NotRun }).Count
    $passed = $Results.Length - $failed - $notRun
    $skipResults = @($Results | Where-Object { Test-FlowSkipped $_ })
    $skipped = $skipResults.Count   # Slice 533: each skip is labelled by its typed SkipReason (no voice, needs tablet), next to the real counts
    $skipLabel = Format-SkipReasons $skipResults
    $mismatch = @($Results | Where-Object { $_.PSObject.Properties['BuildMismatch'] }).Count -gt 0   # Slice 752: a refused build is not a crash
    $why = if (@($Results | Where-Object { Test-RunnerStuck $_ }).Count -gt 0) { 'runner stuck' } elseif ($mismatch -and $skipped -gt 0) { "build mismatch; $skipped skipped, $skipLabel" } elseif ($mismatch) { 'build mismatch' } elseif ($skipped -gt 0 -and $skipped -eq $notRun -and $failed -eq 0) { "skipped, $skipLabel" } elseif ($skipped -gt 0) { "app crashed; $skipped skipped, $skipLabel" } else { 'app crashed' }
    return ('{0}: {1} passed, {2} failed, {3} not run ({4}) in {5:n1} s.' -f $App, $passed, $failed, $notRun, $why, $Seconds)
}

# Slice 241: the one line that names a crash, from Find-AppCrashLines output (the exception / signal / ANR line, else the first line).
function Get-FirstCrashLine([object[]]$Crash) {
    $all = @($Crash)
    $key = @($all | Where-Object { $_ -match 'Process:|ANR in|am_anr|Fatal signal|FATAL|Exception' })
    return ((@($key) + $all)[0]).Trim()
}

# Slice 241: `app crashed in <flow>: <first crash line>` for every flow that crashed, or nothing.
function Format-CrashSummary([object[]]$Results) {
    return @(@($Results) | Where-Object { @($_.Crash).Count -gt 0 } | ForEach-Object { 'app crashed in {0}: {1}' -f $_.Name, (Get-FirstCrashLine $_.Crash) })
}

# Slice 301 item 1: the wait after the crash watch killed Maestro has a limit. If `taskkill /T /F` did not end the process, the run reports `crash-kill-failed` and goes on
# instead of hanging until the night watchdog. Returns $true when the process ended. Debug line per branch (WATCH kill-wait done / WATCH crash-kill-failed).
$script:CrashKillWaitSeconds = 60
$script:CrashKillRetrySeconds = 15
function Wait-AfterCrashKill($Process, [int]$Seconds = $script:CrashKillWaitSeconds, [int]$RetryEvery = $script:CrashKillRetrySeconds, [scriptblock]$Kill = { param($ProcessId) Stop-ProcessTree $ProcessId }, [bool]$Killed = $false) {
    $endKind = if ($Killed) { 'after the kill' } else { 'by itself' }
    $left = $Seconds
    while ($left -gt 0) {
        $slice = [Math]::Min($RetryEvery, $left)
        if ($Process.WaitForExit($slice * 1000)) { Write-Host "WATCH kill-wait done: the Maestro process ended $endKind."; return $true }
        $left -= $slice
        if ($left -gt 0) { Write-Host "WATCH kill-wait: pid $($Process.Id) still alive; killing the tree again."; & $Kill $Process.Id }   # Slice 301 review: a first kill that raced a spawning child is tried again
    }
    Write-Host "WATCH runner-stuck: the Maestro process (pid $($Process.Id)) was still alive $Seconds s after the kill."
    return $false
}

# Slice 301 (one design): a Maestro tree is launched only by Invoke-MaestroWatched, and it returns only when the tree has ended or the result says RunnerStuck. Every exit path (natural end,
# crash-kill, timeout) goes through this one bounded wait-and-rekill. Returns the end state: RunnerStuck (the tree is still alive after the wait), ExitCode (-1 when killed or stuck), Killed, StuckPid.
function Resolve-MaestroEnd($Process, [bool]$Killed, [int]$Seconds = $script:CrashKillWaitSeconds, [int]$RetryEvery = $script:CrashKillRetrySeconds, [scriptblock]$Kill = { param($ProcessId) Stop-ProcessTree $ProcessId }) {
    $ended = Wait-AfterCrashKill $Process $Seconds $RetryEvery $Kill $Killed
    $code = if ($Killed -or -not $ended) { -1 } else { [int]$Process.ExitCode }
    return [pscustomobject]@{ RunnerStuck = (-not $ended); ExitCode = $code; Killed = $Killed; StuckPid = $(if ($ended) { 0 } else { [int]$Process.Id }) }
}

# The one predicate checked before EVERY further Maestro launch (crash retry, guarded rerun, next flow): a result whose Maestro tree would not exit.
function Test-RunnerStuck($Result) {
    return [bool]($Result -and $Result.PSObject.Properties['RunnerStuck'] -and $Result.RunnerStuck)
}

# Pure: the stop reason text for a stuck runner (never "app crashed").
function Format-RunnerStuckReason([int]$ProcessId) {
    return ('runner stuck: Maestro tree {0} would not exit' -f $ProcessId)
}

# Pure: why the run must stop after this flow result, or '' to go on: a stuck Maestro tree first (it may still hold the device and driver), else the first crash line.
function Get-RunStopReason($Result) {
    if (Test-RunnerStuck $Result) { return (Format-RunnerStuckReason ([int]$Result.StuckPid)) }
    if (@($Result.Crash).Count -gt 0) { return (Get-FirstCrashLine $Result.Crash) }
    return ''
}

# Pure: the stop/NOTRUN line for a stop reason: a stuck runner is named as that, anything else is the app's crash.
function Format-RunStopLine([string]$FlowName, [string]$Reason) {
    if ($Reason -like 'runner stuck:*') { return $Reason }
    return "app crashed in ${FlowName}: $Reason"
}

# Slice 301 review: builds the one-attempt scriptblock for Invoke-CrashRetryFlow. $Guarded is the guarded-flow function as a scriptblock (${function:Invoke-GuardedFlow}): a closure runs in
# its own module and cannot see the calling script's functions, so it calls the block it captured.
function New-GuardedFlowRunBlock([scriptblock]$Guarded, [string]$Maestro, $File) {
    return { & $Guarded $Maestro $File }.GetNewClosure()
}

# Pure: the problem line of a flow whose Maestro tree would not exit.
function Format-RunnerStuckLine([int]$ProcessId, [int]$Seconds) {
    return ('{0} (still alive {1} s after the kill; the run stops).' -f (Format-RunnerStuckReason $ProcessId), $Seconds)
}

# Pure: one summary line per flow whose Maestro tree would not exit, or nothing.
function Format-RunnerStuckSummary([object[]]$Results) {
    return @(@($Results) | Where-Object { Test-RunnerStuck $_ } | ForEach-Object { '{0} (flow {1})' -f (Format-RunnerStuckReason ([int]$_.StuckPid)), $_.Name })
}

# The flow's own log (`<app>-<flow>.log`, rewritten by Save-FlowLogcat after every run): its write time, or $null when there is none. Taken before a run so an attempt log can tell
# whether that run saved a log of its own.
function Get-FlowLogStamp([string]$Dir, [string]$AppName, [string]$FlowName) {
    $plain = Join-Path $Dir "$AppName-$FlowName.log"
    if (-not (Test-Path $plain)) { return $null }
    return (Get-Item $plain).LastWriteTimeUtc
}

# Slice 301 item 2: a crash-retried flow keeps each attempt's log, `<app>-<flow>.attempt<N>.log` beside the flow's own log: the flow's marker lines (copied from
# `<app>-<flow>.log`, which the next attempt overwrites) and the crash buffer the watch saw. Returns the path written, or $null when it could not be written.
# $SavedAfter (the Get-FlowLogStamp taken before that attempt's run, $null for "no check"; pass $false when there was no log before): the attempt log is written only from a flow log
# that run saved, i.e. one newer than the stamp; otherwise nothing is written and the line says so (a missing second log must not leave the first attempt's text under "attempt 2").
function Save-AttemptLog([string]$Dir, [string]$AppName, [string]$FlowName, [int]$Attempt, [string]$CrashLog, $SavedAfter = $null) {
    try {
        $null = New-Item -ItemType Directory -Force $Dir
        if ($Attempt -eq 1) { Get-ChildItem $Dir -Filter "$AppName-$FlowName.attempt*.log" -File -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue }   # a retry starts with attempt 1: older runs' attempt logs are not read as this run's
        $plain = Join-Path $Dir "$AppName-$FlowName.log"
        if ($null -ne $SavedAfter) {
            $stamp = Get-FlowLogStamp $Dir $AppName $FlowName
            $fresh = $stamp -and (($SavedAfter -is [bool]) -or $stamp -gt [datetime]$SavedAfter)
            if (-not $fresh) { Write-Host "LOGCAT no attempt $Attempt log for ${FlowName}: that run did not save a flow log."; return $null }
        }
        $markers = if (Test-Path $plain) { "$(Get-Content $plain -Raw)" } else { '' }
        $path = Join-Path $Dir "$AppName-$FlowName.attempt$Attempt.log"
        Set-Content -Path $path -Value ("--- flow log, attempt $Attempt ---`n$markers`n--- crash buffer, attempt $Attempt ---`n$CrashLog") -Encoding UTF8
        return $path
    } catch { Write-Host "LOGCAT attempt $Attempt log could not be kept for ${FlowName}: $($_.Exception.Message)"; return $null }
}

# Pure: one summary line per crash-retried flow naming both attempts' log paths (own `retry-logs` prefix: Format-RetrySummary owns the `crash-retried` line).
function Format-RetryLogLines([object[]]$Results) {
    return @(@($Results) | Where-Object { $_.PSObject.Properties['RetryLogs'] -and @($_.RetryLogs).Count -gt 0 } | ForEach-Object { 'retry-logs {0}: {1}' -f $_.Name, ((@($_.RetryLogs) | ForEach-Object { if ($_) { $_ } else { '(not kept)' } }) -join ' and ') })
}

# Slice 247 item c, Slice 301 review: the crash-retry glue lives here (not in run-flows.ps1, which cannot be dot-sourced) so test-speed.ps1 drives it with stubs. $RunFlow runs one attempt and
# returns the flow result; $IsRetryable takes the first run's crash log. A first run whose Maestro tree is stuck (Test-RunnerStuck) is never retried (its tree may still hold the out/err files
# and the device): it is returned as it is, with RunnerStuck set, so the report says `runner stuck`.
function Invoke-CrashRetryFlow([string]$FlowName, [string]$LogDir, [string]$AppName, [scriptblock]$RunFlow, [scriptblock]$IsRetryable) {
    $stamp1 = Get-FlowLogStamp $LogDir $AppName $FlowName
    $first = & $RunFlow
    if (Test-RunnerStuck $first) { Write-Host "WATCH no retry for ${FlowName}: the Maestro tree would not exit."; return $first }
    if (-not $first.Problem -or @($first.Crash).Count -eq 0) { return $first }
    if (-not (& $IsRetryable $first.CrashLog)) { Write-Host "WATCH no retry for ${FlowName}: not a Mono SIGSEGV within $($script:MonoRetryMaxUptimeSeconds) s of the start."; return $first }
    $line = Format-CrashRetryLine $FlowName (Get-FirstCrashLine $first.Crash)
    Write-Host $line
    if ($first.Phases) { Write-Host $first.Phases }
    $firstLog = Save-AttemptLog $LogDir $AppName $FlowName 1 $first.CrashLog $(if ($stamp1) { $stamp1 } else { $false })   # the second run overwrites the flow's log, so the first attempt's is kept under its own name now
    $stamp2 = Get-FlowLogStamp $LogDir $AppName $FlowName
    $second = & $RunFlow   # the one predicate was checked on $first above; a stuck second run is returned with RunnerStuck and no third run follows
    $secondLog = Save-AttemptLog $LogDir $AppName $FlowName 2 $second.CrashLog $(if ($stamp2) { $stamp2 } else { $false })
    $second.RetryLogs = @($firstLog, $secondLog)
    $second.Retried = $line
    if ($second.Problem) { $second.Problem = "First attempt: $(Get-FirstCrashLine $first.Crash)`n" + $second.Problem }   # Slice 301 review: a second failure still names what the first one crashed with
    $second.FirstRunSeconds = $first.Seconds
    $second.Seconds += $first.Seconds   # the row's time is both runs, so a flow that crashes on every cold start does not look quick
    return $second
}

# The dump goes to a file on the device and is read with `exec-out cat`: `uiautomator dump /dev/tty` returns only the "dumped to" line from a non-tty host shell.
$script:UiDumpDevicePath = '/sdcard/rtst-ui-dump.xml'
function Get-UiDumpXml([scriptblock]$AdbCall = { param($a) Invoke-EmulatorAdbText $a }) {
    $null = & $AdbCall @('shell', 'am', 'force-stop', $script:MaestroDriverPackage)
    $null = & $AdbCall @('shell', 'rm', '-f', $script:UiDumpDevicePath)
    $null = & $AdbCall @('shell', 'uiautomator', 'dump', $script:UiDumpDevicePath)
    $xml = & $AdbCall @('exec-out', 'cat', $script:UiDumpDevicePath)
    $null = & $AdbCall @('shell', 'rm', '-f', $script:UiDumpDevicePath)
    return $xml
}

# Slice 225 item 21: TalkBack on the emulator without the Settings UI, so no permission dialog appears (the dialog stopped the Slice 226/231 TalkBack checks). It writes the two secure settings
# the Settings switch writes. Disable-EmulatorTalkBack restores what Enable-EmulatorTalkBack found. NOT confirmed on a device: that TalkBack (com.google.android.marvin.talkback) is on the AVD image,
# and that it starts without its first-run tutorial; Test-EmulatorTalkBackOn is how the check proves it (accessibility_enabled = 1).
$script:TalkBackService = 'com.google.android.marvin.talkback/com.google.android.marvin.talkback.TalkBackService'
$script:AccessibilityServicesSetting = 'enabled_accessibility_services'
$script:AccessibilityEnabledSetting = 'accessibility_enabled'

# Pure: the adb arguments that turn TalkBack on, given the services already enabled (kept, colon-separated) and not duplicated.
function Get-TalkBackEnableCommands([string]$CurrentServices) {
    $current = @("$CurrentServices".Trim() -split ':' | Where-Object { $_ -and $_ -ne 'null' })
    $services = (@($current | Where-Object { $_ -ne $script:TalkBackService }) + $script:TalkBackService) -join ':'
    $servicesCommand = @('shell', 'settings', 'put', 'secure', $script:AccessibilityServicesSetting, $services)
    $enabledCommand = @('shell', 'settings', 'put', 'secure', $script:AccessibilityEnabledSetting, '1')
    return @($servicesCommand, $enabledCommand)
}

# Pure: the adb arguments that put the settings back as they were before (null = the setting did not exist).
function Get-TalkBackDisableCommands([string]$PreviousServices, [string]$PreviousEnabled) {
    $services = "$PreviousServices".Trim()
    $enabled = "$PreviousEnabled".Trim()
    $first = if ($services -and $services -ne 'null') { @('shell', 'settings', 'put', 'secure', $script:AccessibilityServicesSetting, $services) } else { @('shell', 'settings', 'delete', 'secure', $script:AccessibilityServicesSetting) }
    $second = if ($enabled -and $enabled -ne 'null') { @('shell', 'settings', 'put', 'secure', $script:AccessibilityEnabledSetting, $enabled) } else { @('shell', 'settings', 'delete', 'secure', $script:AccessibilityEnabledSetting) }
    return @($first, $second)
}

# Turns TalkBack on; returns what to give to Disable-EmulatorTalkBack. Throws when accessibility_enabled is not 1 afterwards.
function Enable-EmulatorTalkBack([scriptblock]$AdbCall = { param($a) Invoke-EmulatorAdbText $a }) {
    $previous = [pscustomobject]@{
        Services = "$(& $AdbCall @('shell', 'settings', 'get', 'secure', $script:AccessibilityServicesSetting))".Trim()
        Enabled = "$(& $AdbCall @('shell', 'settings', 'get', 'secure', $script:AccessibilityEnabledSetting))".Trim()
    }
    foreach ($command in Get-TalkBackEnableCommands $previous.Services) { $null = & $AdbCall $command }
    if (-not (Test-EmulatorTalkBackOn $AdbCall)) { throw 'TalkBack did not switch on: settings get secure accessibility_enabled is not 1 (is TalkBack on this AVD image?).' }
    return $previous
}

function Disable-EmulatorTalkBack($Previous, [scriptblock]$AdbCall = { param($a) Invoke-EmulatorAdbText $a }) {
    foreach ($command in Get-TalkBackDisableCommands $Previous.Services $Previous.Enabled) { $null = & $AdbCall $command }
}

function Test-EmulatorTalkBackOn([scriptblock]$AdbCall = { param($a) Invoke-EmulatorAdbText $a }) {
    $enabled = "$(& $AdbCall @('shell', 'settings', 'get', 'secure', $script:AccessibilityEnabledSetting))".Trim()
    $services = "$(& $AdbCall @('shell', 'settings', 'get', 'secure', $script:AccessibilityServicesSetting))"
    return ($enabled -eq '1' -and $services.Contains('talkback'))
}

# Slice 215: an adb call that gives up after $Seconds (a wedged adbd/qemu makes `adb shell` block forever). Returns the output, or $null on a timeout (the process is killed).
function Invoke-AdbBounded([string[]]$AdbArgs, [int]$Seconds = 15) {
    $info = New-Object Diagnostics.ProcessStartInfo $script:Adb
    $info.Arguments = ($AdbArgs -join ' ')
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $proc = [Diagnostics.Process]::Start($info)
    $out = $proc.StandardOutput.ReadToEndAsync()
    $err = $proc.StandardError.ReadToEndAsync()
    if (-not $proc.WaitForExit($Seconds * 1000)) { try { $proc.Kill() } catch { }; return $null }
    $proc.WaitForExit()
    return ($out.Result + $err.Result)
}

# Slice 269 (moved from run-flows.ps1 so test-log-marker.ps1 can load it): the marker starts a token and ends it: no word character follows,
# and no ".", "/" or "-" followed by a word character either. `PAGE 1` must not match `PAGE 10`, `PAGE 1.5`, `PAGE 1/10` or `PAGE 1-x`, but `PAGE 1,` and `PAGE 1:` match.
function Test-LogMarker([string]$Log, [string]$Marker) {
    # Slice 601: a marker that ends in "=" (`ms=`) is a prefix on purpose, the run-time value follows it, so the end-of-token rule is dropped for it alone; every other marker keeps the rule.
    $tail = if ($Marker.EndsWith('=')) { '' } else { '(?!\w|[./-]\w)' }
    return $Log -match ('(?<!\S)' + [regex]::Escape($Marker) + $tail)
}

# Slice 315 item 9: the one place that says whether a marker can ever match. It asks Test-LogMarker itself, on the shortest log lines a marker could sit in (alone, or after a space and a prefix),
# so lint-flows.ps1 can never disagree with the matcher: a marker is flagged iff this returns $false. An empty marker never matches.
# Slice 595 item 21: the flow's `# expect-no-log:` texts must not be in its RTST-TEST log, and each `# expect-log-once:` text is logged by some app start and never twice by one
# (the pid of an `adb logcat -d` line tells the starts apart). Returns one problem line each. Pure.
function Get-LogAssertionProblems([string]$Log, [string]$FlowText) {
    $lines = @("$Log" -split "`r?`n")
    $problems = @()
    foreach ($header in [regex]::Matches($FlowText, '(?m)^#[ \t]*(expect-no-log|expect-log-once):[ \t]*(\S.*?)[ \t\r]*$')) {
        $kind = $header.Groups[1].Value
        $marker = $header.Groups[2].Value
        $hits = @($lines | Where-Object { Test-LogMarker $_ $marker })
        if ($kind -ceq 'expect-no-log') {
            if ($hits.Count) { $problems += "'$marker' must not be logged, but was $($hits.Count) time(s)" }
            continue
        }
        if (-not $hits.Count) { $problems += "'$marker' must be logged once per app start, but never was"; continue }
        $most = @($hits | Group-Object { if ($_ -match '^\S+\s+\S+\s+(\d+)\s+\d+\s') { $Matches[1] } else { '' } } | Sort-Object Count -Descending)[0].Count
        if ($most -gt 1) { $problems += "'$marker' must be logged once per app start, but one start logged it $most times" }
    }
    return $problems
}

function Test-LogMarkerCanMatch([string]$Marker) {
    if ([string]::IsNullOrWhiteSpace($Marker)) { return $false }
    foreach ($line in @($Marker, "I tag: $Marker", "I tag: $Marker end")) {
        if (Test-LogMarker $line $Marker) { return $true }
    }
    return $false
}

# Slice 532: `# needs: slow-link` = the emulator's network is throttled for the flow (`adb emu network speed|delay`), so a download lasts long enough for its wait UI to show. The values are the
# emulator console's presets (speed gsm|hscsd|gprs|umts|edge|hsdpa|lte|evdo|full, delay gprs|edge|umts|none) or numbers (speed kbit/s, NOT KB/s: 1000 = about 122 KB/s, `network status` shows both; or <up>:<down>, delay ms or <min>:<max>). A flow that needs it
# and a run that passes no -NetSpeed/-NetDelay gets NO throttle (the default is empty; the download is held by the tc police below instead). Why no plain rate: measured on the tablet emulator (Slice 532 review #3), Wi-Fi on: at 1000 the store list and prefetch time out; at 4000 the list
# loads but the book download stalls (its WaitLine never clears in 200 s, also at 8000); at 16000 the prefetch lands in about 2 s, before the wait UI matters. Pure: the console commands for a speed and a delay; an empty one is left out.
$script:SlowLinkDefaultSpeed = ''   # resume pass: no plain rate fits (see Start-DownloadHold below); a run throttles the link only when it passes -NetSpeed/-NetDelay
$script:SlowLinkDefaultDelay = ''
$script:NetThrottleOffSpeed = 'full'
$script:NetThrottleOffDelay = 'none'
function Test-NetThrottleValue([string]$Value) {
    return ($Value -match '^[a-z0-9]+$' -or $Value -match '^\d+(\.\d+)?:\d+(\.\d+)?$')
}

function Get-NetThrottleCommands([string]$Speed, [string]$Delay) {
    foreach ($value in @($Speed, $Delay)) {
        if ($value -and -not (Test-NetThrottleValue $value)) { throw "'$value' is not an emulator network speed or delay (a preset name, a number, or <a>:<b>)." }
    }
    $commands = @()
    if ($Speed) { $commands += "network speed $Speed" }
    if ($Delay) { $commands += "network delay $Delay" }
    return $commands
}

# Sends the throttle to the running emulator and logs what was set (the Debug-visible proof of which path ran); the console answers OK or KO.
# Only an answer with a line "OK" and a zero exit code counts (an unreachable emulator, an empty answer or adb's own error text is a failure, never a silent unthrottled run).
function Set-NetThrottle([string]$Speed, [string]$Delay) {
    $ErrorActionPreference = 'Continue'   # Windows PowerShell 5.1 turns a native call's stderr under 2>&1 into a terminating error when the caller's preference is Stop: judge by exit code and the OK line instead
    foreach ($command in @(Get-NetThrottleCommands $Speed $Delay)) {
        $answer = "$(& $script:Adb -s $script:Serial emu ($command -split ' ') 2>&1 | Out-String)"
        if ($LASTEXITCODE -ne 0 -or $answer -cnotmatch '(?m)^OK') { throw "The emulator did not accept '$command' on $($script:Serial): $($answer.Trim())" }
    }
    Write-Host "NET THROTTLE: $($script:Serial) speed '$Speed', delay '$Delay'."
}

# Puts the link back to full/none (the emulator's default) with one retry; returns $true when it took, $false (after a warning) when not. Never throws: the caller is a finally block.
function Reset-NetThrottle {
    foreach ($attempt in 1, 2) {
        try { Set-NetThrottle $script:NetThrottleOffSpeed $script:NetThrottleOffDelay; return $true }
        catch { Write-Host "NET THROTTLE: warning, reset to full/none failed (attempt $attempt of 2): $($_.Exception.Message)"; if ($attempt -eq 1) { Start-Sleep -Seconds 2 } }
    }
    return $false
}

# Slice 532 (resume): `# needs: slow-link` holds only the DOWNLOAD, not the link: a bandwidth throttle either stalls the store list or lets the book land in about 2 s, so no plain rate fits. Instead, with `adb root`,
# a `tc` ingress police on wlan0 drops (nearly) all incoming packets once logcat shows $script:DownloadHoldMarker, for -HoldSeconds, then the police is removed
# (also by run-flows.ps1's finally). Pure: the tc commands. The emulator's Wi-Fi interface is wlan0; the policer lets 1 kbit/s through, enough to keep the socket open but not to finish the book.
$script:DownloadHoldInterfaces = @('eth0', 'wlan0')   # probed 2026-12-07 on the tablet emulator: its traffic runs over eth0 (10.0.2.15) while Wi-Fi shows NO-CARRIER; both are policed, a missing one is skipped
$script:DownloadHoldInterface = 'wlan0'
# Slice 701 part A removed the first-book prefetch, the only code that wrote this line, and with it the last flow that has `# needs: slow-link`. The app writes no line when a Store download starts: a new slow-link flow adds
# one (TestHookLog) and names it here first, else its hold ends with "marker ... not seen, nothing held".
$script:DownloadHoldMarker = '[Prefetch] downloading'
$script:DownloadHoldDefaultSeconds = 20
$script:DownloadHoldPrio = 4242   # review: a prio no system filter uses, so the release deletes only our police
function Get-DownloadHoldCommands([string]$Interface = $script:DownloadHoldInterface) {
    return @(
        "tc qdisc replace dev $Interface clsact",   # clsact, not ingress: Android already has a clsact on its uplink (eth0 on the emulator), and replace keeps it
        "tc filter add dev $Interface ingress protocol all prio $script:DownloadHoldPrio u32 match u32 0 0 police rate 1kbit burst 1k conform-exceed drop"
    )
}
function Get-DownloadReleaseCommands([string]$Interface = $script:DownloadHoldInterface) { return @("tc filter del dev $Interface ingress protocol all prio $script:DownloadHoldPrio") }
function Get-DownloadHoldCommandSets { return @($script:DownloadHoldInterfaces | ForEach-Object { , @(Get-DownloadHoldCommands $_) }) }
function Get-DownloadReleaseCommandSets { return @($script:DownloadHoldInterfaces | ForEach-Object { , @(Get-DownloadReleaseCommands $_) }) }

# adbd restarts as root (the serial stays); done before Maestro starts so no running flow loses its connection. Throws when the build does not allow it.
function Enable-EmulatorRoot {
    $ErrorActionPreference = 'Continue'
    $answer = "$(& $script:Adb -s $script:Serial root 2>&1 | Out-String)"
    & $script:Adb -s $script:Serial wait-for-device 2>&1 | Out-Null
    $who = ''
    foreach ($try in 1..10) {   # adbd restarts after `adb root`: wait-for-device can still see the old shell, so poll up to ~10 s
        $who = "$(& $script:Adb -s $script:Serial shell id 2>&1 | Out-String)"
        if ($who -match 'uid=0\(root\)') { break }
        Start-Sleep -Seconds 1
    }
    if ($who -notmatch 'uid=0\(root\)') { throw "adb root did not give a root shell on $($script:Serial) (the download hold needs a google_apis AVD): $($answer.Trim()) / $($who.Trim())" }
}

# Gives root back after the hold (adb root leaves adbd as root until the emulator restarts, and later flows, run-as and installs would run on a different device than they were written for). Best effort:
# returns $true when the shell is no longer root, otherwise prints a warning and returns $false. Never throws (the caller is a finally block).
function Disable-EmulatorRoot {
    $ErrorActionPreference = 'Continue'
    $answer = "$(& $script:Adb -s $script:Serial unroot 2>&1 | Out-String)"
    & $script:Adb -s $script:Serial wait-for-device 2>&1 | Out-Null
    foreach ($try in 1..10) {
        $who = "$(& $script:Adb -s $script:Serial shell id 2>&1 | Out-String)"
        if ($who -notmatch 'uid=0\(root\)' -and $who -match 'uid=') { return $true }
        Start-Sleep -Seconds 1
    }
    Write-Host "DOWNLOAD HOLD: warning, adb unroot did not give the shell back on $($script:Serial): $($answer.Trim())"
    return $false
}

# Pure: $true when a tc problem text only says there was nothing to delete (no filter, no clsact, no such interface), which is fine for a release.
function Test-TcNothingToRelease([string]$Problem) {
    return ("$Problem" -match '(?i)(no such file|invalid argument|cannot find specified|cannot find device|does not exist|doesn.t exist)')
}

# Runs the tc commands (as root) and returns the problem text, or '' when all took. Used by the hold job and the release; each command is a separate adb shell call.
function Invoke-TcCommands([string]$AdbPath, [string]$Serial, [string[]]$Commands) {
    $problems = @()
    foreach ($command in $Commands) {
        $answer = "$(& $AdbPath -s $Serial shell $command 2>&1 | Out-String)"
        if ($LASTEXITCODE -ne 0 -or $answer -match '(?i)(error|not found|invalid|cannot|no such)') { $problems += "'$command': $($answer.Trim())" }
    }
    return ($problems -join '; ')
}

# Removes the police on every interface and returns the problem text, or '' when it is gone (a "nothing to delete" answer counts as gone). Retries once. $Sets: each one string[] or one `;;`-joined string.
function Invoke-TcRelease([string]$AdbPath, [string]$Serial, $Sets) {
    $problem = ''
    foreach ($attempt in 1, 2) {
        $found = @()
        foreach ($set in @($Sets)) {
            foreach ($command in @($set | ForEach-Object { $_ -split ';;' })) {
                $one = Invoke-TcCommands $AdbPath $Serial @($command)
                if ($one -and -not (Test-TcNothingToRelease $one)) { $found += $one }
            }
        }
        $problem = $found -join '; '
        if (-not $problem) { return '' }
        if ($attempt -eq 1) { Start-Sleep -Seconds 1 }
    }
    return $problem
}

# Starts the background hold for one flow: waits (up to -WaitSeconds) for the marker in the RTST-TEST log, applies the police, keeps it for -HoldSeconds, removes it. Returns the job; the log lines
# `DOWNLOAD HOLD: ...` come back through Stop-DownloadHold (the Debug-visible proof of which path ran). Start it after the flow's logcat clear.
function Start-DownloadHold([int]$HoldSeconds = $script:DownloadHoldDefaultSeconds, [int]$WaitSeconds = 120) {
    $body = {
        param($AdbPath, $Serial, $Marker, $Hold, $Wait, $HoldSets, $ReleaseSets, $TcSource)
        . ([scriptblock]::Create($TcSource))
        $deadline = (Get-Date).AddSeconds($Wait)
        while ((Get-Date) -lt $deadline) {
            $log = "$(& $AdbPath -s $Serial logcat -d -s RTST-TEST 2>&1 | Out-String)"
            if ($log.Contains($Marker)) {
                $null = Invoke-TcRelease $AdbPath $Serial $ReleaseSets   # a police left by an earlier run would make the add fail
                $held = @(); $failed = @()
                foreach ($set in $HoldSets) {
                    $problem = Invoke-TcCommands $AdbPath $Serial @($set -split ';;')
                    if ($problem) { $failed += $problem } else { $held += ($set -split ' ')[4] }
                }
                if ($held.Count -eq 0) { "DOWNLOAD HOLD: could not start: $($failed -join ' | ')"; return }
                "DOWNLOAD HOLD: started after '$Marker' on $($held -join ', ') for $Hold s"
                Start-Sleep -Seconds $Hold
                $left = Invoke-TcRelease $AdbPath $Serial $ReleaseSets
                if ($left) { "DOWNLOAD HOLD: warning, the police may still be on after $Hold s (release failed): $left" } else { "DOWNLOAD HOLD: released after $Hold s" }
                return
            }
            Start-Sleep -Milliseconds 300
        }
        "DOWNLOAD HOLD: marker '$Marker' not seen in $Wait s, nothing held"
    }
    $tcSource = "function Invoke-TcCommands { $(${function:Invoke-TcCommands}.ToString()) }`nfunction Test-TcNothingToRelease { $(${function:Test-TcNothingToRelease}.ToString()) }`nfunction Invoke-TcRelease { $(${function:Invoke-TcRelease}.ToString()) }"
    $holdSets = @(Get-DownloadHoldCommandSets | ForEach-Object { $_ -join ';;' })   # one string per interface: the job gets no nested arrays
    $releaseSets = @(Get-DownloadReleaseCommandSets | ForEach-Object { $_ -join ';;' })
    return Start-Job -ScriptBlock $body -ArgumentList $script:Adb, $script:Serial, $script:DownloadHoldMarker, $HoldSeconds, $WaitSeconds, $holdSets, $releaseSets, $tcSource
}

# Ends the hold: stops the job, removes the police (a missing one is fine), prints the job's DOWNLOAD HOLD lines, returns $true when the release command ran without a problem other than "nothing to delete".
function Stop-DownloadHold($Job) {
    if ($Job) {
        $null = Stop-Job $Job -ErrorAction SilentlyContinue
        foreach ($line in @(Receive-Job $Job -ErrorAction SilentlyContinue)) { Write-Host $line }
        Remove-Job $Job -Force -ErrorAction SilentlyContinue
    }
    $ErrorActionPreference = 'Continue'
    $problem = Invoke-TcRelease $script:Adb $script:Serial @(Get-DownloadReleaseCommandSets)
    if ($problem) { Write-Host "DOWNLOAD HOLD: warning, the release failed twice, the police may still be on: $problem"; return $false }
    return $true
}

# Slice 317 item 4: a flow whose header says `# needs: voice` reads text aloud. On an emulator with no voice no read ever starts, so the engine's ENGINE_READY marker never appears and the
# flow fails at a marker or a screen: that is a missing voice, not a bug in the feature the flow checks. Pure: $Needs are the flow's `# needs:` values, $Log the RTST-TEST log of the run.
# Design changed after review check 1 (two strikes): the emulator's own answer decides, before the flow runs, so a UI failure in a needs-voice flow is never run and then excused.
# $TtsServices is the output of `adb shell cmd package query-services -a android.intent.action.TTS_SERVICE`. "No engine" is true when "No services found" appears anywhere in it (an extra adb line,
# a warning or a CRLF does not defeat it); empty output (a timeout returns $null), an error text or a component line is "unknown"/"engine present" and never skips a flow.
$script:NoTtsServicesAnswer = 'No services found'
function Test-NoTtsEngine([string]$TtsServices) {
    return ("$TtsServices" -match [regex]::Escape($script:NoTtsServicesAnswer))
}

function Test-NoVoiceSkip([string[]]$Needs, [bool]$EmulatorHasNoTtsEngine) {
    return (@($Needs) -contains 'voice') -and $EmulatorHasNoTtsEngine
}

# The one place that says whether a result is a skip; the end-of-run summary and run-flows' exit code both ask it, so they cannot drift.
function Test-FlowSkipped($Result) {
    return [bool]($Result.NotRun -and "$($Result.SkipReason)")
}

# Slice 533: a skip carries a typed reason (SkipReason on the result), never told apart by the wording of its NotRun message.
$script:SkipReasonNoVoice = 'no voice'
$script:SkipReasonNeedsTablet = 'needs tablet'

# The distinct reasons of the skipped results, in a fixed order, joined for the summary ("no voice", "needs tablet", "no voice and needs tablet").
function Format-SkipReasons([object[]]$SkipResults) {
    $present = @($SkipResults | ForEach-Object { "$($_.SkipReason)" })
    $ordered = @($script:SkipReasonNoVoice, $script:SkipReasonNeedsTablet | Where-Object { $present -contains $_ })
    return ($ordered -join ' and ')
}

# True when at least one skipped result has this reason (run-flows prints the no-voice probe line on it).
function Test-AnySkipReason([object[]]$Results, [string]$Reason) {
    return (@($Results | Where-Object { (Test-FlowSkipped $_) -and "$($_.SkipReason)" -eq $Reason }).Count -gt 0)
}

# Review round 2: one transient "No services found" (package service not yet up) must not skip every needs-voice flow with exit 0. $Probe returns adb's answer; both probes, $WaitSeconds apart, must say no engine.
$script:NoTtsProbeWaitSeconds = 10
function Test-NoTtsEngineConfirmed([scriptblock]$Probe, [int]$WaitSeconds = $script:NoTtsProbeWaitSeconds) {
    if (-not (Test-NoTtsEngine (& $Probe))) { return $false }
    if ($WaitSeconds -gt 0) { Start-Sleep -Seconds $WaitSeconds }
    return (Test-NoTtsEngine (& $Probe))
}

# The run summary's line that says how the skip was decided.
function Format-NoVoiceProbeLine {
    return "no-voice skip: decided by two probes $($script:NoTtsProbeWaitSeconds) s apart that both answered 'No services found' (cmd package query-services -a android.intent.action.TTS_SERVICE)."
}

function Get-EmulatorTtsServices {
    return "$(Invoke-AdbBounded @('-s', $script:Serial, 'shell', 'cmd', 'package', 'query-services', '-a', 'android.intent.action.TTS_SERVICE'))"
}

function Format-NoVoiceSkipLine([string]$FlowName) {
    return "SKIP ${FlowName}: no voice on this emulator (no TTS engine installed), so the flow could not read aloud; this is not a failure of the feature it checks."
}

# Slice 315 item 1: the Maestro CLI (Java) copies the dev app's APK (69-97 MB) to %TEMP%\tmp<digits>.apk about once per clearState and never deletes it (207 files, 16 GB in one day).
# Likely cause, not proven. Each run gives Maestro's JVM its own java.io.tmpdir (a folder only this run writes to, passed in MAESTRO_OPTS, which the maestro launcher adds to the java command line),
# so the copies are deleted by deleting that folder: no scan of %TEMP% by time or name, and another run's files are never touched.
function Get-MaestroTempDir([string]$ToolsDir, [int]$Instance) {
    return (Join-Path $ToolsDir "maestro-tmp\i$Instance-$PID")
}

# The -D option that moves the JVM's temp folder into $Dir (a path without spaces: MAESTRO_OPTS is word-split).
function Get-MaestroTempOption([string]$Dir) {
    return "-Djava.io.tmpdir=$Dir"
}

# Slice 315 item 3: a path safe to put in MAESTRO_OPTS (which the launcher word-splits): the folder itself when it has no space, else its 8.3 short path (the folder must exist),
# else a clear error before Maestro starts, never a silently truncated option.
function Get-SpaceFreePath([string]$Dir) {
    if ($Dir -notmatch '\s') { return $Dir }
    $short = ''
    try { $short = (New-Object -ComObject Scripting.FileSystemObject).GetFolder($Dir).ShortPath } catch { $short = '' }   # no-fallback: the error below names the path
    if (-not $short -or $short -match '\s') { throw "Maestro's option folder '$Dir' has a space and no 8.3 short name; MAESTRO_OPTS would be split at the space. Move the tools folder to a path without spaces (or enable 8.3 names)." }
    return $short
}

# Slice 315 item 1: at the start of a run, deletes the maestro-tmp\i<inst>-<pid> folders a killed or crashed run left behind: only those whose pid is no longer alive, never one whose pid is.
# Returns how many folders it removed.
function Remove-StaleMaestroTempDirs([string]$ToolsDir) {
    $base = Join-Path $ToolsDir 'maestro-tmp'
    if (-not (Test-Path -LiteralPath $base)) { return 0 }
    $removed = 0
    foreach ($dir in @(Get-ChildItem -LiteralPath $base -Directory -ErrorAction SilentlyContinue)) {
        if ($dir.Name -notmatch '^i\d+-(\d+)$') { continue }
        if (Test-ProcessAlive ([int]$Matches[1])) { continue }
        $null = Remove-MaestroTempDir $dir.FullName
        if (-not (Test-Path -LiteralPath $dir.FullName)) { $removed++ }
    }
    return $removed
}

# Deletes the per-run folder after the run and returns how many files it held (prints the proof that the cleanup ran). A file still held open stays and is named with the real error, never silently.
function Remove-MaestroTempDir([string]$Dir) {
    if (-not $Dir -or -not (Test-Path -LiteralPath $Dir)) { return 0 }
    $count = @(Get-ChildItem -LiteralPath $Dir -Recurse -File -ErrorAction SilentlyContinue).Count
    try { Remove-Item -LiteralPath $Dir -Recurse -Force -ErrorAction Stop } catch {   # no-fallback: best-effort cleanup of scratch files, the reason is printed
        Write-Host "MAESTRO-TEMP-APK left in ${Dir}: $($_.Exception.Message)"
        return 0
    }
    if ($count -gt 0) { Write-Host "MAESTRO-TEMP-APK removed $count file$(if ($count -eq 1) { '' } else { 's' }) from $Dir." }
    return $count
}

# Slice 825 part D: the package service's answer, asked the way Get-EmulatorHealthProblem asks it; $Probe returns the text of `pm path android` (or $null when adb did not answer).
# Returns $null when the service answers, else the problem (the same wording as Resolve-HealthProblem). sys.boot_completed is not asked: it stays 1 when the service has died.
function Get-PackageServiceProblem([scriptblock]$Probe = { Invoke-AdbBounded @('-s', $script:Serial, 'shell', 'pm', 'path', 'android') }) {
    $pm = & $Probe
    if ($null -eq $pm) { return 'adb shell did not answer within 15 s (adbd or the emulator is wedged)' }
    return (Resolve-HealthProblem $pm $script:BootCompletedValue)
}

# Slice 825 part D: asks the package service until it answers, for at most $Seconds (it can be a few seconds late after a good resume). $null = it answered; else the last problem.
function Wait-PackageService([int]$Seconds, [scriptblock]$Probe = { Invoke-AdbBounded @('-s', $script:Serial, 'shell', 'pm', 'path', 'android') }, [int]$PollMilliseconds = 1000) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ($true) {
        $problem = Get-PackageServiceProblem $Probe
        if (-not $problem) { return $null }
        if ((Get-Date) -ge $deadline) { return $problem }
        Start-Sleep -Milliseconds $PollMilliseconds
    }
}

# Asks the emulator; an adb failure counts as an empty answer and a hung adb as a timeout answer, so a dead emulator is a problem, never an exception or a hang.
function Get-EmulatorHealthProblem {
    $ErrorActionPreference = 'Continue'
    $pm = Invoke-AdbBounded @('-s', $script:Serial, 'shell', 'pm', 'path', 'android')
    if ($null -eq $pm) { return 'adb shell did not answer within 15 s (adbd or the emulator is wedged)' }
    $boot = Invoke-AdbBounded @('-s', $script:Serial, 'shell', 'getprop', 'sys.boot_completed')
    if ($null -eq $boot) { return 'adb shell did not answer within 15 s (adbd or the emulator is wedged)' }
    return (Resolve-HealthProblem $pm $boot)
}

# Evidence for the next death (item 10): the crash log, the guest's memory, and the host's free RAM and the qemu working set, saved to $Dir.
function Save-EmulatorEvidence([string]$Dir) {
    $ErrorActionPreference = 'Continue'
    $null = New-Item -ItemType Directory -Force $Dir
    "$(Invoke-AdbBounded @('-s', $script:Serial, 'logcat', '-b', 'crash', '-d'))" | Out-File (Join-Path $Dir 'logcat-crash.txt') -Encoding utf8
    "$(Invoke-AdbBounded @('-s', $script:Serial, 'shell', 'dumpsys', 'meminfo'))" | Out-File (Join-Path $Dir 'dumpsys-meminfo.txt') -Encoding utf8
    $os = Get-CimInstance Win32_OperatingSystem
    $qemuPid = Get-EmulatorPortOwnerPid
    $qemu = if ($qemuPid) { Get-Process -Id $qemuPid -ErrorAction SilentlyContinue } else { $null }
    $host_ = "host free RAM: {0:n0} MB of {1:n0} MB" -f ($os.FreePhysicalMemory / 1KB), ($os.TotalVisibleMemorySize / 1KB)
    $host_ += "`r`nqemu pid: $qemuPid working set: $(if ($qemu) { '{0:n0} MB' -f ($qemu.WorkingSet64 / 1MB) } else { 'process not found' })"
    $host_ | Out-File (Join-Path $Dir 'host-memory.txt') -Encoding utf8
    Write-Host "EMULATOR UNHEALTHY evidence saved to $Dir (logcat-crash.txt, dumpsys-meminfo.txt, host-memory.txt)."
}

# Slice 389: Maestro needs a live JDK. A machine JAVA_HOME that points at a removed JDK failed every preflight (Slice 291 worked around it by hand).
function Test-JdkHome([string]$JdkHome) {
    if ([string]::IsNullOrWhiteSpace($JdkHome)) { return $false }
    return (Test-Path -LiteralPath (Join-Path $JdkHome 'bin\java.exe')) -or (Test-Path -LiteralPath (Join-Path $JdkHome 'bin/java'))
}

# Best first (see the end of the function): every folder under the search roots (and the roots themselves, for Android Studio's jbr) that holds bin\java, ordered by the version in the folder name.
function Get-InstalledJdkHomes([string[]]$Roots) {
    $found = foreach ($root in $Roots) {
        if (-not (Test-Path -LiteralPath $root)) { continue }
        if (Test-JdkHome $root) { Get-JdkInfo $root ''; continue }   # a root that is itself a JDK (Android Studio's jbr)
        foreach ($dir in (Get-ChildItem -LiteralPath $root -Directory -ErrorAction SilentlyContinue)) {
            if (Test-JdkHome $dir.FullName) { Get-JdkInfo $dir.FullName $dir.Name }
        }
    }
    # Maestro's docs recommend Java 17 or 21: newest major in 17..21 first, then newer ones (newest first); below 17 and unreadable versions are ignored.
    $ok = @($found | Where-Object { $_.Major -ge 17 })
    $pref = @($ok | Where-Object { $_.Major -le 21 } | Sort-Object Major, Minor, Patch -Descending)
    $rest = @($ok | Where-Object { $_.Major -gt 21 } | Sort-Object Major, Minor, Patch -Descending)
    return @(@($pref) + @($rest) | ForEach-Object { $_.Path })
}

# Slice 389 review: the version comes from the JDK's own `release` file (JAVA_VERSION="21.0.11", old style "1.8.0_292" means 8), else from a jdk-NN style token in the folder name.
# A name that cannot be parsed gives Major 0 (ignored), never an error. Pure; returns Path, Major, Minor, Patch.
function Get-JdkInfo([string]$JdkHome, [string]$FolderName) {
    $text = ''
    $releaseFile = Join-Path $JdkHome 'release'
    if (Test-Path -LiteralPath $releaseFile) {
        $line = Get-Content -LiteralPath $releaseFile -ErrorAction SilentlyContinue | Where-Object { $_ -match '^\s*JAVA_VERSION\s*=' } | Select-Object -First 1
        if ($line) { $text = ($line -replace '^\s*JAVA_VERSION\s*=\s*', '').Trim().Trim('"') }
    }
    if (-not $text) {
        $m = [regex]::Match($FolderName, '(?i)(?:jdk|java|openjdk|temurin|corretto|zulu|jbr)[-_ ]?(\d{1,3}(?:\.\d{1,3}){0,2})')
        if ($m.Success) { $text = $m.Groups[1].Value }
    }
    $n = [regex]::Match($text, '^(\d{1,3})(?:\.(\d{1,3}))?(?:\.(\d{1,3}))?')
    $parts = @(1..3 | ForEach-Object { if ($n.Success -and $n.Groups[$_].Success) { [int]$n.Groups[$_].Value } else { 0 } })
    if ($parts[0] -eq 1 -and $n.Groups[2].Success) { $parts = @($parts[1], $parts[2], 0) }   # 1.8.0_292 is Java 8
    if (-not $n.Success -and -not $FolderName) { $parts = @(17, 0, 0) }   # a root with no release file and no name (Android Studio's jbr): taken as 17
    return [pscustomobject]@{ Path = $JdkHome; Major = $parts[0]; Minor = $parts[1]; Patch = $parts[2] }
}

function Get-JdkSearchRoots {
    $roots = @((Join-Path $HOME '.jdks'))
    $vendors = @('Eclipse Adoptium', 'Microsoft', 'Java', 'Amazon Corretto', 'Zulu')
    foreach ($pf in @($env:ProgramFiles, ${env:ProgramFiles(x86)})) { if ($pf) { foreach ($v in $vendors) { $roots += (Join-Path $pf $v) } } }
    if ($env:ProgramFiles) { $roots += (Join-Path $env:ProgramFiles 'Android\Android Studio\jbr') }
    return $roots
}

# Returns the JDK home to use: a valid JAVA_HOME first, else the newest installed one, else $null.
function Select-JdkHome([string]$CurrentJavaHome, [string[]]$Roots) {
    $current = if ($CurrentJavaHome) { $CurrentJavaHome.Trim().Trim('"').Trim() } else { '' }   # a quoted or padded JAVA_HOME is still a path
    if ((Test-JdkHome $current) -and (Test-JdkVersionOk $current)) { return $current }
    return (Get-InstalledJdkHomes $Roots | Select-Object -First 1)
}

# A JAVA_HOME below Java 17 fails Maestro with an unsupported class version; an unreadable version is given the benefit of the doubt.
function Test-JdkVersionOk([string]$JdkHome) {
    $major = (Get-JdkInfo $JdkHome (Split-Path -Leaf $JdkHome)).Major
    return ($major -eq 0) -or ($major -ge 17)
}

# The major version in `java -version` output (openjdk version "21.0.2", java version "1.8.0_292"); 0 when it cannot be read. Pure.
function Get-JavaMajorFromVersionText([string]$Text) {
    $m = [regex]::Match("$Text", 'version\s+"(\d{1,3})(?:\.(\d{1,3}))?')
    if (-not $m.Success) { return 0 }
    if ($m.Groups[1].Value -eq '1' -and $m.Groups[2].Success) { return [int]$m.Groups[2].Value }   # "1.8.0_292" is Java 8
    return [int]$m.Groups[1].Value
}

# Maestro's own launcher falls back to `java` on PATH when JAVA_HOME is unset, so a working one of Java 17 or newer counts as a JDK found
# (a Java 8 or an unreadable stub fails Maestro with an unsupported class version).
function Test-JavaOnPath {
    if (-not (Get-Command java -CommandType Application -ErrorAction SilentlyContinue)) { return $false }
    $saved = $ErrorActionPreference; $ErrorActionPreference = 'Continue'   # java -version writes to stderr
    try { $text = (& java -version 2>&1 | ForEach-Object { "$_" }) -join "`n" } catch { $text = '' } finally { $ErrorActionPreference = $saved }
    return ((Get-JavaMajorFromVersionText $text) -ge 17)
}

# Per process only, never the machine environment. Prints the choice; one line and $false when no JDK exists.
# $Roots and $JavaOnPath are for the self-test. A bad JAVA_HOME is removed when only `java` on PATH is left, because the launcher would try it first and fail.
function Set-ProcessJavaHome([string[]]$Roots = (Get-JdkSearchRoots), [bool]$JavaOnPath = (Test-JavaOnPath)) {
    $chosen = Select-JdkHome $env:JAVA_HOME $Roots
    if (-not $chosen -and $JavaOnPath) {
        if ($env:JAVA_HOME) { Write-Host "JDK: JAVA_HOME is unusable ($($env:JAVA_HOME)); using java on PATH for this run only."; $env:JAVA_HOME = $null } else { Write-Host 'JDK: JAVA_HOME is not set; using java on PATH.' }
        return $true
    }
    if (-not $chosen) { Write-Host 'JDK not found: JAVA_HOME is missing or points at a removed or too old (below 17) JDK, no Java 17 or newer is on PATH and no JDK is installed under ~/.jdks, Program Files (Eclipse Adoptium, Microsoft, Java, Amazon Corretto, Zulu) or Android Studio.'; return $false }
    if ($chosen -eq $env:JAVA_HOME) { Write-Host "JDK: JAVA_HOME is valid ($chosen)."; return $true }
    if ($chosen -eq "$($env:JAVA_HOME)".Trim().Trim('"').Trim()) { $env:JAVA_HOME = $chosen; return $true }
    Write-Host "JDK: JAVA_HOME is $(if ($env:JAVA_HOME) { "unusable ($($env:JAVA_HOME))" } else { 'not set' }); using $chosen for this run only."
    $env:JAVA_HOME = $chosen
    return $true
}

# Slice 769 A3: a flow that runs `setOrientation` leaves the emulator's auto-rotate and fixed rotation changed for the next flow (the phone runner already puts them back, Slice 753/755).
# The two system settings every flow's orientation change writes.
$script:RotationSettingKeys = @('user_rotation', 'accelerometer_rotation')   # the fixed rotation goes back first, then auto-rotate (as rotate.ps1 does for portrait), so the screen never swings in between

# What `settings get system <key>` printed, as the value to put back: the digits, 'null' (the key was never set: a restore deletes it) or $null (unreadable, so nothing is ever touched). Pure.
function ConvertTo-RotationReading([string]$Output) {
    $text = "$Output".Trim()
    if ($text -ceq 'null') { return 'null' }
    if ($text -match '^-?\d+$') { return $text }
    return $null
}

# The adb argument lists (after `-s <serial>`) that bring the rotation settings from $After back to $Before; both are key -> reading as ConvertTo-RotationReading gives it.
# A key whose before-reading is unreadable, or that is unchanged, gets no command. Pure.
function Get-RotationRestoreArguments($Before, $After) {
    foreach ($key in $script:RotationSettingKeys) {
        if (-not $Before.ContainsKey($key) -or $null -eq $Before[$key]) { continue }
        if ($After.ContainsKey($key) -and $After[$key] -ceq $Before[$key]) { continue }
        if ($Before[$key] -ceq 'null') { Write-Output -NoEnumerate @('shell', 'settings', 'delete', 'system', $key) }
        else { Write-Output -NoEnumerate @('shell', 'settings', 'put', 'system', $key, $Before[$key]) }
    }
}
