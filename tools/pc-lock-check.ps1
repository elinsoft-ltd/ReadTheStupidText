# Slice 713: the VM, lease, emulator, activity and recording locks ask the PC lock first. Dot-sourced, not run (Windows PowerShell 5.1 and pwsh).
# The PC lock (~/.claude/skills/pc-lock/pc-lock.mjs) gives one step of one session the whole PC. While it is pending or locked for someone else, nothing
# heavy starts here; whoever is already inside (a device lease, a registered activity or the VM lock) finishes. No script or no node (CI, a cloud session)
# means no lock. Ask BEFORE taking a mutex or a lock file: waiting here while holding one would block the holder of the PC lock.
$script:PcLockScript = if ($env:RTST_PC_LOCK_SCRIPT) { $env:RTST_PC_LOCK_SCRIPT } else { Join-Path $HOME '.claude\skills\pc-lock\pc-lock.mjs' }
$script:PcLockPollSeconds = 15
$script:PcLockCallSeconds = 60       # a status, check or release call that hangs is given up after this
$script:PcLockMinRequestSeconds = 10 # a request gets at least this long, also when the caller's deadline has passed
$script:PcLockDroppedCode = 75
$script:PcLockStepPrefix = 'tools: '

# A self-test (test-*.ps1) and the processes it starts never ask this PC's real lock; test-pc-lock-check.ps1 clears the variable and uses a fake script.
# The variable reads "<pid>:<unix seconds it ends>": a self-test run in-process in a terminal leaves it behind, and the end time stops it from silencing the lock of every
# process that terminal starts later (Slice 750 part B). A self-test lasts minutes; its own children, started meanwhile, still skip the lock.
$script:PcLockOffSeconds = 600
function Get-PcLockOffValue { return ('{0}:{1}' -f $PID, ([DateTimeOffset]::UtcNow.ToUnixTimeSeconds() + $script:PcLockOffSeconds)) }
function Test-PcLockOff {
    $match = [regex]::Match("$env:RTST_PC_LOCK_OFF", '^(\d+):(\d+)$')
    return ($match.Success -and [int64]$match.Groups[2].Value -gt [DateTimeOffset]::UtcNow.ToUnixTimeSeconds())
}
if (@(Get-PSCallStack | Where-Object { $_.ScriptName -and (Split-Path $_.ScriptName -Leaf) -like 'test-*.ps1' }).Count -gt 0) { $env:RTST_PC_LOCK_OFF = Get-PcLockOffValue }
elseif ("$env:RTST_PC_LOCK_OFF" -like "$PID`:*") { $env:RTST_PC_LOCK_OFF = $null }   # left behind by a self-test run in this same shell

