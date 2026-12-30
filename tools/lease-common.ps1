# Shared lease helpers for every device the test tooling uses (Slice 206 for the phone, Slice 207 for the emulator). Dot-sourced, not run.
# A lease is a file <worktrees>\.<phone|emulator>\lease-<key>.json holding owner, taken and expires (unix seconds, so ConvertFrom-Json in 5.1 and 7
# read the same numbers). The key is the phone's own `getprop ro.serialno`, or the emulator's adb serial (emulator-5554). An expired lease is free; a
# corrupt or unreadable one is held (see Read-Lease). Read-modify-write runs under a named mutex, so two sessions cannot both take it.
# The emulator kind also stores the owner's process id and start time: a lease whose owner process is gone is free (a crashed run never blocks the next).
. (Join-Path $PSScriptRoot 'emulator\activity.ps1')
$script:LeaseDir = Join-Path (Get-WorktreesRoot) '.phone'
$script:EmulatorLeaseDir = Join-Path (Get-WorktreesRoot) '.emulator'
$script:LeaseKinds = @{
    phone    = @{ Mutex = 'rtst-phone-lease-'; TracksProcess = $false }
    emulator = @{ Mutex = 'rtst-emulator-lease-'; TracksProcess = $true }
}
$script:DefaultLeaseMinutes = 120
$script:MaxLeaseMinutes = 1440
$script:LeaseLockSeconds = 10
$script:LeaseReadAttempts = 3
$script:UnreadableLeaseOwner = '(lease file unreadable)'
$script:CorruptLeaseOwner = '(lease file corrupt: remove it by hand)'
$script:RenewBelowMinutes = 15

# The one process-alive check for the phone and emulator tooling (Slice 315, review finding 3); a pid of 0 or less is never alive.
function Test-ProcessAlive([int]$ProcessId) {
    if ($ProcessId -le 0) { return $false }
    return [bool](Get-Process -Id $ProcessId -ErrorAction SilentlyContinue)
}

function Get-UnixNow { return [DateTimeOffset]::UtcNow.ToUnixTimeSeconds() }

function Get-LeaseDir([string]$Kind) {
    if (-not $script:LeaseKinds.ContainsKey($Kind)) { throw "Unknown lease kind '$Kind'." }
    if ($Kind -eq 'emulator') { return $script:EmulatorLeaseDir }
    return $script:LeaseDir
}

function Get-LeasePath([string]$Key, [string]$Kind = 'phone') {
    return Join-Path (Get-LeaseDir $Kind) ('lease-{0}.json' -f ($Key -replace '[^\w.-]', '_'))
}

