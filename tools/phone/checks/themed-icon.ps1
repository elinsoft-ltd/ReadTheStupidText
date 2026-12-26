# check: Apps=dino EstimateSeconds=180 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  themed-icon: the S21's themed (monochrome) icon for Dino Reader, screenshot of the app drawer and one crop per Dino icon (Slice 498 B2). Replaces the Maestro flow, whose swipe never opened the One UI drawer.
.DESCRIPTION
  All through adb and uiautomator dumps (Samsung One UI 7, English phone), nothing in the app is touched:
  1. Settings > Wallpaper and style > Colour palette. Reads the master switch (color_theme_switch_bar) and the "Apply palette to app icons" switch (switch_app_icon) and writes both to
     themed-icon-first-state.txt in the output folder BEFORE any tap. Taps only a switch that is off (master first: the themed row is greyed until it is on), then Apply, and waits until the page confirms or closes.
  2. In up to 4 rounds: Home, a dump shows the home screen, the drawer swipe (scaled from 1080x2400 to the real screen), a dump proves the drawer is open. Then sideways, from page 1, until a node labelled Dino
     shows or the last page of the drawer's page indicator was read (over 10 pages when it can't be read). Every Dino label is listed with its bounds (the dev app and the store app can both be there; the check
     does not say which is which).
  3. Proof: screencap themed-icon-s21.png plus one crop per Dino icon; the detail line quotes the paths, the installed versions of both packages and how many hues each crop has (few = themed, many = full colour).
     The hue count is a helper, not the verdict: an agent still looks at the picture.
  4. finally: puts back only the switches this run turned on, themed icons first, then the master, Apply, reopens the page and reads both again. A switch not back at its first state fails the check, by name.
     It has its own time limit (RestoreSeconds), so it also runs when the check's budget is used up.
  Every step that cannot find its node fails with that step's name. The phone's network is never touched.
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')
. (Join-Path $PSScriptRoot '_themedicon.ps1')

$script:StorePackage = 'uk.sirous.dinoreader'
$script:SettingsPackage = 'com.android.settings'
$script:WallpaperText = 'Wallpaper and style'
$script:PalettePattern = '^Colou?r palette$'   # whole text: a Settings row's summary may name the palette too
$script:MaxSettingsScrolls = 12
$script:DefaultDrawerPages = 10   # the drawer's page limit when its page indicator can't be read
$script:DrawerRounds = 4          # Home and swipe again: a launcher that is redrawing (after the palette change) can lose a swipe
$script:DrawerPollSeconds = 5     # one round's wait for Home, and then for the open drawer
$script:HomeSettleSeconds = 1
$script:StepWaitSeconds = 20
$script:ScreenshotName = 'themed-icon-s21.png'

$script:RestoreSeconds = 150   # the restore's own time: it runs also when the check's budget is used up, and never longer than this

function Get-ScreenNodes { return @(Read-NodesWithEnabled (Get-PhoneDumpXml $Phone)) }

# One poll of the screen: its nodes and what a failure message says of them. A failed dump (the launcher or the page is redrawing) is only a poll without an answer; the end of the budget is not.
function Read-ScreenPoll {
    try {
        $nodes = @(Get-ScreenNodes)
        return [pscustomobject]@{ Nodes = $nodes; Summary = (Format-ScreenSummary $nodes); Failed = $false }
    } catch {
        if (Test-BudgetError $_.Exception.Message) { throw (Get-BudgetErrorMessage $_.Exception.Message) }
        return [pscustomobject]@{ Nodes = @(); Summary = $_.Exception.Message; Failed = $true }
    }
}

