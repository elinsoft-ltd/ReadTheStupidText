# check: Apps=dino EstimateSeconds=400 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  reorder-drag: a real finger drag in the shelf's reorder mode moves the book to the finger's row, at the top and the bottom of a 26-book shelf (Slice 625).
.DESCRIPTION
  1. Fresh process and the big shelf as in reorder-frames (`big-shelf tiles=24`, 26 books), grown-up mode, `shelf-reorder-move from=1 to=1` opens the reorder mode.
  2. At the top of the shelf, and again after swiping in the gap between two columns until it no longer moves (the bottom): `adb shell input swipe` drags the highest book in view one row down, then the lowest one row up, both at least 80 dp inside the view (nearer the edge the mode scrolls by itself). Positions come from the Debug hook `reorder-tiles`.
     The swipes must scroll the shelf by at least one tile height (a wiggling tile moves a few px on its own).
  3. Each drag must log `[Reorder] drag start`, `drag finger source=native`, `drag end drop` (never `drag end cancelled`), give the order with the book at the target's place and leave every book in view wiggling (not judged when the app logs reduceMotion=True: animations are off on the phone).
  Debug build only (the hooks): it never counts in production analytics. Dino only.
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App,
    [int]$ShelfSeconds = 240,
    [int]$BigShelfTiles = 24,
    [int]$HookSeconds = 60,
    [int]$SwipeMs = 1500,        # the finger's way from the book to its new place
    [int]$EdgeMarginDp = 80,     # just over the mode's 72 dp edge scroll band
    [int]$MaxScrollSwipes = 10,
    [switch]$CleanShelf          # `pm clear` the dev app first, as in reorder-frames
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')
. (Join-Path $PSScriptRoot '_reorder.ps1')

$package = Get-DevPackage $App
if ($App -ne 'dino') { return (New-CheckResult $false 'the reorder mode check is for Dino Reader only.') }

function Get-ShownShelf([string]$AppPid) {
    $sent = Send-DevHook $Phone $App 'reorder-tiles'
    $answer = Wait-LogMatch $Phone $package $AppPid 'HOOK reorder-tiles (ok \d+|failed|fault)' $HookSeconds $sent 'waiting for reorder-tiles'
    if (-not $answer -or $answer.Line -match 'HOOK reorder-tiles (failed|fault)') { throw "reorder-tiles did not work: $(if ($answer) { ($answer.Line -split 'RTST-TEST ')[-1].Trim() } else { "no answer in $HookSeconds s" })" }
    $shelf = ConvertFrom-TileLines @(Get-PidLog $Phone $AppPid $sent)
    if (-not $shelf) { throw 'reorder-tiles answered ok but its tile lines do not match the count (lines lost from the log?).' }
    return @{ Shelf = $shelf; Sent = $sent }
}

function Invoke-Swipe([int]$X1, [int]$Y1, [int]$X2, [int]$Y2, [int]$Ms) {
    Invoke-Adb $Phone @('shell', 'input', 'swipe', "$X1", "$Y1", "$X2", "$Y2", "$Ms") | Out-Null
}

# One drag of the plan for $End; returns $null when it did all it must, else what went wrong.
function Invoke-OneDrag([string]$AppPid, [string]$End, [int]$Margin) {
    Assert-WithinBudget "dragging a $End book"
    $shown = Get-ShownShelf $AppPid
    $plan = Get-DragPlan $shown.Shelf.Tiles $shown.Shelf.View $Margin $End
    if (-not $plan) { return "no two books of one column in view for a $End drag" }
    $order = Get-HookOrder $AppPid 'shelf-reorder-move' @{ from = '1'; to = '1' } $HookSeconds
    $from = Get-TileCentre $plan.Source
    $to = Get-TileCentre $plan.Target
    $sent = (Get-ShownShelf $AppPid).Sent   # a phone time just before the swipe, so only this drag's lines are read
    Invoke-Swipe $from.X $from.Y $to.X $to.Y $SwipeMs
    Start-Sleep -Milliseconds 1500          # the drop slides into place and the wiggle restarts, staggered
    $lines = @(Get-PidLog $Phone $AppPid $sent)
    $after = Get-HookOrder $AppPid 'shelf-reorder-move' @{ from = '1'; to = '1' } $HookSeconds
    $wrong = Test-DragLines $lines
    if ($wrong) { return "$($plan.Source.Id) -> place of $($plan.Target.Id): $wrong" }
    $expected = Get-ExpectedOrder $order $plan.Source.Id $plan.Target.Id
    if (($expected -join ',') -cne ($after -join ',')) { return "$($plan.Source.Id) dropped on $($plan.Target.Id): the order is $($after -join ','), expected $($expected -join ',')" }
    $now = (Get-ShownShelf $AppPid).Shelf
    $still = @(Get-StillBooks $now.Tiles $now.View $lines)
    if ($still.Count) { return "$($plan.Source.Id) moved, but these books in view do not wiggle: $($still -join ', ')" }
    Write-Host "   $End drag: $($plan.Source.Id) to the place of $($plan.Target.Id), held"
    return $null
}

