<#
.SYNOPSIS
  Self-test for the pure parts of the Slice 532 download hold (common.ps1): the tc command builders, the `;;` round-trip into the job, the release's "nothing to delete" check. Needs no device. Run in pwsh and powershell 5.1.
#>
$ErrorActionPreference = 'Stop'
if (-not $env:ANDROID_HOME -and -not $env:ANDROID_SDK_ROOT) { $env:ANDROID_HOME = [IO.Path]::GetTempPath() }   # common.ps1 only needs it to build paths
. (Join-Path $PSScriptRoot 'common.ps1')
$script:failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ("$Expected" -ne "$Actual") { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

$hold = @(Get-DownloadHoldCommands 'eth0')
Assert-Equal 'hold has two commands' 2 $hold.Count
Assert-Equal 'hold names the interface in the clsact' $true ($hold[0] -like 'tc qdisc replace dev eth0 clsact')
Assert-Equal 'hold polices ingress' $true ($hold[1] -like 'tc filter add dev eth0 ingress*police*')
Assert-Equal 'release deletes only our unique prio' 'tc filter del dev eth0 ingress protocol all prio 4242' @(Get-DownloadReleaseCommands 'eth0')[0]
Assert-Equal 'hold adds at the same unique prio' $true ($hold[1] -like '* protocol all prio 4242 u32*')

$sets = @(Get-DownloadHoldCommandSets)
Assert-Equal 'one hold set per interface' $script:DownloadHoldInterfaces.Count $sets.Count
Assert-Equal 'each hold set keeps its two commands' 2 $sets[0].Count
$joined = @($sets | ForEach-Object { $_ -join ';;' })
$round = @($joined[0] -split ';;')
Assert-Equal 'the ;; round-trip keeps the commands' ($sets[0] -join '|') ($round -join '|')
Assert-Equal 'release sets: one per interface' $script:DownloadHoldInterfaces.Count @(Get-DownloadReleaseCommandSets).Count

Assert-Equal 'default speed is no throttle' '' $script:SlowLinkDefaultSpeed
Assert-Equal 'default delay is no throttle' '' $script:SlowLinkDefaultDelay

Assert-Equal 'nothing to delete: no filter chain' $true (Test-TcNothingToRelease "'tc filter del dev eth0 ingress prio 1': Error: Cannot find specified filter chain.")
Assert-Equal 'nothing to delete: no device' $true (Test-TcNothingToRelease "'tc filter del dev wlan0 ingress prio 1': Cannot find device ""wlan0""")
Assert-Equal 'nothing to delete: no qdisc' $true (Test-TcNothingToRelease "Error: Parent Qdisc doesn't exists.")
Assert-Equal 'nothing to delete: never-added filter (RTNETLINK invalid argument)' $true (Test-TcNothingToRelease "'tc filter del dev wlan0 ingress protocol all prio 4242': RTNETLINK answers: Invalid argument")
Assert-Equal 'a real failure is a failure' $false (Test-TcNothingToRelease "'tc filter del dev eth0 ingress prio 1': error: permission denied")
Assert-Equal 'an empty problem is nothing' $false (Test-TcNothingToRelease '')

if ($script:failed -gt 0) { Write-Host "$($script:failed) failure(s)"; exit 1 }
Write-Host 'test-download-hold: all passed'
exit 0