# Polls the screen until $Find (a scriptblock over the nodes) returns something or the seconds are up; Node is then $null. Summary is what the last poll saw.
function Search-Screen([string]$Step, [scriptblock]$Find, [int]$Seconds) {
    $until = (Get-Date).AddSeconds($Seconds)
    do {
        Assert-WithinBudget $Step
        $poll = Read-ScreenPoll
        $node = & $Find $poll.Nodes
        if ($node) { break }
        Start-Sleep -Milliseconds 800
    } while ((Get-Date) -lt $until)
    return [pscustomobject]@{ Node = $node; Summary = $poll.Summary }
}

# Search-Screen that must find it: throws "step <Step>: ..." with what was on screen when it never does.
function Wait-ForNode([string]$Step, [scriptblock]$Find, [int]$Seconds = $script:StepWaitSeconds) {
    $seen = Search-Screen $Step $Find $Seconds
    if ($seen.Node) { return $seen.Node }
    throw "step '$Step': not seen within $Seconds s ($($seen.Summary))."
}

function Find-TextNode($Nodes, [string]$Pattern) { return (@($Nodes | Where-Object { $_.Text -match $Pattern }) | Select-Object -First 1) }

function Invoke-TapAt([int]$X, [int]$Y) { Invoke-Adb $Phone @('shell', 'input', 'tap', "$X", "$Y") | Out-Null }

function Invoke-SwipeOn($Size, [string]$Direction) {
    $s = Get-SwipePoints $Size $Direction
    Invoke-Adb $Phone @('shell', 'input', 'swipe', "$($s.X1)", "$($s.Y1)", "$($s.X2)", "$($s.Y2)", "$($s.Ms)") | Out-Null
    Start-Sleep -Milliseconds 700
}

# Both switches, waiting for them to show; one that never does is $null (the caller names it).
function Read-Switches {
    $until = (Get-Date).AddSeconds($script:StepWaitSeconds)
    do {
        Assert-WithinBudget 'reading both switches'
        $nodes = (Read-ScreenPoll).Nodes
        $states = @{ master = (Get-SwitchState $nodes $script:MasterRowId); themed = (Get-SwitchState $nodes $script:ThemedRowId) }
        if ($states.master -and $states.themed) { return $states }
        Start-Sleep -Milliseconds 800
    } while ((Get-Date) -lt $until)
    return $states
}

# Settings, scroll to Wallpaper and style, Colour palette; returns when a switch of the page is on screen (both fit the S21's page without a scroll). It does not ask for both: with one missing, the restore
# still has the other to put back.
function Open-PalettePage($Size) {
    Invoke-Adb $Phone @('shell', 'am', 'start', '-a', 'android.settings.SETTINGS', '--activity-clear-task') | Out-Null
    $row = $null
    for ($i = 0; $i -le $script:MaxSettingsScrolls -and -not $row; $i++) {
        Assert-WithinBudget "find $($script:WallpaperText)"
        $poll = Read-ScreenPoll
        $row = Find-TextNode $poll.Nodes ('^' + [regex]::Escape($script:WallpaperText) + '$')
        # a failed dump says nothing about this view: it is read again, not scrolled past
        if ($poll.Failed) { Start-Sleep -Milliseconds 800 } elseif (-not $row) { Invoke-SwipeOn $Size 'Scroll' }
    }
    if (-not $row) { throw "step 'find $($script:WallpaperText)': not found in Settings after $($script:MaxSettingsScrolls) scrolls ($($poll.Summary))." }
    $c = Get-NodeCentre $row; Invoke-TapAt $c.X $c.Y
    $palette = Wait-ForNode "open $($script:WallpaperText)" { param($n) Find-TextNode $n $script:PalettePattern }
    $c = Get-NodeCentre $palette; Invoke-TapAt $c.X $c.Y
    Wait-ForNode 'open Colour palette' { param($n) $s = Get-SwitchState $n $script:MasterRowId; if ($s) { $s } else { Get-SwitchState $n $script:ThemedRowId } } | Out-Null
}

