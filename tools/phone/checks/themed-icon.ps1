# check: Apps=dino EstimateSeconds=180 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  themed-icon: the S21's themed (monochrome) icon for Dino Reader, screenshot of the app drawer and one crop per Dino icon (Slice 498 B2). Replaces the Maestro flow, whose swipe never opened the One UI drawer.
.DESCRIPTION
  All through adb and uiautomator dumps (Samsung One UI 7, English phone), nothing in the app is touched:
  1. Settings > Wallpaper and style > Colour palette. Reads the master switch (color_theme_switch_bar) and the "Apply palette to app icons" switch (switch_app_icon) and writes both to
     themed-icon-first-state.txt in the output folder BEFORE any tap. Taps only a switch that is off (master first: the themed row is greyed until it is on), then Apply, and waits until the page confirms or closes.
  2. Home, the drawer swipe (scaled from 1080x2400 to the real screen), a dump proves the drawer is open, then at most 6 sideways pages until a node labelled Dino shows. Every Dino label is listed with its bounds
     (the dev app and the store app can both be there; the check does not say which is which).
  3. Proof: screencap themed-icon-s21.png plus one crop per Dino icon; the detail line quotes the paths, the installed versions of both packages and how many hues each crop has (few = themed, many = full colour).
     The hue count is a helper, not the verdict: an agent still looks at the picture.
  4. finally: puts back only the switches this run turned on, themed icons first, then the master, Apply, reopens the page and reads both again. A switch not back at its first state fails the check, by name.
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
$script:PalettePattern = 'Colou?r palette'
$script:MaxSettingsScrolls = 12
$script:MaxDrawerPages = 6
$script:StepWaitSeconds = 20
$script:ScreenshotName = 'themed-icon-s21.png'

function Get-ScreenNodes { return @(Read-UiNodes (Get-PhoneDumpXml $Phone)) }

# Polls the screen until $Find (a scriptblock over the nodes) returns a node; throws "step <Step>: ..." when it never does.
function Wait-ForNode([string]$Step, [scriptblock]$Find, [int]$Seconds = $script:StepWaitSeconds) {
    $until = (Get-Date).AddSeconds($Seconds)
    do {
        Assert-WithinBudget $Step
        $node = & $Find (Get-ScreenNodes)
        if ($node) { return $node }
        Start-Sleep -Milliseconds 800
    } while ((Get-Date) -lt $until)
    throw "step '$Step': the node did not show within $Seconds s."
}

function Find-TextNode($Nodes, [string]$Pattern) { return (@($Nodes | Where-Object { $_.Text -match $Pattern }) | Select-Object -First 1) }

function Invoke-TapAt([int]$X, [int]$Y) { Invoke-Adb $Phone @('shell', 'input', 'tap', "$X", "$Y") | Out-Null }

function Invoke-SwipeOn($Size, [string]$Direction) {
    $s = Get-SwipePoints $Size $Direction
    Invoke-Adb $Phone @('shell', 'input', 'swipe', "$($s.X1)", "$($s.Y1)", "$($s.X2)", "$($s.Y2)", "$($s.Ms)") | Out-Null
    Start-Sleep -Milliseconds 700
}

function Read-Switches {
    $nodes = Get-ScreenNodes
    return @{ master = (Get-SwitchState $nodes $script:MasterRowId); themed = (Get-SwitchState $nodes $script:ThemedRowId) }
}

# Settings, scroll to Wallpaper and style, Colour palette; returns when both switch rows are on screen (the themed row is further down on some builds: one scroll is allowed).
function Open-PalettePage($Size) {
    Invoke-Adb $Phone @('shell', 'am', 'start', '-a', 'android.settings.SETTINGS', '--activity-clear-task') | Out-Null
    $row = $null
    for ($i = 0; $i -le $script:MaxSettingsScrolls -and -not $row; $i++) {
        $row = Find-TextNode (Get-ScreenNodes) ('^' + [regex]::Escape($script:WallpaperText) + '$')
        if (-not $row) { Invoke-SwipeOn $Size 'Up' }
    }
    if (-not $row) { throw "step 'find $($script:WallpaperText)': not found in Settings after $($script:MaxSettingsScrolls) scrolls." }
    $c = Get-NodeCentre $row; Invoke-TapAt $c.X $c.Y
    $palette = Wait-ForNode "open $($script:WallpaperText)" { param($n) Find-TextNode $n $script:PalettePattern }
    $c = Get-NodeCentre $palette; Invoke-TapAt $c.X $c.Y
    Wait-ForNode 'open Colour palette: master switch row' { param($n) Find-NodeByIdName $n $script:MasterRowId } | Out-Null
    Wait-ForNode 'open Colour palette: themed-icon row' { param($n) Find-NodeByIdName $n $script:ThemedRowId } | Out-Null
}

function Invoke-SwitchTap([string]$Name, [string]$RowId) {
    $state = Wait-ForNode "read the $Name switch" { param($n) Get-SwitchState $n $RowId }
    Invoke-TapAt $state.X $state.Y
    $want = -not $state.Checked
    Wait-ForNode "the $Name switch turns $(if ($want) { 'on' } else { 'off' })" { param($n) $s = Get-SwitchState $n $RowId; if ($s -and $s.Checked -eq $want) { $s } } | Out-Null
}

