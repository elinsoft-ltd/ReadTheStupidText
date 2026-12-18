<#
.SYNOPSIS
  Self-test for the free-memory check before the VM refresh starts the VM (Slice 673 item 5). Needs no VM and no Hyper-V: only the pure decision and message are run;
  the wiring is checked by reading the scripts. Run it in both `powershell` (5.1) and `pwsh`.
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_common.ps1')

$failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ($Expected -ne $Actual) { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

$users = @(
    [pscustomobject]@{ Name = 'claude'; Count = 24; GB = 4.2 },
    [pscustomobject]@{ Name = 'chrome'; Count = 9; GB = 4.0 }
)
Assert-Equal 'enough memory: no problem' $null (Get-StartMemoryProblem -NeedMB 6656 -FreeMB 9000 -TopUsers $users)
Assert-Equal 'exactly enough: no problem' $null (Get-StartMemoryProblem -NeedMB 6656 -FreeMB 6656 -TopUsers $users)
$line = Get-StartMemoryProblem -NeedMB 6656 -FreeMB 3100 -TopUsers $users
Write-Host "Sample message: $line"
Assert-Equal 'names the needed MB' $true ($line -like '*needs 6656 MB*')
Assert-Equal 'names the free MB' $true ($line -like '*only 3100 MB free*')
Assert-Equal 'names the users with count and GB' $true ($line -like '*24 claude 4.2 GB, 9 chrome 4.0 GB*')
Assert-Equal 'is one line' $false ($line -match "[\r\n]")
Assert-Equal 'no users: still a message' $true ([bool](Get-StartMemoryProblem -NeedMB 6656 -FreeMB 100))
Assert-Equal 'no users: no empty users list' $false ((Get-StartMemoryProblem -NeedMB 6656 -FreeMB 100) -like '*Largest*')
Assert-Equal 'the needed amount is the VM size plus the headroom' 6656 ([int]($script:VmMemoryBytes / 1MB) + $script:StartHeadroomMB)

# Wiring: the check runs first on the -UpdateOnly path (before any state changes) and before the full build deletes the old VM; both files the elevated runner copies hold it.
$vm = Get-Content (Join-Path $PSScriptRoot 'New-TestVm.ps1') -Raw
$ready = $vm.IndexOf('function Assert-UpdateOnlyReady')
$check = $vm.IndexOf('Assert-HostMemoryForVm', $ready)
Assert-Equal 'the update path calls the check' $true ($check -gt $ready)
Assert-Equal 'the check comes before the checkpoint repair' $true ($check -lt $vm.IndexOf('Repair-CheckpointNames', $ready))
$build = $vm.IndexOf('Assert-HostMemoryForVm', $vm.IndexOf('# ---- main ----'))
Assert-Equal 'the full build calls the check' $true ($build -gt 0)
Assert-Equal 'the full build checks before Remove-ExistingVm' $true ($build -lt $vm.IndexOf('    Remove-ExistingVm', $build))
$common = Get-Content (Join-Path $PSScriptRoot '_common.ps1') -Raw
$boot = $vm.IndexOf('function New-CleanFromBoot')
$bootEnd = $vm.IndexOf('function Assert-CleanVerified', $boot)
Assert-Equal 'New-CleanFromBoot has no memory check (a recovery path only tries Start-VM)' $true ($vm.Substring($boot, $bootEnd - $boot) -notmatch 'Assert-HostMemoryForVm|Get-HostMemoryProblemForVm')
$verified = $vm.IndexOf('function Assert-CleanVerified')
Assert-Equal 'Assert-CleanVerified restores without the memory check' $true ($vm.IndexOf('Restore-CleanCheckpoint -Start -SkipMemoryCheck', $verified) -gt $verified)
Assert-Equal 'Restore-CleanCheckpoint has -SkipMemoryCheck' $true ($common -match 'if \(-not \$SkipMemoryCheck\) \{ Assert-HostMemoryForVm \}; Start-VM')
$skip = $vm.IndexOf('function Get-ShrinkSkipReason')
$skipEnd = $vm.IndexOf('function Start-ShrinkMachine', $skip)
Assert-Equal 'the shrink skip reason checks memory before the first change' $true ($vm.Substring($skip, $skipEnd - $skip) -match 'Get-HostMemoryProblemForVm')
$wake = $vm.IndexOf('function Wake-VmForShutdown')
Assert-Equal 'Wake-VmForShutdown checks memory inside the try, before its Start-VM' $true ($vm.IndexOf('try { Assert-HostMemoryForVm; Start-VM', $wake) -gt $wake)
Assert-Equal 'Restore-CleanCheckpoint -Start checks memory before Start-VM unless told not to' $true ($common -match 'if \(\$Start\) \{ if \(-not \$SkipMemoryCheck\)')

# Get-HostMemoryProblemForVm with the host stubbed: Running -> $null; Off -> the problem line, or $null when there is room.
$script:state = 'Running'; $script:freeKB = 100KB
function Get-VM { [CmdletBinding()] param($Name) return [pscustomobject]@{ State = $script:state } }
function Get-VMMemory { [CmdletBinding()] param($VMName) return [pscustomobject]@{ Startup = 6GB } }
function Get-CimInstance { param($ClassName) return [pscustomobject]@{ FreePhysicalMemory = $script:freeKB } }
function Get-TopMemoryUsers { return @() }
Assert-Equal 'a running VM has no memory problem' $null (Get-HostMemoryProblemForVm)
$script:state = 'Off'
$problem = Get-HostMemoryProblemForVm
Assert-Equal 'an off VM with 100 MB free has a problem naming needed and free' $true ($problem -like '*needs 6656 MB, only 0 MB free*' -or $problem -like '*needs 6656 MB, only 100 MB free*')
$script:freeKB = 7000MB / 1KB
Assert-Equal 'an off VM with room has no problem' $null (Get-HostMemoryProblemForVm)
Assert-Equal 'a running VM skips the check with a log line' $true ((Get-Content (Join-Path $PSScriptRoot '_common.ps1') -Raw) -match '(?s)function Assert-HostMemoryForVm.*?if \(Test-VmIsRunning\) \{ Write-Host .Free-memory check skipped')

if ($failed) { Write-Host "$failed refresh-memory checks failed (PowerShell $($PSVersionTable.PSVersion))."; exit 1 }
Write-Host "All refresh-memory checks pass (PowerShell $($PSVersionTable.PSVersion))."
exit 0
