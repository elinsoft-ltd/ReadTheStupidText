<#
.SYNOPSIS
  Self-test for the disk-shrink state machine, Stop-VmGracefully and the best-effort guest cleanup in New-TestVm.ps1 (Slice 493).
  Needs no VM and no Hyper-V: the functions are read out of the script with the PowerShell parser and run against stubs
  and a temp folder. Run it in both `powershell` (5.1) and `pwsh`.
#>
$ErrorActionPreference = 'Stop'
$scriptPath = Join-Path $PSScriptRoot 'New-TestVm.ps1'
$errors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile($scriptPath, [ref]$null, [ref]$errors)
if (@($errors).Count -gt 0) { [Console]::WriteLine("FAIL: New-TestVm.ps1 does not parse: $($errors[0].Message)"); exit 1 }

$script:failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ("$Expected" -ne "$Actual") { $script:failed++; [Console]::WriteLine("FAIL: $Name expected [$Expected] got [$Actual]") }
}
function Get-Thrown([scriptblock]$Block) { try { & $Block; return $null } catch { return $_.Exception.Message } }
function Get-FunctionText([string[]]$Names) {
    $parts = foreach ($n in $Names) {
        $d = $ast.Find({ param($x) $x -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $x.Name -eq $n }, $true)
        if (-not $d) { [Console]::WriteLine("FAIL: $n is not defined in New-TestVm.ps1"); exit 1 }
        $d.Extent.Text
    }
    return ($parts -join "`n")
}

# ---- constants the functions read (copied from the script's own definitions through the parser, so a rename fails here)
$constText = $ast.FindAll({ param($x) $x -is [System.Management.Automation.Language.AssignmentStatementAst] -and $x.Parent -is [System.Management.Automation.Language.NamedBlockAst] }, $false) |
    Where-Object { $_.Left.Extent.Text -match '^\$(Shrink(BackupSuffix|MarkerSuffix|States|RoomExtraBytes)|StrayPollLimit|CleanupStepTimeoutMin|MergeTimeoutMin)$' } | ForEach-Object { $_.Extent.Text }
. ([scriptblock]::Create($constText -join "`n"))
$script:VmName = 'test-vm'
$script:CheckpointName = 'clean'
$script:ShrinkOutcome = 'not run'
$script:SkipCompact = $false
$script:Elevated = $true
function Test-Elevated { return $script:Elevated }
$script:CleanupIncomplete = $false
$secret = New-Object System.Security.SecureString
$secret.AppendChar('p')
$cred = New-Object System.Management.Automation.PSCredential('u', $secret)

# ---- stubs for everything outside the state machine
function Write-Host { $script:w.Host += ($args -join ' ') }
function Write-Warning([string]$Message) { $script:w.Warnings += $Message }
function Add-UpdateWarning([string]$message) { $script:w.Warnings += $message }
function Get-DiskChain { return , @($script:w.Disk) }
function Test-Checkpoint([string]$Name) { return ($script:w.Checkpoints -contains $Name) }
function Get-VM { [CmdletBinding()] param($Name) return [pscustomobject]@{ State = $script:w.State } }
function Wait-CheckpointMerge { param($KeepCheckpoint) }
function Get-ChainBytes { return (Get-Item $script:w.Disk).Length }
function Get-FreeBytes([string]$path) { return $script:w.Free }
function Stop-VmGracefully { $script:w.State = 'Off' }
function Get-HostMemoryProblemForVm { return $script:w.MemoryProblem }   # Slice 673 item 5: the real helper reads the host; covered in test-refresh-memory.ps1
function Stop-VmHard { $script:w.State = 'Off' }
function Use-Failure([string]$Where) {
    if ($script:w.Fail[$Where] -gt 0) { $script:w.Fail[$Where]--; throw "$Where boom" }
}
function Remove-AllCheckpoints { Use-Failure 'merge'; $script:w.Log += 'merge'; $script:w.Checkpoints = @() }
function Optimize-VHD { param($Path, $Mode) Use-Failure 'optimize'; $script:w.Log += 'optimize'; Set-Content -Path $Path -Value 'small' }
function New-CleanFromBoot { param($Credential) Use-Failure 'retake'; $script:w.Log += 'retake'; $script:w.Checkpoints = @('clean'); $script:w.State = 'Running' }
function Assert-CleanVerified { param($Credential) Use-Failure 'verify'; $script:w.Log += 'verify'; $script:w.State = 'Off' }