# The node to run pc-lock.mjs with, or $null when there is no PC lock here.
function Get-PcLockNode {
    if ((Test-PcLockOff) -or -not (Test-Path -LiteralPath $script:PcLockScript)) { return $null }
    return (Get-Command node -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
}

# Runs one pc-lock.mjs command; its progress (stderr) shows. Returns Code ($null when it was stopped at $Seconds) and Out.
function Invoke-PcLockScript([string]$Node, [string[]]$Arguments, [double]$Seconds = $script:PcLockCallSeconds) {
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = $Node
    $info.Arguments = (@($script:PcLockScript) + $Arguments | ForEach-Object { '"{0}"' -f ($_ -replace '"', '') }) -join ' '
    $info.UseShellExecute = $false
    $info.RedirectStandardOutput = $true
    $process = [System.Diagnostics.Process]::Start($info)
    try {
        $out = $process.StandardOutput.ReadToEndAsync()
        $ended = $process.WaitForExit([int]($Seconds * 1000))
        if (-not $ended) { $process.Kill() }
        $process.WaitForExit()
        return [pscustomobject]@{ Code = $(if ($ended) { $process.ExitCode } else { $null }); Out = $out.Result }
    } finally {
        if (-not $process.HasExited) { $process.Kill() }   # Ctrl+C during the wait
        $process.Dispose()
    }
}

# The state `status` prints; $null (with a warning) when it cannot be read.
function Read-PcLockStatus([string]$Node) {
    try {
        $answer = Invoke-PcLockScript $Node @('status')
        $status = $answer.Out | ConvertFrom-Json -ErrorAction Stop
        if ($answer.Code -eq 0 -and $status.state) { return $status }
        $problem = "exit $($answer.Code), printed '$("$($answer.Out)".Trim())'"
    } catch { $problem = $_.Exception.Message }
    Write-Warning "The PC lock could not be read ($problem): going on without it."
    return $null
}

# This process runs under the lock when PC_LOCK_TOKEN is the lock's own token (the rule of .github/scripts/test-map.mjs; `status` never prints the token).
function Test-PcLockToken {
    if (-not $env:PC_LOCK_TOKEN) { return $false }
    $temp = @($env:TEMP, $env:TMP, [IO.Path]::GetTempPath() | Where-Object { $_ })[0]
    $file = if ($env:PC_LOCK_FILE) { $env:PC_LOCK_FILE } else { Join-Path $temp 'pc-lock.json' }
    try { return ((Get-Content -LiteralPath $file -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop).token -ceq $env:PC_LOCK_TOKEN) } catch { return $false }
}

function Test-PcLockSession($Status) {
    return [bool]($env:CLAUDE_CODE_SESSION_ID -and $Status.session -ceq $env:CLAUDE_CODE_SESSION_ID)
}

function Test-PcLockToolsStep($Status) { return "$($Status.step)" -like "$($script:PcLockStepPrefix)*" }

# The parent process id of $ProcessId, or 0; replaced by tests through $script:PcLockParentProbe.
function Get-PcLockParentId([int]$ProcessId) {
    if ($script:PcLockParentProbe) { return [int](& $script:PcLockParentProbe $ProcessId) }
    try {
        if ([Environment]::OSVersion.Platform -eq 'Win32NT') { return [int](Get-CimInstance Win32_Process -Filter "ProcessId=$ProcessId" -Property ParentProcessId -OperationTimeoutSec 10 -ErrorAction Stop).ParentProcessId }
        return [int]((Get-Content -LiteralPath "/proc/$ProcessId/stat" -Raw -ErrorAction Stop) -replace '^.*\)\s+\S+\s+(\d+).*$', '$1')
    } catch { return 0 }   # no-fallback: an unreadable parent ends the walk, so the process is not an ancestor
}

# True when $Candidate is this process or one of its ancestors (the holder of a lock this process runs under).
function Test-PcLockAncestor([int]$Candidate) {
    $id = $PID
    for ($depth = 0; $depth -lt 32 -and $id -gt 0; $depth++) {
        if ($id -eq $Candidate) { return $true }
        $id = Get-PcLockParentId $id
    }
    return $false
}

function Format-PcLockTime($Value) {
    try {
        $at = if ($Value -is [datetime]) { $Value } else { [datetime]::Parse($Value, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::RoundtripKind) }
        return $at.ToLocalTime().ToString('HH:mm')
    } catch { return "$Value" }
}

# Who has the PC lock and the latest time it ends, or $null when nothing has to wait (free, held by this session, unreadable, or no lock here).
function Get-PcLockHold {
    $node = Get-PcLockNode
    if (-not $node) { return $null }
    $status = Read-PcLockStatus $node
    # The session's own lock passes, except one a tools script took ('tools: ...', Request-PcLock): a sibling process of the session (another agent) is not inside it. Its holder and children carry the token.
    if (-not $status -or $status.state -eq 'free' -or (Test-PcLockToken) -or ((Test-PcLockSession $status) -and -not (Test-PcLockToolsStep $status))) { return $null }
    $null = Invoke-PcLockScript $node @('check')   # `status` still shows a holder that died; this frees its lock
    $status = Read-PcLockStatus $node
    if (-not $status -or $status.state -eq 'free') { return $null }
    return "the PC lock is $($status.state) for slice $($status.slice), $($status.step) (pid $($status.pid), session $($status.session)), free at the latest at $(Format-PcLockTime $status.freeBy)"
}

# ---- Already inside: a process that holds a lease, a registered activity or the VM lock, and what it starts, is never made to wait (it would block the
# holder of the PC lock, who waits for it). The list lives in an environment variable, so scripts called with & and child processes see it.
function Get-PcLockInside { return @("$env:RTST_PC_LOCK_INSIDE" -split ';' | Where-Object { $_ }) }

# A mark counts while its process lives and what it stood for is still there: a lease file that is still live (and, for an emulator lease, still this process's),
# an activity file still registered. A long-lived shell that took a lease in-process and then lost or released it elsewhere is no longer inside (Slice 750 part B).
function Test-PcLockMarkerValid([string]$Mark) {
    $at = $Mark.LastIndexOf('@')
    if ($at -lt 1) { return $false }
    $key = $Mark.Substring(0, $at)
    $markPid = 0
    if (-not [int]::TryParse($Mark.Substring($at + 1), [ref]$markPid) -or -not (Get-Process -Id $markPid -ErrorAction SilentlyContinue)) { return $false }
    if ($key -match '^lease-(phone|emulator)-(.+)$' -and (Get-Command Read-Lease -ErrorAction SilentlyContinue)) {
        $lease = Read-Lease $Matches[2] 0 $Matches[1]
        return [bool]($lease -and (-not $lease.OwnerPid -or $lease.OwnerPid -eq $markPid))
    }
    if ($key -like '*.json' -and $script:ActivityDir) { return (Test-Path -LiteralPath (Join-Path $script:ActivityDir $key)) }
    return $true
}

function Test-PcLockInside {
    return @(Get-PcLockInside | Where-Object { Test-PcLockMarkerValid $_ }).Count -gt 0
}

function Remove-PcLockInside([string]$Key) {
    $env:RTST_PC_LOCK_INSIDE = @(Get-PcLockInside | Where-Object { $_ -notlike "$Key@*" }) -join ';'
}

function Add-PcLockInside([string]$Key) {
    Remove-PcLockInside $Key
    $env:RTST_PC_LOCK_INSIDE = @(@(Get-PcLockInside) + "$Key@$PID") -join ';'
}

# Returns at once when the PC lock is free, held by this session, not there, or this process is already inside; else waits, saying for whom and until when.
function Wait-PcLockFree([string]$What) {
    $null = Wait-PcLockFreeUntil $What ([datetime]::MinValue)
}

# The same wait for a caller with a time limit of its own (Slice 750 part B). Returns $true when nothing holds the lock (now or after the wait), $false when
# $Deadline passed while someone still held it: the caller then does not start its work, and $script:PcLockLastHold says who held it. [datetime]::MinValue: no deadline.
$script:PcLockLastHold = $null
function Wait-PcLockFreeUntil([string]$What, [datetime]$Deadline) {
    $script:PcLockLastHold = $null
    if (Test-PcLockInside) { return $true }
    while ($hold = Get-PcLockHold) {
        if ($Deadline -ne [datetime]::MinValue -and (Get-Date) -ge $Deadline) { $script:PcLockLastHold = $hold; return $false }
        Write-Host "PC LOCK: $What waits: $hold."
        $pause = $script:PcLockPollSeconds
        if ($Deadline -ne [datetime]::MinValue) { $pause = [math]::Max(0.2, [math]::Min($pause, ($Deadline - (Get-Date)).TotalSeconds)) }   # the last sleep ends at the deadline
        if ($global:RtstRunBudget) { Start-BudgetSleep $pause "$What waited for the PC lock" } else { Start-Sleep -Milliseconds ([int]($pause * 1000)) }   # run-flows.ps1 -Budget
    }
    return $true
}

# ---- Taking it, for a step that needs the whole PC.
# Waits for the lock until $Deadline and sets PC_LOCK_TOKEN for the processes this one starts. Returns a handle for Release-PcLock, or $null when there is no
# PC lock here. Under a lock this session already has nothing is asked and the handle releases nothing. Throws when the lock was not given.
function Request-PcLock([string]$Step, [datetime]$Deadline) {
    $node = Get-PcLockNode
    if (-not $node) { return $null }
    if (Test-PcLockToken) { return [pscustomobject]@{ Token = $null; Previous = $null } }
    # The session's own step is used as it is only when it is locked (a pending one does not hold the PC yet) and its holder is this process or one above it, so this
    # process never waits on its own lock. A tools lock, or a step of another agent of the session (another holder), is asked for here and waited for (Slice 750 part B).
    $status = Read-PcLockStatus $node
    if ($status -and $status.state -eq 'locked' -and (Test-PcLockSession $status) -and -not (Test-PcLockToolsStep $status) -and (Test-PcLockAncestor ([int]$status.pid))) { return [pscustomobject]@{ Token = $null; Previous = $null } }
    $seconds = [math]::Max($script:PcLockMinRequestSeconds, ($Deadline - (Get-Date)).TotalSeconds)
    $slice = Split-Path (Split-Path $PSScriptRoot -Parent) -Leaf   # the worktree's name
    $answer = Invoke-PcLockScript $node @('request', '--holder-pid', "$PID", '--slice', $slice, '--step', "$($script:PcLockStepPrefix)$Step") $seconds
    $lock = try { $answer.Out | ConvertFrom-Json -ErrorAction Stop } catch { $null }
    if ($lock.token) {
        $handle = [pscustomobject]@{ Token = $lock.token; Previous = $env:PC_LOCK_TOKEN }
        $env:PC_LOCK_TOKEN = $lock.token
        return $handle
    }
    if ($null -eq $answer.Code) {
        $null = Invoke-PcLockScript $node @('check')   # frees the request of the process stopped here
        throw "The PC lock was not free in time for $Step."
    }
    if ($answer.Code -eq $script:PcLockDroppedCode) { throw "The PC lock request for $Step was dropped (others were still busy): not started." }
    throw "The PC lock request for $Step failed (exit $($answer.Code)): not started."
}

# Puts PC_LOCK_TOKEN back and releases the lock this handle took. Never throws.
function Release-PcLock($Handle) {
    if (-not $Handle -or -not $Handle.Token) { return }
    $token = $Handle.Token
    $Handle.Token = $null   # a second release does nothing
    $env:PC_LOCK_TOKEN = $Handle.Previous
    try {
        $code = (Invoke-PcLockScript (Get-PcLockNode) @('release', '--token', $token)).Code
        if ($code -ne 0) { Write-Warning "The PC lock was not released (exit $code): it frees itself when this process ends." }
    } catch { Write-Warning "The PC lock was not released: $($_.Exception.Message)" }
}
