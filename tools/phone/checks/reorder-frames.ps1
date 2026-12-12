# check: Apps=dino EstimateSeconds=300 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  reorder-frames: the shelf's reorder mode on a big shelf (26 books) stays smooth and a drag keeps the order (Slice 604, Slice 624).
.DESCRIPTION
  1. Fresh process, skip-first-run, then the Debug pretend store (`test-store mode=ok`, `fake-purchases mode=on`, `fake-subscription state=active`) and `big-shelf tiles=24` (24 copies of the test books on top of the books already there: 26 in all, a shelf that scrolls).
  2. `shelf-reorder-move from=1 to=1` opens the reorder mode without changing the order and logs the order it opened with.
  3. `dumpsys gfxinfo <pkg> reset`, the mode stays open for -Seconds (10), then gfxinfo prints the frames drawn and the janky ones (the same framestats the system keeps per frame).
  4. One drag: `shelf-reorder-move from=<last> to=1` must log the order with the last book first and the others in their old order.
  FAIL over -MaxJankPercent (10) janky frames by gfxinfo or by the app's own `[Reorder] frames total= dropped= complete=True` line (which must be there), or when the order does not hold. Also prints the app's `[Reorder]` summary lines (tag RTST), which show whether the tiles were built.
  Slice 624 item 1 (measuring): -CleanShelf runs `pm clear` on the dev app first (a repeatable shelf); -PerfArgs 'wiggle=off shadow=off clip=off' sends the Debug `reorder-perf` hook before the mode opens (each word optional); -BigShelfTiles and -MinBooks set the shelf size (run-checks.ps1 -BigShelfTiles/-MinBooks/-CleanShelf/-PerfArgs forward them). It prints every `[Reorder] wiggle window` line, the main thread's worst stall with its spans (`main-stall` hook) and the render thread's gfxinfo split.
  Debug build only (the hooks): it never counts in production analytics. Dino only.
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App,
    [int]$Seconds = 10,
    [double]$MaxJankPercent = 10,
    [int]$ShelfSeconds = 240,
    [int]$BigShelfTiles = 24,
    [int]$MinBooks = 24,
    [int]$HookSeconds = 60,
    [switch]$CleanShelf,         # Slice 624 item 1: `pm clear` the dev app first, so the shelf holds only the test books and the big-shelf copies (a repeatable book count)
    [string]$PerfArgs = ''       # Slice 624 item 1: the `reorder-perf` hook's arguments, e.g. 'wiggle=off shadow=off clip=off', sent before the mode opens ('' sends nothing)
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

$package = Get-DevPackage $App
if ($App -ne 'dino') { return (New-CheckResult $false 'the reorder mode check is for Dino Reader only.') }

# "Total frames rendered: 612" / "Janky frames: 14 (2.29%)" from `dumpsys gfxinfo <pkg>`; $null when the app drew nothing.
function Get-GfxJank([string[]]$Lines) {
    $text = $Lines -join "`n"
    if ($text -notmatch 'Total frames rendered:\s*(\d+)') { return $null }
    $total = [int]$Matches[1]
    if ($text -notmatch 'Janky frames:\s*(\d+)\s*\(([\d.,]+)%\)') { return [pscustomobject]@{ Total = $total; Janky = 0; Percent = 0.0 } }
    return [pscustomobject]@{ Total = $total; Janky = [int]$Matches[1]; Percent = [double]::Parse(($Matches[2] -replace ',', '.'), [Globalization.CultureInfo]::InvariantCulture) }
}

# The drag of the last book to the front: the last id first, the others unchanged.
function Test-OrderHeld([string[]]$Before, [string[]]$After) {
    if ($Before.Count -lt 2 -or $After.Count -ne $Before.Count) { return $false }
    $last = $Before.Count - 1
    $expected = @($Before[$last]) + @($Before[0..($last - 1)])
    return (($expected -join ',') -ceq ($After -join ','))
}

# "[Reorder] frames total=180 dropped=3 complete=True slow=False" from the app's own meter: $null when the line is missing or the window was cut short.
function Get-AppFrames([string[]]$Lines) {
    foreach ($line in $Lines) {
        if ($line -match 'frames total=(\d+) dropped=(\d+) complete=True') {
            $total = [int]$Matches[1]
            $dropped = [int]$Matches[2]
            return [pscustomobject]@{ Total = $total; Dropped = $dropped; Percent = $(if ($total -gt 0) { [math]::Round(100.0 * $dropped / $total, 1) } else { 0.0 }) }
        }
    }
    return $null
}

