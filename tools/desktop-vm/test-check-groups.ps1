<#
.SYNOPSIS
  Self-test for the named Dino check groups of Invoke-DesktopTest.ps1 (_groups.ps1, Slice 825 part B). Needs no VM and no package. Run in pwsh and powershell 5.1.
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_common.ps1')
. (Join-Path $PSScriptRoot '_groups.ps1')
$script:failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ("$Expected" -ne "$Actual") { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}
$checksDir = Join-Path $PSScriptRoot 'checks'
$names = @(Get-DinoGroupNames)
Assert-Equal 'there are groups' $true ($names.Count -ge 2)

# The groups together hold every default check, and nothing else.
$held = @()
foreach ($n in $names) { $held += @(Resolve-DinoGroup $n $checksDir) }
$held = @($held | Select-Object -Unique)
foreach ($c in $script:DinoDefaultChecks) { Assert-Equal "default check $c is in a group" $true ($held -contains $c) }
foreach ($c in $held) { Assert-Equal "group check $c is a default check" $true ($script:DinoDefaultChecks -contains $c) }

# dino-icon-capture is in no group and not in the default list.
Assert-Equal 'icon capture is not a default check' $false ($script:DinoDefaultChecks -contains 'dino-icon-capture')
foreach ($n in $names) { Assert-Equal "icon capture is not in group $n" $false (@(Resolve-DinoGroup $n $checksDir) -contains 'dino-icon-capture') }

# Each group starts with the base chain, holds every check once, and each check has its prerequisites before it.
foreach ($n in $names) {
    $list = @(Resolve-DinoGroup $n $checksDir)
    Assert-Equal "group $n starts with the base chain" ($script:DinoGroupBase -join ',') (@($list | Select-Object -First $script:DinoGroupBase.Count) -join ',')
    Assert-Equal "group $n lists no check twice" $list.Count @($list | Select-Object -Unique).Count
    for ($i = 0; $i -lt $list.Count; $i++) {
        foreach ($need in @(Get-CheckAfter (Join-Path $checksDir "$($list[$i]).ps1") $checksDir)) {
            Assert-Equal "group $n : $need comes before $($list[$i])" $true ([array]::IndexOf($list, $need) -ge 0 -and [array]::IndexOf($list, $need) -lt $i)
        }
    }
    Assert-Equal "group $n fits under 10 minutes (at most 10 checks)" $true ($list.Count -le 10)
}

# dino-window closes and restarts the app: it is the last check of the last group, and last in its own group.
$windowGroup = @($names | Where-Object { (@(Resolve-DinoGroup $_ $checksDir)) -contains 'dino-window' })
Assert-Equal 'dino-window is in exactly one group' 1 $windowGroup.Count
Assert-Equal 'dino-window is last in its group' 'dino-window' (@(Resolve-DinoGroup $windowGroup[0] $checksDir) | Select-Object -Last 1)

# An unknown group is refused with a plain message naming the groups.
$message = ''
try { Resolve-DinoGroup 'no-such-group' $checksDir | Out-Null } catch { $message = $_.Exception.Message }
Assert-Equal 'unknown group is refused' $true ($message -like '*no such group*' -and $message -like "*$($names[0])*")

if ($script:failed -gt 0) { Write-Host "$($script:failed) check(s) failed."; exit 1 }
Write-Host 'test-check-groups: all passed.'
exit 0
