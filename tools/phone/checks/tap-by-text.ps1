# check: Apps=dino EstimateSeconds=90 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  tap-by-text: proves tap.ps1 can read the screen and tap by visible text on the real phone (Slice 548).
.DESCRIPTION
  Opens the Dino dev app on its gallery (skip-first-run hook, English), then
  1. find-by-text probe: `tap.ps1 -List` must exit 0 and list the gallery's texts ('My stories' and the corner tab 'Settings'); exit 8 means every uiautomator dump variant was killed
     (the cause and what was tried are in the output: usually a leftover Maestro driver holding the one UiAutomation slot),
  2. tap by text: `tap.ps1 -Text Settings -ExpectText <the grown-ups hint>`: a locked corner tab shows the hint 'Store and Settings are for grown-ups. Tap the lock to unlock.', so the
     exit code 0 proves the tap landed and the screen after it was read. Nothing is changed in the app (the lock stays on).
  This check fails against the old behaviour on a phone where the dump is killed (tap.ps1 exited 1 then); with the Slice 548 chain it frees the slot and passes.
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

$script:TapScript = Join-Path $PSScriptRoot '..\tap.ps1'
$script:HomeText = 'My stories'
$script:TapTargetText = 'Settings'
$script:GrownUpsHint = 'Store and Settings are for grown-ups. Tap the lock to unlock.'   # AppResources Lock_GrownUpsHint (English)
$script:GalleryWaitSeconds = 10

function Invoke-TapScript([string[]]$Arguments) {
    Assert-WithinBudget "running tap.ps1 $($Arguments -join ' ')"
    $engine = (Get-Process -Id $PID).Path
    $output = @(& $engine -NoProfile -File $script:TapScript @Arguments -App $App -Serial $Phone @(Get-AllowEmulatorArguments $Phone))
    $output | ForEach-Object { Write-Host "   tap: $_" }
    return @{ ExitCode = $LASTEXITCODE; Output = $output }
}

if ($App -ne 'dino') { throw 'tap-by-text runs on the Dino dev app only (RTST is in maintenance mode).' }
$package = Get-DevPackage $App
$appPid = Start-DevAppWithHook $Phone $package
if (-not (Wait-LogMatch $Phone $package $appPid 'HOOK skip-first-run ok' 60 0 'waiting for the app to skip first run')) { throw 'The skip-first-run hook did not report ok within 60 s.' }
Start-Sleep -Seconds $script:GalleryWaitSeconds

$probe = Invoke-TapScript @('-List')
if ($probe.ExitCode -ne 0) { throw "find-by-text probe: tap.ps1 -List exited $($probe.ExitCode) (8 = every uiautomator dump variant failed; see the output above for the cause and what was tried)." }
foreach ($expected in $script:HomeText, $script:TapTargetText) {
    if (-not ($probe.Output -match [regex]::Escape($expected))) { throw "find-by-text probe: '$expected' is not among the texts on the gallery." }
}
$tap = Invoke-TapScript @('-Text', $script:TapTargetText, '-ExpectText', $script:GrownUpsHint)
if ($tap.ExitCode -ne 0) { throw "tap by text: tap.ps1 -Text $($script:TapTargetText) -ExpectText exited $($tap.ExitCode) (3 not found, 5 the expected text did not appear, 7 tap sent but unconfirmed, 8 no dump)." }
return (New-CheckResult $true "tap.ps1 listed the gallery texts and tapped '$($script:TapTargetText)' by text; the grown-ups hint appeared (exit 0)")
