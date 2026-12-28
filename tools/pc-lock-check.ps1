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
if (@(Get-PSCallStack | Where-Object { $_.ScriptName -and (Split-Path $_.ScriptName -Leaf) -like 'test-*.ps1' }).Count -gt 0) { $env:RTST_PC_LOCK_OFF = "$PID" }
elseif ($env:RTST_PC_LOCK_OFF -eq "$PID") { $env:RTST_PC_LOCK_OFF = $null }   # left behind by a self-test run in this same shell

# The node to run pc-lock.mjs with, or $null when there is no PC lock here.
function Get-PcLockNode {
    if ($env:RTST_PC_LOCK_OFF -or -not (Test-Path -LiteralPath $script:PcLockScript)) { return $null }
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
    if (-not $status -or $status.state -eq 'free' -or (Test-PcLockToken) -or (Test-PcLockSession $status)) { return $null }
    $null = Invoke-PcLockScript $node @('check')   # `status` still shows a holder that died; this frees its lock
    $status = Read-PcLockStatus $node
    if (-not $status -or $status.state -eq 'free') { return $null }
    return "the PC lock is $($status.state) for slice $($status.slice), $($status.step) (pid $($status.pid), session $($status.session)), free at the latest at $(Format-PcLockTime $status.freeBy)"
}

# ---- Already inside: a process that holds a lease, a registered activity or the VM lock, and what it starts, is never made to wait (it would block the
# holder of the PC lock, who waits for it). The list lives in an environment variable, so scripts called with & and child processes see it.
function Get-PcLockInside { return @("$env:RTST_PC_LOCK_INSIDE" -split ';' | Where-Object { $_ }) }

function Test-PcLockInside {
    return @(Get-PcLockInside | Where-Object { Get-Process -Id ([int]($_ -split '@')[-1]) -ErrorAction SilentlyContinue }).Count -gt 0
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
    if (Test-PcLockInside) { return }
    while ($hold = Get-PcLockHold) {
        Write-Host "PC LOCK: $What waits: $hold."
        if ($global:RtstRunBudget) { Start-BudgetSleep $script:PcLockPollSeconds "$What waited for the PC lock" } else { Start-Sleep -Seconds $script:PcLockPollSeconds }   # run-flows.ps1 -Budget
    }
}

# ---- Taking it, for a step that needs the whole PC.
# Waits for the lock until $Deadline and sets PC_LOCK_TOKEN for the processes this one starts. Returns a handle for Release-PcLock, or $null when there is no
# PC lock here. Under a lock this session already has nothing is asked and the handle releases nothing. Throws when the lock was not given.
function Request-PcLock([string]$Step, [datetime]$Deadline) {
    $node = Get-PcLockNode
    if (-not $node) { return $null }
    if (Test-PcLockToken) { return [pscustomobject]@{ Token = $null; Previous = $null } }
    # The session's own lock, unless another process of it took it here: that one releases it when its own step ends, so this step asks for itself.
    $status = Read-PcLockStatus $node
    if ($status -and (Test-PcLockSession $status) -and "$($status.step)" -notlike "$($script:PcLockStepPrefix)*") { return [pscustomobject]@{ Token = $null; Previous = $null } }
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
