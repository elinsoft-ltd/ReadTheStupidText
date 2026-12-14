# The reorder mode's helpers, shared by reorder-frames.ps1 and reorder-drag.ps1 (Slice 625). Dot-sourced after common.ps1, _lib.ps1 and _device.ps1; the underscore keeps it out of the check catalogue.
# The hook helpers read the dot-sourcing check's $Phone, $App and $package.

# One hook that answers `HOOK <name> <word>` with a word from $Words; returns the answer line or throws.
function Invoke-SetupHook([string]$AppPid, [string]$Command, [hashtable]$HookArgs, [string]$Words, [int]$Seconds) {
    $sent = Send-DevHook $Phone $App $Command $HookArgs
    $answer = Wait-LogMatch $Phone $package $AppPid "HOOK $Command ($Words|failed|fault)" $Seconds $sent "waiting for $Command"
    if (-not $answer -or $answer.Line -match "HOOK $Command (failed|fault)") { throw "$Command did not work: $(if ($answer) { ($answer.Line -split 'RTST-TEST ')[-1].Trim() } else { "no answer in $Seconds s" })" }
}

# A hook that answers `HOOK <name> moved <ids>` (shelf-reorder-move): the ids.
function Get-HookOrder([string]$AppPid, [string]$Command, [hashtable]$HookArgs, [int]$Seconds) {
    $sent = Send-DevHook $Phone $App $Command $HookArgs
    $answer = Wait-LogMatch $Phone $package $AppPid "HOOK $Command (moved|failed|fault)" $Seconds $sent "waiting for $Command"
    if (-not $answer) { throw "No 'HOOK $Command' answer within $Seconds s." }
    if ($answer.Line -notmatch "HOOK $Command moved (\S+)") { throw "$Command did not move: $(($answer.Line -split 'RTST-TEST ')[-1].Trim())" }
    return @($Matches[1] -split ',')
}

