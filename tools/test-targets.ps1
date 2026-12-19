<#
.SYNOPSIS
  Which apps a change needs device tests for (Slice 180): dino-android, dino-windows. RTST is parked (Slice 507, Slice 616): it is never named.
.DESCRIPTION
  Takes the files changed since the merge base with -Base (committed, uncommitted and untracked; or -Files) and maps them with
  the same rules CI uses to decide what to build (.github/scripts/ship-targets.mjs --local), plus a rule for the test tooling
  itself: a change under tools/ or .maestro/ runs the apps whose checks it edits, and a tooling file it cannot place runs
  every app (failing safe means testing more, never less). iOS stays CI-only (no Mac here).
  Prints the runs and the skipped apps with the reason. -Raw writes only the app names (dino) of -Platform to the
  pipeline, for run-flows.ps1 and Invoke-DesktopTest.ps1 -App auto. A caller may add an app; it never drops one silently.
  Slice 207: -Checks prints the fast checks the same diff needs instead: one `dotnet build` line per Dino app the code change names
  (Mobile.Shared always names the Dino Android app) and one `dotnet test` line per test project it reaches (the shared projects reach
  Shared.Tests, Shared.Windows.Tests and DinoReader.Tests; DinoReader.Core and the Dino app reach tests/Dino/DinoReader.Tests and Shared.Tests).
  Slice 616: a file under src/Rtst/ or tests/Rtst/ (or ReadTheStupidText.Rtst.slnx) is dropped from the change first and one line says RTST is parked:
  no RTST build, test or device run is ever named. A change that cannot be read names every Dino check. A tooling-only change prints no build or test line.
.EXAMPLE
  .\test-targets.ps1                       # both Dino apps, with reasons
  .\test-targets.ps1 -Platform android -Raw
  .\test-targets.ps1 -Files src/Dino/DinoReader.App/Views/ReaderPage.xaml
#>
param(
    [ValidateSet('android', 'windows', 'all')][string]$Platform = 'all',
    [string]$Base = 'origin/main',
    [string[]]$Files,
    # The checkout to read the changes of; default: the checkout this script lives in (never the caller's current directory).
    [string]$RepoRoot,
    [switch]$Raw,
    [switch]$Checks
)
$ErrorActionPreference = 'Stop'
$repoRoot = if ($RepoRoot) { (Resolve-Path $RepoRoot).Path } else { (Resolve-Path (Join-Path $PSScriptRoot '..')).Path }
$shipTargets = Join-Path $repoRoot '.github\scripts\ship-targets.mjs'
$unknown = '*'

$allRuns = @('dino-android', 'dino-windows')   # Slice 616: RTST is parked (Slice 507), so it is never a candidate
# Tooling that touches no device check (story builders and uploads): it never needs a device run.
$noDevicePrefixes = @('tools/dino/DinoReader.BookBuilder/', 'tools/dino/upload-store-story.ps1')
# Slice 616: RTST's own files and its solution file. They are dropped from the change; one line says RTST is parked.
$rtstParkedPattern = '^(src/Rtst/|tests/Rtst/|ReadTheStupidText\.Rtst\.slnx$)'
$rtstParkedLine = 'RTST is parked (maintenance mode, Slice 507): nothing to run for a change under src/Rtst/ or tests/Rtst/.'
$script:rtstParked = $false

# The files that count: RTST-parked paths are removed (and remembered), the unknown marker passes through.
function Remove-ParkedFiles([string[]]$Changed) {
    $kept = @($Changed | Where-Object { $_ -eq $unknown -or $_ -notmatch $rtstParkedPattern })
    if ($kept.Count -lt @($Changed).Count) { $script:rtstParked = $true }
    return $kept
}

function Get-ChangedFiles {
    if ($Files) { return @(Remove-ParkedFiles @($Files)) }
    $out = & node $shipTargets --local --files --base $Base --repo-root $repoRoot
    # Unknown only on a node/git failure or its `*` answer; a clean tree is an empty list, not "unknown".
    if ($LASTEXITCODE -ne 0 -or @($out) -contains $unknown) { return @($unknown) }
    return @(Remove-ParkedFiles @($out | Where-Object { $_ }))
}

