<#
.SYNOPSIS
  Self-test for Test-LogMarker (Slice 269): a marker followed by "," or ":" matches, a longer token does not. Needs no emulator. Run in pwsh and powershell 5.1.
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')
$script:failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ("$Expected" -ne "$Actual") { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

Assert-Equal 'a whole marker matches' $true (Test-LogMarker "I RTST-TEST: PAGE 1" 'PAGE 1')
Assert-Equal 'a marker followed by a comma matches' $true (Test-LogMarker "PAGE 1, words=4" 'PAGE 1')
Assert-Equal 'a marker followed by a colon matches' $true (Test-LogMarker "PAGE 1: ok" 'PAGE 1')
Assert-Equal 'PAGE 1 does not match PAGE 10' $false (Test-LogMarker "PAGE 10" 'PAGE 1')
Assert-Equal 'PAGE 1 does not match PAGE 1.5' $false (Test-LogMarker "PAGE 1.5" 'PAGE 1')
Assert-Equal 'PAGE 1 does not match PAGE 1/10' $false (Test-LogMarker "PAGE 1/10" 'PAGE 1')
Assert-Equal 'PAGE 1 does not match PAGE 1-x' $false (Test-LogMarker "PAGE 1-x" 'PAGE 1')
Assert-Equal 'a marker followed by a full stop at the end matches' $true (Test-LogMarker "done PAGE 1." 'PAGE 1')
Assert-Equal 'a marker inside a longer token does not match' $false (Test-LogMarker "XPAGE 1" 'PAGE 1')
Assert-Equal 'a marker ending in = matches its value (Slice 601)' $true (Test-LogMarker "I RTST-TEST: [Main] worst stall ms=27 since=x" '[Main] worst stall ms=')
Assert-Equal 'a marker ending in = still needs a token start (Slice 601)' $false (Test-LogMarker "XYms=27" 'ms=')
Assert-Equal 'a marker ending in ) keeps the end-of-token rule (Slice 601)' $false (Test-LogMarker "got a.b (1)x" 'a.b (1)')
Assert-Equal 'a marker ending in ) still matches before a comma (Slice 601)' $true (Test-LogMarker "got a.b (1), more" 'a.b (1)')
Assert-Equal 'a marker ending in : keeps the end-of-token rule (Slice 601)' $false (Test-LogMarker "got stall:x" 'stall:')
Assert-Equal 'a marker ending in : still matches before a space (Slice 601)' $true (Test-LogMarker "got stall: x" 'stall:')
Assert-Equal 'regex characters in a marker are literal' $true (Test-LogMarker "got a.b (1)" 'a.b (1)')
Assert-Equal 'a run-time digit after a marker ending in = matches (Slice 595 item 20)' $true (Test-LogMarker "I RTST-TEST: [NewBooksPush] tap since=5" '[NewBooksPush] tap since=')

# Slice 595 item 21: expect-no-log and expect-log-once.
function New-Line([int]$ProcessId, [string]$Text) { return "12-14 10:00:00.000  $ProcessId  $ProcessId I RTST-TEST: $Text" }
$flow = "# expect-no-log: unclean exit`r`n# expect-log-once: started ok`r`nappId: x"
$oneStart = (New-Line 1 'started ok') + "`r`n" + (New-Line 1 'other')
$twoStarts = (New-Line 1 'started ok') + "`r`n" + (New-Line 2 'started ok')
Assert-Equal 'absent and once: no problem for one start' 0 @(Get-LogAssertionProblems $oneStart $flow).Count
Assert-Equal 'once is per app start: two starts, one each' 0 @(Get-LogAssertionProblems $twoStarts $flow).Count
Assert-Equal 'twice in one start is a problem' 1 @(Get-LogAssertionProblems ($oneStart + "`n" + (New-Line 1 'started ok')) $flow).Count
Assert-Equal 'never logged is a problem for expect-log-once' 1 @(Get-LogAssertionProblems (New-Line 1 'other') $flow).Count
Assert-Equal 'a forbidden marker is a problem' 1 @(Get-LogAssertionProblems ($oneStart + "`n" + (New-Line 1 'unclean exit: session')) $flow).Count
Assert-Equal 'a flow with neither header has no problem' 0 @(Get-LogAssertionProblems 'unclean exit' '# expect-log: a').Count

if ($script:failed -gt 0) { Write-Host "$($script:failed) check(s) failed."; exit 1 }
Write-Host 'test-log-marker: all passed.'
exit 0