# Runs $LockedBody holding the machine-wide mutex for this device; an abandoned mutex (its holder died) is taken over.
function Invoke-WithLeaseLock([string]$Key, [scriptblock]$LockedBody, [string]$Kind = 'phone') {
    $mutex = New-Object Threading.Mutex($false, ('Global\' + $script:LeaseKinds[$Kind].Mutex + ($Key -replace '[^\w.-]', '_')))
    $got = $false
    try {
        try { $got = $mutex.WaitOne($script:LeaseLockSeconds * 1000) } catch [Threading.AbandonedMutexException] { $got = $true }
        if (-not $got) { throw "Another session has held the $Kind lease lock for more than $($script:LeaseLockSeconds) s." }
        & $LockedBody
    } finally {
        if ($got) { $mutex.ReleaseMutex() }
        $mutex.Dispose()
    }
}

# The live lease, or $null when there is none, it expired, or (emulator kind) its owner process no longer runs. A file that cannot be read after
# retries, or whose JSON is corrupt, is a held lease (fail closed): a corrupt one is held until its file is older than the longest lease allowed
# (MaxLeaseMinutes), or until someone removes it by hand.
function Read-Lease([string]$Key, [int64]$Now = 0, [string]$Kind = 'phone') {
    if ($Now -le 0) { $Now = Get-UnixNow }
    $path = Get-LeasePath $Key $Kind
    if (-not (Test-Path $path)) { return $null }
    $text = $null
    for ($try = 1; $try -le $script:LeaseReadAttempts -and $null -eq $text; $try++) {
        try { $text = [IO.File]::ReadAllText($path) } catch [IO.IOException] { Start-Sleep -Milliseconds 100 } catch [UnauthorizedAccessException] { Start-Sleep -Milliseconds 100 }
    }
    if ($null -eq $text) { return [pscustomobject]@{ Owner = $script:UnreadableLeaseOwner; Taken = $Now; Expires = $Now + 60; OwnerPid = 0 } }
    try { $lease = $text | ConvertFrom-Json -ErrorAction Stop } catch { return Resolve-CorruptLease $path $Now }
    if (-not $lease.owner -or [int64]$lease.expires -le $Now) { return $null }
    if ($lease.pid -and -not (Test-ActivityProcessAlive $lease)) { return $null }
    return [pscustomobject]@{ Owner = "$($lease.owner)"; Taken = [int64]$lease.taken; Expires = [int64]$lease.expires; OwnerPid = [int]$lease.pid }
}

function Resolve-CorruptLease([string]$Path, [int64]$Now) {
    $written = [DateTimeOffset]::new((Get-Item $Path).LastWriteTimeUtc).ToUnixTimeSeconds()
    $until = $written + ($script:MaxLeaseMinutes * 60)
    if ($until -le $Now) { return $null }
    return [pscustomobject]@{ Owner = $script:CorruptLeaseOwner; Taken = $written; Expires = $until; OwnerPid = 0 }
}

# Temp file, then rename, so a reader never sees half of it. Callers hold the lease lock.
function Write-Lease([string]$Key, [string]$Owner, [int]$Minutes, [int64]$Now = 0, [string]$Kind = 'phone') {
    if ($Now -le 0) { $Now = Get-UnixNow }
    $null = New-Item -ItemType Directory -Force (Get-LeaseDir $Kind)
    $path = Get-LeasePath $Key $Kind
    $temp = "$path.$PID.tmp"
    $record = @{ owner = $Owner; taken = $Now; expires = $Now + ($Minutes * 60) }
    if ($script:LeaseKinds[$Kind].TracksProcess) {
        $record.pid = $PID
        $record.procStart = (Get-Process -Id $PID).StartTime.ToFileTimeUtc()
    }
    $record | ConvertTo-Json | Set-Content $temp
    Move-Item $temp $path -Force
}

# "3 h 10 min" / "12 min" for an age or a wait in seconds.
function Format-LeaseSpan([int64]$Seconds) {
    $minutes = [math]::Max([int64]0, [int64][math]::Floor($Seconds / 60))
    if ($minutes -lt 60) { return "$minutes min" }
    return ('{0} h {1} min' -f [math]::Floor($minutes / 60), ($minutes % 60))
}

# A corrupt lease (Read-Lease fail-closed record) says how old its file is and when it frees by itself: Taken is the file's write time, Expires that plus the longest lease (Slice 216).
function Format-CorruptLeaseHolder($Lease, [int64]$Now, [string]$Kind = 'phone') {
    $frees = [DateTimeOffset]::FromUnixTimeSeconds($Lease.Expires).LocalDateTime.ToString('HH:mm')
    $remedy = if ($Kind -eq 'phone') { 'lease.ps1 -Clear -Corrupt removes it now' } else { "delete the lease-*.json that does not parse in $(Get-LeaseDir $Kind) by hand" }
    return "a corrupt lease file (written $(Format-LeaseSpan ($Now - $Lease.Taken)) ago, frees itself at $frees; $remedy)"
}

function Format-LeaseHolder($Lease, [int64]$Now = 0, [string]$Kind = 'phone') {
    if ($Lease.Owner -ceq $script:CorruptLeaseOwner) {
        if ($Now -le 0) { $Now = Get-UnixNow }
        return (Format-CorruptLeaseHolder $Lease $Now $Kind)
    }
    $until = [DateTimeOffset]::FromUnixTimeSeconds($Lease.Expires).LocalDateTime.ToString('HH:mm')
    return "'$($Lease.Owner)' (until $until)"
}

# True when $Held (a live lease) blocks $Owner: another owner, or (emulator kind) the same owner name held by another running process.
function Test-LeaseBlocks($Held, [string]$Owner, [string]$Kind) {
    if (-not $Held) { return $false }
    if ($Held.Owner -ne $Owner) { return $true }
    return [bool]($script:LeaseKinds[$Kind].TracksProcess -and $Held.OwnerPid -and $Held.OwnerPid -ne $PID)
}

# $true and the lease is written (or renewed by the same owner); $false when another owner holds it. Read, decision and write are one guarded step,
# and an expired lease is replaced under the same guard. A free device is asked of the PC lock first, before that guard (Slice 713); renewing a held lease is not.
# A caller with a time limit passes $Deadline: when it passes while the PC lock is held, nothing is taken and $false comes back with $script:PcLockLastHold set (Slice 750 part B).
function Request-Lease([string]$Key, [string]$Owner, [int]$Minutes, [int64]$Now = 0, [string]$Kind = 'phone', [datetime]$Deadline = [datetime]::MinValue) {
    if ($Minutes -lt 1 -or $Minutes -gt $script:MaxLeaseMinutes) { throw "Lease minutes must be 1 to $($script:MaxLeaseMinutes) (got $Minutes)." }
    $script:PcLockLastHold = $null
    if (-not (Read-Lease $Key $Now $Kind) -and -not (Wait-PcLockFreeUntil "the $Kind lease for $Key" $Deadline)) { return $false }
    $taken = Invoke-WithLeaseLock $Key {
        $held = Read-Lease $Key $Now $Kind
        if (Test-LeaseBlocks $held $Owner $Kind) { return $false }
        Write-Lease $Key $Owner $Minutes $Now $Kind
        return $true
    } $Kind
    if ($taken) { Add-PcLockInside "lease-$Kind-$Key" }
    if ($taken -and $Kind -eq 'emulator') { Set-EmulatorLastUsed $Key }
    return $taken
}

function Remove-Lease([string]$Key, [string]$Owner, [int64]$Now = 0, [string]$Kind = 'phone') {
    return (Invoke-WithLeaseLock $Key {
        $held = Read-Lease $Key $Now $Kind
        if ($held -and $held.Owner -ne $Owner) { return $false }
        Remove-Item (Get-LeasePath $Key $Kind) -Force -ErrorAction SilentlyContinue
        Remove-PcLockInside "lease-$Kind-$Key"
        if ($Kind -eq 'emulator') { Set-EmulatorLastUsed $Key }
        return $true
    } $Kind)
}

# True when the caller's own lease has less than RenewBelowMinutes left.
function Test-LeaseNeedsRenewal($Lease, [string]$Owner, [int64]$Now) {
    return [bool]($Lease -and $Lease.Owner -ceq $Owner -and ($Lease.Expires - $Now) -lt ($script:RenewBelowMinutes * 60))
}

# 'Renewed' when $Owner holds a live lease (its expiry moves to $Minutes from now), 'NotHeld' when nobody does, 'Other' when someone else does.
function Update-Lease([string]$Key, [string]$Owner, [int]$Minutes, [int64]$Now = 0, [string]$Kind = 'phone') {
    if ($Now -le 0) { $Now = Get-UnixNow }
    return (Invoke-WithLeaseLock $Key {
        $held = Read-Lease $Key $Now $Kind
        if (-not $held) { return 'NotHeld' }
        if ($held.Owner -cne $Owner -or (Test-LeaseBlocks $held $Owner $Kind)) { return 'Other' }  # same name, another running process (emulator kind) is someone else
        Write-Lease $Key $Owner $Minutes $Now $Kind
        if ($Kind -eq 'emulator') { Set-EmulatorLastUsed $Key }
        return 'Renewed'
    } $Kind)
}

# ---- Waiting for a device (Slice 207). Used by run-flows.ps1 and audio-timing.ps1 -Emulator.
$script:ExitLeaseHeld = 4
$script:EmulatorLeaseMinutes = 30
$script:LeaseNoticeSeconds = 60
$script:DeviceOwnerVariable = 'RTST_DEVICE_OWNER'

# The owner name this session uses on a device: RTST_DEVICE_OWNER, else the phone owner RTST_PHONE_OWNER, else "<Default>-<pid>".
function Get-DeviceLeaseOwner([string]$Default) {
    foreach ($name in $script:DeviceOwnerVariable, 'RTST_PHONE_OWNER') {
        $value = [Environment]::GetEnvironmentVariable($name)
        if ($value) { return $value }
    }
    return "$Default-$PID"
}

# $true when $Owner still holds the lease after renewing it (also when it lapsed with nobody else taking it: it is taken again); $false when another
# owner has it, which means this run no longer has the device to itself and must stop.
function Confirm-DeviceLease([string]$Key, [string]$Owner, [int]$Minutes, [string]$Kind) {
    $state = Update-Lease $Key $Owner $Minutes 0 $Kind
    if ($state -eq 'Renewed') { return $true }
    if ($state -eq 'NotHeld') { return [bool](Request-Lease $Key $Owner $Minutes 0 $Kind) }
    return $false
}

# Takes the lease, waiting up to $WaitMinutes while another owner holds it (says "LEASE waiting on <holder>" once a minute).
# Returns $null once taken, else the holder's text when the wait ran out.
function Wait-ForLease([string]$Key, [string]$Owner, [int]$Minutes, [double]$WaitMinutes, [string]$Kind, [int]$PollSeconds = 5) {
    $deadline = (Get-Date).AddMinutes($WaitMinutes)
    $nextNotice = Get-Date
    while ($true) {
        if (Request-Lease $Key $Owner $Minutes 0 $Kind $deadline) { return $null }
        if ($script:PcLockLastHold) { return $script:PcLockLastHold }   # the deadline passed while the PC lock was held: the wait is over, the device is not taken
        $held = Read-Lease $Key 0 $Kind
        if (-not $held) { if ((Get-Date) -ge $deadline) { return '(lease unreadable)' }; Start-Sleep -Milliseconds 200; continue }  # released between the request and the read: try again shortly
        $holder = Format-LeaseHolder $held 0 $Kind
        if ((Get-Date) -ge $deadline) { return $holder }
        if ((Get-Date) -ge $nextNotice) { Write-Host "LEASE waiting on $holder"; $nextNotice = (Get-Date).AddSeconds($script:LeaseNoticeSeconds) }
        Start-Sleep -Seconds $PollSeconds
    }
}

# Slice 752: pure; what `dumpsys package <pkg>` says about the installed build ("versionCode=N lastUpdateTime=T"); '' when the package is not installed.
# Shared by the phone lease record and the emulator install record.
function Get-InstalledBuildIdentity([string]$PackageDump) {
    $code = [regex]::Match("$PackageDump", 'versionCode=(\d+)')
    $update = [regex]::Match("$PackageDump", 'lastUpdateTime=([^\r\n]+)')
    if (-not $code.Success -and -not $update.Success) { return '' }
    $codeText = if ($code.Success) { $code.Groups[1].Value } else { '?' }
    $updateText = if ($update.Success) { ($update.Groups[1].Value.Trim() -replace '\s+', '_') } else { '?' }
    return "versionCode=$codeText lastUpdateTime=$updateText"
}

# ---- Last use and process identity of an emulator, and whether an idle one is stopped (Slice 760 item 11). ----
# One stamp file per emulator serial, beside the state file; its write time is the last use. Idle = now minus that time; no stamp = not idle.
function Get-EmulatorStampDir {
    if ($env:RTST_EMULATOR_STATE_DIR) { return $env:RTST_EMULATOR_STATE_DIR }   # the self-test seam common.ps1 keeps the state files in
    return $script:EmulatorLeaseDir
}

function Get-EmulatorLastUsedFile([string]$Serial) {
    return Join-Path (Get-EmulatorStampDir) ('last-used-{0}.stamp' -f ($Serial -replace '[^\w.-]', '_'))
}

# Marks the emulator as used now (a phone serial is ignored). Never fails the caller.
function Set-EmulatorLastUsed([string]$Serial) {
    if ($Serial -notlike 'emulator-*') { return }
    try {
        $null = New-Item -ItemType Directory -Force (Get-EmulatorStampDir) -ErrorAction Stop
        Set-Content (Get-EmulatorLastUsedFile $Serial) ([datetime]::UtcNow.ToString('o')) -ErrorAction Stop
    } catch { Write-Warning "The last-used stamp of $Serial was not written: $($_.Exception.Message)" }
}

# Minutes since the last use, or $null when there is no stamp.
function Get-EmulatorIdleMinutes([string]$Serial) {
    $file = Get-EmulatorLastUsedFile $Serial
    if (-not (Test-Path $file)) { return $null }
    return ([datetime]::UtcNow - (Get-Item $file).LastWriteTimeUtc).TotalMinutes
}

# A process's start time as a number (the form lease and activity files keep); 0 when there is no process or the time cannot be read.
function Get-ProcessStartStamp($Process) {
    if (-not $Process) { return [int64]0 }
    try { return [int64]$Process.StartTime.ToFileTimeUtc() } catch { return [int64]0 }
}

# Pure: what the process now under a recorded pid is. 'same', 'gone', 'reused' (another start time) or 'unknown' (no start time recorded, as in an older state file, or none readable).
function Get-RecordedProcessMatch($RecordedStart, [bool]$Alive, [int64]$ActualStart) {
    if (-not $RecordedStart) { return 'unknown' }
    if (-not $Alive) { return 'gone' }
    if (-not $ActualStart) { return 'unknown' }
    if ([int64]$RecordedStart -ne $ActualStart) { return 'reused' }
    return 'same'
}

# The process of a state file, or $null when its pid is not running or is another process now. A state file without a start time keeps the pid as the only proof.
function Get-RecordedProcess($State) {
    $process = Get-Process -Id $State.pid -ErrorAction SilentlyContinue
    if (-not $process) { return $null }
    if ($State.procStart -and [int64]$State.procStart -ne (Get-ProcessStartStamp $process)) { return $null }
    return $process
}

# Pure: the port's owner is the recorded process, or its own child (qemu under emulator.exe). A child cannot be older than its parent, so an older one only carries a reused parent id.
function Test-PortOwnedByRecorded([int]$OwnerPid, [int]$OwnerParentPid, [int64]$OwnerStart, [int]$RecordedPid, [int64]$RecordedStart) {
    if ($OwnerPid -le 0) { return $false }
    if ($OwnerPid -eq $RecordedPid) { return $true }
    return ($OwnerParentPid -eq $RecordedPid -and $OwnerStart -ge $RecordedStart)
}

# True when the state file's process still runs and it, or its child, is $OwnerPid (the process that listens on the emulator's port).
function Test-RecordedEmulator($State, [int]$OwnerPid) {
    if ($OwnerPid -le 0 -or -not (Get-RecordedProcess $State)) { return $false }
    $parent = (Get-CimInstance Win32_Process -Filter "ProcessId=$OwnerPid" -ErrorAction SilentlyContinue).ParentProcessId
    $ownerStart = Get-ProcessStartStamp (Get-Process -Id $OwnerPid -ErrorAction SilentlyContinue)
    return (Test-PortOwnedByRecorded $OwnerPid ([int]$parent) $ownerStart ([int]$State.pid) ([int64]$State.procStart))
}

# Pure. Whether an idle emulator is stopped: only one start-warm.ps1 started (never one it adopted from a person), whose recorded process is still that one and owns the port, that nothing
# uses (no live lease, no flows run) and whose last use is at least $MinIdleMinutes old. The first reason that applies is returned: 'stop' or 'keep-<reason>'.
function Get-IdleEmulatorVerdict([string]$StartedBy, [string]$ProcessMatch, [bool]$OwnsPort, [bool]$LeaseHeld, [bool]$FlowsActive, $IdleMinutes, [double]$MinIdleMinutes) {
    if ($StartedBy -ne 'start-warm') { return 'keep-not-started-by-tools' }
    if ($ProcessMatch -eq 'gone') { return 'keep-not-running' }
    if ($ProcessMatch -eq 'reused') { return 'keep-pid-reused' }
    if ($ProcessMatch -ne 'same') { return 'keep-no-start-time' }
    if (-not $OwnsPort) { return 'keep-port-not-owned' }
    if ($LeaseHeld) { return 'keep-leased' }
    if ($FlowsActive) { return 'keep-flows-running' }
    if ($null -eq $IdleMinutes) { return 'keep-no-last-use' }
    if ($IdleMinutes -lt $MinIdleMinutes) { return 'keep-not-idle-long-enough' }
    return 'stop'
}

# ---- Raw adb writes (Slice 760 item 12). ----
# Adb joins the arguments after `shell` with spaces and the device shell splits that text again, so the check reads the joined text the way that shell does: quotes, commands, redirects.
$script:ShellTokenPattern = @'
'[^']*'|"(?:\\.|[^"\\])*"|\\\r?\n|\\.|\d*>&(?:\d+|-)|\d*>&|&>>?|\d*>>?\|?|<<<?|\$\(\([^)]*\)\)|\$\(|&&|\|\||\s*\n\s*|[;&|()`]|[ \t\r]+|[^\s'"\\;&|()<>`$]+|.
'@
$script:DoubleQuoteSubstitutionPattern = @'
(?<!\\)\$\((?<body>(?>[^()]+|\((?<depth>)|\)(?<-depth>))*(?(depth)(?!)))\)|(?<!\\)`(?<body>[^`]*)`
'@
# Words that may stand before the command name; assignments, options and durations (`timeout 5`) are skipped as well.
$script:ShellPrefixWords = 'if', 'then', 'else', 'elif', 'do', 'while', 'until', '!', '{', '}', '{}', 'nohup', 'exec', 'command', 'time', 'setsid', 'env', 'nice', 'timeout', 'toybox', 'busybox'
$script:ShellWriteCommands = 'input', 'monkey', 'svc', 'rm', 'rmdir', 'mkdir', 'mv', 'cp', 'touch', 'kill', 'pkill', 'killall', 'reboot', 'setprop', 'ln', 'chmod', 'chown', 'dd', 'truncate'
# Tools that both read and write: the subcommand decides.
$script:ShellWriteSubcommands = @{
    am            = '^(force-stop|start|start-activity|startservice|start-service|start-foreground-service|stopservice|stop-service|stop-app|broadcast|kill|kill-all|instrument|compat|crash|send-trim-memory|set-debug-app|clear-debug-app|set-inactive|set-standby-bucket)$'
    pm            = '^(clear|uninstall|install.*|disable.*|enable|grant|revoke|reset-permissions|suspend|unsuspend|hide|unhide|set-.+|trim-caches|compile|create-user|remove-user)$'
    settings      = '^(put|delete|reset)$'
    device_config = '^(put|delete|reset|set_sync_disabled_for_tests)$'
    content       = '^(insert|update|delete|call)$'
    appops        = '^(set|reset)$'
    locksettings  = '^(set-.+|clear|remove)$'
}

# The device shell's view of $Text: Commands (each a list of words, quotes removed), Outputs (redirect targets) and Nested (command substitutions inside double quotes).
function Split-ShellText([string]$Text) {
    $parsed = @{ Commands = [Collections.Generic.List[object]]::new(); Outputs = [Collections.Generic.List[string]]::new(); Nested = [Collections.Generic.List[string]]::new() }
    $state = @{ Words = [Collections.Generic.List[string]]::new(); Word = $null; Redirect = '' }
    foreach ($token in [regex]::Matches($Text, $script:ShellTokenPattern)) { Add-ShellToken $parsed $state $token.Value }
    Complete-ShellCommand $parsed $state
    return $parsed
}

function Add-ShellToken($Parsed, $State, [string]$Token) {
    if ($Token -match '^\d*>&(\d+|-)$') { Complete-ShellWord $Parsed $State }
    elseif ($Token -match '^(\d*>&|&>>?|\d*>>?\|?|<<<?)$') { Complete-ShellWord $Parsed $State; $State.Redirect = if ($Token[0] -eq '<') { 'in' } else { 'out' } }
    elseif ($Token -match '^(&&|\|\||\$\(|[;&|()`]|\s*\n\s*)$') { Complete-ShellCommand $Parsed $State }
    elseif ($Token -match '^([ \t\r]+|\\\r?\n)$') { Complete-ShellWord $Parsed $State }
    else { $State.Word = "$($State.Word)" + (Get-ShellWordPiece $Parsed $Token) }
}

