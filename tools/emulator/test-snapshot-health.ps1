<#
.SYNOPSIS
  Self-test for Slice 825 part D: after a start from the saved state, the package service is asked (`pm path android`, the pattern Resolve-HealthProblem uses),
  a dead answer is a problem, a late-but-good answer is not, and start-warm.ps1 stops the emulator and drops the saved state on a dead answer.
  Stubbed answers only: starts no emulator and runs no adb. Run in pwsh and powershell 5.1.
#>
$ErrorActionPreference = 'Stop'
if (-not $env:ANDROID_HOME -and -not $env:ANDROID_SDK_ROOT) { $env:ANDROID_HOME = [IO.Path]::GetTempPath() }
. (Join-Path $PSScriptRoot 'common.ps1')
$script:failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ("$Expected" -ne "$Actual") { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

$good = { "package:/apk/framework-res.apk`n" }
$dead = { "cmd: Can't find service: package`n" }
$silent = { $null }
Assert-Equal 'a good answer is no problem' '' (Get-PackageServiceProblem $good)
Assert-Equal 'a dead answer is a problem naming it' $true ((Get-PackageServiceProblem $dead) -like '*pm path android did not answer*')
Assert-Equal 'no answer at all is a problem' $true ((Get-PackageServiceProblem $silent) -like '*did not answer*')

# Bounded: a dead service is given up on after the time, not at the first look; the last problem comes back.
$script:looks = 0
$countDead = { $script:looks++; "cmd: Can't find service: package" }
$started = Get-Date
$problem = Wait-PackageService 1 $countDead 200
Assert-Equal 'a dead service is still dead at the end of the wait' $true ([bool]$problem)
Assert-Equal 'it was asked more than once' $true ($script:looks -gt 1)
Assert-Equal 'and the wait stopped (well under 5 s)' $true (((Get-Date) - $started).TotalSeconds -lt 5)

# A service a few seconds late after a good resume is not called dead.
$script:looks = 0
$late = { $script:looks++; if ($script:looks -lt 3) { "cmd: Can't find service: package" } else { 'package:/apk/framework-res.apk' } }
Assert-Equal 'a late but good answer is healthy' '' (Wait-PackageService 5 $late 50)
Assert-Equal 'it took three looks' 3 $script:looks

# start-warm.ps1 (which starts an emulator, so it is only read): it asks the service after a booted resume and, on a dead answer, stops, drops the state and goes cold.
$source = Get-Content (Join-Path $PSScriptRoot 'start-warm.ps1') -Raw
$ast = [System.Management.Automation.Language.Parser]::ParseInput($source, [ref]$null, [ref]$null)
$resume = $ast.Find({ param($node) $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Start-FromSnapshot' }, $true).Extent.Text
. ([scriptblock]::Create($resume))
$script:AvdName = 'avd'; $script:CleanSnapshotName = 'rtst-clean'; $script:SnapshotBootSeconds = 1; $script:PackageServiceWaitSeconds = 1; $script:StateDir = [IO.Path]::GetTempPath()
$UnderLoad = [switch]::new($false)
$script:Events = @()
function Start-EmulatorProcess([string]$Mode) { $script:Events += "start-$Mode"; return [pscustomobject]@{ Id = 4242; HasExited = $false } }
function Wait-BootCompleted($Seconds, $Proc) { return $true }
function Stop-ResumedEmulator($Proc) { $script:Events += 'stop' }
function Remove-CleanSnapshot([string]$Avd) { $script:Events += "drop-$Avd" }
function Get-SnapshotFailFile { return (Join-Path $script:StateDir 'snapshot-fails-selftest.txt') }
function Read-SnapshotFailures { return 0 }
function Test-OtherEmulatorOnline { return $false }
function Resolve-SnapshotRemoval($a, $b) { return $false }

function Wait-PackageService([int]$Seconds) { return "pm path android did not answer (system_server is gone): [Can't find service: package]" }
$result = @(Start-FromSnapshot 6>&1 | Where-Object { $_ -is [pscustomobject] -and $_ -isnot [System.Management.Automation.InformationRecord] })
Assert-Equal 'a dead answer: start, stop, drop the saved state at once' 'start-snapshot,stop,drop-avd' ($script:Events -join ',')
Assert-Equal 'a dead answer: no process is returned, so the cold start follows' 0 $result.Count

$script:Events = @()
function Wait-PackageService([int]$Seconds) { return $null }
$result = @(Start-FromSnapshot 6>&1 | Where-Object { $_ -isnot [System.Management.Automation.InformationRecord] })
Assert-Equal 'a good answer: only the start, nothing stopped or dropped' 'start-snapshot' ($script:Events -join ',')
Assert-Equal 'a good answer: the process is returned' 4242 $result[0].Id

if ($script:failed) { Write-Host "$($script:failed) check(s) failed."; exit 1 }
Write-Host 'test-snapshot-health: all checks passed.'
exit 0
