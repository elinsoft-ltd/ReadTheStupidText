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
Assert-Equal 'the needed amount is the given size plus the headroom (6 GB)' 6656 (Get-StartMemoryNeedMB -Bytes 6GB)
Assert-Equal 'the needed amount follows the size given (4 GB)' 4608 (Get-StartMemoryNeedMB -Bytes 4GB)
Assert-Equal 'the build size is 6 GB' 6656 (Get-StartMemoryNeedMB -Bytes $script:VmMemoryBytes)

# Wiring, read from the scripts: the check runs only where a run makes its own first, planned VM start, never on a recovery path.
function Get-FunctionBody([string]$Text, [string]$Name, [string]$Next) {
    $start = $Text.IndexOf("function $Name")
    $end = $Text.IndexOf("`nfunction ", $start + 10)
    if ($end -lt 0) { $end = $Text.Length }
    return $Text.Substring($start, $end - $start)
}
$vm = Get-Content (Join-Path $PSScriptRoot 'New-TestVm.ps1') -Raw
$common = Get-Content (Join-Path $PSScriptRoot '_common.ps1') -Raw
$update = Get-FunctionBody $vm 'Update-CleanImage' 'Invoke-OnlineBuild'
$ready = $update.IndexOf('Assert-UpdateOnlyReady')
$gate = $update.IndexOf('Assert-HostMemoryForVm -Bytes (Get-VmStartupBytes)')
$restore = $update.IndexOf('Restore-CleanCheckpoint -Start')
Assert-Equal 'the refresh checks the VM startup size' $true ($gate -gt 0)
Assert-Equal 'the refresh checks after Assert-UpdateOnlyReady (repairs and shrink recovery come first)' $true ($gate -gt $ready -and $ready -ge 0)
Assert-Equal 'the refresh checks right before its own Restore-CleanCheckpoint -Start' $true ($gate -lt $restore -and $restore -gt 0)
Assert-Equal 'nothing but a comment and one line sits between the check and the restore' $true ($update.Substring($gate, $restore - $gate) -notmatch 'Enable-|Invoke-|Set-|Remove-|Stop-')
$build = $vm.IndexOf('Assert-HostMemoryForVm -Bytes $script:VmMemoryBytes', $vm.IndexOf('# ---- main ----'))
Assert-Equal 'the full build checks with the build size' $true ($build -gt 0)
Assert-Equal 'the full build checks before Remove-ExistingVm' $true ($build -lt $vm.IndexOf('    Remove-ExistingVm', $build))
Assert-Equal 'the shrink skip reason checks the VM startup size' $true ((Get-FunctionBody $vm 'Get-ShrinkSkipReason' 'Start-ShrinkMachine') -match 'Get-HostMemoryProblemForVm -Bytes \(Get-VmStartupBytes\)')
foreach ($pair in @(('Assert-UpdateOnlyReady', 'Publish-NewCheckpoint'), ('Wake-VmForShutdown', 'Stop-VmGracefully'), ('New-CleanFromBoot', 'Assert-CleanVerified'),
        ('Assert-CleanVerified', 'Undo-Shrink'), ('Undo-Shrink', 'Resume-Shrink'))) {
    $body = Get-FunctionBody $vm $pair[0] $pair[1]
    Assert-Equal "$($pair[0]) has no memory check (recovery path)" $true ($body -notmatch 'Assert-HostMemoryForVm|Get-HostMemoryProblemForVm')
}
$resume = Get-FunctionBody $vm 'Resume-Shrink' ''
Assert-Equal 'Resume-Shrink has no memory check (recovery path)' $true ($resume -notmatch 'Assert-HostMemoryForVm|Get-HostMemoryProblemForVm')
$restoreFn = Get-FunctionBody $common 'Restore-CleanCheckpoint' 'Invoke-InteractiveScript'
Assert-Equal 'Restore-CleanCheckpoint has no memory check' $true ($restoreFn -notmatch 'Assert-HostMemoryForVm|Get-HostMemoryProblemForVm|SkipMemoryCheck')
Assert-Equal 'no -SkipMemoryCheck anywhere' $true (($vm + $common) -notmatch 'SkipMemoryCheck')

# Test-VmHoldsMemory and the problem line, with the host stubbed.
$script:state = 'Running'; $script:freeKB = 100KB
function Get-VM { [CmdletBinding()] param($Name) if ($script:state -eq 'missing') { throw 'no VM' }; return [pscustomobject]@{ State = $script:state } }
function Get-VMMemory { [CmdletBinding()] param($VMName) return [pscustomobject]@{ Startup = 4GB } }
function Get-CimInstance { param($ClassName) return [pscustomobject]@{ FreePhysicalMemory = $script:freeKB } }
function Get-TopMemoryUsers { return @() }
foreach ($s in 'Running', 'Paused', 'PausedCritical', 'Starting', 'Stopping', 'Saving', 'Resuming') {
    $script:state = $s
    Assert-Equal "$s holds memory" $true (Test-VmHoldsMemory)
    Assert-Equal "$s has no memory problem" $null (Get-HostMemoryProblemForVm -Bytes 6GB)
}
foreach ($s in 'Off', 'Saved', 'missing') { $script:state = $s; Assert-Equal "$s does not hold memory" $false (Test-VmHoldsMemory) }
Assert-Equal 'the configured startup size is read from the VM' 4GB (Get-VmStartupBytes)
$script:state = 'Off'
$problem = Get-HostMemoryProblemForVm -Bytes 6GB
Assert-Equal 'an off VM with 100 MB free has a problem naming needed and free' $true ($problem -like '*needs 6656 MB, only 100 MB free*')
$script:freeKB = 5000MB / 1KB
Assert-Equal 'a 6 GB VM with 5000 MB free has a problem' $true ([bool](Get-HostMemoryProblemForVm -Bytes 6GB))
Assert-Equal 'a 4 GB VM (the old VM size) with 5000 MB free has none: the size given decides' $null (Get-HostMemoryProblemForVm -Bytes 4GB)
function Get-Thrown([scriptblock]$Code) { try { & $Code | Out-Null; return $null } catch { return $_.Exception.Message } }
Assert-Equal 'Assert-HostMemoryForVm throws the line for the size given' $true ($null -ne (Get-Thrown { Assert-HostMemoryForVm -Bytes 6GB }))
Assert-Equal 'Assert-HostMemoryForVm passes for a size that fits' $null (Get-Thrown { Assert-HostMemoryForVm -Bytes 4GB })
$script:state = 'Paused'
Assert-Equal 'a paused VM skips the check even when memory is short' $null (Get-Thrown { Assert-HostMemoryForVm -Bytes 6GB })
Assert-Equal 'the skip leaves a log line' $true ($common -match '(?s)function Assert-HostMemoryForVm.*?if \(Test-VmHoldsMemory\) \{ Write-Host .Free-memory check skipped')

if ($failed) { Write-Host "$failed refresh-memory checks failed (PowerShell $($PSVersionTable.PSVersion))."; exit 1 }
Write-Host "All refresh-memory checks pass (PowerShell $($PSVersionTable.PSVersion))."
exit 0