# Apply, then wait until the page confirms or closes (the Apply button is gone); never goes Home on a page that still shows it.
function Invoke-ApplyAndWait {
    $apply = Wait-ForNode 'find Apply' { param($n) Find-NodeByIdName $n $script:ApplyButtonId }
    $c = Get-NodeCentre $apply; Invoke-TapAt $c.X $c.Y
    Wait-ForNode 'Apply confirmed or the page closed' { param($n) if (-not (Find-NodeByIdName $n $script:ApplyButtonId)) { [pscustomobject]@{ Done = $true } } } | Out-Null
}

function Get-DrawerReady($Size) {
    Invoke-Adb $Phone @('shell', 'input', 'keyevent', 'KEYCODE_HOME') | Out-Null
    Start-Sleep -Seconds 1
    Invoke-SwipeOn $Size 'Up'
    Wait-ForNode 'the app drawer is open' { param($n) if (Test-DrawerOpen $n) { [pscustomobject]@{ Open = $true } } } | Out-Null
}

# Pages sideways, at most MaxDrawerPages times, until a Dino label shows; returns every Dino label of that page.
function Find-DinoOnDrawer($Size) {
    for ($page = 0; $page -le $script:MaxDrawerPages; $page++) {
        $labels = @(Get-DinoLabelNodes (Get-ScreenNodes))
        if ($labels.Count -gt 0) { return $labels }
        Invoke-SwipeOn $Size 'Left'
    }
    throw "step 'find Dino in the drawer': no node labelled Dino after $($script:MaxDrawerPages) sideways pages."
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

# One crop per Dino label (the icon sits above its label: the box from the label's top up by its own width); returns "path (N hues, Verdict)" strings.
function Save-IconCrops([string]$Screenshot, $Labels, [string]$OutDir) {
    Add-Type -AssemblyName System.Drawing
    $bitmap = New-Object System.Drawing.Bitmap $Screenshot
    try {
        $index = 0
        return @($Labels | ForEach-Object {
            $index++
            $width = $_.Right - $_.Left
            $top = [Math]::Max(0, $_.Top - $width); $height = [Math]::Min($bitmap.Height - $top, $_.Bottom - $top)
            $rect = New-Object System.Drawing.Rectangle ([Math]::Max(0, $_.Left)), $top, ([Math]::Min($width, $bitmap.Width - $_.Left)), $height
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

# Puts back only what this run turned on (themed first, then master), Apply, reopens the page and compares both switches with the first state. Returns the problems (empty = as found).
function Restore-Switches($Size, $First, [string[]]$TurnedOn) {
    if ($TurnedOn.Count -eq 0) { return @() }
    Open-PalettePage $Size
    foreach ($name in (Get-SwitchRestoreOrder $TurnedOn)) {
        $rowId = if ($name -ceq 'themed') { $script:ThemedRowId } else { $script:MasterRowId }
        $now = Get-SwitchState (Get-ScreenNodes) $rowId
        if ($now -and $now.Checked) { Invoke-SwitchTap $name $rowId }
    }
    if ((Find-NodeByIdName (Get-ScreenNodes) $script:ApplyButtonId)) { Invoke-ApplyAndWait }
    Open-PalettePage $Size
    return @(Get-SwitchRestoreProblems $First (Read-Switches))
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
        Invoke-SwitchTap $name $(if ($name -ceq 'themed') { $script:ThemedRowId } else { $script:MasterRowId })
        $turnedOn += $name
    }
    if ($turnedOn.Count -gt 0) { Invoke-ApplyAndWait }
    Get-DrawerReady $size
    $labels = Find-DinoOnDrawer $size
    $shot = Save-ScreenShot $outDir
    $crops = Save-IconCrops $shot $labels $outDir
    $versions = "dev $devPackage $(Get-InstalledVersionText (Invoke-Adb $Phone @('shell', 'dumpsys', 'package', $devPackage))), store $($script:StorePackage) $(Get-InstalledVersionText (Invoke-Adb $Phone @('shell', 'dumpsys', 'package', $script:StorePackage)))"
    $detail = "screenshot '$shot'; Dino labels: $(Format-DinoLabels $labels); crops: $($crops -join ', '); installed: $versions; first switches: $(Format-SwitchStates $first); an agent still looks at the picture"
} catch { $failure = $_ } finally {
    $problems = @()
    try { $problems = @(Restore-Switches $size $first $turnedOn) } catch { $problems = @("restore failed: $($_.Exception.Message)") }
    $script:RestoreProblems = $problems
}
if ($failure) { throw "$($failure.Exception.Message)$(if ($script:RestoreProblems.Count) { ' | ' + ($script:RestoreProblems -join '; ') })" }
if ($script:RestoreProblems.Count) { return (New-CheckResult $false "switches not put back: $($script:RestoreProblems -join '; '); $detail") }
return (New-CheckResult $true "$detail; switches put back to $(Format-SwitchStates $first)")
