<#
.SYNOPSIS
  Self-test for the update-round poll rule in New-TestVm.ps1 (Slice 661): a guest that restarted by itself ends the round,
  a guest that does not answer is "blind", a result file wins. Needs no VM; the functions are read out with the parser.
  Run it in both `powershell` (5.1) and `pwsh`.
#>
$ErrorActionPreference = 'Stop'
$errors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'New-TestVm.ps1'), [ref]$null, [ref]$errors)
if (@($errors).Count -gt 0) { [Console]::WriteLine("FAIL: New-TestVm.ps1 does not parse: $($errors[0].Message)"); exit 1 }
$script:failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ("$Expected" -ne "$Actual") { $script:failed++; [Console]::WriteLine("FAIL: $Name expected [$Expected] got [$Actual]") }
}
$names = 'ConvertFrom-JsonSafe', 'Get-UpdatePollVerdict', 'New-RebootedRoundResult', 'Get-UpdateStallLimit','Test-StuckOnSelfRestarts', 'Get-UpdateKey', 'Resolve-UpdateFailures', 'Get-ChainBytes'
$text = foreach ($n in $names) {
    $d = $ast.Find({ param($x) $x -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $x.Name -eq $n }, $true)
    if (-not $d) { [Console]::WriteLine("FAIL: $n is not defined in New-TestVm.ps1"); exit 1 }
    $d.Extent.Text
}
. ([scriptblock]::Create($text -join "`n"))

$t0 = [datetime]'2026-12-16T08:00:00'
$t1 = [datetime]'2026-12-16T08:20:00'
function New-Files($Result = $null, $Boot = $t0, $Task = 'Running') { [pscustomobject]@{ Status = '{}'; Result = $Result; Boot = $Boot; TaskState = $Task } }

Assert-Equal 'no answer is blind' 'blind' (Get-UpdatePollVerdict -Files $null -BootAtStart $t0)
Assert-Equal 'running task, same boot' 'working' (Get-UpdatePollVerdict -Files (New-Files) -BootAtStart $t0)
Assert-Equal 'result file wins' 'result' (Get-UpdatePollVerdict -Files (New-Files -Result '{"found":1}' -Boot $t1 -Task 'Ready') -BootAtStart $t0)
Assert-Equal 'half-written result is not a result' 'working' (Get-UpdatePollVerdict -Files (New-Files -Result '{"fo') -BootAtStart $t0)
Assert-Equal 'newer boot, task gone, no result: rebooted' 'rebooted' (Get-UpdatePollVerdict -Files (New-Files -Boot $t1 -Task 'Ready') -BootAtStart $t0)
Assert-Equal 'newer boot but task still running: working' 'working' (Get-UpdatePollVerdict -Files (New-Files -Boot $t1) -BootAtStart $t0)
Assert-Equal 'no boot known at start: working' 'working' (Get-UpdatePollVerdict -Files (New-Files -Boot $t1 -Task 'Ready') -BootAtStart $null)
$tSync = $t0.AddSeconds(3)
Assert-Equal 'boot 3 s newer (time sync) is not a reboot' 'working' (Get-UpdatePollVerdict -Files (New-Files -Boot $tSync -Task 'Ready') -BootAtStart $t0)
Assert-Equal 'boot 1 min newer is inside the margin' 'working' (Get-UpdatePollVerdict -Files (New-Files -Boot $t0.AddMinutes(1) -Task 'Ready') -BootAtStart $t0)
Assert-Equal 'boot 3 min newer is a reboot' 'rebooted' (Get-UpdatePollVerdict -Files (New-Files -Boot $t0.AddMinutes(3) -Task 'Ready') -BootAtStart $t0)
Assert-Equal 'wider margin is honoured' 'working' (Get-UpdatePollVerdict -Files (New-Files -Boot $t0.AddMinutes(3) -Task 'Ready') -BootAtStart $t0 -MarginMin 5)
Assert-Equal 'same boot, task gone, no result: working (the alive check reports it)' 'working' (Get-UpdatePollVerdict -Files (New-Files -Boot $t0 -Task 'Ready') -BootAtStart $t0)
Assert-Equal 'running task gets the long stall limit' 25 (Get-UpdateStallLimit -Files (New-Files) -Blind 0 -BlindLimit 4 -BaseLimit 10 -LongLimit 25)
Assert-Equal 'finished task gets the base stall limit' 10 (Get-UpdateStallLimit -Files (New-Files -Task 'Ready') -Blind 0 -BlindLimit 4 -BaseLimit 10 -LongLimit 25)
Assert-Equal 'few blind polls get the base stall limit' 10 (Get-UpdateStallLimit -Files $null -Blind 3 -BlindLimit 4 -BaseLimit 10 -LongLimit 25)
Assert-Equal 'enough blind polls get the long stall limit' 25 (Get-UpdateStallLimit -Files $null -Blind 4 -BlindLimit 4 -BaseLimit 10 -LongLimit 25)
$r = New-RebootedRoundResult
Assert-Equal 'rebooted result asks for a reboot' $true $r.reboot
Assert-Equal 'rebooted result is synthetic' $true $r.synthetic
Assert-Equal 'rebooted result does not claim an install' $true ($null -eq $r.installed)
Assert-Equal 'one synthetic round is not stuck' $false (Test-StuckOnSelfRestarts -Result $r -PreviousWasSynthetic $false)
Assert-Equal 'two synthetic rounds in a row are stuck' $true (Test-StuckOnSelfRestarts -Result $r -PreviousWasSynthetic $true)
Assert-Equal 'a real round after a synthetic one is not stuck' $false (Test-StuckOnSelfRestarts -Result ([pscustomobject]@{ found = 1; installed = 1 }) -PreviousWasSynthetic $true)