# One hook that answers `HOOK <name> <word>` with a word from $Words; returns the answer line or throws.
function Invoke-SetupHook([string]$AppPid, [string]$Command, [hashtable]$HookArgs, [string]$Words, [int]$Seconds) {
    $sent = Send-DevHook $Phone $App $Command $HookArgs
    $answer = Wait-LogMatch $Phone $package $AppPid "HOOK $Command ($Words|failed|fault)" $Seconds $sent "waiting for $Command"
    if (-not $answer -or $answer.Line -match "HOOK $Command (failed|fault)") { throw "$Command did not work: $(if ($answer) { ($answer.Line -split 'RTST-TEST ')[-1].Trim() } else { "no answer in $Seconds s" })" }
}

function Get-HookOrder([string]$AppPid, [string]$Command, [hashtable]$HookArgs) {
    $sent = Send-DevHook $Phone $App $Command $HookArgs
    $answer = Wait-LogMatch $Phone $package $AppPid "HOOK $Command (moved|failed|fault)" $HookSeconds $sent "waiting for $Command"
    if (-not $answer) { throw "No 'HOOK $Command' answer within $HookSeconds s." }
    if ($answer.Line -notmatch "HOOK $Command moved (\S+)") { throw "$Command did not move: $(($answer.Line -split 'RTST-TEST ')[-1].Trim())" }
    return @($Matches[1] -split ',')
}

# "wiggle=off shadow=off" (spaces or commas) -> @{ wiggle = 'off'; shadow = 'off' }; a word without `=` throws, so a typo never measures the wrong thing.
function ConvertTo-HookArgs([string]$Text) {
    $result = @{}
    foreach ($word in ($Text -split '[\s,]+' | Where-Object { $_ })) {
        $pair = $word -split '=', 2
        if ($pair.Count -ne 2 -or -not $pair[0] -or -not $pair[1]) { throw "-PerfArgs word '$word' is not name=value (e.g. 'wiggle=off shadow=off clip=off')." }
        $result[$pair[0]] = $pair[1]
    }
    return $result
}

$perfHookArgs = ConvertTo-HookArgs $PerfArgs
if ($CleanShelf) {
    Write-Host "   -CleanShelf: pm clear $package (the shelf, the settings and any installed packs of the dev app are wiped)"
    Invoke-Adb $Phone @('shell', 'am', 'force-stop', $package) | Out-Null
    $cleared = (Invoke-Adb $Phone @('shell', 'pm', 'clear', $package)) -join ' '
    if ($global:LASTEXITCODE -ne 0 -or $cleared -notmatch 'Success') { throw "pm clear $package failed: $cleared" }
}
$appPid = Start-DevAppWithHook $Phone $package
if (-not (Wait-LogMatch $Phone $package $appPid 'HOOK skip-first-run ok' 60 0 'waiting for the app to skip first run')) { throw 'The skip-first-run hook did not report ok within 60 s.' }
Set-DevNoUsageMarker $Phone $package
# The big shelf (Slice 601 hook) needs the Debug test store, the pretend store and an active pretend subscription: a sold copy downloaded while it runs is recorded as opened by it.
Invoke-SetupHook $appPid 'test-store' @{ mode = 'ok' } 'ok' $HookSeconds
Invoke-SetupHook $appPid 'fake-purchases' @{ mode = 'on' } 'ok' $HookSeconds
Invoke-SetupHook $appPid 'fake-subscription' @{ state = 'active' } 'ok' $HookSeconds
Invoke-SetupHook $appPid 'big-shelf' @{ tiles = "$BigShelfTiles" } 'ok \d+' $ShelfSeconds   # answers `started` at once, then `ok <tiles> sold=<n>` (or `failed ...`) when the last copy has landed

# The reorder mode opens only in grown-up mode: unlock for the default 600 s, so the lock timer cannot close the mode during the measurement.
$sent = Send-DevHook $Phone $App 'unlock' @{ seconds = '600' }
$unlock = Wait-LogMatch $Phone $package $appPid 'HOOK unlock (entered|failed|fault)' $HookSeconds $sent 'waiting for grown-up mode'
if (-not $unlock -or $unlock.Line -notmatch 'HOOK unlock entered') { throw "Grown-up mode was not entered: $(if ($unlock) { ($unlock.Line -split 'RTST-TEST ')[-1].Trim() } else { "no answer in $HookSeconds s" })" }

