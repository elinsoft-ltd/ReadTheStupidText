<#
.SYNOPSIS
  Creates the second test AVD, RTST_Test2, as a twin of RTST_Test (Slice 180), or with -Tablet the tablet AVD RTST_Tablet (Slice 242).
.DESCRIPTION
  Copies only config.ini (same system image, device, RAM and screen) and writes the AVD's .ini pointer. No system image is
  downloaded: it is the one RTST_Test already uses. The emulator creates the disk files on the first boot, so the new AVD
  starts small on C: and grows as the first one did (RTST_Test's userdata is about 12 GB after heavy use).
  Does nothing when the AVD exists (-Force recreates it, deleting its disk files).
  -Tablet (Slice 242 item 5): RTST_Tablet is the same twin with a tablet screen, 1600 x 2560 px at 320 dpi = 800 x 1280 dp (short side 800 dp, above the 600 dp
  tablet line). Run flows on it with `run-flows.ps1 -Instance tablet` (instance 3, port 5558); start it with `start-warm.ps1 -Instance tablet`.
#>
param(
    [switch]$Force,
    [switch]$Tablet,
    # Slice 403 item 13: -Fold <profile>-<outer|inner>, e.g. RTST_Fold8-inner or RTST_Fold8Ultra-outer, makes the twin RTST_<profile>_<screen> with that screen's pixel size and the profile's dpi from fold-profiles.json.
    # It is a plain screen of the drawn size (no hinge sensor, which needs a foldable device definition from a system image this script does not install): flows get the fold from the Debug `fold-state` hook, and the real hinge is checked on a foldable.
    [string]$Fold = '',
    # Prints the screen the twin would get (width, height, density) and exits: the test seam, nothing is created.
    [switch]$WhatIf
)
$ErrorActionPreference = 'Stop'

$avdHome = if ($env:ANDROID_AVD_HOME) { $env:ANDROID_AVD_HOME } else { Join-Path $env:USERPROFILE '.android\avd' }
$sourceName = 'RTST_Test'
$twinName = if ($Tablet) { 'RTST_Tablet' } else { 'RTST_Test2' }
# The tablet screen: a 600 dp short side is the tablet line; 800 dp leaves room above it.
$tabletScreen = @{ 'hw.lcd.width' = '1600'; 'hw.lcd.height' = '2560'; 'hw.lcd.density' = '320' }
if ($Fold) {
    $foldProfiles = Get-Content (Join-Path $PSScriptRoot 'fold-profiles.json') -Raw | ConvertFrom-Json
    $foldName, $foldScreen = $Fold -split '-', 2
    $foldProfile = $foldProfiles.profiles | Where-Object { $_.name -eq $foldName } | Select-Object -First 1
    if (-not $foldProfile -or $foldScreen -notin @('outer', 'inner')) { throw "Unknown -Fold '$Fold': use <profile>-outer or <profile>-inner with a profile of fold-profiles.json." }
    $size = $foldProfile.$foldScreen
    $Tablet = $true # the same swap of the screen keys as the tablet twin
    $tabletScreen = @{ 'hw.lcd.width' = "$($size.widthPx)"; 'hw.lcd.height' = "$($size.heightPx)"; 'hw.lcd.density' = "$($foldProfiles.dpi)" }
    $twinName = "${foldName}_$foldScreen"
}
if ($WhatIf) { Write-Host "WhatIf $twinName width=$($tabletScreen['hw.lcd.width']) height=$($tabletScreen['hw.lcd.height']) density=$($tabletScreen['hw.lcd.density'])"; return }
$sourceDir = Join-Path $avdHome "$sourceName.avd"
$twinDir = Join-Path $avdHome "$twinName.avd"
$twinIni = Join-Path $avdHome "$twinName.ini"

if (-not (Test-Path (Join-Path $sourceDir 'config.ini'))) { throw "$sourceName was not found in $avdHome; create it first." }
if ((Test-Path $twinDir) -and -not $Force) { Write-Host "$twinName already exists."; return }
if (Test-Path $twinDir) { Remove-Item $twinDir -Recurse -Force }
$null = New-Item -ItemType Directory -Force $twinDir
# The twin must not claim the first AVD's name: AvdId and the display name are rewritten, every other line is copied as it is (the tablet also swaps its screen size).
$config = Get-Content (Join-Path $sourceDir 'config.ini') | ForEach-Object {
    if ($_ -match '^AvdId\s*=') { "AvdId=$twinName" }
    elseif ($_ -match '^avd\.ini\.displayname\s*=') { "avd.ini.displayname=$twinName" }
    elseif ($Tablet -and $_ -match '^(hw\.lcd\.(width|height|density))\s*=') { "$($Matches[1]) = $($tabletScreen[$Matches[1]])" }
    else { $_ }
}
if ($Tablet) {
    # A source config without one of the three keys would leave the tablet phone-sized or mixed: append what the copy did not replace.
    foreach ($key in $tabletScreen.Keys) {
        if (-not ($config | Where-Object { $_ -match ('^' + [regex]::Escape($key) + '\s*=') })) { $config += "$key = $($tabletScreen[$key])" }
    }
    # A copied skin sets its own screen size and wins over hw.lcd.* (the "tablet" would boot phone-sized): drop the skin lines so the hw.lcd size above is used.
    $config = @($config | Where-Object { $_ -notmatch '^skin\.(name|path)\s*=' })
}
$config | Set-Content (Join-Path $twinDir 'config.ini')

# The pointer file says where the AVD lives and which Android target it uses (the target line is copied from the first AVD's own pointer).
$target = Get-Content (Join-Path $avdHome "$sourceName.ini") | Where-Object { $_ -like 'target=*' } | Select-Object -First 1
@('avd.ini.encoding=UTF-8', "path=$twinDir", "path.rel=avd\$twinName.avd", $target) | Set-Content $twinIni
Write-Host "Created $twinName at $twinDir (config only; disk files appear on the first boot)."
