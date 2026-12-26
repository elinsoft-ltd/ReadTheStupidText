# Pure helpers for checks/themed-icon.ps1 (Slice 498 B2). Dot-sourced after common.ps1 (Read-UiNodes, Get-NodeCentre); no adb in here, so test-phone-lib.ps1 needs no device.

$script:DressroomPackage = 'com.samsung.android.app.dressroom'
$script:SwitchToggleId = 'switch_toggle'
$script:MasterRowId = 'color_theme_switch_bar'
$script:ThemedRowId = 'switch_app_icon'
$script:ApplyButtonId = 'bottom_button'
$script:SwipeFromHeight = 2400   # the swipe `540 1680 540 600` was found by hand on the 1080x2400 S21
$script:SwipeFromWidth = 1080
$script:DinoLabelPattern = '^Dino\b'
$script:HueBins = 12
$script:MinColouredShare = 0.05   # a hue bin counts when it holds at least this share of the coloured pixels
$script:ThemedMaxHues = 2         # one tint (plus its neighbouring bin) is a themed icon; three or more hues is the full-colour dino
$script:LauncherPackage = 'com.sec.android.app.launcher'
$script:PageIndicatorId = 'applist_page_indicator'
$script:IconInsideMinRatio = 0.6  # a node at least this tall for its width holds the icon and its label (the S21's launcher icons are 249x289); a flatter one is the label alone
$script:IconHeightShare = 0.74    # the icon's share of such a node, from its top (icon at 12 to 71 percent, label from 77 percent, measured on the S21's Home)

# Read-UiNodes plus Enabled (common.ps1's nodes do not carry it): the themed row is greyed until the master is on, and Apply is greyed until something changed.
function Read-NodesWithEnabled([string]$Xml) {
    foreach ($tag in [regex]::Matches($Xml, '<node\b[^>]*>')) {
        $enabled = $tag.Value -notmatch '\senabled="false"'
        Read-UiNodes $tag.Value | Add-Member -NotePropertyName Enabled -NotePropertyValue $enabled -PassThru
    }
}

# The row node (by its resource id's last part) and the switch inside it: the first switch_toggle whose bounds lie in the row's. $null when either is missing.
function Get-SwitchState($Nodes, [string]$RowId) {
    $row = @($Nodes | Where-Object { $_.Id -and $_.Id.EndsWith(":id/$RowId", [StringComparison]::Ordinal) }) | Select-Object -First 1
    if (-not $row) { return $null }
    $toggle = @($Nodes | Where-Object {
        $_.Id -and $_.Id.EndsWith(":id/$($script:SwitchToggleId)", [StringComparison]::Ordinal) -and
        $_.Left -ge $row.Left -and $_.Right -le $row.Right -and $_.Top -ge $row.Top -and $_.Bottom -le $row.Bottom
    }) | Select-Object -First 1
    if (-not $toggle) { return $null }
    $centre = Get-NodeCentre $toggle
    return [pscustomobject]@{ Checked = [bool]$toggle.Checked; Enabled = ($toggle.Enabled -ne $false); X = $centre.X; Y = $centre.Y }
}

# The first node whose resource id ends with ":id/<IdName>"; $null when none.
function Find-NodeByIdName($Nodes, [string]$IdName) {
    return (@($Nodes | Where-Object { $_.Id -and $_.Id.EndsWith(":id/$IdName", [StringComparison]::Ordinal) }) | Select-Object -First 1)
}

# Apply has taken effect when the page closed (no button any more) or stayed with the button greyed (nothing left to apply). An empty dump proves neither.
function Test-ApplyFinished($Nodes) {
    if (@($Nodes).Count -eq 0) { return $false }
    $button = Find-NodeByIdName $Nodes $script:ApplyButtonId
    return [bool](-not $button -or $button.Enabled -eq $false)
}