# Swipes in the column gap until two swipes in a row leave the shelf still (one can be swallowed); returns how far it went in px, whether that is a real scroll, and whether it stopped, which is the bottom.
function Invoke-ScrollToBottom([string]$AppPid, [int]$Margin) {
    $shelf = (Get-ShownShelf $AppPid).Shelf
    $gap = Get-ColumnGap $shelf.Tiles
    if ($null -eq $gap) { throw 'The reorder shelf shows one column only: no gap to scroll from.' }
    $height = $shelf.Tiles[0].Bottom - $shelf.Tiles[0].Top
    $pixels = 0
    $still = 0
    for ($i = 0; $i -lt $MaxScrollSwipes -and $still -lt 2; $i++) {
        Invoke-Swipe $gap ($shelf.View.Bottom - $Margin) $gap ($shelf.View.Top + $Margin) 300
        Start-Sleep -Milliseconds 1200
        $now = (Get-ShownShelf $AppPid).Shelf
        $shift = Get-ShelfShift $shelf.Tiles $now.Tiles
        $still = if (Test-ShelfStill 0 $shift $height) { $still + 1 } else { 0 }
        $pixels += $shift
        $shelf = $now
    }
    return [pscustomobject]@{ Pixels = $pixels; Scrolled = Test-ShelfScrolled $pixels $height; AtBottom = $still -ge 2 }
}

# The failures of the top and the bottom drag; none when both held.
function Invoke-DragPair([string]$AppPid, [string]$Where, [int]$Margin) {
    return @('top', 'bottom' | ForEach-Object { $wrong = Invoke-OneDrag $AppPid $_ $Margin; if ($wrong) { "$Where, $_ drag: $wrong" } })
}

$density = ConvertFrom-WmDensity @(Invoke-Adb $Phone @('shell', 'wm', 'density'))
if ($density -le 0) { throw "'wm density' printed no density." }
$margin = [int]($EdgeMarginDp * $density)
$appPid = Start-ReorderShelf $BigShelfTiles $ShelfSeconds $HookSeconds -Clean:$CleanShelf
$books = Get-HookOrder $appPid 'shelf-reorder-move' @{ from = '1'; to = '1' } $HookSeconds   # opens the mode
if (-not (Wait-LogMatch $Phone $package $appPid '\[Reorder\] tiles built' $ShelfSeconds 0 'waiting for the reorder tiles to be built')) { throw "No '[Reorder] tiles built' line within $ShelfSeconds s." }
Start-Sleep -Seconds 4   # the open's pictures load and its frame meter ends

$failures = @(Invoke-DragPair $appPid 'top of the shelf' $margin)
$scroll = Invoke-ScrollToBottom $appPid $margin
if (-not $scroll.Scrolled) { $failures += "the swipes in the column gap did not scroll the shelf (moved $($scroll.Pixels) px, less than one tile)" }
if (-not $scroll.AtBottom) { $failures += "the shelf was still moving after $MaxScrollSwipes swipes: the bottom was not reached" }
$failures += @(Invoke-DragPair $appPid "bottom of the shelf (scrolled $($scroll.Pixels) px)" $margin)

$detail = "$($books.Count) books, scrolled $($scroll.Pixels) px"
if ($failures.Count) { return (New-CheckResult $false "$detail; $($failures -join ' ; ')") }
return (New-CheckResult $true "$detail; top and bottom drags held before and after scrolling")