# The CI flags (windows, android, dinoapp, dinowin) for these files, as device runs.
function Get-ShipRuns([string[]]$Changed) {
    $flags = @{}
    $lines = @($Changed | & node $shipTargets --local --stdin)
    # A node failure or an answer with no flags must mean "test more", never "no apps".
    if ($LASTEXITCODE -ne 0 -or $lines.Count -eq 0) { return @($script:allRuns) }
    $lines | ForEach-Object { $k, $v = $_ -split '=', 2; $flags[$k] = ($v -eq 'true') }
    $runs = @()   # Slice 616: the CI `android` and `windows` flags are RTST's; they name no run here
    if ($flags['dinoapp']) { $runs += 'dino-android' }
    if ($flags['dinowin']) { $runs += 'dino-windows' }
    return $runs
}

# The apps a test-tooling file affects: an empty array means none (",@()" keeps it from collapsing to $null); $null means "cannot place it".
function Get-ToolRuns([string]$File) {
    $android = @('dino-android')   # Slice 616: RTST is parked, so a tooling file never names an RTST run
    $windows = @('dino-windows')
    switch -Regex ($File) {
        '\.md$' { return ,@() }
        '^tools/emulator/(build-cache|activity)\.ps1$' { return $allRuns }  # dot-sourced by the Windows VM scripts too
        '^tools/(test-targets|test-test-targets)\.ps1$' { return ,@() }  # picks the apps; it is checked by running it, not by a device run
        '^tools/lease-common\.ps1$' { return $android }  # dot-sourced by the emulator and phone scripts only
        '^\.maestro/rtst/' { return ,@() }
        '^\.maestro/dino/' { return @('dino-android') }
        '^\.maestro/' { return $android }
        '^tools/desktop-vm/checks/rtst-' { return ,@() }
        '^tools/desktop-vm/checks/dino-' { return @('dino-windows') }
        '^tools/desktop-vm/' { return $windows }
        '^tools/(emulator|phone)/' { return $android }
        default { }
    }
    if ($noDevicePrefixes | Where-Object { $File.StartsWith($_) }) { return ,@() }
    return $null
}

function Get-DeviceRuns([string[]]$Changed) {
    if ($Changed -contains $unknown) { return @{ Runs = $allRuns; Why = @{ all = 'the changed files could not be read (no merge base, or git/node failed), so everything runs' } } }
    if ($Changed.Count -eq 0) { return @{ Runs = @(); Why = @{ none = $(if ($script:rtstParked) { 'every changed file is RTST, which is parked' } else { 'no changed files since the merge base' }) } } }
    $runs = @(Get-ShipRuns $Changed)
    $why = @{}
    foreach ($file in ($Changed | Where-Object { $_ -match '^(tools|\.maestro)/' })) {
        $toolRuns = Get-ToolRuns $file
        if ($null -eq $toolRuns) { $runs = $allRuns; $why['all'] = "$file is test tooling this script cannot place, so everything runs"; continue }
        $runs += $toolRuns
    }
    return @{ Runs = @($allRuns | Where-Object { $runs -contains $_ }); Why = $why }
}

function Select-Platform([string[]]$Runs) {
    if ($Platform -eq 'all') { return $Runs }
    return @($Runs | Where-Object { $_ -like "*-$Platform" })
}