# `wm size` prints "Physical size: 1080x2400" (and "Override size: ..." when changed; the override is what the screen really is). $null when neither line is there.
function Get-ScreenSize([string[]]$Lines) {
    $override = @($Lines | ForEach-Object { [regex]::Match("$_", 'Override size:\s*(\d+)x(\d+)') } | Where-Object { $_.Success }) | Select-Object -First 1
    $physical = @($Lines | ForEach-Object { [regex]::Match("$_", 'Physical size:\s*(\d+)x(\d+)') } | Where-Object { $_.Success }) | Select-Object -First 1
    $match = if ($override) { $override } else { $physical }
    if (-not $match) { return $null }
    return [pscustomobject]@{ Width = [int]$match.Groups[1].Value; Height = [int]$match.Groups[2].Value }
}

# The drawer-opening swipe (540,1680 to 540,600 on 1080x2400) scaled to the real screen; Direction 'Up' opens the drawer, 'Left' pages sideways and 'Right' pages back, 'Scroll' drags a list up by a third of the screen, slowly, so no row is flung past.
function Get-SwipePoints($Size, [string]$Direction) {
    $w = $Size.Width; $h = $Size.Height
    $x = [int]($w * 540 / $script:SwipeFromWidth)
    switch ($Direction) {
        'Up' { return [pscustomobject]@{ X1 = $x; Y1 = [int]($h * 1680 / $script:SwipeFromHeight); X2 = $x; Y2 = [int]($h * 600 / $script:SwipeFromHeight); Ms = 250 } }
        'Scroll' { return [pscustomobject]@{ X1 = $x; Y1 = [int]($h * 0.70); X2 = $x; Y2 = [int]($h * 0.35); Ms = 900 } }
        'Left' { return [pscustomobject]@{ X1 = [int]($w * 0.85); Y1 = [int]($h * 0.5); X2 = [int]($w * 0.15); Y2 = [int]($h * 0.5); Ms = 250 } }
        'Right' { return [pscustomobject]@{ X1 = [int]($w * 0.15); Y1 = [int]($h * 0.5); X2 = [int]($w * 0.85); Y2 = [int]($h * 0.5); Ms = 250 } }
        default { throw "Get-SwipePoints: unknown direction '$Direction' (Up, Scroll, Left or Right)." }
    }
}

# The next move after a drawer page without Dino was read. $Current is that dump's page (0: not readable), $Pages the indicator's page count or the default, $FromFirst whether page 1 was read, $Indicated whether
# any dump so far named its page. 'Right' pages back to page 1 (the drawer can open on a later one), 'Left' goes on, 'Done' = the last page was read, 'GiveUp' = the swipes are used up. Pages reached count, not
# swipes sent, so a lost swipe is sent again; with no page ever named, only the swipes can be counted.
function Get-DrawerMove([int]$Current, [int]$Pages, [int]$Swipes, [bool]$FromFirst, [bool]$Indicated) {
    if ($FromFirst -and $Current -ge $Pages) { return 'Done' }
    if ($Swipes -ge 2 * $Pages + 3) { return 'GiveUp' }
    if (-not $Indicated) { if ($Swipes -ge $Pages - 1) { return 'GiveUp' } else { return 'Left' } }
    if ($FromFirst) { return 'Left' }
    return 'Right'
}

# The home screen is up when the launcher shows its hotseat (the dock).
function Test-HomeSeen($Nodes) {
    return (@($Nodes | Where-Object { $_.Package -ceq $script:LauncherPackage -and $_.Id -match ':id/hotseat' }).Count -gt 0)
}

# The open drawer's page indicator: its "Page N of M." nodes are the dots inside applist_page_indicator (Home has its own indicator under another id), the selected one is the current page. $null when it can't be read.
function Get-DrawerPage($Nodes) {
    $launcher = @($Nodes | Where-Object { $_.Package -ceq $script:LauncherPackage })
    $bar = Find-NodeByIdName $launcher $script:PageIndicatorId
    if (-not $bar) { return $null }
    $current = $null; $count = $null
    foreach ($node in $launcher) {
        $page = [regex]::Match("$($node.Desc)", '^Page (\d+) of (\d+)\.')
        if (-not $page.Success -or $node.Left -lt $bar.Left -or $node.Right -gt $bar.Right -or $node.Top -lt $bar.Top -or $node.Bottom -gt $bar.Bottom) { continue }
        $count = [int]$page.Groups[2].Value
        if ($node.Selected) { $current = [int]$page.Groups[1].Value }
    }
    if (-not $count) { return $null }
    return [pscustomobject]@{ Current = $current; Count = $count }
}

