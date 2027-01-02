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
    # By time, not by count: two groups of 7 and 9 checks ran past 10 minutes on the VM.
    $seconds = try { Get-DinoRunSeconds $list } catch { $_.Exception.Message }
    Assert-Equal "group $n takes at most $($script:DinoGroupLimitSeconds) s (start and checks: $seconds)" $true ($seconds -is [int] -and $seconds -le $script:DinoGroupLimitSeconds)
    Write-Host "group ${n}: $seconds s ($($list -join ', '))"
}

# Every default check has a time, and a check without one is refused by name.
foreach ($c in $script:DinoDefaultChecks) { Assert-Equal "default check $c has a time in DinoCheckSeconds" $true ($script:DinoCheckSeconds.Contains($c)) }
$message = ''
try { Get-DinoRunSeconds @('dino-launch', 'dino-not-timed') | Out-Null } catch { $message = $_.Exception.Message }
Assert-Equal 'a check with no time is refused by name' $true ($message -like 'dino-not-timed: no time*')
Assert-Equal 'a run is the start plus its checks' ($script:DinoStartSeconds + $script:DinoCheckSeconds['dino-launch']) (Get-DinoRunSeconds @('dino-launch'))

# dino-window closes and restarts the app: it is the last check of the last group, and last in its own group.
$windowGroup = @($names | Where-Object { (@(Resolve-DinoGroup $_ $checksDir)) -contains 'dino-window' })
Assert-Equal 'dino-window is in exactly one group' 1 $windowGroup.Count
Assert-Equal 'dino-window is last in its group' 'dino-window' (@(Resolve-DinoGroup $windowGroup[0] $checksDir) | Select-Object -Last 1)
Assert-Equal 'dino-window is in the last group' $names[-1] $windowGroup[0]
# dino-desktop-polish resizes the window and dino-window first measures the size the app opened at.
Assert-Equal 'dino-desktop-polish does not run before dino-window' $false (@(Resolve-DinoGroup $windowGroup[0] $checksDir) -contains 'dino-desktop-polish')

# An unknown group is refused with a plain message naming the groups.
$message = ''
try { Resolve-DinoGroup 'no-such-group' $checksDir | Out-Null } catch { $message = $_.Exception.Message }
Assert-Equal 'unknown group is refused' $true ($message -like '*no such group*' -and $message -like "*$($names[0])*")

# -App dino with no -Group and no -Check runs every group, one after another; anything else is one session.
Assert-Equal 'dino, no group, no check: every group' ($names -join ',') (@(Resolve-DinoRunGroups -App 'dino' -Group '' -Check '') -join ',')
Assert-Equal 'dino with -Group: one session' 0 @(Resolve-DinoRunGroups -App 'dino' -Group 'shelf' -Check '').Count
Assert-Equal 'dino with -Check: one session' 0 @(Resolve-DinoRunGroups -App 'dino' -Group '' -Check 'dino-record').Count
Assert-Equal 'rtst has no groups' 0 @(Resolve-DinoRunGroups -App 'rtst' -Group '' -Check '').Count
Assert-Equal 'the groups run are the ones that hold the default list' $true (@(Resolve-DinoRunGroups -App 'dino' -Group '' -Check '').Count -eq $names.Count)

# How the exit codes combine: a failure (1) outranks a NO-GO (3) whatever the order, a NO-GO outranks a pass, a failing group does not hide the next.
Assert-Equal 'all pass' 0 (Get-CombinedExitCode @(0, 0, 0))
Assert-Equal 'one fail then passes' 1 (Get-CombinedExitCode @(1, 0, 0))
Assert-Equal 'a fail after a NO-GO wins' 1 (Get-CombinedExitCode @(3, 1, 0))
Assert-Equal 'a fail before a NO-GO wins' 1 (Get-CombinedExitCode @(0, 1, 3))
Assert-Equal 'a NO-GO alone stays a NO-GO' 3 (Get-CombinedExitCode @(0, 3, 0))
Assert-Equal 'any other non-zero code is a failure' 1 (Get-CombinedExitCode @(0, 7))
Assert-Equal 'no runs is a pass' 0 (Get-CombinedExitCode @())
Assert-Equal 'a single failure is 1, not its own code' 1 (Get-CombinedExitCode @(5))

# What each group's own run gets from the caller's options.
$given = @{ App = 'dino'; VmRoot = 'X:\vm'; Sabotage = 'KillApp'; SkipPreflight = $true; Processors = 2; KeepRunning = $true; CopyOut = 'X:\out'; WithPack = 'p1'; MinFreeMemoryGB = 9 }
$first = New-GroupRunArguments -Given $given -Name 'reading' -Package 'X:\pkg.msix' -IsLast $false
$last = New-GroupRunArguments -Given $given -Name 'window' -Package 'X:\pkg.msix' -IsLast $true
Assert-Equal 'group run: the group' 'reading' $first['Group']
Assert-Equal 'group run: the one package' 'X:\pkg.msix' $first['Package']
Assert-Equal 'group run: options go on (Sabotage)' 'KillApp' $first['Sabotage']
Assert-Equal 'group run: options go on (Processors)' 2 $first['Processors']
Assert-Equal 'group run: options go on (WithPack)' 'p1' $first['WithPack']
Assert-Equal 'group run: options go on (VmRoot)' 'X:\vm' $first['VmRoot']
Assert-Equal 'group run: options go on (MinFreeMemoryGB)' 9 $first['MinFreeMemoryGB']
Assert-Equal 'group run: options go on (SkipPreflight)' $true $first['SkipPreflight']
Assert-Equal 'group run: KeepRunning not on a group that is not the last' $false $first.ContainsKey('KeepRunning')
Assert-Equal 'group run: KeepRunning on the last group' $true $last['KeepRunning']
Assert-Equal 'group run: CopyOut sub-folder per group' 'X:\out\reading' $first['CopyOut']
Assert-Equal 'group run: the caller hashtable is not changed' 'X:\out' $given['CopyOut']
Assert-Equal 'group run: no CopyOut given, none made' $false (New-GroupRunArguments -Given @{ App = 'dino' } -Name 'shelf' -Package 'p' -IsLast $true).ContainsKey('CopyOut')

if ($script:failed -gt 0) { Write-Host "$($script:failed) check(s) failed."; exit 1 }
Write-Host 'test-check-groups: all passed.'
exit 0