# ---- Slice 207: -Checks, the fast checks (builds and unit tests) a change needs.
$testGroups = @{ 'Shared.Tests' = 'Shared'; 'Shared.Windows.Tests' = 'Shared'; 'DinoReader.Tests' = 'Dino' }  # Slice 371: the tests/<group>/ folder of each project
$allTests = @('Shared.Tests', 'Shared.Windows.Tests', 'DinoReader.Tests')  # every test project Dino work runs (Slice 616: ReadTheStupidText.Tests is RTST's and parked; Slice 615: Shared.Windows.Tests holds the Windows-only shared tests, run wherever Shared.Tests runs)
# First match wins. A path reaches the test projects named here; builds come from the CI rules (Get-ShipRuns) plus Mobile.Shared below.
$testRules = @(
    @{ Pattern = '^src/Shared/Sirous\.Reading\.(Mobile\.Shared|Application|Domain|Infrastructure|Documents)/'; Tests = $allTests }  # Dino references Infrastructure and Documents too
    # FallbackGuardTests and SherpaVersionPinTests (Shared.Tests) scan all of src/, so every code folder also reaches Shared.Tests (the CI selector does the same).
    @{ Pattern = '^src/Shared/AndroidSherpaPackaging\.props$'; Tests = @('Shared.Tests') }
    @{ Pattern = '^src/Dino/DinoReader\.(Core|App)/'; Tests = @('DinoReader.Tests', 'Shared.Tests') }
    @{ Pattern = '^(tools/dino/DinoReader\.BookBuilder|content/dino)/'; Tests = @('DinoReader.Tests') }
    # Slice 675 part D: once content/dino is ignored, a book change shows in this repo only as a new pin (content.mjs push writes it), so the pin selects what the folder selected.
    @{ Pattern = '^content\.lock$'; Tests = @('DinoReader.Tests') }
    # TestFakes.cs, TranslationFakes.cs and MainThreadStub.cs are Shared.Tests files; RTST's tests link them (parked), so only Shared.Tests runs (Slice 616).
    @{ Pattern = '^tests/Shared/Shared\.Tests/'; Tests = @('Shared.Tests') }
    @{ Pattern = '^tests/Shared/Shared\.Windows\.Tests/'; Tests = @('Shared.Windows.Tests') }
    @{ Pattern = '^tests/Dino/DinoReader\.Tests/'; Tests = @('DinoReader.Tests') }
    # Shared build inputs reach every project, so every test project runs (the same fail-safe as an unknown file).
    @{ Pattern = '^(Directory\.(Build|Packages)\.(props|targets)|global\.json|nuget\.config|[^/]+\.slnx)$'; Tests = $allTests }
)
$buildCommands = [ordered]@{
    'dino-android' = 'dotnet build src/Dino/DinoReader.App/DinoReader.App.csproj -f net11.0-android'
    'dino-windows' = 'dotnet build src/Dino/DinoReader.App/DinoReader.App.csproj -f net11.0-windows10.0.19041.0 -p:IncludeAndroid=false -p:Platform=x64'
}

function Get-FastCheckTests([string[]]$Changed) {
    if ($Changed -contains $unknown) { return $allTests }
    $tests = @(foreach ($file in $Changed) { foreach ($rule in $testRules) { if ($file -match $rule.Pattern) { $rule.Tests; break } } })
    if ($tests -contains 'Shared.Tests') { $tests += 'Shared.Windows.Tests' }  # Slice 615: the Windows-only shared tests run wherever Shared.Tests does
    return @($allTests | Where-Object { $tests -contains $_ })
}

function Get-FastCheckBuilds([string[]]$Changed) {
    if ($Changed -contains $unknown) { return @($buildCommands.Keys) }
    $code = @($Changed | Where-Object { $_ -notmatch '^(tools|\.maestro)/' })
    if ($code.Count -eq 0) { return @() }
    $runs = @(Get-ShipRuns $code)
    if ($code | Where-Object { $_ -match '^src/Shared/Sirous\.Reading\.Mobile\.Shared/' }) { $runs += 'dino-android' }
    return @($buildCommands.Keys | Where-Object { $runs -contains $_ })
}

# Slice 376 item 4: a flow edit or a manifest edit runs the flow lint and the contact-sheet self-test (a takeScreenshot with no manifest entry failed only in CI, PR #1097).
$flowSelfTestPattern = '^(\.maestro/|tools/emulator/(screenshot-frames\.json|contact-sheet\.ps1|test-contact-sheet\.ps1|lint-flows\.ps1|test-lint-flows\.ps1|common\.ps1)$|tools/emulator/fixtures/)'
$flowSelfTestCommands = @('pwsh -NoProfile -Command ./tools/emulator/lint-flows.ps1', 'pwsh -NoProfile -Command ./tools/emulator/test-lint-flows.ps1', 'pwsh -NoProfile -Command ./tools/emulator/test-contact-sheet.ps1')