# Slice 673 item 7b: a failure that a later round installs is no problem at the end.
$kbTitle = '2026-12 Security Update (KB5143579) (26300.10251)'
function New-Round([int]$Round, [string[]]$Failures = @(), [string[]]$Outcomes = @()) { [pscustomobject]@{ Round = $Round; Failures = $Failures; Outcomes = $Outcomes } }
Assert-Equal 'key: KB number from a failure line' 'KB5143579' (Get-UpdateKey "${kbTitle}: install failed, result code 4, HRESULT 0x80240022")
Assert-Equal 'key: KB number from an installed title' 'KB5143579' (Get-UpdateKey $kbTitle)
Assert-Equal 'key: no KB, the title before the first colon' 'Some Driver Update' (Get-UpdateKey 'Some Driver Update: boom: more')
$res = Resolve-UpdateFailures -Rounds @((New-Round 1 -Failures @("${kbTitle}: install failed, result code 4")), (New-Round 2 -Outcomes @("installed $kbTitle")), (New-Round 3))
Assert-Equal 'run of 2026-12-18: nothing remains' 0 @($res.Remaining).Count
Assert-Equal 'run of 2026-12-18: one recovered' 1 @($res.Recovered).Count
Assert-Equal 'recovered: the KB' 'KB5143579' $res.Recovered[0].Key
Assert-Equal 'recovered: failed in round' 1 $res.Recovered[0].FailedRound
Assert-Equal 'recovered: installed in round' 2 $res.Recovered[0].InstalledRound
$res = Resolve-UpdateFailures -Rounds @((New-Round 1 -Failures @("${kbTitle}: boom")), (New-Round 2 -Outcomes @('installed Another Update (KB1)')))
Assert-Equal 'never installed: stays' 1 @($res.Remaining).Count
Assert-Equal 'never installed: nothing recovered' 0 @($res.Recovered).Count
$res = Resolve-UpdateFailures -Rounds @((New-Round 1 -Outcomes @("installed $kbTitle")), (New-Round 2 -Failures @("${kbTitle}: boom")))
Assert-Equal 'installed BEFORE it failed: stays' 1 @($res.Remaining).Count
$res = Resolve-UpdateFailures -Rounds @((New-Round 1 -Failures @("${kbTitle}: boom")), (New-Round 1 -Outcomes @("installed $kbTitle")))
Assert-Equal 'installed in the SAME round: stays' 1 @($res.Remaining).Count
$res = Resolve-UpdateFailures -Rounds @((New-Round 1 -Failures @('Some Driver Update: boom')), (New-Round 2 -Outcomes @('installed Some Driver Update')))
Assert-Equal 'no KB: matched on the title' 0 @($res.Remaining).Count
$res = Resolve-UpdateFailures -Rounds @((New-Round 1 -Failures @("${kbTitle}: a", 'Other Update (KB2): b')), (New-Round 2 -Outcomes @("installed $kbTitle")))
Assert-Equal 'two failures, one recovered: the other remains' 'Other Update (KB2): b' (@($res.Remaining) -join '|')
$res = Resolve-UpdateFailures -Rounds @((New-Round 1 -Failures @("${kbTitle}: a")), (New-Round 2 -Failures @("${kbTitle}: b")), (New-Round 3 -Outcomes @("installed $kbTitle")))
Assert-Equal 'failed twice, installed in round 3: one info entry, none remaining' '1/0' ("$(@($res.Recovered).Count)/$(@($res.Remaining).Count)")
Assert-Equal 'no rounds: empty' 0 (@((Resolve-UpdateFailures -Rounds @()).Remaining).Count)

# Slice 673 item 7a: the chain's size is the sum of its files; a pipe once passed the whole chain on as one array and summed the file COUNT (0.0 GB).
$chainDir = Join-Path ([IO.Path]::GetTempPath()) ("chain-bytes-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $chainDir | Out-Null
try {
    $fa = Join-Path $chainDir 'a.avhdx'; $fb = Join-Path $chainDir 'b.vhdx'
    [IO.File]::WriteAllBytes($fa, (New-Object byte[] 3000)); [IO.File]::WriteAllBytes($fb, (New-Object byte[] 1000))
    function Get-DiskChain { return , @($script:chainFiles) }   # the same shape as the real one: one array behind a comma
    $script:chainFiles = @($fa, $fb)
    Assert-Equal 'chain of two files: the sum of their bytes' 4000 (Get-ChainBytes)
    $script:chainFiles = @($fb)
    Assert-Equal 'chain of one file: its bytes' 1000 (Get-ChainBytes)
} finally { Remove-Item $chainDir -Recurse -Force -ErrorAction SilentlyContinue }

# Slice 673: the reboot wait must outlast a slow cumulative-update finish, and the stall watch must still end a dead guest first.
$src = Get-Content (Join-Path $PSScriptRoot 'New-TestVm.ps1') -Raw
$rebootTimeout = [int]([regex]::Match($src, '\$UpdateRebootTimeoutMin = (\d+)').Groups[1].Value)
$rebootStall = [int]([regex]::Match($src, '\$UpdateRebootStallMin = (\d+)').Groups[1].Value)
Assert-Equal 'reboot wait is at least 60 min' $true ($rebootTimeout -ge 60)
Assert-Equal 'reboot stall limit is shorter than the reboot wait' $true ($rebootStall -gt 0 -and $rebootStall -lt $rebootTimeout)

if ($script:failed) { [Console]::WriteLine("$($script:failed) update-poll checks failed (PowerShell $($PSVersionTable.PSVersion))."); exit 1 }
[Console]::WriteLine("All update-poll checks pass (PowerShell $($PSVersionTable.PSVersion)).")
exit 0
