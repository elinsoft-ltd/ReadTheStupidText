# check: Apps=dino EstimateSeconds=180 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  themed-icon: the S21's themed (monochrome) icon for Dino Reader, screenshot of the app drawer and one crop per Dino icon (Slice 498 B2). Replaces the Maestro flow, whose swipe never opened the One UI drawer.
.DESCRIPTION
  All through adb and uiautomator dumps (Samsung One UI 7, English phone), nothing in the app is touched:
  1. Settings > Wallpaper and style > Colour palette. Reads the master switch (color_theme_switch_bar) and the "Apply palette to app icons" switch (switch_app_icon) and writes both to
     themed-icon-first-state.txt in the output folder BEFORE any tap. Taps only a switch that is off (master first: the themed row is greyed until it is on), then Apply, and waits until the page confirms or closes.
  2. In up to 4 rounds: Home, a dump shows the home screen, the drawer swipe (scaled from 1080x2400 to the real screen), a dump proves the drawer is open (the polls are quick dumps, so a round is bounded; the
     last round uses the full dump chain). Then sideways, from page 1, until the Dino icons of every installed Dino app showed or the last page of the drawer's page indicator was read (with no readable
     indicator: back the page count, then forward). The dev app and the store app both carry the label "Dino" (ApplicationTitle in the csproj; only the package differs, the dev build is built with
     ApplicationId ...dbg), so the launcher cannot say which icon is which: the check wants one icon per installed Dino app and crops every one. A drawer page counts as read only when it shows the drawer.
  3. Proof: screencap themed-icon-s21.png (one per page with a Dino icon) plus one crop per Dino icon; the detail line quotes the paths, the installed versions of both packages and how many hues each crop has
     (few = themed, many = full colour, none = Blank). The hue count is a helper, not the verdict: an agent still looks at the picture, so a good run is MEASURED, never PASS. It FAILS when no crop was made, when
     an installed Dino app has no icon found, or when no crop reads themed.
  4. finally: puts back only the switches this run turned on, themed icons first, then the master, Apply, reopens the page and reads both again. A switch not back at its first state fails the check, by name.
     While the themed switch could not be put back and time remains, the master stays on (it greys the themed row, so no later try could turn themed off). It has its own time limit (RestoreSeconds), so it also
     runs when the check's budget is used up.
  A progress line comes every 15 s. A failure message names packages, counts and the labels the check looks for, never other text from the screen.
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
$script:PalettePattern = $script:PaletteEntryPattern   # whole text: a Settings row's summary may name the palette too
$script:MaxSettingsScrolls = 12   # swipes sent in Settings (a swipe is counted when sent, a failed dump sends none)
$script:SettingsFindSeconds = 90  # the time bound of that search: failed dumps cost time, not swipes
$script:CheckStarted = Get-Date
$script:NextProgress = [datetime]::MinValue
$script:DefaultDrawerPages = 10   # the drawer's page limit when its page indicator can't be read
$script:DrawerRounds = 4          # Home and swipe again: a launcher that is redrawing (after the palette change) can lose a swipe
$script:DrawerPollSeconds = 5     # one round's wait for Home, and then for the open drawer
$script:HomeSettleSeconds = 1
$script:StepWaitSeconds = 20
$script:ScreenshotName = 'themed-icon-s21.png'

$script:RestoreSeconds = 150   # the restore's own time: it runs also when the check's budget is used up, and never longer than this
$script:RestoreTryFitSeconds = 45   # a try needs about this long: with less left, the master is turned off even when the themed switch could not be put back

# -Quick: one plain dump with a short adb timeout (Get-PhoneDumpXml -Quick), so a poll cannot outlast the seconds its caller gave it by more than that timeout.
function Get-ScreenNodes([switch]$Quick) {
    if ($Quick) { return @(Read-NodesWithEnabled (Get-PhoneDumpXml $Phone -Quick)) }
    return @(Read-NodesWithEnabled (Get-PhoneDumpXml $Phone))
}