# Slice 635 item 65: the same paths as the `paths:` filter of .github/workflows/public-name.yml (what tools/dino/check-public-name.mjs scans); keep the two lists equal.
$publicNamePattern = '^(PRIVACY\.md$|content\.lock$|site/|alexa/skill-package/|content/dino/[^/]+/book\.json$|worker/[^/]+\.ts$|worker/(events|sonos)/|docs/plan/slices/|src/Dino/DinoReader\.App/(DinoReader\.App\.csproj|Platforms/Windows/Package\.appxmanifest|Resources/Strings/AppResources\.resx)$|tools/dino/([^/]+\.mjs|public-name\.json)$|tools/dino/(picture-lessons|store-notifications)/|\.github/scripts/store-products[^/]*\.mjs$|docs/store-listings/dino/[^/]+\.md$|docs/analytics/ninjalog-[^/]*\.template\.json$|docs/analytics/ninjalog-dashboards/|\.github/workflows/public-name\.yml$)'
$publicNameCommand = 'node tools/dino/check-public-name.mjs'

# Flow commands and the public-name command are decided separately: a change can need both, and an unreadable change (`*`) needs everything.
function Get-FastCheckSelfTests([string[]]$Changed) {
    $isUnknown = $Changed -contains $unknown
    $commands = @()
    if ($isUnknown -or @($Changed | Where-Object { $_ -match $flowSelfTestPattern }).Count -gt 0) { $commands += $flowSelfTestCommands }
    # PR #1919 failed `public-name` in CI on "Dino Reader" in a store-listing note; run the same Node check locally for the files it scans.
    if ($isUnknown -or @($Changed | Where-Object { $_ -match $publicNamePattern }).Count -gt 0) { $commands += $publicNameCommand }
    return $commands
}

function Write-FastChecks([string[]]$Changed) {
    $builds = @(Get-FastCheckBuilds $Changed)
    $tests = @(Get-FastCheckTests $Changed)
    $selfTests = @(Get-FastCheckSelfTests $Changed)
    foreach ($app in $builds) { Write-Output $buildCommands[$app] }
    foreach ($project in $tests) { Write-Output "dotnet test tests/$($testGroups[$project])/$project/$project.csproj" }
    foreach ($command in $selfTests) { Write-Output $command }
    if ($script:rtstParked) { Write-Host $rtstParkedLine }
    if ($builds.Count + $tests.Count + $selfTests.Count -eq 0) { if (-not $script:rtstParked) { Write-Host 'No build or unit-test project is touched by this change (test tooling and docs only).' } }
    elseif ($builds | Where-Object { $_ -like '*-android' }) { Write-Host 'note: where only the maui-android workload is installed, add -p:IncludeWindows=false to the Android builds.' }
}

# @(...) keeps an emptied list (every file was an RTST one) an empty array; a bare $null would pipe as one null file and name everything.
if ($Checks) { Write-FastChecks @(Get-ChangedFiles); return }

$result = Get-DeviceRuns @(Get-ChangedFiles)
if ($script:rtstParked) { Write-Host $rtstParkedLine }
$selected = @(Select-Platform $result.Runs)
$candidates = @(Select-Platform $allRuns)
if ($Raw) {
    $skipped = @($candidates | Where-Object { $selected -notcontains $_ })
    if ($skipped.Count -gt 0) { Write-Host "device tests skipped (the change does not touch them): $($skipped -join ', ')" }
    if ($selected.Count -eq 0) { Write-Host "NO $Platform APP IS TOUCHED BY THIS CHANGE: no device test will run. That is not a test pass, it is a skip." }
    $selected | ForEach-Object { ($_ -split '-')[0] } | Select-Object -Unique
    return
}
Write-Host ("device runs: " + $(if ($selected.Count) { $selected -join ', ' } else { '(none)' }))
if ($selected.Count -eq 0) { Write-Host "NO APP IS TOUCHED BY THIS CHANGE: no device test will run. That is not a test pass, it is a skip." }
foreach ($skip in ($candidates | Where-Object { $selected -notcontains $_ })) { Write-Host "skipped: $skip (no changed file maps to it)" }
foreach ($note in $result.Why.Values) { Write-Host "note: $note" }
