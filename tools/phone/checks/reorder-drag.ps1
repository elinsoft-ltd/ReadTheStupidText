# check: Apps=dino EstimateSeconds=400 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  reorder-drag: a real finger drag in the shelf's reorder mode moves the book to the finger's row, at the top and the bottom of a 26-book shelf (Slice 625).
.DESCRIPTION
  1. Fresh process and the big shelf as in reorder-frames (`big-shelf tiles=24`, 26 books), grown-up mode, `shelf-reorder-move from=1 to=1` opens the reorder mode.
  2. At the top of the shelf, and again after swiping in the gap between two columns until it no longer moves (the bottom): a finger held still for 600 ms (`input motionevent`, Slice 665; a plain `adb shell input swipe` only scrolls the shelf) then drags the highest book in view one row down, then the lowest one row up, both at least 80 dp inside the view (nearer the edge the mode scrolls by itself). Positions come from the Debug hook `reorder-tiles`.
     The swipes must scroll the shelf by at least one tile height (a wiggling tile moves a few px on its own).
  Slice 665: each drag first holds the finger still for 600 ms (`input motionevent`), then moves; afterwards a quick vertical swipe starting on a book must scroll the shelf and a quick sideways one must do nothing, and neither may log `drag start` or change the order.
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
    [int]$HoldMs = 600,          # Slice 665: the finger stays still this long first (the app's hold is 500 ms)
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

# Slice 665: a drag is a press held still for 500 ms and then moved, so the finger goes down, stays $HoldMs, and moves in $Steps steps over $Ms (one `adb shell` line, so the gaps are the phone's own).
function Invoke-HoldDrag([int]$X1, [int]$Y1, [int]$X2, [int]$Y2, [int]$Ms) {
    $steps = 10
    $pause = '{0:0.###}' -f ($Ms / $steps / 1000.0)
    $line = "input motionevent DOWN $X1 $Y1; sleep $('{0:0.###}' -f ($HoldMs / 1000.0))"
    for ($i = 1; $i -le $steps; $i++) {
        $x = [int]($X1 + ($X2 - $X1) * $i / $steps)
        $y = [int]($Y1 + ($Y2 - $Y1) * $i / $steps)
        $line += "; input motionevent MOVE $x $y; sleep $pause"
    }
    $line += "; input motionevent UP $X2 $Y2"
    Invoke-Adb $Phone @('shell', $line) | Out-Null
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
    Invoke-HoldDrag $from.X $from.Y $to.X $to.Y $SwipeMs
    Start-Sleep -Milliseconds 1500         # the drop slides into place and the wiggle restarts, staggered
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

# Slice 704 A5: where a quick swipe ends: $Delta further on from $Start where there is room up to $Max, else $Delta back toward $Min, and never outside [$Min, $Max].
function Get-SwipeTarget([int]$Start, [int]$Delta, [int]$Min, [int]$Max) {
    $target = if ($Start + $Delta -le $Max) { $Start + $Delta } else { $Start - $Delta }
    return [math]::Max($Min, [math]::Min($Max, $target))
}

# Slice 746 d: Android eats the touch slop at the start of a drag, so a swipe of $Length px moves the shelf by less. The distance the check wants is the swipe's own length less a fifth of it (the slop with room to spare:
# 566 px moved 487 px = 86%), and never more than one tile: a swipe that is long enough still wants a whole tile, a short one wants proportionally less. A shelf that does not scroll at all (about 0 px) still fails,
# and so does a picked-up book (the 'drag start' and order checks below), so the number is not lowered to pass.
function Get-WantedScroll([int]$SwipeLength, [int]$TileHeight) { return [math]::Max(1, [math]::Min($TileHeight, [int][math]::Floor($SwipeLength * 0.8))) }   # at least 1 px, so a swipe the target clamp cut to nothing cannot pass without a scroll

# Slice 665: a quick swipe that starts on a book is not a drag. Vertical: the shelf scrolls by at least a tile and the order is unchanged; sideways: the shelf stays, the order is unchanged. Neither logs '[Reorder] drag start'.
# Returns the failures; none when both held.
function Invoke-QuickSwipes([string]$AppPid) {
    $failures = @()
    $order = Get-HookOrder $AppPid 'shelf-reorder-move' @{ from = '1'; to = '1' } $HookSeconds
    foreach ($kind in 'vertical', 'sideways') {
        $before = Get-ShownShelf $AppPid
        $tiles = $before.Shelf.Tiles
        $view = $before.Shelf.View
        $height = $tiles[0].Bottom - $tiles[0].Top
        $from = Get-TileCentre ($tiles | Where-Object { $c = Get-TileCentre $_; $c.Y -gt $view.Top + $margin -and $c.Y -lt $view.Bottom - $margin } | Select-Object -First 1)
        # The target stays inside the view: it goes the way there is room for the swipe (right or left, down or up) and is clamped to the view less the edge margin.
        $toX = if ($kind -eq 'sideways') { Get-SwipeTarget $from.X ([int](($view.Right - $view.Left) * 0.3)) ($view.Left + $margin) ($view.Right - $margin) } else { $from.X }
        $toY = if ($kind -eq 'vertical') { Get-SwipeTarget $from.Y ([int](($view.Bottom - $view.Top) * 0.3)) ($view.Top + $margin) ($view.Bottom - $margin) } else { $from.Y }
        $wanted = Get-WantedScroll ([math]::Abs($toY - $from.Y)) $height
        $sent = $before.Sent
        Invoke-Swipe $from.X $from.Y $toX $toY 250   # a quick swipe, no hold: the finger moves at once, so it scrolls and never drags
        Start-Sleep -Milliseconds 1500
        $lines = @(Get-PidLog $Phone $AppPid $sent)
        $shift = Get-ShelfShift $tiles (Get-ShownShelf $AppPid).Shelf.Tiles
        $now = Get-HookOrder $AppPid 'shelf-reorder-move' @{ from = '1'; to = '1' } $HookSeconds
        if ($lines -match '\[Reorder\] drag start') { $failures += "$kind quick swipe: it became a drag ('[Reorder] drag start')" }
        if (($order -join ',') -cne ($now -join ',')) { $failures += "$kind quick swipe: the order changed to $($now -join ',')" }
        if ($kind -eq 'vertical' -and -not (Test-ShelfScrolled ([math]::Abs($shift)) $wanted)) { $failures += "vertical quick swipe: the shelf did not scroll enough (moved $shift px, wanted $wanted px of a $([math]::Abs($toY - $from.Y)) px swipe)" }
        if ($kind -eq 'sideways' -and -not (Test-ShelfStill 0 $shift $height)) { $failures += "sideways quick swipe: the shelf moved $shift px, it must not" }
    }
    return $failures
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

$failures += @(Invoke-QuickSwipes $appPid)

$detail = "$($books.Count) books, scrolled $($scroll.Pixels) px"
if ($failures.Count) { return (New-CheckResult $false "$detail; $($failures -join ' ; ')") }
return (New-CheckResult $true "$detail; top and bottom drags held (600 ms hold) before and after scrolling; quick swipes scrolled or did nothing and moved no book")