# Brings one switch ('master' or 'themed') to $Want and returns whether it had to be tapped. The themed row is greyed for a moment after the master changes, so it waits for a switch that can be tapped.
function Set-PaletteSwitch([string]$Name, [bool]$Want) {
    $rowId = if ($Name -ceq 'themed') { $script:ThemedRowId } else { $script:MasterRowId }
    $wanted = if ($Want) { 'on' } else { 'off' }
    $state = Wait-ForNode "read the $Name switch, ready to turn $wanted" { param($n) $s = Get-SwitchState $n $rowId; if ($s -and ($s.Enabled -or $s.Checked -eq $Want)) { $s } }
    if ($state.Checked -eq $Want) { return $false }
    Invoke-TapAt $state.X $state.Y
    Wait-ForNode "the $Name switch turns $wanted" { param($n) $s = Get-SwitchState $n $rowId; if ($s -and $s.Checked -eq $Want) { $s } } | Out-Null
    return $true
}

# Apply (greyed until something changed), then wait until the page confirms (the button is greyed again) or closes; never goes Home before that.
function Invoke-ApplyAndWait {
    $apply = Wait-ForNode 'find Apply, ready to tap' { param($n) $b = Find-NodeByIdName $n $script:ApplyButtonId; if ($b -and $b.Enabled) { $b } }
    $c = Get-NodeCentre $apply; Invoke-TapAt $c.X $c.Y
    Wait-ForNode 'Apply confirmed or the page closed' { param($n) Test-ApplyFinished $n } | Out-Null
}

# In rounds: Home, the home screen seen, a short settle, the swipe, then a few seconds for the open drawer. A round that shows no home screen sends no swipe.
function Get-DrawerReady($Size) {
    $step = 'the app drawer is open'
    $swipes = 0
    for ($round = 1; $round -le $script:DrawerRounds; $round++) {
        Assert-WithinBudget $step
        Invoke-Adb $Phone @('shell', 'input', 'keyevent', 'KEYCODE_HOME') | Out-Null
        $seen = Search-Screen $step { param($n) Test-HomeSeen $n } $script:DrawerPollSeconds
        if (-not $seen.Node) { continue }
        Start-Sleep -Seconds $script:HomeSettleSeconds
        Invoke-SwipeOn $Size 'Up'
        $swipes++
        $seen = Search-Screen $step { param($n) Test-DrawerOpen $n } $script:DrawerPollSeconds
        if ($seen.Node) { return }
    }
    throw "step '$step': not seen after $($script:DrawerRounds) rounds, $swipes swipes sent ($($seen.Summary))."
}

# Pages sideways until a Dino label shows or the drawer indicator's last page was read, from page 1 (Get-DrawerMove; DefaultDrawerPages swipes' worth when the indicator can't be read); returns every Dino label
# of that page. A page whose dump failed is read again, not swiped past.
function Find-DinoOnDrawer($Size) {
    $step = 'find Dino in the drawer'
    $pages = $script:DefaultDrawerPages
    $swipes = 0
    $fromFirst = $false; $indicated = $false
    while ($true) {
        $seen = Search-Screen $step { param($n) if (@($n).Count -gt 0) { [pscustomobject]@{ Nodes = $n } } } $script:StepWaitSeconds
        if (-not $seen.Node) { throw "step '$step': the screen could not be read for $($script:StepWaitSeconds) s after $swipes sideways pages ($($seen.Summary))." }
        $labels = @(Get-DinoLabelNodes $seen.Node.Nodes)
        if ($labels.Count -gt 0) { return $labels }
        $page = Get-DrawerPage $seen.Node.Nodes
        $current = 0
        if ($page) { $pages = $page.Count; $current = [int]$page.Current }
        if ($current -gt 0) { $indicated = $true }
        if ($current -eq 1) { $fromFirst = $true }
        $move = Get-DrawerMove $current $pages $swipes $fromFirst $indicated
        if ($move -ceq 'Done' -or $move -ceq 'GiveUp') { throw "step '$step': no node labelled Dino after $swipes sideways pages of $pages ($($seen.Summary))." }
        Invoke-SwipeOn $Size $move
        $swipes++
    }
}