. ([scriptblock]::Create((Get-FunctionText 'Get-ShrinkPaths', 'Get-ShrinkState', 'Set-ShrinkState', 'Resolve-ShrinkState', 'Remove-ShrinkLeftovers',
    'Invoke-ShrinkStep', 'Invoke-ShrinkFrom', 'Undo-Shrink', 'Get-ShrinkFatalMessage', 'Invoke-ShrinkGuarded', 'Resume-Shrink', 'Test-ShrinkInterrupted',
    'Copy-DiskAside', 'Get-ShrinkSkipReason', 'Start-ShrinkMachine', 'Invoke-ShrinkDisk', 'Assert-CleanPresent', 'Get-DoneState')))

function New-World([string]$DiskText = 'orig') {
    $dir = Join-Path ([IO.Path]::GetTempPath()) ("shrink-test-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir | Out-Null
    $disk = Join-Path $dir 'disk.vhdx'
    Set-Content -Path $disk -Value $DiskText
    $script:w = @{ Dir = $dir; Disk = $disk; Checkpoints = @('clean'); State = 'Off'; Log = @(); Host = @(); Warnings = @(); Fail = @{}; Free = 100GB }
}
function Read-Disk { return ((Get-Content $script:w.Disk -Raw) + '').Trim() }
function Read-StatesReached { return (($script:w.Host | Where-Object { $_ -like '  shrink state: *' } | ForEach-Object { $_.Substring(16) }) -join ',') }
function Test-Leftovers { return ((Test-Path "$($script:w.Disk).shrink-state") -or (Test-Path "$($script:w.Disk).shrink-state.tmp") -or (Test-Path "$($script:w.Disk).shrink-backup") -or (Test-Path "$($script:w.Disk).shrink-backup.partial")) }
function Set-ResumeFiles([string]$State, [string]$Disk, [bool]$Backup, [string[]]$Checkpoints) {
    Set-Content -Path $script:w.Disk -Value $Disk
    if ($State) { Set-Content -Path "$($script:w.Disk).shrink-state" -Value $State }
    if ($Backup) { Set-Content -Path "$($script:w.Disk).shrink-backup" -Value 'orig' }
    $script:w.Checkpoints = @($Checkpoints)
}
function Remove-World { Remove-Item $script:w.Dir -Recurse -Force -ErrorAction SilentlyContinue }

# ---- 1. the whole machine, forward
New-World
$null = Invoke-ShrinkDisk -Credential $cred
Assert-Equal 'forward: every state reached in order' 'started,merged,backup-made,optimized,clean-retaken,verified' (Read-StatesReached)
Assert-Equal 'forward: steps ran in order' 'merge,optimize,retake,verify' ($script:w.Log -join ',')
Assert-Equal 'forward: no marker or backup left' $false (Test-Leftovers)
Assert-Equal 'forward: the compacted disk is kept' 'small' (Read-Disk)
Assert-Equal 'forward: summary says shrunk' $true ($script:ShrinkOutcome -like 'shrunk *')
Assert-Equal 'forward: Done state names the outcome' $true ((Get-DoneState) -like '*disk shrink: shrunk *')
Remove-World

# ---- 2. a step fails -> rollback restores the backup and retakes 'clean'
foreach ($where in 'optimize', 'retake', 'verify') {
    New-World
    $script:w.Fail[$where] = 1
    $null = Invoke-ShrinkDisk -Credential $cred
    Assert-Equal "fail at $where : the old disk is back" 'orig' (Read-Disk)
    Assert-Equal "fail at $where : clean exists" $true (Test-Checkpoint 'clean')
    Assert-Equal "fail at $where : no marker or backup left" $false (Test-Leftovers)
    Assert-Equal "fail at $where : summary says rolled back" $true ($script:ShrinkOutcome -like 'FAILED and rolled back*')
    Assert-Equal "fail at $where : a warning names it" $true (@($script:w.Warnings | Where-Object { $_ -like "*$where boom*" }).Count -ge 1)
    Remove-World
}

# ---- 3. a failed rollback fails loudly and keeps the state
New-World
$script:w.Fail['optimize'] = 1
$script:w.Fail['retake'] = 1   # the retake inside the rollback
$msg = Get-Thrown { Invoke-ShrinkDisk -Credential $cred }
Assert-Equal 'rollback failure throws, naming NO usable clean' $true ("$msg" -like '*NO usable ''clean''*')
Assert-Equal 'rollback failure: the marker keeps rolled-back' 'rolled-back' ((Get-Content "$($script:w.Disk).shrink-state" -Raw).Trim())
Assert-Equal 'rollback failure: the old disk is back' 'orig' (Read-Disk)
Assert-Equal 'Assert-CleanPresent throws with no clean' $true ((Get-Thrown { Assert-CleanPresent }) -like 'NO ''clean'' checkpoint exists*')
Assert-Equal 'Get-DoneState never reports Done without clean' $true ((Get-Thrown { Get-DoneState }) -like 'NO ''clean''*')
$script:w.Fail = @{}
$null = Resume-Shrink -Credential $cred   # the next run finishes the retake
Assert-Equal 'after a failed rollback the next resume retakes clean' $true (Test-Checkpoint 'clean')
Assert-Equal 'after a failed rollback the next resume cleans up' $false (Test-Leftovers)
Remove-World

# ---- 4. skips change nothing
New-World
$script:w.Free = 1KB
$null = Invoke-ShrinkDisk -Credential $cred
Assert-Equal 'no room: nothing ran' '' ($script:w.Log -join ',')
Assert-Equal 'no room: no marker written' $false (Test-Leftovers)
Assert-Equal 'no room: outcome says skipped' $true ($script:ShrinkOutcome -like 'skipped (not enough room*')
Remove-World
New-World
$script:w.MemoryProblem = 'Not enough free memory to start the VM: needs 6656 MB, only 3100 MB free. Close some of them.'
$null = Invoke-ShrinkDisk -Credential $cred
Assert-Equal 'no memory: nothing ran' '' ($script:w.Log -join ',')
Assert-Equal 'no memory: no marker written' $false (Test-Leftovers)
Assert-Equal 'no memory: clean is untouched' $true (Test-Checkpoint 'clean')
Assert-Equal 'no memory: outcome says skipped with the numbers' $true ($script:ShrinkOutcome -like 'skipped (*needs 6656 MB, only 3100 MB free*')
Assert-Equal 'no memory: one warning' 1 @($script:w.Warnings | Where-Object { $_ -like 'Disk shrink skipped, nothing was changed:*3100 MB free*' }).Count
Remove-World
New-World
$script:SkipCompact = $true
$null = Invoke-ShrinkDisk -Credential $cred
Assert-Equal '-SkipCompact: outcome says skipped' 'skipped (-SkipCompact)' $script:ShrinkOutcome
Assert-Equal '-SkipCompact: nothing ran' '' ($script:w.Log -join ',')
$script:SkipCompact = $false
Remove-World

# ---- 5. resume from every state: state -> (disk before, backup present, checkpoints) -> expected steps, disk after, result
$cases = @(
    @{ State = 'started';       Disk = 'orig';  Backup = $false; Cp = @('clean');  Steps = 'merge,optimize,retake,verify'; DiskAfter = 'small'; Result = 'shrunk' },
    @{ State = 'merged';        Disk = 'orig';  Backup = $false; Cp = @();         Steps = 'optimize,retake,verify';       DiskAfter = 'small'; Result = 'shrunk' },
    @{ State = 'backup-made';   Disk = 'half';  Backup = $true;  Cp = @();         Steps = 'merge,merge,retake,verify';    DiskAfter = 'orig';  Result = 'rolled back' },
    @{ State = 'optimized';     Disk = 'small'; Backup = $true;  Cp = @();         Steps = 'retake,verify';                DiskAfter = 'small'; Result = 'shrunk' },
    @{ State = 'clean-retaken'; Disk = 'small'; Backup = $true;  Cp = @('clean');   Steps = 'verify';                       DiskAfter = 'small'; Result = 'shrunk' },
    @{ State = 'verified';      Disk = 'small'; Backup = $true;  Cp = @('clean');   Steps = '';                             DiskAfter = 'small'; Result = 'shrunk' },
    @{ State = 'rolled-back';   Disk = 'orig';  Backup = $false; Cp = @();         Steps = 'merge,retake,verify';          DiskAfter = 'orig';  Result = 'shrunk' }
)
foreach ($c in $cases) {
    New-World
    Set-ResumeFiles -State $c.State -Disk $c.Disk -Backup $c.Backup -Checkpoints $c.Cp
    Assert-Equal "$($c.State): detected as interrupted" $true (Test-ShrinkInterrupted)
    $answer = Resume-Shrink -Credential $cred
    Assert-Equal "$($c.State): steps" $c.Steps ($script:w.Log -join ',')
    Assert-Equal "$($c.State): disk" $c.DiskAfter (Read-Disk)
    Assert-Equal "$($c.State): result" $true ($answer -like "$($c.Result)*")
    # the recovery warning follows the structured result, not the account text: a resume from 'rolled-back' that finishes is no rollback (review pass 8 medium #3)
    Assert-Equal "$($c.State): recovery warning only for a real rollback" ($c.Result -eq 'rolled back') (@($script:w.Warnings | Where-Object { $_ -like '*interrupted disk shrink was recovered*' }).Count -ge 1)
    Assert-Equal "$($c.State): clean exists" $true (Test-Checkpoint 'clean')
    Assert-Equal "$($c.State): nothing left behind" $false (Test-Leftovers)
    Assert-Equal "$($c.State): nothing left to resume" $false (Test-ShrinkInterrupted)
    Remove-World
}

# ---- 6. a lost or unreadable marker
New-World
Set-ResumeFiles -State '' -Disk 'half' -Backup $true -Checkpoints @()
$null = Resume-Shrink -Credential $cred
Assert-Equal 'no marker, backup, no clean: rolled back' 'orig' (Read-Disk)
Remove-World
New-World
Set-ResumeFiles -State '' -Disk 'small' -Backup $true -Checkpoints @('clean')
$null = Resume-Shrink -Credential $cred
Assert-Equal 'no marker, backup, clean exists: the disk is kept' 'small' (Read-Disk)
Assert-Equal 'no marker, backup, clean exists: the read-back runs before the backup goes (review pass 8 finding 3)' 'verify' ($script:w.Log -join ',')
Assert-Equal 'no marker, backup, clean exists: backup deleted after the read-back' $false (Test-Leftovers)
Remove-World
New-World
Set-ResumeFiles -State '' -Disk 'small' -Backup $true -Checkpoints @('clean')
Set-Content -Path "$($script:w.Disk).shrink-state" -Value '' -NoNewline   # a marker cut to 0 bytes
$script:w.Fail['verify'] = 1
$null = Get-Thrown { Resume-Shrink -Credential $cred }
Assert-Equal 'empty marker, failing read-back: the old disk is back, not the compacted one' 'orig' (Read-Disk)
Assert-Equal 'empty marker, failing read-back: clean exists' $true (Test-Checkpoint 'clean')
Remove-World
New-World
$paths = [pscustomobject]@{ Marker = "$($script:w.Disk).shrink-state"; MarkerTemp = "$($script:w.Disk).shrink-state.tmp" }
Set-ShrinkState $paths 'merged'
Set-ShrinkState $paths 'backup-made'
Assert-Equal 'the marker is written through a temp file that is renamed away' $false (Test-Path $paths.MarkerTemp)
Assert-Equal 'the marker holds the last state' 'backup-made' (Get-ShrinkState $paths)
Remove-World
New-World
Set-ResumeFiles -State 'garbage' -Disk 'orig' -Backup $false -Checkpoints @('clean')
$null = Resume-Shrink -Credential $cred
Assert-Equal 'unknown marker text, no backup: starts over' 'merge,optimize,retake,verify' ($script:w.Log -join ',')
Remove-World
New-World
Assert-Equal 'a clean VM with no marker is not interrupted' $false (Test-ShrinkInterrupted)
Remove-World

# ---- 6b. recovery never compacts under -SkipCompact or without elevation (review pass 8 finding 2), and is a warning (finding 5)
foreach ($mode in 'SkipCompact', 'not elevated') {
    foreach ($state in 'started', 'merged') {
        New-World
        Set-ResumeFiles -State $state -Disk 'orig' -Backup $false -Checkpoints $(if ($state -eq 'started') { @('clean') } else { @() })
        if ($mode -eq 'SkipCompact') { $script:SkipCompact = $true } else { $script:Elevated = $false }
        $answer = Resume-Shrink -Credential $cred
        $script:SkipCompact = $false; $script:Elevated = $true
        Assert-Equal "$mode, $state : no Optimize-VHD" $false ($script:w.Log -contains 'optimize')
        Assert-Equal "$mode, $state : rolled back to a usable clean" 'merge,merge,retake,verify' ($script:w.Log -join ',')
        Assert-Equal "$mode, $state : the disk is untouched" 'orig' (Read-Disk)
        Assert-Equal "$mode, $state : nothing left behind" $false (Test-Leftovers)
        Assert-Equal "$mode, $state : the answer says rolled back" $true ($answer -like 'rolled back*')
        Assert-Equal "$mode, $state : a rollback is a warning" $true (@($script:w.Warnings | Where-Object { $_ -like '*interrupted disk shrink was recovered*' }).Count -ge 1)
        Remove-World
    }
}
New-World
Set-ResumeFiles -State 'backup-made' -Disk 'half' -Backup $true -Checkpoints @()
$null = Resume-Shrink -Credential $cred
Assert-Equal 'a rolled-back resume names the state in its rollback warning' $true (@($script:w.Warnings | Where-Object { $_ -like "*state 'backup-made'*" }).Count -ge 1)
Remove-World

# ---- 7. Step-StrayDiskFiles (nit 6): fail fast on an unmerged stray file, never while a merge runs
. ([scriptblock]::Create((Get-FunctionText 'Step-StrayDiskFiles')))
$tracker = @{ Polls = 0; Last = '' }
$snap = [pscustomobject]@{ Orphans = @('a.avhdx'); Merging = $false }
$msg = $null
for ($i = 0; $i -lt 10 -and -not $msg; $i++) { $msg = Get-Thrown { Step-StrayDiskFiles -Tracker $tracker -Snapshot $snap } }
Assert-Equal 'a stray file throws after the poll limit (first poll only records it)' ($StrayPollLimit + 1) ($i)
Assert-Equal 'the stray message names the file' $true ("$msg" -like '*a.avhdx*')
$tracker = @{ Polls = 0; Last = '' }
$busy = [pscustomobject]@{ Orphans = @('a.avhdx'); Merging = $true }
Assert-Equal 'a running merge never counts as stray' $null (Get-Thrown { 1..20 | ForEach-Object { Step-StrayDiskFiles -Tracker $tracker -Snapshot $busy } })

# ---- 8. best-effort guest cleanup (review pass 7 finding 2): a timeout, a lost session or a failing step never throws
. ([scriptblock]::Create((Get-FunctionText 'Invoke-GuestCleanupStep', 'Invoke-GuestCleanup')))
$script:GuestCleanupSteps = @(@{ Name = 's1'; Script = {} }, @{ Name = 's2'; Script = {} }, @{ Name = 's3'; Script = {} })
function New-VmSession { param($Credential) if ($script:w.SessionFails) { throw 'no session' }; return 'session' }
function Invoke-Command { [CmdletBinding()] param($Session, $ScriptBlock, [switch]$AsJob) $script:w.Calls += $ScriptBlock; return 'job' }
function Receive-Job { [CmdletBinding()] param($Job) if ($script:w.ReceiveFails) { throw 'step failed' } }
function Remove-Job { [CmdletBinding()] param($Job, [switch]$Force) }
function Remove-PSSession { [CmdletBinding()] param($Session) }
function Get-GuestUsedGb { param($Credential) return '1.0 GB' }
function Wait-CleanupJob { param($Job, $Name) $script:w.Waits += $Name; return (-not ($script:w.TimeoutOn -eq $Name)) }
New-World
$script:w.Calls = @(); $script:w.Waits = @(); $script:w.TimeoutOn = 's2'
Assert-Equal 'a timeout does not throw' $null (Get-Thrown { Invoke-GuestCleanup -Credential $cred })
Assert-Equal 'a timeout stops the later steps' 's1,s2' ($script:w.Waits -join ',')
Assert-Equal 'a timeout marks the cleanup incomplete' $true $script:CleanupIncomplete
$script:w.Checkpoints = @('clean')
Assert-Equal 'the Done state says clean (cleanup incomplete) after a timeout (review pass 8 finding 1)' $true ((Get-DoneState) -like '*checkpoint: clean (cleanup incomplete*')
$script:CleanupIncomplete = $false
Assert-Equal 'the Done state says plain clean without a timeout' $true ((Get-DoneState) -like '*checkpoint: clean; *')
Assert-Equal 'a timeout is one warning naming the kept updates' $true (@($script:w.Warnings | Where-Object { $_ -like "*'s2' timed out*updates are kept*" }).Count -eq 1)
$script:w.Warnings = @(); $script:w.Waits = @(); $script:w.TimeoutOn = $null; $script:w.ReceiveFails = $true
Assert-Equal 'a failing step does not throw' $null (Get-Thrown { Invoke-GuestCleanup -Credential $cred })
Assert-Equal 'a failing step does not stop the others' 's1,s2,s3' ($script:w.Waits -join ',')
Assert-Equal 'each failing step is a warning' 3 @($script:w.Warnings | Where-Object { $_ -like '*failed: step failed*' }).Count
$script:w.Warnings = @(); $script:w.ReceiveFails = $false; $script:w.SessionFails = $true
Assert-Equal 'a lost session does not throw' $null (Get-Thrown { Invoke-GuestCleanup -Credential $cred })
Assert-Equal 'a lost session is a warning' $true (@($script:w.Warnings | Where-Object { $_ -like '*no session*' }).Count -ge 1)
Remove-World

# ---- 9. Stop-VmGracefully handles Saved and Paused, and warns on the power cut (review pass 7 finding 3)
. ([scriptblock]::Create((Get-FunctionText 'Stop-VmGracefully', 'Wake-VmForShutdown')))
function Get-VM { [CmdletBinding()] param($Name) return [pscustomobject]@{ State = $script:w.State } }
function Assert-HostMemoryForVm { }   # Slice 673 item 5: the real check reads the host's memory; covered in test-refresh-memory.ps1
function Resume-VM { param($Name) $script:w.Log += 'resume'; $script:w.State = 'Running' }
function Start-VM { [CmdletBinding()] param($Name) if ($script:w.StartFails) { throw 'cannot restore' }; $script:w.Log += 'start'; $script:w.State = 'Running' }
function Remove-VMSavedState { param($VMName) $script:w.Log += 'drop-saved'; $script:w.State = 'Off' }
function Stop-VM { [CmdletBinding()] param($Name, [switch]$Force, [switch]$TurnOff) $script:w.Log += $(if ($TurnOff) { 'poweroff' } else { 'shutdown' }); if ($TurnOff -or -not $script:w.Stuck) { $script:w.State = 'Off' } }
function Wait-VmOff { param($Minutes) return ($script:w.State -eq 'Off') }
$vmCases = @(
    @{ Name = 'Off'; State = 'Off'; Stuck = $false; StartFails = $false; Log = ''; Warn = 0; End = 'Off' },
    @{ Name = 'Running'; State = 'Running'; Stuck = $false; StartFails = $false; Log = 'shutdown'; Warn = 0; End = 'Off' },
    @{ Name = 'Paused'; State = 'Paused'; Stuck = $false; StartFails = $false; Log = 'resume,shutdown'; Warn = 0; End = 'Off' },
    @{ Name = 'Saved'; State = 'Saved'; Stuck = $false; StartFails = $false; Log = 'start,shutdown'; Warn = 0; End = 'Off' },
    @{ Name = 'Saved that will not start'; State = 'Saved'; Stuck = $false; StartFails = $true; Log = 'drop-saved'; Warn = 1; End = 'Off' },
    @{ Name = 'Running but Windows hangs'; State = 'Running'; Stuck = $true; StartFails = $false; Log = 'shutdown,poweroff'; Warn = 1; End = 'Off' }
)
foreach ($c in $vmCases) {
    New-World
    $script:w.State = $c.State; $script:w.Stuck = $c.Stuck; $script:w.StartFails = $c.StartFails
    Assert-Equal "Stop-VmGracefully $($c.Name): no throw" $null (Get-Thrown { Stop-VmGracefully })
    Assert-Equal "Stop-VmGracefully $($c.Name): calls" $c.Log ($script:w.Log -join ',')
    Assert-Equal "Stop-VmGracefully $($c.Name): warnings" $c.Warn @($script:w.Warnings).Count
    Assert-Equal "Stop-VmGracefully $($c.Name): ends" $c.End $script:w.State
    Remove-World
}

if ($script:failed) { [Console]::WriteLine("$($script:failed) shrink-state checks failed (PowerShell $($PSVersionTable.PSVersion))."); exit 1 }
[Console]::WriteLine("All shrink-state checks pass (PowerShell $($PSVersionTable.PSVersion)).")
exit 0