# A progress line at most every ProgressSeconds (_device.ps1 asks that no wait is silent); the check runs about three minutes.
function Write-StepProgress([string]$Step) {
    if ((Get-Date) -lt $script:NextProgress) { return }
    $script:NextProgress = (Get-Date).AddSeconds($script:ProgressSeconds)
    Write-Host ("   themed-icon: {0} ({1:0} s into the check)" -f $Step, ((Get-Date) - $script:CheckStarted).TotalSeconds)
}

# One poll of the screen: its nodes and what a failure message says of them. A failed dump (the launcher or the page is redrawing) is only a poll without an answer; the end of the budget is not.
function Read-ScreenPoll([switch]$Quick) {
    try {
        $nodes = @(Get-ScreenNodes -Quick:$Quick)
        return [pscustomobject]@{ Nodes = $nodes; Summary = (Format-ScreenSummary $nodes); Failed = $false }
    } catch {
        if (Test-BudgetError $_.Exception.Message) { throw (Get-BudgetErrorMessage $_.Exception.Message) }
        return [pscustomobject]@{ Nodes = @(); Summary = $_.Exception.Message; Failed = $true }
    }
}

# Polls the screen until $Find (a scriptblock over the nodes) returns something or the seconds are up; Node is then $null. Summary is what the last poll saw.
function Search-Screen([string]$Step, [scriptblock]$Find, [int]$Seconds, [switch]$Quick) {
    $until = (Get-Date).AddSeconds($Seconds)
    do {
        Assert-WithinBudget $Step
        Write-StepProgress $Step
        $poll = Read-ScreenPoll -Quick:$Quick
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
        Write-StepProgress 'reading both switches'
        $poll = Read-ScreenPoll
        $states = @{ master = (Get-SwitchState $poll.Nodes $script:MasterRowId); themed = (Get-SwitchState $poll.Nodes $script:ThemedRowId); Why = $poll.Summary }
        if ($states.master -and $states.themed) { return $states }
        Start-Sleep -Milliseconds 800
    } while ((Get-Date) -lt $until)
    return $states   # Why: what the last poll saw or why it failed (Format-SwitchStates names it when a switch is missing)
}

# Settings, scroll to Wallpaper and style, Colour palette; returns when a switch of the page is on screen (both fit the S21's page without a scroll). It does not ask for both: with one missing, the restore
# still has the other to put back.
function Open-PalettePage($Size) {
    Invoke-Adb $Phone @('shell', 'am', 'start', '-a', 'android.settings.SETTINGS', '--activity-clear-task') | Out-Null
    $row = $null
    $sent = 0
    $until = (Get-Date).AddSeconds($script:SettingsFindSeconds)
    while (-not $row) {
        Assert-WithinBudget "find $($script:WallpaperText)"
        Write-StepProgress "find $($script:WallpaperText)"
        $poll = Read-ScreenPoll
        $row = Find-TextNode $poll.Nodes ('^' + [regex]::Escape($script:WallpaperText) + '$')
        if ($row -or (Get-Date) -ge $until -or ($sent -ge $script:MaxSettingsScrolls -and -not $poll.Failed)) { break }   # bounded by swipes sent and by time
        # a failed dump says nothing about this view: it is read again, not scrolled past, and sends no swipe
        if ($poll.Failed) { Start-Sleep -Milliseconds 800 } else { Invoke-SwipeOn $Size 'Scroll'; $sent++ }
    }
    if (-not $row) { throw "step 'find $($script:WallpaperText)': not found in Settings after $sent swipes sent ($($poll.Summary))." }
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
        # Quick dumps bound a round to about DrawerPollSeconds plus one short dump; the last round uses the full dump chain (it can free a held UiAutomation slot, a quick dump never does).
        $quick = $round -lt $script:DrawerRounds
        $seen = Search-Screen $step { param($n) Test-HomeSeen $n } $script:DrawerPollSeconds -Quick:$quick
        if (-not $seen.Node) { continue }
        Start-Sleep -Seconds $script:HomeSettleSeconds
        Invoke-SwipeOn $Size 'Up'
        $swipes++
        $seen = Search-Screen $step { param($n) Test-DrawerOpen $n } $script:DrawerPollSeconds -Quick:$quick
        if ($seen.Node) { return }
    }
    throw "step '$step': not seen after $($script:DrawerRounds) rounds, $swipes swipes sent ($($seen.Summary))."
}