# Only the launcher's own nodes count. Home (Test-HomeSeen) also shows a screenful of labelled icons, so it is never an open drawer. Without it the drawer is open when a
# container id names the apps view or, failing that, a screenful of labelled icons shows. On the S21 (dumps of 2026-12-26) the open drawer's ids are apps_screen, applist_container,
# applist_fast_recycler_view and applist_page_indicator: the name pattern matches none of them, so there the screenful of labelled icons is what says open.
function Test-DrawerOpen($Nodes, [int]$MinLabels = 12) {
    $launcher = @($Nodes | Where-Object { $_.Package -ceq $script:LauncherPackage })
    if (Test-HomeSeen $launcher) { return $false }
    if (@($launcher | Where-Object { $_.Id -match '(?i)apps_?(view|list|pages|container)|all_apps|drawer' }).Count -gt 0) { return $true }
    return (@($launcher | Where-Object { $_.Clickable -and ($_.Text -or $_.Desc) }).Count -ge $MinLabels)
}

# What a dump showed, for a failure message: the packages, the first labels and the ids' last parts. SystemUI is left out (its notifications are private).
function Format-ScreenSummary($Nodes, [int]$Max = 12) {
    $app = @(Select-AppNodes $Nodes)
    if ($app.Count -eq 0) { return 'on screen: nothing readable' }
    $packages = @($app | ForEach-Object { $_.Package } | Where-Object { $_ } | Select-Object -Unique)
    $labels = @($app | ForEach-Object { if ($_.Text) { $_.Text } else { $_.Desc } } | Where-Object { $_ } | Select-Object -Unique -First $Max)
    $ids = @($app | ForEach-Object { $_.Id -replace '^.*:id/', '' } | Where-Object { $_ } | Select-Object -Unique -First $Max)
    return "on screen: packages $($packages -join ', '); labels $($labels -join ', '); ids $($ids -join ', ')"
}

# The box of the icon a Dino label belongs to, clamped to the screen: inside the node when it is tall enough to hold icon and label, else the square above the label. $null when nothing of it is on the screen.
function Get-IconCropBox($Node, [int]$ScreenWidth, [int]$ScreenHeight) {
    $width = $Node.Right - $Node.Left; $height = $Node.Bottom - $Node.Top
    $holdsIcon = $height -ge $script:IconInsideMinRatio * $width
    $side = if ($holdsIcon) { [int][Math]::Min($width, $script:IconHeightShare * $height) } else { $width }
    $top = if ($holdsIcon) { $Node.Top } else { $Node.Top - $side }
    $left = $Node.Left + [int](($width - $side) / 2)
    $right = [Math]::Min($ScreenWidth, $left + $side); $bottom = [Math]::Min($ScreenHeight, $top + $side)
    $left = [Math]::Max(0, $left); $top = [Math]::Max(0, $top)
    if ($right -le $left -or $bottom -le $top) { return $null }
    return [pscustomobject]@{ Left = $left; Top = $top; Width = $right - $left; Height = $bottom - $top }
}

# Every launcher node labelled as Dino (text or description), with its bounds, in dump order; a Dino notification in the status bar is not an icon. The dev app and the store app can both show "Dino Reader", so
# nothing here says which is which.
function Get-DinoLabelNodes($Nodes) {
    return @($Nodes | Where-Object { $_.Package -ceq $script:LauncherPackage -and $_.Right -gt $_.Left -and $_.Bottom -gt $_.Top -and (($_.Text -match $script:DinoLabelPattern) -or ($_.Desc -match $script:DinoLabelPattern)) } | ForEach-Object {
        [pscustomobject]@{ Label = $(if ($_.Text) { $_.Text } else { $_.Desc }); Left = $_.Left; Top = $_.Top; Right = $_.Right; Bottom = $_.Bottom }
    })
}

function Format-DinoLabels($Labels) {
    if (@($Labels).Count -eq 0) { return 'no Dino label' }
    return ((@($Labels) | ForEach-Object { "'$($_.Label)' [$($_.Left),$($_.Top)][$($_.Right),$($_.Bottom)]" }) -join '; ')
}

