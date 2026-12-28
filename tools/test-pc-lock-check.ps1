<#
.SYNOPSIS
  Slice 713 self-test: the VM lock, the leases, the emulator lock, the activities and the quiet machine ask the PC lock first (tools/pc-lock-check.ps1).
  Run it in both `powershell` (5.1) and `pwsh`. Needs node, no device, no VM.
.DESCRIPTION
  The PC lock here is a fake pc-lock.mjs in a temp folder with its own state file; the mutexes are Local\ ones and the leases and activities go to that folder,
  so this PC's real locks are never asked, taken or freed. The fake writes each command it gets to calls.txt. `looks` in its state file: the lock is freed
  after that many looks at the status, which makes a wait end without a second process.
#>
$ErrorActionPreference = 'Stop'
$script:failed = 0

function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ($Expected -ne $Actual) { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

if (-not $env:ANDROID_HOME -and -not $env:ANDROID_SDK_ROOT) { $env:ANDROID_HOME = [IO.Path]::GetTempPath() }
. (Join-Path $PSScriptRoot 'desktop-vm\_common.ps1')
. (Join-Path $PSScriptRoot 'emulator\common.ps1')
. (Join-Path $PSScriptRoot 'recording-lock.ps1')
Assert-Equal 'a self-test does not ask the real PC lock' $null (Get-PcLockNode)

$id = [guid]::NewGuid().ToString('N')
$script:Dir = Join-Path ([IO.Path]::GetTempPath()) "rtst-pc-lock-test-$id"
$null = New-Item -ItemType Directory -Force $script:Dir
$script:QuietMutexName = "Local\RTST_Quiet_$id"; $script:LockName = "Local\RTST_Vm_$id"; $script:MutexName = "Local\RTST_Emu_$id"
$script:ActivityDir = Join-Path $script:Dir 'activity'; $script:LeaseDir = Join-Path $script:Dir 'phone'; $script:EmulatorLeaseDir = Join-Path $script:Dir 'emulator'
$script:ForeignProcessProbe = { @() }
$script:EmulatorUp = $false
function Test-EmulatorPresent { return $script:EmulatorUp }
$script:PcLockPollSeconds = 0
$script:PcLockMinRequestSeconds = 3
$script:PcLockScript = Join-Path $script:Dir 'pc-lock.mjs'
$script:LockFile = Join-Path $script:Dir 'pc-lock.json'
$script:CallsFile = Join-Path $script:Dir 'calls.txt'
$script:TouchedVariables = 'RTST_PC_LOCK_OFF', 'RTST_PC_LOCK_INSIDE', 'PC_LOCK_FILE', 'PC_LOCK_TOKEN', 'CLAUDE_CODE_SESSION_ID', 'FAKE_MODE'
$before = @{}
foreach ($name in $script:TouchedVariables) { $before[$name] = [Environment]::GetEnvironmentVariable($name) }

@'
import { appendFileSync, existsSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
const file = process.env.PC_LOCK_FILE;
const mode = process.env.FAKE_MODE;
const [command, ...args] = process.argv.slice(2);
const option = (name) => args[args.indexOf(`--${name}`) + 1];
const read = () => (existsSync(file) ? JSON.parse(readFileSync(file, 'utf8')) : null);
appendFileSync(join(dirname(file), 'calls.txt'), `${command}\n`);
const commands = {
  status() {
    if (mode === 'garbage') return console.log('not json');
    if (mode === 'status-fails') return process.exit(3);
    const lock = read();
    if (!lock) return console.log('{"state":"free"}');
    if (lock.looks === 0) { rmSync(file); return console.log('{"state":"free"}'); }
    if (lock.looks) writeFileSync(file, JSON.stringify({ ...lock, looks: lock.looks - 1 }));
    const { token, ...shown } = lock;
    return console.log(JSON.stringify(shown));
  },
  check() { if (read()?.dead) rmSync(file); },
  request() {
    if (mode === 'dropped') process.exit(75);
    if (mode === 'request-fails') process.exit(1);
    if (read()) return setTimeout(() => {}, 60000);
    const lock = { state: 'locked', token: 'mine', pid: Number(option('holder-pid')), session: '', slice: option('slice'), step: option('step'), freeBy: new Date().toISOString() };
    writeFileSync(file, JSON.stringify(lock));
    return console.log(JSON.stringify(lock));
  },
  release() { if (read()?.token !== option('token')) process.exit(1); rmSync(file); },
};
commands[command]();
'@ | Set-Content -LiteralPath $script:PcLockScript -Encoding ASCII

# Puts the fake back to "free, nobody inside, no session" or to a lock held by session 'other' with the given extra fields.
function Reset-Fake([hashtable]$Lock) {
    foreach ($name in $script:TouchedVariables) { Remove-Item "Env:$name" -ErrorAction SilentlyContinue }
    $env:PC_LOCK_FILE = $script:LockFile
    Remove-Item $script:LockFile, $script:CallsFile, $script:ActivityDir, $script:LeaseDir, $script:EmulatorLeaseDir -Recurse -Force -ErrorAction SilentlyContinue
    if ($Lock) { Set-FakeLock $Lock }
}
# Session 'other' takes the lock, with the variables of this process left as they are.
function Set-FakeLock([hashtable]$Lock) {
    $state = @{ state = 'locked'; token = 'theirs'; pid = 4242; session = 'other'; slice = '900'; step = 'timing run'; freeBy = '2030-01-02T03:04:05.000Z' }
    foreach ($key in $Lock.Keys) { $state[$key] = $Lock[$key] }
    [IO.File]::WriteAllText($script:LockFile, ($state | ConvertTo-Json))   # no BOM: node and ConvertFrom-Json read the same bytes
}
function Get-Calls([string]$Command) { return @(Get-Content $script:CallsFile -ErrorAction SilentlyContinue | Where-Object { -not $Command -or $_ -eq $Command }).Count }
function Get-ThrownText([scriptblock]$Block) { try { $null = & $Block; return $null } catch { return $_.Exception.Message } }
function Get-WaitText { return (@(Wait-PcLockFree 'the test' 3>&1 6>&1 | ForEach-Object { "$_" }) -join ' ') }   # not Out-String: 5.1 wraps long lines

try {
    # --- Wait-PcLockFree
    Reset-Fake
    Assert-Equal 'a free lock passes without a word' '' (Get-WaitText)
    Assert-Equal 'a free lock was asked for' 1 (Get-Calls 'status')
    $endsAt = ([datetimeoffset]'2030-01-02T03:04:05Z').LocalDateTime.ToString('HH:mm')
    foreach ($state in 'pending', 'locked') {
        Reset-Fake @{ state = $state; looks = 3 }
        $text = Get-WaitText
        Assert-Equal "$state for someone else waits" $true ($text -match "the test waits: the PC lock is $state for slice 900, timing run")
        Assert-Equal "$state names the holder and the latest end" $true ($text -match 'pid 4242, session other' -and $text -match "free at the latest at $endsAt")
        Assert-Equal "$state goes on by itself once it is free" $false (Test-Path $script:LockFile)
    }
    Reset-Fake @{ dead = $true }
    Assert-Equal 'the lock of a dead holder is freed, not waited for' '' (Get-WaitText)
    Reset-Fake @{}; $env:PC_LOCK_TOKEN = 'theirs'
    Assert-Equal 'the holder of the token passes' '' (Get-WaitText)
    $env:PC_LOCK_TOKEN = 'an old token'
    Assert-Equal 'an old token does not count' $true ("$(Get-PcLockHold)" -match 'slice 900')
    Reset-Fake @{}; $env:CLAUDE_CODE_SESSION_ID = 'other'
    Assert-Equal 'the session of the holder passes' '' (Get-WaitText)
    Reset-Fake @{ session = '' }; $env:CLAUDE_CODE_SESSION_ID = ''
    Assert-Equal 'two empty sessions are not the same session' $true ([bool](Get-PcLockHold))
    foreach ($mode in 'garbage', 'status-fails') {
        Reset-Fake @{}; $env:FAKE_MODE = $mode
        Assert-Equal "$mode passes with a warning" $true ((Get-WaitText) -match 'could not be read')
    }

    # --- the locks ask it; a caller already inside is not asked
    Reset-Fake @{ looks = 3 }
    $text = & { if (-not (Request-Lease 'dev-1' 'me' 30)) { 'REFUSED' } } 6>&1 | Out-String
    Assert-Equal 'a new phone lease waits, then is taken' $true ($text -match 'the phone lease for dev-1 waits' -and $text -notmatch 'REFUSED')
    Reset-Fake @{}
    $null = New-Item -ItemType Directory -Force $script:LeaseDir
    Write-Lease 'dev-1' 'someone' 30
    Assert-Equal 'a device another owner has is refused without asking the PC lock' $false (Request-Lease 'dev-1' 'me' 30)
    Assert-Equal 'not asked' 0 (Get-Calls)

    Reset-Fake
    Assert-Equal 'a lease taken before the PC lock' $true (Request-Lease 'emulator-1' 'me' 30 0 'emulator')
    Set-Content $script:LockFile '{"state":"pending","token":"theirs","pid":1,"session":"other","slice":"900","step":"x","looks":3}' -Encoding ASCII
    Remove-Item $script:CallsFile
    Assert-Equal 'is renewed while the PC lock is pending' $true (Request-Lease 'emulator-1' 'me' 30 0 'emulator')
    $activity = Start-Activity 'flows-dino-i1' 0
    Enter-VmLock; Exit-VmLock
    (Lock-Emulator 5).ReleaseMutex()
    Stop-Activity $activity
    Assert-Equal 'and its owner gets the next locks without being asked' 0 (Get-Calls)
    $engine = (Get-Process -Id $PID).Path
    $child = & $engine -NoProfile -Command ". '$PSScriptRoot\pc-lock-check.ps1'; Test-PcLockInside" | Out-String
    Assert-Equal 'a process it starts is inside too' 'True' $child.Trim()
    Assert-Equal 'the lease is given back' $true (Remove-Lease 'emulator-1' 'me' 0 'emulator')
    $text = & { $null = Request-Lease 'emulator-1' 'me' 30 0 'emulator' } 6>&1 | Out-String
    Assert-Equal 'the next request waits' $true ($text -match 'the emulator lease for emulator-1 waits: the PC lock is pending')

    Reset-Fake @{ looks = 3 }
    $text = & { Enter-VmLock } 6>&1 | Out-String
    Assert-Equal 'the VM lock waits, then is taken' $true ($text -match 'the test VM waits' -and (Test-PcLockInside))
    Exit-VmLock
    Assert-Equal 'giving it back ends being inside' $false (Test-PcLockInside)
    Reset-Fake @{ looks = 3 }
    $text = & { (Lock-Emulator 5).ReleaseMutex() } 6>&1 | Out-String
    Assert-Equal 'starting an emulator waits' $true ($text -match 'the emulator emulator-5554 waits')
    Reset-Fake @{}; $script:EmulatorUp = $true
    (Lock-Emulator 5).ReleaseMutex()
    Assert-Equal 'an emulator that already runs is not asked about (it can be stopped)' 0 (Get-Calls)
    $script:EmulatorUp = $false

    # start-warm.ps1 -Instance any: only its function is loaded (the script starts an emulator), with a mutex of this test.
    $ast = [System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'emulator\start-warm.ps1'), [ref]$null, [ref]$null)
    $select = $ast.Find({ param($node) $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Select-FreeInstance' }, $true).Extent.Text
    . ([scriptblock]::Create($select.Replace('Global\RTST_EmulatorPick', "Local\RTST_Pick_$id")))
    $TimeoutSeconds = 5
    function Set-EmulatorInstance { }
    # Runs under the pick mutex: notes whether the wait was already over, then takes the PC lock for someone else.
    function Test-InstanceTaken { $script:FreeAtPick = -not (Test-Path $script:LockFile); Reset-Fake @{}; Add-PcLockInside 'emulator-pick'; return $false }
    Reset-Fake @{ looks = 3 }
    $text = & { (Select-FreeInstance).ReleaseMutex() } 6>&1 | Out-String
    Assert-Equal 'picking a free emulator waits before it takes the pick mutex' $true ($text -match 'a free emulator instance waits' -and $script:FreeAtPick)
    Assert-Equal 'and does not ask again while it holds that mutex' 0 (Get-Calls)
    Assert-Equal 'and is no longer inside afterwards' $false (Test-PcLockInside)

    # start-warm.ps1 under its start/stop mutex: only its snapshot lease function and its main part are loaded; the emulator start is a stub.
    $lease = $ast.Find({ param($node) $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Save-CleanSnapshotUnderLease' }, $true).Extent.Text
    . ([scriptblock]::Create($lease))
    $main = [scriptblock]::Create((@($ast.EndBlock.Statements | Select-Object -Last 2 | ForEach-Object { $_.Extent.Text }) -join "`n"))
    $Instance = '1'; $NetSpeed = ''; $NetDelay = ''
    function Save-CleanSnapshot { $script:SnapshotSaved = $true }
    function Clear-InstalledKeys { }
    # Someone else takes the PC lock during the boot, after the mutex is held.
    function Start-Emulator { Set-FakeLock @{ looks = 3 }; Save-CleanSnapshotUnderLease }
    Reset-Fake
    $env:RTST_PC_LOCK_INSIDE = 'emulator-start-1@1'   # a mark of a parent process
    $script:SnapshotSaved = $false
    $text = & { . $main } 6>&1 | Out-String
    Assert-Equal 'the clean-snapshot lease is not waited for under the start/stop mutex' $false ($text -match 'PC LOCK: ')
    Assert-Equal 'and the snapshot is not saved while another session holds the PC lock' $false $script:SnapshotSaved
    Assert-Equal 'a printed line says why, with the holder' $true ($text -match 'SNAPSHOT: not saving' -and $text -match 'the PC lock is locked for slice 900')
    Assert-Equal 'the start leaves only the mark it inherited' 'emulator-start-1@1' $env:RTST_PC_LOCK_INSIDE
    function Start-Emulator { Save-CleanSnapshotUnderLease }
    Reset-Fake
    $env:RTST_PC_LOCK_INSIDE = 'emulator-start-1@1'
    $null = & { . $main } 6>&1
    Assert-Equal 'a free PC lock saves the snapshot' $true $script:SnapshotSaved
    Reset-Fake @{}; $env:PC_LOCK_TOKEN = 'theirs'; $env:RTST_PC_LOCK_INSIDE = 'emulator-start-1@1'
    $script:SnapshotSaved = $false
    $null = & { . $main } 6>&1
    Assert-Equal 'the holder of the PC lock saves it' $true $script:SnapshotSaved
    Reset-Fake; $env:RTST_PC_LOCK_INSIDE = 'emulator-start-1@1'
    function Start-Emulator { Set-FakeLock @{ looks = 3 }; Save-CleanSnapshotUnderLease }
    function Start-Emulator { throw 'the boot failed' }
    Reset-Fake
    Assert-Equal 'a failed start throws' 'the boot failed' (Get-ThrownText { . $main })
    Assert-Equal 'and leaves no mark' $false (Test-PcLockInside)

    foreach ($kind in 'vm-dino', 'flows-dino-i1') {
        Reset-Fake @{}
        Assert-Equal "$kind does not start under someone else's PC lock" $true ("$(Get-ThrownText { Start-Activity $kind 0 })" -match "Not starting ${kind}: .*the PC lock is locked for slice 900")
    }
    Reset-Fake @{}
    Stop-Activity (Start-Activity 'build-dino-android' 0)
    Assert-Equal 'a build goes on' 0 (Get-Calls)

    # --- Request-PcLock and Release-PcLock
    $soon = (Get-Date).AddMinutes(1)
    Reset-Fake; $env:PC_LOCK_TOKEN = 'an old token'
    $handle = Request-PcLock 'a test' $soon
    $lock = Get-Content $script:LockFile -Raw | ConvertFrom-Json
    Assert-Equal 'the holder is this process' $PID $lock.pid
    Assert-Equal 'the token is set for the processes it starts' 'mine' $env:PC_LOCK_TOKEN
    Release-PcLock (Request-PcLock 'a nested step' $soon)
    Assert-Equal 'a nested request asks nothing and releases nothing' $true ((Get-Calls 'request') -eq 1 -and (Test-Path $script:LockFile))
    Release-PcLock $handle
    Assert-Equal 'the release frees the lock and puts the variable back' $true (-not (Test-Path $script:LockFile) -and $env:PC_LOCK_TOKEN -eq 'an old token')
    Reset-Fake @{ pid = $PID }; $env:CLAUDE_CODE_SESSION_ID = 'other'
    Release-PcLock (Request-PcLock 'a test' $soon)
    Assert-Equal 'a lock the session took for this process is used and not released' $true ((Get-Calls 'request') -eq 0 -and (Test-Path $script:LockFile))
    $script:PcLockParentProbe = { param($id) if ($id -eq $PID) { 777 } else { 0 } }
    Reset-Fake @{ pid = 777 }; $env:CLAUDE_CODE_SESSION_ID = 'other'
    Release-PcLock (Request-PcLock 'a test' $soon)
    Assert-Equal 'a lock the session took for a parent process is used too' 0 (Get-Calls 'request')
    Reset-Fake @{}; $env:CLAUDE_CODE_SESSION_ID = 'other'
    Assert-Equal 'a step of another agent of the session (another holder) is waited for, up to the deadline' $true ("$(Get-ThrownText { Request-PcLock 'a test' (Get-Date) })" -match 'not free in time')
    Reset-Fake @{ state = 'pending'; pid = $PID }; $env:CLAUDE_CODE_SESSION_ID = 'other'
    Assert-Equal 'a pending lock of the session does not count as held' $true ("$(Get-ThrownText { Request-PcLock 'a test' (Get-Date) })" -match 'not free in time' -and (Get-Calls 'request') -eq 1)
    $script:PcLockParentProbe = $null
    Reset-Fake @{ step = 'tools: a recording' }; $env:CLAUDE_CODE_SESSION_ID = 'other'
    Assert-Equal 'a lock another run of the session took is waited for, up to the deadline' $true ("$(Get-ThrownText { Request-PcLock 'a test' (Get-Date) })" -match 'not free in time')

    # --- who passes (Get-PcLockHold)
    Reset-Fake @{ step = 'tools: a recording' }; $env:CLAUDE_CODE_SESSION_ID = 'other'
    Assert-Equal 'a tools lock of the same session holds a sibling process' $true ("$(Get-PcLockHold)" -match 'tools: a recording')
    $env:PC_LOCK_TOKEN = 'theirs'
    Assert-Equal 'the holder and its children (the token) pass' $null (Get-PcLockHold)
    Reset-Fake @{ step = 'timing run' }; $env:CLAUDE_CODE_SESSION_ID = 'other'
    Assert-Equal 'a session lock whose step is not a tools one passes' $null (Get-PcLockHold)

    # --- a time limit ends the PC-lock wait
    Reset-Fake @{}
    $sw = [Diagnostics.Stopwatch]::StartNew()
    Assert-Equal 'a wait with a deadline gives up while the lock is held' $false (Wait-PcLockFreeUntil 'the test' (Get-Date).AddSeconds(1) 6>$null)
    Assert-Equal 'and names the holder' $true ("$script:PcLockLastHold" -match 'slice 900')
    Assert-Equal 'within the deadline' $true ($sw.Elapsed.TotalSeconds -lt 20)
    Assert-Equal 'a lease is not taken then' $false ([bool](Request-Lease 'dev-1' 'me' 30 0 'phone' (Get-Date).AddSeconds(1) 6>$null))
    Assert-Equal 'and none was written' $null (Read-Lease 'dev-1' 0 'phone')
    $held = Wait-ForLease 'dev-1' 'me' 30 0.02 'phone' 0 6>$null
    Assert-Equal 'Wait-ForLease ends at its own wait with the PC lock holder' $true ("$held" -match 'the PC lock is locked for slice 900' -and -not (Read-Lease 'dev-1' 0 'phone'))
    Assert-Equal 'Lock-Emulator ends at its timeout and starts nothing' $true ("$(Get-ThrownText { Lock-Emulator 1 6>$null })" -match 'not free within 1 s')
    Assert-Equal 'stopping an emulator never asks' $true ($null -ne (Lock-Emulator 1 -Stopping))
    Reset-Fake @{ looks = 2 }
    Assert-Equal 'a wait with a deadline still ends when the holder frees it first' $true (Wait-PcLockFreeUntil 'the test' (Get-Date).AddSeconds(30) 6>$null)

    # --- an inside mark stops counting when what it stood for is gone
    Reset-Fake
    $null = Request-Lease 'emulator-9' 'me' 30 0 'emulator'
    Assert-Equal 'a lease taken in this process puts it inside' $true (Test-PcLockInside)
    Remove-Item (Get-LeasePath 'emulator-9' 'emulator') -Force   # released elsewhere
    Assert-Equal 'a lease released elsewhere no longer counts' $false (Test-PcLockInside)
    Remove-PcLockInside 'lease-emulator-emulator-9'
    $null = Request-Lease 'emulator-9' 'me' 30 0 'emulator'
    Write-Lease 'emulator-9' 'me' 1 ([DateTimeOffset]::UtcNow.ToUnixTimeSeconds() - 600) 'emulator'   # expired
    Assert-Equal 'an expired lease no longer counts' $false (Test-PcLockInside)
    Remove-PcLockInside 'lease-emulator-emulator-9'
    Reset-Fake
    $activity = Start-Activity 'flows-dino-i1' 0
    Assert-Equal 'a registered activity puts it inside' $true (Test-PcLockInside)
    Remove-Item $activity -Force
    Assert-Equal 'an activity file removed no longer counts' $false (Test-PcLockInside)

    # --- the self-test's switch-off ends: its own children skip the lock, a terminal's later processes do not
    Reset-Fake
    $env:RTST_PC_LOCK_OFF = Get-PcLockOffValue
    Assert-Equal 'a self-test and its children skip the real lock' $null (Get-PcLockNode)
    $env:RTST_PC_LOCK_OFF = "999:$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds() - 5)"
    Assert-Equal 'a switch-off left behind by a self-test that ended asks the lock again' $true ($null -ne (Get-PcLockNode))
    $env:RTST_PC_LOCK_OFF = "$PID"
    Assert-Equal 'an old bare-pid value switches nothing off' $true ($null -ne (Get-PcLockNode))
    Remove-Item Env:RTST_PC_LOCK_OFF
    Reset-Fake; $env:FAKE_MODE = 'dropped'
    Assert-Equal 'a dropped request throws' $true ("$(Get-ThrownText { Request-PcLock 'a test' $soon })" -match 'was dropped')
    $env:FAKE_MODE = 'request-fails'
    Assert-Equal 'a failed request throws' $true ("$(Get-ThrownText { Request-PcLock 'a test' $soon })" -match 'failed \(exit 1\)')
    Assert-Equal 'neither leaves a token' $null $env:PC_LOCK_TOKEN

    # --- the quiet machine and the recording lock take and release both
    Reset-Fake
    $quiet = Enter-QuietMachine 1
    Assert-Equal 'a quiet machine has the PC lock and the quiet lock' $true ((Test-Path $script:LockFile) -and $quiet -is [System.Threading.Mutex])
    Exit-QuietMachine $quiet
    Assert-Equal 'and frees the PC lock' $false (Test-Path $script:LockFile)
    $null = New-Item -ItemType Directory -Force $script:ActivityDir
    '{ "pid": 0, "kind": ' | Set-Content (Join-Path $script:ActivityDir 'vm-half-written.json')   # counts as a live job of another process
    Assert-Equal 'a job already running is still waited for' $true ("$(Get-ThrownText { Enter-QuietMachine 0 })" -match 'still busy')
    Assert-Equal 'giving up frees the PC lock and the token' $true (-not (Test-Path $script:LockFile) -and -not $env:PC_LOCK_TOKEN)
    Remove-Item $script:ActivityDir -Recurse -Force
    $script:ForeignProcessProbe = { @('MSBuild') }
    Assert-Equal 'a recording gives up on a busy foreign process' $true ("$(Get-ThrownText { Enter-RecordingLock 0 6>$null })" -match 'MSBuild')
    Assert-Equal 'and frees the PC lock' $false (Test-Path $script:LockFile)
    $script:ForeignProcessProbe = { @() }
    $recording = Enter-RecordingLock 1 6>$null
    Assert-Equal 'a recording has the PC lock' $true (Test-Path $script:LockFile)
    Remove-Item $script:LockFile   # freed by someone else meanwhile: the release only warns
    Assert-Equal 'Exit-RecordingLock never throws' $null (Get-ThrownText { Exit-RecordingLock $recording 3>$null 6>$null })

    # --- no script on this PC (CI, a cloud session)
    Reset-Fake @{}
    $script:PcLockScript = Join-Path $script:Dir 'not-there.mjs'
    Assert-Equal 'a missing script means no lock' '' (Get-WaitText)
    $quiet = Enter-QuietMachine 1
    Assert-Equal 'the quiet lock still works without it' $true ($quiet -is [System.Threading.Mutex])
    Exit-QuietMachine $quiet
    Assert-Equal 'nothing was asked' 0 (Get-Calls)
}
finally {
    foreach ($name in $script:TouchedVariables) { if ($null -eq $before[$name]) { Remove-Item "Env:$name" -ErrorAction SilentlyContinue } else { Set-Item "Env:$name" $before[$name] } }
    Remove-Item $script:Dir -Recurse -Force -ErrorAction SilentlyContinue
}
if ($script:failed) { Write-Host "$($script:failed) PC lock checks failed (PowerShell $($PSVersionTable.PSVersion))."; exit 1 }
Write-Host "All PC lock checks pass (PowerShell $($PSVersionTable.PSVersion))."
exit 0