function Save-ScreenShot([string]$OutDir) {
    $remote = "/sdcard/$($script:ScreenshotName)"
    Invoke-Adb $Phone @('shell', 'screencap', '-p', $remote) | Out-Null
    $local = Join-Path $OutDir $script:ScreenshotName
    Invoke-Adb $Phone @('pull', $remote, $local) | Out-Null
    Invoke-Adb $Phone @('shell', 'rm', '-f', $remote) | Out-Null
    if (-not (Test-Path $local)) { throw "step 'screenshot': $local was not pulled." }
    return $local
}

# One crop per Dino label (Get-IconCropBox: only the icon, whether the node holds it or is the label under it); returns "path (N hues, Verdict)" strings.
function Save-IconCrops([string]$Screenshot, $Labels, [string]$OutDir) {
    Add-Type -AssemblyName System.Drawing
    $bitmap = New-Object System.Drawing.Bitmap $Screenshot
    try {
        $index = 0
        return @($Labels | ForEach-Object {
            $index++
            $box = Get-IconCropBox $_ $bitmap.Width $bitmap.Height
            if (-not $box) { throw "step 'crop the icons': the icon of $(Format-DinoLabels $_) is not on the $($bitmap.Width)x$($bitmap.Height) screenshot." }
            $rect = New-Object System.Drawing.Rectangle $box.Left, $box.Top, $box.Width, $box.Height
            $crop = $bitmap.Clone($rect, $bitmap.PixelFormat)
            $path = Join-Path $OutDir "themed-icon-crop-$index.png"
            try { $crop.Save($path, [System.Drawing.Imaging.ImageFormat]::Png); $hues = Get-HueCount (Read-CropPixels $crop) } finally { $crop.Dispose() }
            "'$path' ($($_.Label): $hues hues, $(Get-IconColourVerdict $hues))"
        })
    } finally { $bitmap.Dispose() }
}

function Read-CropPixels($Crop) {
    $pixels = New-Object System.Collections.Generic.List[object]
    for ($y = 0; $y -lt $Crop.Height; $y += 2) { for ($x = 0; $x -lt $Crop.Width; $x += 2) { $p = $Crop.GetPixel($x, $y); $pixels.Add(@([int]$p.R, [int]$p.G, [int]$p.B)) } }
    return $pixels
}

# Apply for the restore. A try that tapped nothing follows one whose Apply was never confirmed: a greyed or missing button then means nothing is left to apply.
function Complete-Apply([bool]$Tapped) {
    if (-not $Tapped) {
        $page = Wait-ForNode 'read the Apply button' { param($n) if (@($n).Count -gt 0) { [pscustomobject]@{ Finished = (Test-ApplyFinished $n) } } }
        if ($page.Finished) { return }
    }
    Invoke-ApplyAndWait
}

# One try at putting back only what this run turned on (themed first, then master), Apply, then the page reopened and both switches compared with the first state. A switch that cannot be read or
# tapped is a problem, by name, and does not keep the other from going back. Problems go into $Log as they happen, so a later throw keeps them; $Log.Unapplied stays set until a tap is known to be
# applied. Returns whether the phone is as found.
function Restore-Switches($Size, $First, [string[]]$TurnedOn, $Log) {
    Open-PalettePage $Size
    $tapped = $false
    foreach ($name in (Get-SwitchRestoreOrder $TurnedOn)) {
        try { if (Set-PaletteSwitch $name $false) { $tapped = $true } } catch { $tapped = $true; $Log.Problems += "$name switch not put back: $($_.Exception.Message)" }
    }
    if ($tapped) { $Log.Unapplied = $true }
    if ($Log.Unapplied) { try { Complete-Apply $tapped; $Log.Unapplied = $false } catch { $Log.Problems += "restore not applied: $($_.Exception.Message)" } }
    Open-PalettePage $Size
    $left = @(Get-SwitchRestoreProblems $First (Read-Switches))
    $Log.Problems += $left
    return ($left.Count -eq 0 -and -not $Log.Unapplied)
}

