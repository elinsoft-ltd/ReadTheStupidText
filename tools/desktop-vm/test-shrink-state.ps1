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
    Where-Object { $_.Left.Extent.Text -match '^\$(Shrink(BackupSuffix|MarkerSuffix|States|RoomExtraBytes|AltFolder|RestoreSuffix)|StrayPollLimit|CleanupStepTimeoutMin|MergeTimeoutMin)$' } | ForEach-Object { $_.Extent.Text }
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
function Get-DiskChain { return , @(@($script:w.Children) + $script:w.Disk | Where-Object { $_ }) }   # newest child first, base last
function Get-DriveRootOf([string]$Path) { if ($script:w.TwoDrives -and $Path -like "$($script:w.AltDir)*") { return 'X:\' } return 'C:\' }   # Slice 673 item 6d: a second "drive" is only a different root string
function Test-Checkpoint([string]$Name) { return ($script:w.Checkpoints -contains $Name) }
function Get-VM { [CmdletBinding()] param($Name) return [pscustomobject]@{ State = $script:w.State } }
function Wait-CheckpointMerge { param($KeepCheckpoint) }
function Get-ChainBytes { return (Get-Item $script:w.Disk).Length }
function Get-FreeBytes([string]$path) { if ($script:w.TwoDrives -and $path -like "$($script:w.AltDir)*") { $script:w.AltReads++; if ($script:w.AltThrows) { throw 'drive X: is not available' }; return $script:w.AltFree } return $script:w.Free }
function Test-DriveRoot([string]$Root) { return -not ($script:w.AltDriveMissing -and $Root -eq 'X:\') }   # Slice 673 item 6d: the real one is Test-Path on the root
function Remove-OldVmFiles { param([string[]]$Files) if ($script:w.DeleteFails) { throw "these old VM disk files could not be deleted: $($Files -join '; '); delete them and run again." }; foreach ($f in $Files) { Remove-Item $f -Force } }   # the real one (_common.ps1) retries for 60 s
function Copy-Item { [CmdletBinding()] param($Path, $Destination, [switch]$Force)   # records what the marker said when the first byte of a backup copy was written
    if ("$Destination" -like '*.shrink-backup.partial') { $script:w.MarkerAtCopy = (Get-Content "$($script:w.Disk).shrink-state" -Raw).Trim() }
    Microsoft.PowerShell.Management\Copy-Item -Path $Path -Destination $Destination -Force:$Force
}
function Stop-VmGracefully { $script:w.State = 'Off' }
function Get-VmStartupBytes { return 6GB }
function Get-HostMemoryProblemForVm { param([long] $Bytes) return $script:w.MemoryProblem }   # Slice 673 item 5: the real helper reads the host; covered in test-refresh-memory.ps1
function Stop-VmHard { $script:w.State = 'Off' }
function Use-Failure([string]$Where) {
    if ($script:w.Fail[$Where] -gt 0) { $script:w.Fail[$Where]--; throw "$Where boom" }
}
function Remove-AllCheckpoints { Use-Failure 'merge'; $script:w.Log += 'merge'; $script:w.Checkpoints = @() }
function Optimize-VHD { param($Path, $Mode)
    if ($script:w.HideAlt) { Move-Item (Join-Path $script:w.AltDir 'disk.vhdx.shrink-backup') (Join-Path $script:w.Dir 'hidden-backup'); $script:w.AltDriveMissing = $true }   # the other drive vanishes mid-run
    Use-Failure 'optimize'; $script:w.Log += 'optimize'; $script:w.AltSeen = (Test-Path (Join-Path $script:w.AltDir 'disk.vhdx.shrink-backup')); $script:w.BesideSeen = (Test-Path "$Path.shrink-backup"); Set-Content -Path $Path -Value 'small' }
function New-CleanFromBoot { param($Credential) Use-Failure 'retake'; $script:w.Log += 'retake'; $script:w.Checkpoints = @('clean'); $script:w.State = 'Running' }
function Assert-CleanVerified { param($Credential) Use-Failure 'verify'; $script:w.Log += 'verify'; $script:w.State = 'Off' }

. ([scriptblock]::Create((Get-FunctionText 'Get-ShrinkPaths', 'Get-ShrinkState', 'Set-ShrinkState', 'Resolve-ShrinkState', 'Remove-ShrinkLeftovers',
    'Invoke-ShrinkStep', 'Invoke-ShrinkFrom', 'Undo-Shrink', 'Get-ShrinkFatalMessage', 'Invoke-ShrinkGuarded', 'Resume-Shrink', 'Test-ShrinkInterrupted',
    'Get-ShrinkBackupPath', 'Restore-ShrinkBackup', 'Get-ShrinkBackupChoice', 'Select-ShrinkBackupPlace', 'Set-ShrinkBackupPlaceNow', 'Get-LargestChildBytes',
    'Copy-DiskAside', 'Get-ShrinkSkipReason', 'Start-ShrinkMachine', 'Invoke-ShrinkDisk', 'Assert-CleanPresent', 'Get-DoneState',
    'Get-ShrinkMarkerPlace', 'Test-ShrinkPlaceReadable', 'Assert-ShrinkBackupVisible', 'Remove-RestoredBackup')))

function New-World([string]$DiskText = 'orig') {
    $dir = Join-Path ([IO.Path]::GetTempPath()) ("shrink-test-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir | Out-Null
    $disk = Join-Path $dir 'disk.vhdx'
    Set-Content -Path $disk -Value $DiskText
    $script:ActiveVmRoot = Join-Path $dir 'vmroot'
    $script:w = @{ Dir = $dir; Disk = $disk; Checkpoints = @('clean'); State = 'Off'; Log = @(); Host = @(); Warnings = @(); Fail = @{}; Free = 100GB; AltFree = 100GB; TwoDrives = $false; Children = @()
        AltDir = (Join-Path $script:ActiveVmRoot 'shrink-backup'); AltSeen = $false; BesideSeen = $false; AltReads = 0; AltThrows = $false; AltDriveMissing = $false; DeleteFails = $false; HideAlt = $false; MarkerAtCopy = '' }
}
function Use-AltWorld([long]$DiskFree = 5GB) { $script:w.TwoDrives = $true; $script:w.Free = $DiskFree }   # the disk's drive is too small for the copy; the other "drive" has room
function Get-AltBackup { return (Join-Path $script:w.AltDir 'disk.vhdx.shrink-backup') }
function Read-Disk { return ((Get-Content $script:w.Disk -Raw) + '').Trim() }
function Read-StatesReached { return (($script:w.Host | Where-Object { $_ -like '  shrink state: *' } | ForEach-Object { $_.Substring(16) }) -join ',') }
function Test-Leftovers { return ((Test-Path "$($script:w.Disk).shrink-state") -or (Test-Path "$($script:w.Disk).shrink-state.tmp") -or (Test-Path "$($script:w.Disk).shrink-backup") -or (Test-Path "$($script:w.Disk).shrink-backup.partial") -or (Test-Path "$($script:w.Disk).restore-partial") -or (Test-Path (Get-AltBackup)) -or (Test-Path "$(Get-AltBackup).partial")) }
function Set-ResumeFiles([string]$State, [string]$Disk, [bool]$Backup, [string[]]$Checkpoints, [string]$Place = 'beside', [string]$MarkerPlace = '') {
    Set-Content -Path $script:w.Disk -Value $Disk
    $markerText = if ($MarkerPlace) { "$State $MarkerPlace" } elseif ($Backup -and $Place -eq 'alternative') { "$State alternative" } else { $State }   # the new marker names the place; no word = the old format
    if ($State) { Set-Content -Path "$($script:w.Disk).shrink-state" -Value $markerText }
    if ($Backup -and $Place -eq 'beside') { Set-Content -Path "$($script:w.Disk).shrink-backup" -Value 'orig' }
    if ($Backup -and $Place -eq 'alternative') { New-Item -ItemType Directory -Force -Path $script:w.AltDir | Out-Null; Set-Content -Path (Get-AltBackup) -Value 'orig' }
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
Assert-Equal 'rollback failure: the marker keeps rolled-back' 'rolled-back beside' ((Get-Content "$($script:w.Disk).shrink-state" -Raw).Trim())   # the marker names the place too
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

# ---- 6c. Slice 673 item 6d: the backup may go to <VmRoot>\shrink-backup\ when the disk's own drive has no room for it
# the pure choice (chain 10 GB, extra 5 GB: the copy needs 15 GB; the merge needs the largest child + 5 GB)
function Get-Choice([long]$Chain, [long]$DiskFree, [long]$AltFree, [bool]$Same, [long]$Merge) { return (Get-ShrinkBackupChoice -ChainBytes $Chain -DiskFree $DiskFree -AltFree $AltFree -SameDrive $Same -MergeBytes $Merge -DiskDrive 'C:\' -AltDrive 'D:\') }
$c = Get-Choice 10GB 15GB 0 $false 0
Assert-Equal 'choice: the disk drive has the room: beside' 'beside' $c.Place
$c = Get-Choice 10GB 15GB 100GB $true 0
Assert-Equal 'choice: beside wins even when the alternative has room' 'beside' $c.Place
$c = Get-Choice 10GB (15GB - 1) 15GB $false 5GB
Assert-Equal 'choice: one byte short beside, exactly enough elsewhere, merge room exactly enough: alternative' 'alternative' $c.Place
$c = Get-Choice 10GB (10GB) 100GB $false 5GB
Assert-Equal 'choice: merge room (child + 5 GB) exactly on the disk drive: alternative' 'alternative' $c.Place
$c = Get-Choice 10GB (10GB - 1) 100GB $false 5GB
Assert-Equal 'choice: merge room one byte short: skip' $null $c.Place
Assert-Equal 'choice: the merge skip names the disk drive and its need' $true ("$($c.Reason)" -like '*drive C:\ still needs 10.0 GB for the merge*')
$c = Get-Choice 10GB 1GB 100GB $true 0
Assert-Equal 'choice: same drive and no room beside: skip' $null $c.Place
Assert-Equal 'choice: the skip keeps the old prefix and names the drive' $true ("$($c.Reason)" -like 'not enough room on the drive to shrink the disk safely (drive C:\ needs 15.0 GB for the copy beside the disk, has 1.0 GB free; the other place*')
$c = Get-Choice 10GB 6GB (15GB - 1) $false 0
Assert-Equal 'choice: the alternative one byte short: skip' $null $c.Place
Assert-Equal 'choice: the skip names both drives, needed and free' $true ("$($c.Reason)" -like '*drive C:\ needs 15.0 GB*6.0 GB free*drive D:\ needs 15.0 GB*15.0 GB free*')
$c = Get-Choice 0 5GB 0 $true 0
Assert-Equal 'choice: a chain of nothing needs the extra 5 GB: beside at exactly 5 GB' 'beside' $c.Place
# the largest child
New-World
$child = Join-Path $script:w.Dir 'child.avhdx'; Set-Content -Path $child -Value 'xxxxxxxxxx'
Assert-Equal 'largest child: none' 0 (Get-LargestChildBytes)
$script:w.Children = @($child)
Assert-Equal 'largest child: the child file, not the base' (Get-Item $child).Length (Get-LargestChildBytes)
Remove-World

# a full run with the backup in the alternative place
New-World
Use-AltWorld
$null = Invoke-ShrinkDisk -Credential $cred
Assert-Equal 'alt forward: every state reached in order' 'started,merged,backup-made,optimized,clean-retaken,verified' (Read-StatesReached)
Assert-Equal 'alt forward: the backup was in the alternative folder, not beside the disk, while compacting' 'True,False' "$($script:w.AltSeen),$($script:w.BesideSeen)"
Assert-Equal 'alt forward: backup, marker and partials are gone' $false (Test-Leftovers)
Assert-Equal 'alt forward: the alternative folder is left, empty' 0 @(Get-ChildItem $script:w.AltDir -Force).Count
Assert-Equal 'alt forward: the compacted disk is kept' 'small' (Read-Disk)
Assert-Equal 'alt forward: summary says shrunk' $true ($script:ShrinkOutcome -like 'shrunk *')
Assert-Equal 'alt forward: the host line names the choice' $true (@($script:w.Host | Where-Object { $_ -like 'Shrink backup place: alternative*' }).Count -eq 1)
Remove-World
# beside is still chosen and the alternative folder is never made when the disk's drive has room
New-World
$script:w.TwoDrives = $true
$null = Invoke-ShrinkDisk -Credential $cred
Assert-Equal 'beside when there is room: the alternative folder is never made' $false (Test-Path $script:w.AltDir)
Assert-Equal 'beside when there is room: the backup was beside the disk' 'False,True' "$($script:w.AltSeen),$($script:w.BesideSeen)"
Remove-World
# alternative too small / disk drive too small for the merge: a skip that changes nothing and makes no folder
New-World
Use-AltWorld; $script:w.AltFree = 1GB
$null = Invoke-ShrinkDisk -Credential $cred
Assert-Equal 'alt too small: nothing ran, no marker, no folder' '|False|False' "$($script:w.Log -join ',')|$(Test-Leftovers)|$(Test-Path $script:w.AltDir)"
Assert-Equal 'alt too small: the reason names both drives' $true ($script:ShrinkOutcome -like 'skipped (not enough room*drive C:\*drive X:\*')
Remove-World
New-World
Use-AltWorld 1KB
$null = Invoke-ShrinkDisk -Credential $cred
Assert-Equal 'disk drive too small for the merge: skipped, nothing ran' '|False' "$($script:w.Log -join ',')|$(Test-Leftovers)"
Assert-Equal 'disk drive too small for the merge: the reason says so' $true ($script:ShrinkOutcome -like '*still needs 5.0 GB for the merge*')
Remove-World

# a failing step with the backup in the alternative place: the rollback restores the disk bytes from there (no room for a second copy -> in place)
foreach ($where in 'optimize', 'retake', 'verify') {
    New-World
    Use-AltWorld
    $script:w.Fail[$where] = 1
    $null = Invoke-ShrinkDisk -Credential $cred
    Assert-Equal "alt fail at $where : the old disk is back" 'orig' (Read-Disk)
    Assert-Equal "alt fail at $where : clean exists" $true (Test-Checkpoint 'clean')
    Assert-Equal "alt fail at $where : nothing left behind" $false (Test-Leftovers)
    Assert-Equal "alt fail at $where : summary says rolled back" $true ($script:ShrinkOutcome -like 'FAILED and rolled back*')
    Remove-World
}
# every state resumed with the backup in the alternative place (room on the disk's drive for a second copy, and none)
foreach ($free in 100GB, 5GB) {
    foreach ($c in $cases | Where-Object { $_.Backup }) {
        New-World
        Use-AltWorld $free
        Set-ResumeFiles -State $c.State -Disk $c.Disk -Backup $true -Checkpoints $c.Cp -Place 'alternative'
        Assert-Equal "alt $($c.State) free=$($free / 1GB): detected as interrupted" $true (Test-ShrinkInterrupted)
        $answer = Resume-Shrink -Credential $cred
        Assert-Equal "alt $($c.State) free=$($free / 1GB): steps" $c.Steps ($script:w.Log -join ',')
        Assert-Equal "alt $($c.State) free=$($free / 1GB): disk" $c.DiskAfter (Read-Disk)
        Assert-Equal "alt $($c.State) free=$($free / 1GB): result" $true ($answer -like "$($c.Result)*")
        Assert-Equal "alt $($c.State) free=$($free / 1GB): clean exists" $true (Test-Checkpoint 'clean')
        Assert-Equal "alt $($c.State) free=$($free / 1GB): nothing left behind" $false (Test-Leftovers)
        Assert-Equal "alt $($c.State) free=$($free / 1GB): nothing left to resume" $false (Test-ShrinkInterrupted)
        Remove-World
    }
}
# a resume at 'merged' with no copy yet chooses again, now with the merge done (merge need 0)
New-World
Use-AltWorld
Set-ResumeFiles -State 'merged' -Disk 'orig' -Backup $false -Checkpoints @()
$null = Resume-Shrink -Credential $cred
Assert-Equal 'resume at merged: the copy went to the alternative place' 'True,False' "$($script:w.AltSeen),$($script:w.BesideSeen)"
Assert-Equal 'resume at merged: finished and clean' $true ((Test-Checkpoint 'clean') -and -not (Test-Leftovers))
Remove-World
New-World
$script:w.TwoDrives = $true; $script:w.Free = 1KB; $script:w.AltFree = 1KB
Set-ResumeFiles -State 'merged' -Disk 'orig' -Backup $false -Checkpoints @()
$null = Resume-Shrink -Credential $cred
Assert-Equal 'resume at merged with no room anywhere: rolled back to a usable clean, disk untouched' 'orig|True' "$(Read-Disk)|$(Test-Checkpoint 'clean')"
Remove-World
# a stopped cross-drive rollback: the marker says backup-made, the backup is whole, the disk is half copied: the next run rolls back again
New-World
Use-AltWorld
Set-ResumeFiles -State 'backup-made' -Disk 'half-copied' -Backup $true -Checkpoints @() -Place 'alternative'
Set-Content -Path "$($script:w.Disk).restore-partial" -Value 'cut'
$null = Resume-Shrink -Credential $cred
Assert-Equal 'a stopped cross-drive rollback is repeated: the disk is the backup' 'orig' (Read-Disk)
Assert-Equal 'a stopped cross-drive rollback: the restore partial is cleaned too' $false (Test-Leftovers)
Remove-World
# a .partial in either place is cleaned and counts as interrupted
foreach ($place in 'beside', 'alternative') {
    New-World
    Use-AltWorld
    $partial = if ($place -eq 'beside') { "$($script:w.Disk).shrink-backup.partial" } else { New-Item -ItemType Directory -Force -Path $script:w.AltDir | Out-Null; "$(Get-AltBackup).partial" }
    Set-Content -Path $partial -Value 'cut'
    Set-Content -Path "$($script:w.Disk).shrink-state" -Value 'merged'
    $script:w.Checkpoints = @()
    Assert-Equal "$place partial: detected as interrupted" $true (Test-ShrinkInterrupted)
    $null = Resume-Shrink -Credential $cred
    Assert-Equal "$place partial: cleaned" $false (Test-Leftovers)
    Remove-World
}
# the backup in both places: a plain failure naming both files, nothing guessed
New-World
Use-AltWorld
Set-ResumeFiles -State 'optimized' -Disk 'small' -Backup $true -Checkpoints @() -Place 'beside'
Set-ResumeFiles -State 'optimized' -Disk 'small' -Backup $true -Checkpoints @() -Place 'alternative'
$msg = Get-Thrown { Test-ShrinkInterrupted }
Assert-Equal 'both places: the interrupted test fails plainly, naming both files' $true ("$msg" -like "Two disk-shrink backups exist: '*disk.vhdx.shrink-backup' and '*shrink-backup*disk.vhdx.shrink-backup'*")
$msg = Get-Thrown { Resume-Shrink -Credential $cred }
Assert-Equal 'both places: the resume fails plainly and changes nothing' 'True|small|' "$($msg -like 'Two disk-shrink backups exist*')|$(Read-Disk)|$($script:w.Log -join ',')"
Remove-World

# ---- 6d. Slice 673 item 6d review fixes: the marker records the place, a copy on a missing drive is never "no backup", the beside path reads nothing new
function Read-Marker { return ((Get-Content "$($script:w.Disk).shrink-state" -Raw) + '').Trim() }
# the marker format: "<state> <place>", the old "<state>" alone means beside, no marker means no place
New-World
$p = Get-ShrinkPaths
Assert-Equal 'marker: no marker, no place' '|False' "$($p.Place)|$($p.PlaceFromMarker)"
$p.Place = 'alternative'
Set-ShrinkState $p 'merged'
Assert-Equal 'marker: written with the place' 'merged alternative' (Read-Marker)
Assert-Equal 'marker: the state reads back alone' 'merged' (Get-ShrinkState $p)
$p2 = Get-ShrinkPaths
Assert-Equal 'marker: the place reads back' 'alternative|True' "$($p2.Place)|$($p2.PlaceFromMarker)"
Set-Content -Path "$($script:w.Disk).shrink-state" -Value 'backup-made'
$p3 = Get-ShrinkPaths
Assert-Equal 'marker: the old format means beside' 'beside|backup-made' "$($p3.Place)|$(Get-ShrinkState $p3)"
Remove-World
# the place is in the marker before the first byte of the copy is written
New-World
$null = Invoke-ShrinkDisk -Credential $cred
Assert-Equal 'marker at the first byte: beside' 'merged beside' $script:w.MarkerAtCopy
Remove-World
New-World
Use-AltWorld
$null = Invoke-ShrinkDisk -Credential $cred
Assert-Equal 'marker at the first byte: alternative' 'merged alternative' $script:w.MarkerAtCopy
Remove-World
New-World
Use-AltWorld
Set-ResumeFiles -State 'merged' -Disk 'orig' -Backup $false -Checkpoints @()
$null = Resume-Shrink -Credential $cred
Assert-Equal 'marker at the first byte: a resume at merged writes the new choice first' 'merged alternative' $script:w.MarkerAtCopy
Remove-World
# the alternative copy cannot be read (drive missing) at every state that needs it: one plain line, nothing changed
foreach ($state in 'backup-made', 'optimized', 'clean-retaken', 'verified') {
    New-World
    Use-AltWorld
    Set-ResumeFiles -State $state -Disk 'half' -Backup $false -Checkpoints @('clean') -MarkerPlace 'alternative'
    $script:w.AltDriveMissing = $true
    $markerBefore = Read-Marker
    $msg = Get-Thrown { Resume-Shrink -Credential $cred }
    Assert-Equal "drive missing at $state : one plain line" $true ("$msg" -like "the shrink's safety copy should be at *disk.vhdx.shrink-backup but cannot be read (drive missing?): nothing was changed; make the drive available and run again")
    Assert-Equal "drive missing at $state : disk, marker and checkpoints unchanged, no checkpoint calls" "half|$markerBefore||clean" "$(Read-Disk)|$(Read-Marker)|$($script:w.Log -join ',')|$($script:w.Checkpoints -join ',')"
    Assert-Equal "drive missing at $state : no rolled-back, no recovery warning" $false ((Read-Marker) -like 'rolled-back*' -or @($script:w.Warnings | Where-Object { $_ -like '*was recovered*' }).Count -gt 0)
    Assert-Equal "drive missing at $state : still counts as interrupted" $true (Test-ShrinkInterrupted)
    $script:w.AltDriveMissing = $false
    New-Item -ItemType Directory -Force -Path $script:w.AltDir | Out-Null; Set-Content -Path (Get-AltBackup) -Value 'orig'
    $null = Resume-Shrink -Credential $cred
    Assert-Equal "drive back at $state : the run finishes with a clean" $true ((Test-Checkpoint 'clean') -and -not (Test-Leftovers))
    Remove-World
}
# the same inside one run: the other drive vanishes after the copy, then a step fails; the rollback changes nothing
New-World
Use-AltWorld
$script:w.HideAlt = $true; $script:w.Fail['optimize'] = 1
$msg = Get-Thrown { Invoke-ShrinkDisk -Credential $cred }
Assert-Equal 'drive vanishes mid-run: one plain line, not NO usable clean' $true ("$msg" -like "the shrink's safety copy should be at *cannot be read (drive missing?): nothing was changed*" -and "$msg" -notlike '*NO usable*')
Assert-Equal 'drive vanishes mid-run: the disk, the marker and the VM were not touched' 'orig|backup-made alternative|merge' "$(Read-Disk)|$(Read-Marker)|$($script:w.Log -join ',')"
Remove-World
# a missing copy with the drive readable at 'verified' only means the copy was already deleted: the run finishes
New-World
Use-AltWorld
Set-ResumeFiles -State 'verified' -Disk 'small' -Backup $false -Checkpoints @('clean') -MarkerPlace 'alternative'
$null = Resume-Shrink -Credential $cred
Assert-Equal 'verified, copy already deleted, drive readable: finishes and removes the marker' $false (Test-Leftovers)
Remove-World
# beside the disk: a missing copy at backup-made still means "already moved back" (the disk's own drive is readable)
New-World
Set-ResumeFiles -State 'backup-made' -Disk 'orig' -Backup $false -Checkpoints @()
$null = Resume-Shrink -Credential $cred
Assert-Equal 'beside, no copy at backup-made: treated as rolled back, as before' 'merge,retake,verify' ($script:w.Log -join ',')
Remove-World
# the beside path reads nothing new: no alternative drive and no child size when the disk's own drive has room
New-World
$script:w.TwoDrives = $true; $script:w.AltThrows = $true
$script:w.Children = @((Join-Path $script:w.Dir 'vanished.avhdx'))
$null = Invoke-ShrinkDisk -Credential $cred
Assert-Equal 'beside fits: no read of the alternative drive, no child size read, the shrink ran' '0|True' "$($script:w.AltReads)|$($script:ShrinkOutcome -like 'shrunk *')"
Assert-Equal 'beside fits: the host line is the one the old code printed' 1 @($script:w.Host | Where-Object { $_ -like 'Disk file before the shrink: * GB; * GB free on the drive.' }).Count
Remove-World
# beside does not fit and the alternative drive cannot be read: the skip reason says so, nothing changes (first decision)
New-World
Use-AltWorld
$script:w.AltThrows = $true
$null = Invoke-ShrinkDisk -Credential $cred
Assert-Equal 'alt unreadable at the first decision: skipped, nothing ran, no marker' '|False' "$($script:w.Log -join ',')|$(Test-Leftovers)"
Assert-Equal 'alt unreadable at the first decision: the reason names the failure' $true ($script:ShrinkOutcome -like 'skipped (not enough room*could not be read: drive X: is not available*')
Remove-World
# the same at a resume at 'merged': the plain failure path, the disk untouched, a usable clean
New-World
Use-AltWorld
$script:w.AltThrows = $true
Set-ResumeFiles -State 'merged' -Disk 'orig' -Backup $false -Checkpoints @()
$null = Resume-Shrink -Credential $cred
Assert-Equal 'alt unreadable at merged: rolled back, disk untouched, clean exists' 'orig|True' "$(Read-Disk)|$(Test-Checkpoint 'clean')"
Remove-World
# a failed delete of the copy after a cross-drive restore: the disk WAS restored; the message says so, the marker stays, the next run finishes
New-World
Use-AltWorld 5GB
Set-ResumeFiles -State 'backup-made' -Disk 'half' -Backup $true -Checkpoints @() -Place 'alternative'
$script:w.DeleteFails = $true
$msg = Get-Thrown { $null = Resume-Shrink -Credential $cred }
Assert-Equal 'failed delete after the restore: no throw' $null $msg
Assert-Equal 'failed delete after the restore: a warning names the copy and says the next run deletes it' 1 @($script:w.Warnings | Where-Object { $_ -like "the disk was restored from the safety copy, but the copy at '*disk.vhdx.shrink-backup' could not be deleted (the next -UpdateOnly deletes it)*" }).Count
Assert-Equal 'failed delete after the restore: the disk is restored and clean is retaken' 'orig|True|merge,merge,retake,verify' "$(Read-Disk)|$(Test-Checkpoint 'clean')|$($script:w.Log -join ',')"
Assert-Equal 'the cross-drive rollback says what it copies before it copies' 1 @($script:w.Host | Where-Object { $_ -like 'Rolling back: copying the safety copy (* GB) from *disk.vhdx.shrink-backup over the disk * in place...' }).Count
Assert-Equal 'failed delete after the restore: the verified step deletes the copy in the alternative place, marker gone' $false (Test-Leftovers)
Remove-World
New-World
Use-AltWorld 100GB
Set-ResumeFiles -State 'backup-made' -Disk 'half' -Backup $true -Checkpoints @() -Place 'alternative'
$null = Resume-Shrink -Credential $cred
Assert-Equal 'the rollback with room for a second copy also says what it copies' 1 @($script:w.Host | Where-Object { $_ -like 'Rolling back: copying the safety copy (* GB) from *disk.vhdx.shrink-backup to *disk.vhdx.restore-partial, then renaming*' }).Count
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