# Pages sideways until $Expected Dino icons were found (one per installed Dino app: the dev and the store app carry the same label) or the drawer indicator's last page was read, from page 1 (Get-DrawerMove:
# with no readable indicator it pages back DefaultDrawerPages swipes first, then forward). A page counts as read only when it shows the drawer (Test-DrawerOpen) or its page indicator (a sparse last page); a
# dump of another window, the home screen or the status bar alone is read again. A page whose dump failed is read again, not swiped past. Returns every Dino label found; with $OutDir each carries the Shot
# (screencap path) of its own page. Fewer than $Expected at the end is returned as found, not thrown: the caller decides. None at all throws.
function Find-DinoOnDrawer($Size, [int]$Expected = 1, [string]$OutDir = '') {
    $step = 'find Dino in the drawer'
    $pages = $script:DefaultDrawerPages
    $swipes = 0
    $fromFirst = $false; $indicated = $false
    $recorded = @{}; $found = @()
    while ($true) {
        Write-StepProgress $step
        $seen = Search-Screen $step { param($n) if (@($n).Count -gt 0 -and ((Test-DrawerOpen $n) -or (Get-DrawerPage $n))) { [pscustomobject]@{ Nodes = $n } } } $script:StepWaitSeconds
        if (-not $seen.Node) { throw "step '$step': the drawer could not be read for $($script:StepWaitSeconds) s after $swipes swipes sent ($($seen.Summary))." }
        $labels = @(Get-DinoLabelNodes $seen.Node.Nodes)
        $page = Get-DrawerPage $seen.Node.Nodes
        $current = 0
        if ($page) { $pages = $page.Count; $current = [int]$page.Current }
        if ($labels.Count -gt 0) {
            $key = if ($current -gt 0) { "page $current" } else { Format-DinoLabels $labels }   # a page read twice (a lost swipe, paging back) counts once
            if (-not $recorded.ContainsKey($key)) {
                $recorded[$key] = $true
                if ($OutDir) {
                    $shot = Save-ScreenShot $OutDir "themed-icon-s21-$($recorded.Count).png"
                    foreach ($label in $labels) { Add-Member -InputObject $label -NotePropertyName Shot -NotePropertyValue $shot }
                }
                $found += $labels
                if ($found.Count -ge $Expected) { return $found }
            }
        }
        if ($current -gt 0) { $indicated = $true }
        if ($current -eq 1) { $fromFirst = $true }
        $move = Get-DrawerMove $current $pages $swipes $fromFirst $indicated
        if ($move -ceq 'Done' -or $move -ceq 'GiveUp') {
            if ($found.Count -gt 0) { return $found }
            throw "step '$step': no node labelled Dino after $swipes swipes sent (the drawer has $pages pages) ($($seen.Summary))."
        }
        Invoke-SwipeOn $Size $move
        $swipes++
    }
}

function Save-ScreenShot([string]$OutDir, [string]$Name = $script:ScreenshotName) {
    $remote = "/sdcard/$Name"
    Invoke-Adb $Phone @('shell', 'screencap', '-p', $remote) | Out-Null
    $local = Join-Path $OutDir $Name
    Invoke-Adb $Phone @('pull', $remote, $local) | Out-Null
    Invoke-Adb $Phone @('shell', 'rm', '-f', $remote) | Out-Null
    if (-not (Test-Path $local)) { throw "step 'screenshot': $local was not pulled." }
    return $local
}