# Restore-Switches on its own clock (RestoreSeconds), so a used-up budget does not leave the phone changed; it is tried again while that time lasts, and the check's deadline is put back afterwards.
# Empty = as found. Never throws: otherwise it returns what every try collected, naming the switches.
function Invoke-SwitchRestore($Size, $First, [string[]]$TurnedOn) {
    if (@($TurnedOn).Count -eq 0) { return @() }
    $deadline = Get-ActiveDeadline
    $log = @{ Problems = @(); Unapplied = $false }
    try {
        Set-CheckDeadline (Get-Date).AddSeconds($script:RestoreSeconds)
        $until = Get-ActiveDeadline
        do {
            try { if (Restore-Switches $Size $First $TurnedOn $log) { return @() } }
            catch { $log.Problems += "restore failed, may still be on: $($TurnedOn -join ' and ') switch: $($_.Exception.Message)" }
            Start-Sleep -Milliseconds 800
        } while ((Get-Date) -lt $until)
        return @($log.Problems | Select-Object -Unique)
    } finally { Set-CheckDeadline $deadline }
}

if ($App -ne 'dino') { return (New-CheckResult $false 'themed-icon runs on the Dino dev app only (RTST is in maintenance mode).') }
$devPackage = Get-DevPackage $App
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$outDir = Join-Path $repoRoot ("tmp\themed-icon-" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$size = Get-ScreenSize (Invoke-Adb $Phone @('shell', 'wm', 'size'))
if (-not $size) { throw "step 'screen size': 'wm size' printed no size." }

$first = $null; $turnedOn = @(); $failure = $null; $detail = $null
try {
    Open-PalettePage $size
    $first = Read-Switches
    if (-not $first.master -or -not $first.themed) { throw "step 'read the first switch states': $(Format-SwitchStates $first)." }
    Set-Content -Path (Join-Path $outDir 'themed-icon-first-state.txt') -Value (Format-SwitchStates $first)   # before any tap
    foreach ($name in (Get-SwitchTapPlan $first.master $first.themed)) {
        $turnedOn += $name   # before the tap: a tap that lands but is never confirmed is put back too
        Set-PaletteSwitch $name $true | Out-Null
    }
    if ($turnedOn.Count -gt 0) { Invoke-ApplyAndWait }
    Get-DrawerReady $size
    $labels = Find-DinoOnDrawer $size
    $shot = Save-ScreenShot $outDir
    $crops = Save-IconCrops $shot $labels $outDir
    $versions = "dev $devPackage $(Get-InstalledVersionText (Invoke-Adb $Phone @('shell', 'dumpsys', 'package', $devPackage))), store $($script:StorePackage) $(Get-InstalledVersionText (Invoke-Adb $Phone @('shell', 'dumpsys', 'package', $script:StorePackage)))"
    $detail = "screenshot '$shot'; Dino labels: $(Format-DinoLabels $labels); crops: $($crops -join ', '); installed: $versions; first switches: $(Format-SwitchStates $first); an agent still looks at the picture"
} catch { $failure = $_ } finally {
    $script:RestoreProblems = @(Invoke-SwitchRestore $size $first $turnedOn)
}
if ($failure) { throw "$($failure.Exception.Message)$(if ($script:RestoreProblems.Count) { ' | ' + ($script:RestoreProblems -join '; ') })" }
if ($script:RestoreProblems.Count) { return (New-CheckResult $false "switches not put back: $($script:RestoreProblems -join '; '); $detail") }
return (New-CheckResult $true "$detail; switches put back to $(Format-SwitchStates $first)")