# A token's own text without its quoting; notes the substitutions a double-quoted string runs.
function Get-ShellWordPiece($Parsed, [string]$Token) {
    if ($Token.Length -ge 2 -and $Token[0] -eq "'" -and $Token[-1] -eq "'") { return $Token.Substring(1, $Token.Length - 2) }
    if ($Token.Length -ge 2 -and $Token[0] -eq '"' -and $Token[-1] -eq '"') {
        $inner = $Token.Substring(1, $Token.Length - 2)
        foreach ($match in [regex]::Matches($inner, $script:DoubleQuoteSubstitutionPattern)) { $Parsed.Nested.Add($match.Groups['body'].Value) }
        return ($inner -replace '\\(["\\$`])', '$1')
    }
    if ($Token.Length -eq 2 -and $Token[0] -eq '\') { return $Token.Substring(1) }
    return $Token
}

function Complete-ShellWord($Parsed, $State) {
    if ($null -eq $State.Word) { return }
    if ($State.Redirect -eq 'out') { $Parsed.Outputs.Add($State.Word) }
    elseif ($State.Redirect -ne 'in') { $State.Words.Add($State.Word) }
    $State.Redirect = ''
    $State.Word = $null
}

function Complete-ShellCommand($Parsed, $State) {
    Complete-ShellWord $Parsed $State
    if ($State.Words.Count -gt 0) { $Parsed.Commands.Add($State.Words.ToArray()) }
    $State.Words.Clear()
    $State.Redirect = ''
}

# True when the shell text writes: a redirect to a device file, or any of its commands changes something.
function Test-ShellTextWrites([string]$Text) {
    $parsed = Split-ShellText $Text
    if (@($parsed.Outputs | Where-Object { $_ -ne '/dev/null' }).Count -gt 0) { return $true }
    foreach ($nested in $parsed.Nested) { if (Test-ShellTextWrites $nested) { return $true } }
    foreach ($words in $parsed.Commands) { if (Test-ShellCommandWrites $words) { return $true } }
    return $false
}

function Test-ShellCommandWrites([string[]]$Words) {
    $at = 0
    while ($at -lt $Words.Count -and ($Words[$at] -in $script:ShellPrefixWords -or $Words[$at] -match '^[A-Za-z_]\w*=|^-|^\d+(\.\d+)?[smhd]?$')) {
        if ($Words[$at] -eq 'command' -and $Words[$at + 1] -cin '-v', '-V') { return $false }
        $at++
    }
    if ($at -ge $Words.Count) { return $false }
    $name = ($Words[$at] -split '/')[-1]
    $rest = @($Words | Select-Object -Skip ($at + 1))
    if ($name -in $script:ShellWriteCommands) { return $true }
    if ($script:ShellWriteSubcommands.ContainsKey($name)) { return (Test-ShellSubcommandWrites $name $rest) }
    if ($name -in 'run-as', 'su', 'sh', 'bash', 'ash', 'mksh', 'xargs', 'eval') { return (Test-ShellWrapperWrites $name $rest) }
    return (Test-ShellToolWrites $name $rest)
}

# The words after the leading options (`--user 0`, `-d 1` take a value).
function Skip-ShellOptions([string[]]$Words) {
    $at = 0
    while ($at -lt $Words.Count -and $Words[$at].StartsWith('-')) { $at += $(if ($Words[$at] -in '--user', '-d', '-u') { 2 } else { 1 }) }
    return @($Words | Select-Object -Skip $at)
}

function Test-ShellSubcommandWrites([string]$Name, [string[]]$Rest) {
    $tail = @(Skip-ShellOptions $Rest)
    return [bool]($tail.Count -gt 0 -and $tail[0] -match $script:ShellWriteSubcommands[$Name])
}

# Commands that run another command (run-as, su, sh -c, xargs, eval): the inner one is tested.
function Test-ShellWrapperWrites([string]$Name, [string[]]$Rest) {
    if ($Name -eq 'eval') { return (Test-ShellTextWrites ($Rest -join ' ')) }
    if ($Name -eq 'xargs') { return (Test-ShellCommandWrites $Rest) }
    if ($Name -eq 'run-as') { return (Test-ShellCommandWrites @(Skip-ShellOptions @($Rest | Select-Object -Skip 1))) }
    $flag = 0
    while ($flag -lt $Rest.Count -and $Rest[$flag] -cnotmatch '^-[a-z]*c$') { $flag++ }
    if ($flag -lt $Rest.Count) { return (Test-ShellTextWrites "$($Rest[$flag + 1])") }
    if ($Name -eq 'su') { return (Test-ShellCommandWrites @($Rest | Where-Object { $_ -notin 'root', 'shell' })) }
    return $false
}

# Everything else: the tools whose arguments decide; any other command (cat, ls, getprop, dumpsys, logcat, uiautomator ...) reads.
function Test-ShellToolWrites([string]$Name, [string[]]$Rest) {
    switch ($Name) {
        'find' { return (Test-FindWrites $Rest) }
        'sed' { return (@($Rest -cmatch '^(-[a-zA-Z]*i|--in-place)').Count -gt 0) }
        'tar' { return ("$($Rest[0])" -cmatch '^[a-zA-Z]*x' -or @($Rest -cmatch '^(-[a-zA-Z]*x|--extract$)').Count -gt 0) }
        'tee' { return (@($Rest | Where-Object { $_ -notmatch '^-' -and $_ -ne '/dev/null' }).Count -gt 0) }
        'ime' { return ("$($Rest[0])" -notin 'list', '') }
        'wm' { return (Test-WmWrites $Rest) }
        'cmd' { return (Test-CmdWrites $Rest) }
        'dumpsys' { return (Test-DumpsysWrites $Rest) }
    }
    return $false
}

# Slice 769 B1: `dumpsys battery set|unplug|reset` and `dumpsys deviceidle force-idle|unforce|enable|disable|step` change the device (the rest of dumpsys reads). No script of this repo calls them.
function Test-DumpsysWrites([string[]]$Rest) {
    $tail = @(Skip-ShellOptions $Rest)
    if ($tail.Count -lt 2) { return $false }
    if ($tail[0] -ceq 'battery') { return [bool]($tail[1] -cin 'set', 'unplug', 'reset', 'ac', 'usb', 'wireless', 'status', 'level') }   # Slice 780: the short forms `battery ac 0` / `battery level 5` write too
    if ($tail[0] -ceq 'deviceidle') {
        if ($tail[1] -cin 'force-idle', 'unforce', 'enable', 'disable', 'step') { return $true }
        # `whitelist +pkg` / `-pkg` and `tempwhitelist <pkg>` change the lists; a bare `whitelist` or `tempwhitelist` only prints them
        if ($tail[1] -ceq 'whitelist') { return [bool]($tail.Count -ge 3 -and $tail[2] -match '^[+-]') }
        if ($tail[1] -ceq 'tempwhitelist') { return $tail.Count -ge 3 }
    }
    return $false
}

function Test-FindWrites([string[]]$Rest) {
    if ($Rest -contains '-delete') { return $true }
    for ($at = 0; $at -lt $Rest.Count; $at++) {
        if ($Rest[$at] -in '-exec', '-execdir', '-ok') { return (Test-ShellCommandWrites @($Rest | Select-Object -Skip ($at + 1))) }
    }
    return $false
}

# `wm size` and `wm density` without a value only print it.
function Test-WmWrites([string[]]$Rest) {
    $tail = @(Skip-ShellOptions $Rest)
    if ($tail.Count -eq 0 -or $tail[0] -like 'get-*') { return $false }
    return -not ($tail[0] -in 'size', 'density' -and @(Skip-ShellOptions @($tail | Select-Object -Skip 1)).Count -eq 0)
}

# `cmd <service> <subcommand>`: the service's own rules where known, else only get/list/dump-like subcommands read.
function Test-CmdWrites([string[]]$Rest) {
    $tail = @(Skip-ShellOptions $Rest)
    if ($tail.Count -eq 0) { return $false }
    $words = @(Skip-ShellOptions @($tail | Select-Object -Skip 1))
    $tool = @{ package = 'pm'; activity = 'am'; appops = 'appops'; settings = 'settings'; device_config = 'device_config' }[$tail[0]]
    if ($tool) { return (Test-ShellSubcommandWrites $tool $words) }
    if ($tail[0] -eq 'window') { return (Test-WmWrites $words) }
    if ($words.Count -eq 0 -or $words[0] -match '^(get|list|dump|query|resolve|is-|help|status$|path$)') { return $false }
    return -not ($words.Count -eq 1 -and $words[0] -in 'night', 'airplane-mode')   # without a value these two print the setting
}

# Pure. True when the adb argument list (without or with a leading `-s <serial>`) changes the device: install, push and the like, or a shell text (given as one string or split) that writes.
# Reads (dumpsys, getprop, logcat, ls, cat, screencap, `pm list`, `settings get`, a bare `wm size`, `uiautomator dump`) are free.
function Test-AdbWriteArguments([string[]]$AdbArgs) {
    $parts = @($AdbArgs | Where-Object { $null -ne $_ })
    if ($parts.Count -ge 2 -and $parts[0] -eq '-s') { $parts = @($parts | Select-Object -Skip 2) }
    if ($parts.Count -eq 0) { return $false }
    if ($parts[0] -in 'install', 'install-multiple', 'uninstall', 'push', 'sync', 'reboot', 'root', 'unroot', 'remount', 'emu') { return $true }
    if ($parts[0] -notin 'shell', 'exec-in', 'exec-out') { return $false }
    return (Test-ShellTextWrites (@($parts | Select-Object -Skip 1) -join ' '))
}

# Pure: 'allow' or 'refuse'. A write is refused only when another owner holds a live lease on the device and the caller names its own owner (RTST_DEVICE_OWNER, else RTST_PHONE_OWNER);
# a caller with no owner name cannot be told from the holder, so it is allowed (set the variable to be covered). $Held is the result of Read-Lease, or $null.
function Get-AdbWriteVerdict([string[]]$AdbArgs, $Held, [string]$Owner) {
    if (-not (Test-AdbWriteArguments $AdbArgs)) { return 'allow' }
    if (-not $Held -or -not $Owner) { return 'allow' }
    if ("$($Held.Owner)" -ceq $Owner) { return 'allow' }
    return 'refuse'
}

# Throws before a raw adb write on a device whose lease another owner holds. $Kind is 'emulator' (key = adb serial) or 'phone'.
function Assert-AdbWriteAllowed([string]$Key, [string[]]$AdbArgs, [string]$Kind = 'emulator') {
    if (-not (Test-AdbWriteArguments $AdbArgs)) { return }
    $owner = Get-DeviceLeaseOwner ''
    if ($owner -eq "-$PID") { $owner = '' }   # no owner variable set: the fallback name is no real owner
    $held = Read-Lease $Key 0 $Kind
    if ((Get-AdbWriteVerdict $AdbArgs $held $owner) -eq 'refuse') {
        throw "adb write refused: $Key is leased by $(Format-LeaseHolder $held 0 $Kind), not by '$owner'. Take the lease (or wait for it) before changing the device: adb $($AdbArgs -join ' ')"
    }
}
