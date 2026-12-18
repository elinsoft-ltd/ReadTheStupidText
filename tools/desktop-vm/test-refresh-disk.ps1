<#
.SYNOPSIS
  Self-test for the free-disk check before the VM refresh or build starts the VM, the paused-VM message and the VM storage folder (Slice 673 item 6 a, b, c).
  Needs no VM: the pure decisions are run; the wiring is checked by reading the scripts. Run it in both `powershell` (5.1) and `pwsh`.
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_common.ps1')

$failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ($Expected -ne $Actual) { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

# (a) the decision and the line
Assert-Equal 'enough room: no problem' $null (Get-StartDiskProblem -Drive 'C:' -NeedBytes 30GB -FreeBytes 60GB)
Assert-Equal 'exactly enough: no problem' $null (Get-StartDiskProblem -Drive 'C:' -NeedBytes 30GB -FreeBytes 30GB)
$line = Get-StartDiskProblem -Drive 'D:' -NeedBytes 30GB -FreeBytes ([long](21.5 * 1GB))
Write-Host "Sample disk message: $line"
Assert-Equal 'names the drive' $true ($line -like '*drive D: needs*')
Assert-Equal 'names the needed GB' $true ($line -like '*needs 30.0 GB*')
Assert-Equal 'names the free GB' $true ($line -like '*only 21.5 GB free*')
Assert-Equal 'says nothing was started or changed' $true ($line -like '*the VM was not started and nothing was changed.')
Assert-Equal 'is one line' $false ($line -match "[\r\n]")
Assert-Equal 'the refresh need is 30 GB' 30GB $script:RefreshDiskNeedBytes
Assert-Equal 'the build need is 30 GB' 30GB $script:BuildDiskNeedBytes

# (b) the paused message
$pm = Get-PausedVmProblem -State 'PausedCritical' -Drive 'C:' -FreeBytes ([long](0.3 * 1GB))
Write-Host "Sample paused message: $pm"
Assert-Equal 'PausedCritical gives a message' $true ([bool]$pm)
Assert-Equal 'the message names the state' $true ($pm -like '*PausedCritical*')
Assert-Equal 'the message names the drive and its free GB' $true ($pm -like '*drive C: has 0.3 GB free*')
Assert-Equal 'the message says what to do' $true ($pm -like '*Free space on drive C: and run it again.')
Assert-Equal 'the message is one line' $false ($pm -match "[\r\n]")
foreach ($s in 'Running', 'Off', 'Saved', 'Paused', 'Starting', 'Stopping', 'Saving', 'Resuming') {
    Assert-Equal "$s gives no paused message" $null (Get-PausedVmProblem -State $s -Drive 'C:' -FreeBytes 0)
}

# the impure wrappers, with the host stubbed
$script:state = 'Running'; $script:freeBytes = 0.3GB; $script:shots = 0
function Get-VM { [CmdletBinding()] param($Name) return [pscustomobject]@{ State = $script:state } }
function Get-VMHardDiskDrive { [CmdletBinding()] param($VMName) return [pscustomobject]@{ Path = 'C:\RtstDesktopVm\vm\Virtual Hard Disks\disk.vhdx' } }
function Get-FreeBytes([string] $path) { return [long]$script:freeBytes }
function Save-VmScreenshot { param($Reason) $script:shots++; return "C:\screens\x-$Reason.png" }
function Get-Thrown([scriptblock]$Code) { try { & $Code | Out-Null; return $null } catch { return $_.Exception.Message } }
Assert-Equal 'the VM disk drive is read from Hyper-V' 'C:\' (Get-VmDiskRoot)
Assert-Equal 'a running VM: no throw' $null (Get-Thrown { Assert-VmNotPaused })
$script:state = 'PausedCritical'
$msg = Get-Thrown { Assert-VmNotPaused }
Assert-Equal 'a PausedCritical VM throws the plain line with the screen' $true ($msg -like "Hyper-V paused the VM*drive C: has 0.3 GB free*; screen: C:\screens\x-paused.png")
Assert-Equal 'it took the screenshot once' 1 $script:shots
$msg = Get-Thrown { Step-StallWatch -Watch (New-StallWatch -What 'test') }
Assert-Equal 'Step-StallWatch (every wait) throws it at once' $true ($msg -like 'Hyper-V paused the VM*')
$script:state = 'Running'
$script:freeBytes = 10GB
Assert-Equal 'Assert-DiskRoomForVm throws when short' $true ((Get-Thrown { Assert-DiskRoomForVm -Root 'D:\' -NeedBytes 30GB }) -like '*drive D: needs 30.0 GB, only 10.0 GB free*')
Assert-Equal 'Assert-DiskRoomForVm passes with room' $null (Get-Thrown { Assert-DiskRoomForVm -Root 'C:\' -NeedBytes 8GB })
Assert-Equal 'a reclaimed old VM counts as room' $null (Get-Thrown { Assert-DiskRoomForVm -Root 'C:\' -NeedBytes 30GB -ReclaimBytes 25GB })

# wiring, read from the scripts
function Get-FunctionBody([string]$Text, [string]$Name) {
    $start = $Text.IndexOf("function $Name")
    $end = $Text.IndexOf("`nfunction ", $start + 10)
    if ($end -lt 0) { $end = $Text.Length }
    return $Text.Substring($start, $end - $start)
}
$vm = Get-Content (Join-Path $PSScriptRoot 'New-TestVm.ps1') -Raw
$common = Get-Content (Join-Path $PSScriptRoot '_common.ps1') -Raw
$update = Get-FunctionBody $vm 'Update-CleanImage'
$mem = $update.IndexOf('Assert-HostMemoryForVm')
$disk = $update.IndexOf('Assert-DiskRoomForVm -Root (Get-VmDiskRoot) -NeedBytes $script:RefreshDiskNeedBytes')
$restore = $update.IndexOf('Restore-CleanCheckpoint -Start')
Assert-Equal 'the refresh checks disk room beside the memory check, before its own restore' $true ($mem -ge 0 -and $disk -gt $mem -and $disk -lt $restore)
$main = $vm.IndexOf('# ---- main ----')
$build = $vm.IndexOf('Assert-DiskRoomForVm', $main)
Assert-Equal 'the full build checks disk room before Remove-ExistingVm' $true ($build -gt 0 -and $build -lt $vm.IndexOf('    Remove-ExistingVm', $build))
Assert-Equal 'the full build sizes the check on the storage folder drive' $true ($vm.Substring($build, 160) -like '*GetPathRoot($VmStorageDir)*BuildDiskNeedBytes*')
foreach ($name in 'Assert-UpdateOnlyReady', 'Wake-VmForShutdown', 'New-CleanFromBoot', 'Assert-CleanVerified', 'Undo-Shrink', 'Resume-Shrink') {
    Assert-Equal "$name has no disk check (recovery path)" $true ((Get-FunctionBody $vm $name) -notmatch 'Assert-DiskRoomForVm')
}
Assert-Equal 'Restore-CleanCheckpoint has no disk check' $true ((Get-FunctionBody $common 'Restore-CleanCheckpoint') -notmatch 'Assert-DiskRoomForVm')
Assert-Equal 'Step-StallWatch calls Assert-VmNotPaused' $true ((Get-FunctionBody $common 'Step-StallWatch') -match 'Assert-VmNotPaused')
Assert-Equal 'Get-FreeBytes is defined once (in _common.ps1)' $true (([regex]::Matches($vm, 'function Get-FreeBytes')).Count -eq 0 -and ([regex]::Matches($common, 'function Get-FreeBytes')).Count -eq 1)

# (c) the VM storage folder
Assert-Equal 'the default VM storage folder is on C:' 'C:\RtstDesktopVm\vm' $script:DefaultVmStorageDir
Assert-Equal 'New-TestVm takes -VmStorageDir' $true ($vm -match '\[string\] \$VmStorageDir')
Assert-Equal 'no <VmRoot>\vm path is left in New-TestVm.ps1' $true ($vm -notmatch "Join-Path \`$VmRoot 'vm'" -and $vm -notmatch "VmRoot 'vm\\")
Assert-Equal 'New-VmShell creates the VM under the storage folder' $true ((Get-FunctionBody $vm 'New-VmShell') -match '-Path \$VmStorageDir')
Assert-Equal 'no recursive Remove-Item is aimed at the storage folder or VmRoot' $false ($vm -match '(?i)Remove-Item[^\r\n]*\$(VmStorageDir|VmRoot)[^\r\n]*-Recurse|Remove-Item[^\r\n]*-Recurse[^\r\n]*\$(VmStorageDir|VmRoot)')
Assert-Equal 'the full build puts disk.vhdx in the storage folder' $true ($vm -match "Join-Path \`$VmStorageDir 'disk.vhdx'")

# -VmStorageDir validation (pure)
$def = 'C:\RtstDesktopVm\vm'
Assert-Equal 'empty means the default' $def (Resolve-VmStorageDir -Value '' -Default $def)
Assert-Equal 'a good folder is kept (trailing slash trimmed)' 'D:\vms\x' (Resolve-VmStorageDir -Value 'D:/vms/x/' -Default $def)
Assert-Equal 'dots are resolved' 'D:\vms\y' (Resolve-VmStorageDir -Value 'D:\vms\x\..\y' -Default $def)
foreach ($bad in 'C:\', 'C:/', 'C:\.', 'C:\x\..', 'D:', 'rel\path', '..\x', '   ', '\\server\share\x', 'vm') {
    $m = Get-Thrown { Resolve-VmStorageDir -Value $bad -Default $def }
    Assert-Equal "refused: [$bad]" $true ([bool]$m -and $m -like '-VmStorageDir*' -and $m -notmatch "[\r\n]")
}

# reclaimable bytes (pure)
$f = @([pscustomobject]@{ Path = 'C:\a\disk.vhdx'; Length = 10GB }, [pscustomobject]@{ Path = 'c:\b\x.avhdx'; Length = 2GB }, [pscustomobject]@{ Path = 'D:\old\disk.vhdx'; Length = 25GB })
Assert-Equal 'same drive: the sum (drive letter case ignored)' ([long]12GB) (Get-ReclaimableBytes -Files $f -TargetRoot 'C:\')
Assert-Equal 'other drive: 0' ([long]0) (Get-ReclaimableBytes -Files $f -TargetRoot 'E:\')
Assert-Equal 'only the other drive counts for D:' ([long]25GB) (Get-ReclaimableBytes -Files $f -TargetRoot 'D:\')
Assert-Equal 'no files: 0' ([long]0) (Get-ReclaimableBytes -Files @() -TargetRoot 'C:\')

# finding 2: the stray-file check runs before the old VM is touched
$prePos = $vm.IndexOf('Assert-NewDiskPathFree -DiskPath', $main)
Assert-Equal 'the target-path check runs before Remove-ExistingVm' $true ($prePos -gt 0 -and $prePos -lt $vm.IndexOf('    Remove-ExistingVm', $main))

# the deletable rule (pure): inside the VM's own folder AND a name this script's builds make; no other VM is ever read
$folder = 'C:\RtstDesktopVm\vm'
function Get-Kept([string[]]$Paths, [string]$Folder) { return (@(Select-DeletableVmFiles -Paths $Paths -VmFolder $Folder) -join '|') }
Assert-Equal 'inside the folder with the script name: deletable' 'C:\RtstDesktopVm\vm\Virtual Hard Disks\disk.vhdx|C:\RtstDesktopVm\vm\Virtual Hard Disks\disk_332BB567-2D32.avhdx' (Get-Kept @('C:\RtstDesktopVm\vm\Virtual Hard Disks\disk.vhdx', 'C:\RtstDesktopVm\vm\Virtual Hard Disks\disk_332BB567-2D32.avhdx') $folder)
Assert-Equal 'a shared base outside the folder is kept' '' (Get-Kept @('C:\templates\base.vhdx', 'D:\RtstDesktopVm\vm\disk.vhdx') $folder)
Assert-Equal 'inside the folder under another name is kept' '' (Get-Kept @('C:\RtstDesktopVm\vm\Virtual Hard Disks\template.vhdx', 'C:\RtstDesktopVm\vm\disk.vhdx.bak', 'C:\RtstDesktopVm\vm\mydisk.vhdx', 'C:\RtstDesktopVm\vm\disk_x.vhdx') $folder)
Assert-Equal 'the prefix trap (vm2 beside vm) is kept' '' (Get-Kept @('C:\RtstDesktopVm\vm2\disk.vhdx') $folder)
Assert-Equal 'a dotted escape out of the folder is kept' '' (Get-Kept @('C:\RtstDesktopVm\vm\..\other\disk.vhdx') $folder)
Assert-Equal 'a drive-root folder: nothing deletable' '' (Get-Kept @('C:\disk.vhdx', 'C:\x\disk.vhdx') 'C:\')
Assert-Equal 'a drive-root folder without the slash: nothing deletable' '' (Get-Kept @('C:\disk.vhdx') 'C:')
Assert-Equal 'an empty folder: nothing deletable' '' (Get-Kept @('C:\RtstDesktopVm\vm\disk.vhdx') '')
Assert-Equal 'a relative folder: nothing deletable' '' (Get-Kept @('C:\RtstDesktopVm\vm\disk.vhdx') 'vm')
Assert-Equal 'case-insensitive on folder and name' 'c:\rtstdesktopvm\VM\DISK.VHDX|C:\RTSTDESKTOPVM\vm\Disk_A.AVHDX' (Get-Kept @('c:\rtstdesktopvm\VM\DISK.VHDX', 'C:\RTSTDESKTOPVM\vm\Disk_A.AVHDX') $folder)
Assert-Equal 'a trailing slash on the folder is fine' 'C:\RtstDesktopVm\vm\disk.vhdx' (Get-Kept @('C:\RtstDesktopVm\vm\disk.vhdx') 'C:\RtstDesktopVm\vm\')
Assert-Equal 'no paths: nothing' '' (Get-Kept @() $folder)
# the New-VM -Path layout: VM folder T\vm\<VmName>, disks directly in T\vm
function Get-KeptNamed([string[]]$Paths, [string]$Folder, [string]$Name) { return (@(Select-DeletableVmFiles -Paths $Paths -VmFolder $Folder -VmName $Name) -join '|') }
$nf = 'C:\T\vm\rtst-desktop-test'
Assert-Equal 'New-VM layout: disk and checkpoint directly in the parent are deletable' 'C:\T\vm\disk.vhdx|C:\T\vm\disk_x.avhdx' (Get-KeptNamed @('C:\T\vm\disk.vhdx', 'C:\T\vm\disk_x.avhdx') $nf 'rtst-desktop-test')
Assert-Equal 'New-VM layout: name match is case-insensitive' 'C:\T\vm\disk.vhdx' (Get-KeptNamed @('C:\T\vm\disk.vhdx') $nf 'RTST-Desktop-Test')
Assert-Equal 'New-VM layout: another subfolder of the parent is kept' '' (Get-KeptNamed @('C:\T\vm\other\disk.vhdx') $nf 'rtst-desktop-test')
Assert-Equal 'New-VM layout: another name in the parent is kept' '' (Get-KeptNamed @('C:\T\vm\template.vhdx') $nf 'rtst-desktop-test')
Assert-Equal 'folder leaf is not the VM name: parent files kept' '' (Get-KeptNamed @('C:\T\vm\disk.vhdx') 'C:\T\vm\something-else' 'rtst-desktop-test')
Assert-Equal 'no VM name: parent files kept' '' (Get-Kept @('C:\T\vm\disk.vhdx') $nf)
Assert-Equal 'parent is a drive root: kept' '' (Get-KeptNamed @('C:\disk.vhdx') 'C:\rtst-desktop-test' 'rtst-desktop-test')
Assert-Equal 'a dotted escape from the parent is kept' '' (Get-KeptNamed @('C:\T\vm\..\disk.vhdx') $nf 'rtst-desktop-test')
Assert-Equal 'the moved layout still works with a name' 'C:\RtstDesktopVm\vm\Virtual Hard Disks\disk.vhdx' (Get-KeptNamed @('C:\RtstDesktopVm\vm\Virtual Hard Disks\disk.vhdx') $folder 'rtst-desktop-test')
$sample = @(
    [pscustomobject]@{ Path = 'C:\RtstDesktopVm\vm\Virtual Hard Disks\disk.vhdx'; Length = 10GB }, [pscustomobject]@{ Path = 'C:\RtstDesktopVm\vm\Virtual Hard Disks\disk_A.avhdx'; Length = 2GB },
    [pscustomobject]@{ Path = 'C:\templates\base.vhdx'; Length = 20GB })
$deletable = @(Select-DeletableVmFiles -Paths @($sample | ForEach-Object Path) -VmFolder $folder)
$kept = @($sample | Where-Object { $deletable -contains $_.Path })
Assert-Equal 'the reclaim sum counts only the filtered list' ([long]12GB) (Get-ReclaimableBytes -Files $kept -TargetRoot 'C:\')
Assert-Equal 'the redesign: no other VM is read anywhere' $false ($common -match 'Get-OtherVmDiskPaths' -or $vm -match 'Get-OtherVmDiskPaths')

# finding 3: Remove-OldVmFiles tries every file, retries a locked one, then throws once naming all leftovers (stub delete, no real lock)
$dt = Join-Path ([IO.Path]::GetTempPath()) ("rtst-del-test-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $dt -Force | Out-Null
$f1 = "$dt\one.vhdx"; $f2 = "$dt\two.avhdx"; $f3 = "$dt\three.avhdx"
foreach ($p in $f1, $f2, $f3) { Set-Content -LiteralPath $p -Value 'x' }
try {
    $script:OldVmFileDeleteSeconds = 2
    function Remove-Item { [CmdletBinding()] param($LiteralPath, [switch]$Force) if ($LiteralPath -eq $f1 -or $LiteralPath -eq $f3) { throw 'in use' }; Microsoft.PowerShell.Management\Remove-Item -LiteralPath $LiteralPath -Force }
    $m = Get-Thrown { Remove-OldVmFiles -Files @($f1, $f2, $f3) }
    Assert-Equal 'the later file is still deleted after the first one failed' $false (Test-Path -LiteralPath $f2)
    Assert-Equal 'one throw names every leftover' $true ($m -like '*could not be deleted*' -and $m -like "*$f1*" -and $m -like "*$f3*" -and $m -notlike "*$f2*" -and $m -like '*delete them and run again*')
}
finally {
    Microsoft.PowerShell.Management\Remove-Item -LiteralPath Function:\Remove-Item -ErrorAction SilentlyContinue
    foreach ($p in $f1, $f2, $f3) { if (Test-Path -LiteralPath $p) { Microsoft.PowerShell.Management\Remove-Item -LiteralPath $p -Force } }
    if (Test-Path -LiteralPath $dt) { Microsoft.PowerShell.Management\Remove-Item -LiteralPath $dt -Force }
}
$script:OldVmFileDeleteSeconds = 60

# the real Remove-ExistingVm / Get-ReclaimableVmBytes with Hyper-V stubbed: only the listed files go, the folder and a decoy stay
Invoke-Expression (Get-FunctionBody $vm 'Remove-ExistingVm')
Invoke-Expression (Get-FunctionBody $vm 'Get-ReclaimableVmBytes')
Invoke-Expression (Get-FunctionBody $vm 'Assert-NewDiskPathFree')
Invoke-Expression (Get-FunctionBody $vm 'Get-OldVmFilesForBuild')
Assert-Equal 'Remove-OldVmFiles says what it waits for' $true ((Get-FunctionBody $common 'Remove-OldVmFiles') -match 'Deleting \$\(\$left\.Count\) old VM disk files \(waits up to' -and (Get-FunctionBody $common 'Remove-OldVmFiles') -match 'Still waiting for')
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("rtst-disk-test-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path "$tmp\vm\Virtual Hard Disks" -Force | Out-Null
$disk = "$tmp\vm\Virtual Hard Disks\disk.vhdx"; $child = "$tmp\vm\Virtual Hard Disks\disk_A.avhdx"; $decoy = "$tmp\vm\decoy.txt"
New-Item -ItemType Directory -Path "$tmp\shared" -Force | Out-Null
$shared = "$tmp\shared\base.vhdx"; $oddName = "$tmp\vm\Virtual Hard Disks\template.vhdx"
Set-Content -LiteralPath $disk -Value 'base'; Set-Content -LiteralPath $child -Value 'child'; Set-Content -LiteralPath $decoy -Value 'keep me'
Set-Content -LiteralPath $shared -Value 'shared base'; Set-Content -LiteralPath $oddName -Value 'other name'
try {
    $script:state = 'Off'; $script:removed = 0; $script:filesAtRemove = $null
    function Get-VM { [CmdletBinding()] param($Name) return [pscustomobject]@{ State = $script:state; Path = "$tmp\vm" } }
    function Get-VmDiskChainInfo { param($VmName, [switch]$Strict) return ,@(
        [pscustomobject]@{ Path = $child; IsParent = $false }, [pscustomobject]@{ Path = $disk; IsParent = $true },
        [pscustomobject]@{ Path = $shared; IsParent = $true }, [pscustomobject]@{ Path = $oddName; IsParent = $true },
        [pscustomobject]@{ Path = "$tmp\vm\Virtual Hard Disks\disk_gone.avhdx"; IsParent = $false }) }
    $script:VmName = 'stub-vm'
    $realList = Get-OldVmFiles 3>$null   # a variable: the call returns one array object
    Assert-Equal 'the real Get-OldVmFiles lists only own-folder script-named files, no other VM read' "$child|$disk|$tmp\vm\Virtual Hard Disks\disk_gone.avhdx" ($realList -join '|')
    function Stop-VM { [CmdletBinding()] param($Name, [switch]$TurnOff, [switch]$Force) }
    function Get-VMCheckpoint { [CmdletBinding()] param($VMName) }
    function Remove-VMCheckpoint { [CmdletBinding()] param([Parameter(ValueFromPipeline)]$InputObject, $Confirm) process {} }
    function Remove-VM { [CmdletBinding()] param($Name, [switch]$Force) $script:removed++; $script:filesAtRemove = (Test-Path -LiteralPath $disk) }
    $Force = $false; $VmStorageDir = "$tmp\vm"
    $old = Get-OldVmFilesForBuild
    Assert-Equal 'no -Force: the old list is empty (nothing read)' 0 @($old).Count
    Assert-Equal 'no -Force: reclaim 0' ([long]0) (Get-ReclaimableVmBytes -OldFiles $old)
    Assert-Equal 'no -Force: it throws and deletes nothing' $true ((Get-Thrown { Remove-ExistingVm -Files $old }) -like '*Use -Force*' -and (Test-Path -LiteralPath $disk))
    $Force = $true; $VmStorageDir = "$tmp\vm"
    $old = Get-OldVmFilesForBuild 3>$null
    Assert-Equal 'the build list is read once and is the filtered one' 3 @($old).Count
    Assert-Equal 'reclaim counts the filtered files on the target drive only' ([long](Get-Item -LiteralPath $disk).Length + (Get-Item -LiteralPath $child).Length) (Get-ReclaimableVmBytes -OldFiles $old)
    Remove-ExistingVm -Files $old
    Assert-Equal 'Remove-VM ran once, before any file was deleted' $true ($script:removed -eq 1 -and $script:filesAtRemove)
    Assert-Equal 'the old disk files are gone' $false ((Test-Path -LiteralPath $disk) -or (Test-Path -LiteralPath $child))
    Assert-Equal 'the decoy, the shared base, the other-named file and the folders survive' $true ((Test-Path -LiteralPath $decoy) -and (Test-Path -LiteralPath $shared) -and (Test-Path -LiteralPath $oddName) -and (Test-Path -LiteralPath "$tmp\vm\Virtual Hard Disks"))
    Set-Content -LiteralPath $disk -Value 'someone else'
    Assert-Equal 'a disk.vhdx in the way: one plain line naming it, file kept' $true ((Get-Thrown { Assert-NewDiskPathFree -DiskPath $disk -OldFiles @("$tmp\other.vhdx") }) -like "*$disk*already exists and does not belong to the VM*" -and (Test-Path -LiteralPath $disk))
    Assert-Equal 'a stray target file: throws and Remove-VM was never called (the old VM is intact)' $true ($script:removed -eq 1)
    Assert-Equal 'the old VM owns the file at the path (any case): passes' $null (Get-Thrown { Assert-NewDiskPathFree -DiskPath $disk -OldFiles @($disk.ToUpper()) })
    Assert-Equal 'after the delete a file still there: a different, true line' $true ((Get-Thrown { Assert-NewDiskPathFree -DiskPath $disk -AfterDelete }) -like "*could not be deleted, still in use*")
    Remove-Item -LiteralPath $disk -Force
    Assert-Equal 'no file in the way: passes' $null (Get-Thrown { Assert-NewDiskPathFree -DiskPath $disk })
    Assert-Equal 'no file after the delete: passes' $null (Get-Thrown { Assert-NewDiskPathFree -DiskPath $disk -AfterDelete })
    $script:state = $null
    function Get-VM { [CmdletBinding()] param($Name) return $null }
    $old = Get-OldVmFilesForBuild
    Assert-Equal 'no old VM: no list, reclaim 0' ([long]0) ((Get-ReclaimableVmBytes -OldFiles $old) + @($old).Count)
    Remove-ExistingVm -Files $old
    Assert-Equal 'no old VM: nothing deleted' $true (Test-Path -LiteralPath $decoy)
}
finally {
    foreach ($p in $disk, $child, $decoy, $shared, $oddName) { if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Force } }
    foreach ($p in "$tmp\shared", "$tmp\vm\Virtual Hard Disks", "$tmp\vm", $tmp) { if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Force } }
}

# the stubbed full-build flow with the New-VM layout: VM path <T>\vm\rtst-desktop-test, disks directly in <T>\vm
$tmp2 = Join-Path ([IO.Path]::GetTempPath()) ("rtst-disk-test2-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path "$tmp2\vm\rtst-desktop-test" -Force | Out-Null
New-Item -ItemType Directory -Path "$tmp2\vm\other" -Force | Out-Null
$nDisk = "$tmp2\vm\disk.vhdx"; $nChild = "$tmp2\vm\disk_x.avhdx"; $nOther = "$tmp2\vm\other\disk.vhdx"; $nTpl = "$tmp2\vm\template.vhdx"
foreach ($p in $nDisk, $nChild, $nOther, $nTpl) { Set-Content -LiteralPath $p -Value 'x' }
try {
    $script:removed = 0
    function Get-VM { [CmdletBinding()] param($Name) return [pscustomobject]@{ State = 'Off'; Path = "$tmp2\vm\rtst-desktop-test" } }
    function Get-VmDiskChainInfo { param($VmName, [switch]$Strict) return ,@(
        [pscustomobject]@{ Path = $nChild; IsParent = $false }, [pscustomobject]@{ Path = $nDisk; IsParent = $true },
        [pscustomobject]@{ Path = $nOther; IsParent = $true }, [pscustomobject]@{ Path = $nTpl; IsParent = $true }) }
    function Remove-VM { [CmdletBinding()] param($Name, [switch]$Force) $script:removed++ }
    $script:VmName = 'rtst-desktop-test'; $Force = $true; $VmStorageDir = "$tmp2\vm"
    $old = Get-OldVmFilesForBuild 3>$null
    Assert-Equal 'New-VM layout flow: the list is the disk and the checkpoint only' "$nChild|$nDisk" (@($old) -join '|')
    Assert-Equal 'New-VM layout flow: the pre-check passes with the old disk in the way' $null (Get-Thrown { Assert-NewDiskPathFree -DiskPath $nDisk -OldFiles $old })
    Remove-ExistingVm -Files $old
    Assert-Equal 'New-VM layout flow: old disk deleted, others kept, after-delete check passes' $true ($script:removed -eq 1 -and -not (Test-Path -LiteralPath $nDisk) -and -not (Test-Path -LiteralPath $nChild) -and (Test-Path -LiteralPath $nOther) -and (Test-Path -LiteralPath $nTpl) -and $null -eq (Get-Thrown { Assert-NewDiskPathFree -DiskPath $nDisk -AfterDelete }))
}
finally {
    foreach ($p in $nDisk, $nChild, $nOther, $nTpl) { if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Force } }
    foreach ($p in "$tmp2\vm\other", "$tmp2\vm\rtst-desktop-test", "$tmp2\vm", $tmp2) { if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Force } }
}

if ($failed) { Write-Host "$failed refresh-disk checks failed (PowerShell $($PSVersionTable.PSVersion))."; exit 1 }
Write-Host "All refresh-disk checks pass (PowerShell $($PSVersionTable.PSVersion))."
exit 0