# Pixels are @(r,g,b) triples (0-255). The hue bins (of $script:HueBins) holding at least MinColouredShare of the coloured pixels; grey, white and near-black pixels (low saturation or value) are not coloured.
# A themed icon is one tint on the theme's background; the full-colour dino is green, yellow, brown and more. Returns -1 when no pixel is coloured (a blank or purely grey crop).
function Get-HueCount($Pixels) {
    $bins = @(0) * $script:HueBins
    $coloured = 0
    foreach ($p in $Pixels) {
        $r = $p[0] / 255.0; $g = $p[1] / 255.0; $b = $p[2] / 255.0
        $max = [Math]::Max($r, [Math]::Max($g, $b)); $min = [Math]::Min($r, [Math]::Min($g, $b)); $d = $max - $min
        if ($max -lt 0.2 -or $d -lt 0.15 * $max) { continue }
        $hue = if ($max -eq $r) { 60 * ((($g - $b) / $d) % 6) } elseif ($max -eq $g) { 60 * ((($b - $r) / $d) + 2) } else { 60 * ((($r - $g) / $d) + 4) }
        if ($hue -lt 0) { $hue += 360 }
        $bins[[int][Math]::Floor($hue / (360 / $script:HueBins)) % $script:HueBins]++
        $coloured++
    }
    if ($coloured -eq 0) { return -1 }
    return @($bins | Where-Object { $_ -ge $script:MinColouredShare * $coloured }).Count
}

# 'Themed' (at most ThemedMaxHues hues, or a purely grey crop), 'FullColour' (more); 'Blank' is not decided here: the agent looks at the picture.
function Get-IconColourVerdict([int]$HueCount) {
    if ($HueCount -le $script:ThemedMaxHues) { return 'Themed' }
    return 'FullColour'
}

# Which switches to tap to reach "themed icons on": the master first (the themed row is greyed until it is on), then the themed row; only a switch that is off. $null state = the node was not found (the caller fails).
function Get-SwitchTapPlan($Master, $Themed) {
    $plan = @()
    if ($Master -and -not $Master.Checked) { $plan += 'master' }
    if ($Themed -and -not $Themed.Checked) { $plan += 'themed' }
    return $plan
}

# The restore order: themed icons first, then the master, and only the ones this run turned on (the names Get-SwitchTapPlan returned and the check really tapped).
function Get-SwitchRestoreOrder([string[]]$TurnedOn) {
    return @('themed', 'master' | Where-Object { $TurnedOn -ccontains $_ })
}

# The switches that are not back at their first state, by name; empty when the phone is as it was found.
function Get-SwitchRestoreProblems($First, $After) {
    $problems = @()
    foreach ($name in 'master', 'themed') {
        if (-not $After.$name) { $problems += "$name switch not readable after the restore"; continue }
        if ($After.$name.Checked -ne $First.$name.Checked) { $problems += "$name switch is $(if ($After.$name.Checked) { 'on' } else { 'off' }), it was $(if ($First.$name.Checked) { 'on' } else { 'off' }) before the run" }
    }
    return $problems
}

# The first-state record written before any tap: "master=on themed=off".
function Format-SwitchStates($States) {
    return ((@('master', 'themed') | ForEach-Object { "$_=$(if (-not $States.$_) { 'unknown' } elseif ($States.$_.Checked) { 'on' } else { 'off' })" }) -join ' ')
}

# versionName and versionCode from `dumpsys package <pkg>` lines; 'not installed' when the package has none.
function Get-InstalledVersionText([string[]]$PackageDump) {
    $name = @($PackageDump | ForEach-Object { [regex]::Match("$_", 'versionName=(\S+)') } | Where-Object { $_.Success }) | Select-Object -First 1
    $code = @($PackageDump | ForEach-Object { [regex]::Match("$_", 'versionCode=(\d+)') } | Where-Object { $_.Success }) | Select-Object -First 1
    if (-not $name) { return 'not installed' }
    return "$($name.Groups[1].Value) ($(if ($code) { $code.Groups[1].Value } else { 'no code' }))"
}