# One crop per Dino label (Get-IconCropBox: only the icon, whether the node holds it or is the label under it), from the screenshot of the label's own page (its Shot, else $Screenshot);
# returns Text ("path (label: N hues, Verdict)") and Verdict per crop.
function Save-IconCrops([string]$Screenshot, $Labels, [string]$OutDir) {
    Add-Type -AssemblyName System.Drawing
    $index = 0
    return @($Labels | ForEach-Object {
        $index++
        $shot = if ($_.PSObject.Properties['Shot']) { $_.Shot } else { $Screenshot }
        $bitmap = New-Object System.Drawing.Bitmap $shot
        try {
            $box = Get-IconCropBox $_ $bitmap.Width $bitmap.Height
            if (-not $box) { throw "step 'crop the icons': the icon of $(Format-DinoLabels $_) is not on the $($bitmap.Width)x$($bitmap.Height) screenshot." }
            $rect = New-Object System.Drawing.Rectangle $box.Left, $box.Top, $box.Width, $box.Height
            $crop = $bitmap.Clone($rect, $bitmap.PixelFormat)
            $path = Join-Path $OutDir "themed-icon-crop-$index.png"
            try { $crop.Save($path, [System.Drawing.Imaging.ImageFormat]::Png); $hues = Get-HueCount (Read-CropPixels $crop) } finally { $crop.Dispose() }
            $verdict = Get-IconColourVerdict $hues
            [pscustomobject]@{ Text = "'$path' ($($_.Label): $hues hues, $verdict)"; Verdict = $verdict }
        } finally { $bitmap.Dispose() }
    })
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
function Restore-Switches($Size, $First, [string[]]$TurnedOn, $Log, [bool]$MoreTries = $false) {
    Open-PalettePage $Size
    $tapped = $false
    $Log.ThemedFailed = $false   # of this try only
    foreach ($name in (Get-SwitchRestoreOrder $TurnedOn)) {
        # Turning the master off greys the themed row, so no later try could put themed back: while themed is still on and another try fits, the master stays on (the last try puts back what it can).
        if ($name -ceq 'master' -and $Log.ThemedFailed -and $MoreTries) { $Log.Problems += 'master switch left on for the next try: the themed switch is not back yet'; continue }
        try { if (Set-PaletteSwitch $name $false) { $tapped = $true } } catch { $tapped = $true; $Log.Problems += "$name switch not put back: $($_.Exception.Message)"; if ($name -ceq 'themed') { $Log.ThemedFailed = $true } }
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
            try { if (Restore-Switches $Size $First $TurnedOn $log ((Get-Date).AddSeconds($script:RestoreTryFitSeconds) -lt $until)) { return @() } }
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
    $devVersion = Get-InstalledVersionText (Invoke-Adb $Phone @('shell', 'dumpsys', 'package', $devPackage))
    $storeVersion = Get-InstalledVersionText (Invoke-Adb $Phone @('shell', 'dumpsys', 'package', $script:StorePackage))
    if ($devVersion -ceq 'not installed') { throw "step 'dev app installed': $devPackage is not installed, so there is no dev icon to crop." }
    $expected = if ($storeVersion -ceq 'not installed') { 1 } else { 2 }   # both carry the label "Dino": one icon each
    Get-DrawerReady $size
    $labels = Find-DinoOnDrawer $size $expected $outDir
    $crops = @(Save-IconCrops (Join-Path $outDir $script:ScreenshotName) $labels $outDir)
    $outcome = Get-ThemedIconOutcome @($crops | ForEach-Object { $_.Verdict }) $expected
    $detail = "screenshots in '$outDir'; Dino labels: $(Format-DinoLabels $labels); crops: $(($crops | ForEach-Object { $_.Text }) -join ', '); installed: dev $devPackage $devVersion, store $($script:StorePackage) $storeVersion; first switches: $(Format-SwitchStates $first); $($outcome.Detail); an agent still looks at the pictures"
} catch { $failure = $_ } finally {
    $script:RestoreProblems = @(Invoke-SwitchRestore $size $first $turnedOn)
}
if ($failure) { throw "$($failure.Exception.Message)$(if ($script:RestoreProblems.Count) { ' | ' + ($script:RestoreProblems -join '; ') })" }
if ($script:RestoreProblems.Count) { return (New-CheckResult $false "switches not put back: $($script:RestoreProblems -join '; '); $detail") }
return (New-CheckResult $outcome.Passed "$detail; switches put back to $(Format-SwitchStates $first)" $outcome.Passed)   # MEASURED, never PASS: no pass criterion of its own (_lib.ps1, New-CheckResult)