if ($perfHookArgs.Count -gt 0) { Invoke-SetupHook $appPid 'reorder-perf' $perfHookArgs 'ok' $HookSeconds; Write-Host "   reorder-perf $PerfArgs sent before the mode opens" }
Invoke-SetupHook $appPid 'main-stall' @{ label = 'before-reorder' } 'ok' $HookSeconds   # starts the main-thread stall count again, so the next call reads only the open and the 10 s
$before = Get-HookOrder $appPid 'shelf-reorder-move' @{ from = '1'; to = '1' }   # opens the mode; same position, same order
if ($before.Count -lt $MinBooks) { return (New-CheckResult $false "the shelf holds $($before.Count) books, the check needs $MinBooks (big-shelf tiles=$BigShelfTiles).") }
Invoke-Adb $Phone @('shell', 'dumpsys', 'gfxinfo', $package, 'reset') | Out-Null
Write-Host "   reorder mode open with $($before.Count) books; measuring $Seconds s"
$end = (Get-Date).AddSeconds($Seconds)
while ((Get-Date) -lt $end) { Assert-WithinBudget 'measuring the reorder mode'; Start-Sleep -Seconds 1 }
$jank = Get-GfxJank @(Invoke-Adb $Phone @('shell', 'dumpsys', 'gfxinfo', $package) | ForEach-Object { "$_" })

# The main-thread side of the split (gfxinfo above is the render side): the worst main-thread stall and its spans over the open and the 10 s.
$stallSent = Send-DevHook $Phone $App 'main-stall' @{ label = 'reorder-open-and-measure' }
$stall = Wait-LogMatch $Phone $package $appPid 'HOOK main-stall ok' $HookSeconds $stallSent 'waiting for main-stall'
$stallText = if ($stall) { ($stall.Line -split 'RTST-TEST ')[-1].Trim() } else { 'HOOK main-stall: no answer' }
$after = Get-HookOrder $appPid 'shelf-reorder-move' @{ from = "$($before.Count)"; to = '1' }
$held = Test-OrderHeld $before $after
$reorderLines = @(Get-PidLog $Phone $appPid | Where-Object { $_ -match '\[Reorder\] ' } | ForEach-Object { ($_ -split ':\s', 2)[-1].Trim() })
$summary = @($reorderLines | Where-Object { $_ -match '\[Reorder\] (open|tiles|frames|close|perf switches)' })
$wiggleLines = @($reorderLines | Where-Object { $_ -match '\[Reorder\] wiggle window' })
Write-Host "   app summary: $($summary -join ' ; ')"
Write-Host "   wiggle window lines ($($wiggleLines.Count)):"
$wiggleLines | ForEach-Object { Write-Host "     $_" }
Write-Host "   main thread: $stallText"
Write-Host "   render thread (gfxinfo): $(if ($jank) { "$($jank.Total) frames, $($jank.Janky) janky ($($jank.Percent)%)" } else { 'no frames' })"
if ($null -eq $jank) { return (New-CheckResult $false "gfxinfo reported no frames for $package while the mode was open (the app drew nothing). Summary: $($summary -join ' ; ')") }
$appFrames = Get-AppFrames $summary
$detail = "{0} books, {1} frames, {2} janky ({3}%); app meter {4}; drag order {5}{6}" -f $before.Count, $jank.Total, $jank.Janky, $jank.Percent, $(if ($appFrames) { "$($appFrames.Dropped) of $($appFrames.Total) dropped ($($appFrames.Percent)%)" } else { 'no [Reorder] frames line' }), $(if ($held) { 'held' } else { 'NOT held' }), $(if ($PerfArgs) { "; perf [$PerfArgs]" } else { '' })
if (-not $appFrames) { return (New-CheckResult $false "$detail; the app printed no complete '[Reorder] frames' line (its 3-second meter did not finish)") }
if ($jank.Percent -gt $MaxJankPercent) { return (New-CheckResult $false "$detail; over $MaxJankPercent% janky frames") }
if ($appFrames.Percent -gt $MaxJankPercent) { return (New-CheckResult $false "$detail; the app's own meter is over $MaxJankPercent% dropped frames") }
if (-not $held) { return (New-CheckResult $false "$detail; the order after moving book $($before.Count) to the front was $($after -join ',')") }
return (New-CheckResult $true $detail)