# A fresh dev app with a big shelf, in grown-up mode (the reorder mode opens only there): skip-first-run, the Debug test store, the pretend store and subscription, `big-shelf`, `unlock`. -Clean runs `pm clear` first. Returns the app's pid.
function Start-ReorderShelf([int]$Tiles, [int]$ShelfSeconds, [int]$HookSeconds, [switch]$Clean) {
    if ($Clean) {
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
    Invoke-SetupHook $appPid 'big-shelf' @{ tiles = "$Tiles" } 'ok \d+' $ShelfSeconds   # answers `started` at once, then `ok <tiles> sold=<n>` (or `failed ...`) when the last copy has landed
    # Unlock for the default 600 s, so the lock timer cannot close the mode during the check.
    $sent = Send-DevHook $Phone $App 'unlock' @{ seconds = '600' }
    $unlock = Wait-LogMatch $Phone $package $appPid 'HOOK unlock (entered|failed|fault)' $HookSeconds $sent 'waiting for grown-up mode'
    if (-not $unlock -or $unlock.Line -notmatch 'HOOK unlock entered') { throw "Grown-up mode was not entered: $(if ($unlock) { ($unlock.Line -split 'RTST-TEST ')[-1].Trim() } else { "no answer in $HookSeconds s" })" }
    return $appPid
}

# ---- pure: the tile positions the `reorder-tiles` hook logs, and where a drag goes

# The lines of one `reorder-tiles` answer -> @{ Tiles = [{Id;Left;Top;Right;Bottom;Wiggle}]; View = {Left;Top;Right;Bottom} }, or $null when its `ok` line is missing or its count does not match the tile lines.
function ConvertFrom-TileLines([string[]]$Lines) {
    $tiles = @()
    $view = $null
    $count = -1
    foreach ($line in $Lines) {
        if ($line -match 'HOOK reorder-tiles tile (.+?) (-?\d+),(-?\d+),(-?\d+),(-?\d+) wiggle=([01])') {
            $tiles += [pscustomobject]@{ Id = $Matches[1]; Left = [int]$Matches[2]; Top = [int]$Matches[3]; Right = [int]$Matches[4]; Bottom = [int]$Matches[5]; Wiggle = ($Matches[6] -eq '1') }
        }
        elseif ($line -match 'HOOK reorder-tiles ok (\d+) view=(-?\d+),(-?\d+),(-?\d+),(-?\d+)') {
            $count = [int]$Matches[1]
            $view = [pscustomobject]@{ Left = [int]$Matches[2]; Top = [int]$Matches[3]; Right = [int]$Matches[4]; Bottom = [int]$Matches[5] }
        }
    }
    if ($null -eq $view -or $count -ne $tiles.Count) { return $null }
    return [pscustomobject]@{ Tiles = $tiles; View = $view }
}

function Get-TileCentre($Tile) { return [pscustomobject]@{ X = [int](($Tile.Left + $Tile.Right) / 2); Y = [int](($Tile.Top + $Tile.Bottom) / 2) } }

# A drag one row down from the highest book ('top') or one row up from the lowest ('bottom') in the same column, both ends at least $Margin inside the view (nearer to the edge the mode scrolls by itself and the drop moves on); $null when the view holds no such pair.
function Get-DragPlan($Tiles, $View, [int]$Margin, [ValidateSet('top', 'bottom')][string]$End) {
    $inside = @($Tiles | Where-Object { $c = Get-TileCentre $_; $c.Y -ge $View.Top + $Margin -and $c.Y -le $View.Bottom - $Margin })
    $ordered = @($inside | Sort-Object @{ Expression = { (Get-TileCentre $_).Y }; Descending = ($End -eq 'bottom') }, @{ Expression = { $_.Left } })
    $direction = if ($End -eq 'top') { 1 } else { -1 }
    foreach ($source in $ordered) {
        $from = Get-TileCentre $source
        $height = $source.Bottom - $source.Top
        $target = $inside | Where-Object {
            $to = Get-TileCentre $_
            $down = ($to.Y - $from.Y) * $direction
            [math]::Abs($to.X - $from.X) -lt ($source.Right - $source.Left) / 2 -and $down -gt $height / 2 -and $down -lt $height * 1.5
        } | Select-Object -First 1
        if ($target) { return [pscustomobject]@{ Source = $source; Target = $target } }
    }
    return $null
}

# The x of a gap between two neighbouring columns (a swipe there scrolls; one on a cover drags), or $null when the tiles show one column only.
function Get-ColumnGap($Tiles) {
    $first = @($Tiles | Sort-Object Top, Left)[0]
    if (-not $first) { return $null }
    $row = @($Tiles | Where-Object { [math]::Abs($_.Top - $first.Top) -lt ($first.Bottom - $first.Top) / 2 } | Sort-Object Left)
    if ($row.Count -lt 2) { return $null }
    return [int](($row[0].Right + $row[1].Left) / 2)
}

# The order after dropping $SourceId onto $TargetId's place: the book is taken out and put in at that position (what a drop and `shelf-reorder-move` both do).
function Get-ExpectedOrder([string[]]$Order, [string]$SourceId, [string]$TargetId) {
    $to = [array]::IndexOf($Order, $TargetId)
    if ($to -lt 0 -or [array]::IndexOf($Order, $SourceId) -lt 0) { return @() }
    $result = [Collections.Generic.List[string]]::new([string[]]@($Order | Where-Object { $_ -cne $SourceId }))
    $result.Insert($to, $SourceId)
    return $result.ToArray()
}

# $null when the app's lines show one finger drag from the native position ending in a drop, else what is wrong.
function Test-DragLines([string[]]$Lines) {
    if (-not ($Lines -match '\[Reorder\] drag start \S+ from \d+ touch')) { return "no '[Reorder] drag start' line: the swipe did not become a drag (a scroll took it, or it missed the cover)" }
    if ($Lines -match '\[Reorder\] drag end cancelled') { return "'[Reorder] drag end cancelled': the system took the touch away" }
    if (-not ($Lines -match '\[Reorder\] drag finger source=native')) { return "no '[Reorder] drag finger source=native' line" }
    if (-not ($Lines -match '\[Reorder\] drag end drop')) { return "no '[Reorder] drag end drop' line" }
    return $null
}

# The books in view that do not wiggle although they should: none when the app's `drag wiggle` line says reduceMotion=True (a phone with animations off starts no wiggle).
function Get-StillBooks($Tiles, $View, [string[]]$Lines) {
    if ($Lines -match '\[Reorder\] drag wiggle .*reduceMotion=True') { return @() }
    return @($Tiles | Where-Object { $c = Get-TileCentre $_; $c.Y -gt $View.Top -and $c.Y -lt $View.Bottom -and -not $_.Wiggle } | ForEach-Object { $_.Id })
}

# A wiggling tile's Top moves by a few px on its own, so two readings are the same place when they differ by less than a tenth of the tile,
function Test-ShelfStill([int]$Before, [int]$Now, [int]$TileHeight) { return [math]::Abs($Now - $Before) -lt $TileHeight / 10 }

# and only a move of at least one tile height proves that the swipes scrolled the shelf.
function Test-ShelfScrolled([int]$Scrolled, [int]$TileHeight) { return $Scrolled -ge $TileHeight }

# How far the shelf went between two readings, in px (positive = towards the bottom): the middle of every tile's own move, so a dragged or stuck tile cannot speak for the shelf.
function Get-ShelfShift($Before, $Now) {
    $nowTops = [System.Collections.Generic.Dictionary[string, int]]::new([System.StringComparer]::Ordinal)
    foreach ($tile in $Now) { $nowTops[$tile.Id] = $tile.Top }
    $moves = @($Before | Where-Object { $nowTops.ContainsKey($_.Id) } | ForEach-Object { $_.Top - $nowTops[$_.Id] } | Sort-Object)
    if (-not $moves.Count) { throw 'No tile is in both readings of the shelf.' }
    return $moves[[int][math]::Floor($moves.Count / 2)]
}

# The display's pixels per dp from `wm density` ('Override density' wins over 'Physical density'); 0 when neither is printed.
function ConvertFrom-WmDensity([string[]]$Lines) {
    foreach ($label in 'Override', 'Physical') {
        foreach ($line in $Lines) { if ($line -match "$label density:\s*(\d+)") { return [int]$Matches[1] / 160.0 } }
    }
    return 0
}
