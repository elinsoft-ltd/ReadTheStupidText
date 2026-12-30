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
  (Mobile.Shared always names the Dino Android app) and the test lines. Slice 699 part B: the test lines are the `command` of each group
  `test-map.mjs pick --json` picks from .claude/test-map.json; a file no line matches (UNKNOWN) prints every group's command and says so. A `{changed}` in a command is printed filled: the changed files, or `--base origin/main` when unread.
  Slice 616: a file under src/Rtst/ or tests/Rtst/ (or ReadTheStupidText.Rtst.slnx) is dropped from the change first and one line says RTST is parked:
  no RTST build, test or device run is ever named. A change that cannot be read names every Dino check. A tooling-only change prints no build line; it prints the test lines the list gives it (for a tools/ script the tools-selftests-<folder>-pwsh groups that read it, for a tools/ .mjs file tools-node).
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

# Slice 750 L2: Windows PowerShell 5.1 decodes a native command's output with [Console]::OutputEncoding and encodes what it pipes into one with $OutputEncoding, both the OEM/ANSI page by default,
# so a non-ASCII file name came back or went in as `?`. Both are UTF-8 for the call (pwsh already is), then put back.
function Invoke-NodeUtf8([scriptblock]$Command) {
    $oldPipe = $global:OutputEncoding
    $oldConsole = $null
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    try { $oldConsole = [Console]::OutputEncoding; [Console]::OutputEncoding = $utf8 } catch { $oldConsole = $null }   # no console handle (a redirected CI step): the pipe setting alone still holds
    $global:OutputEncoding = $utf8
    try { & $Command } finally {
        $global:OutputEncoding = $oldPipe
        if ($oldConsole) { try { [Console]::OutputEncoding = $oldConsole } catch { $null = $_ } }
    }
}

function Get-ChangedFiles {
    if ($Files) { return @(Remove-ParkedFiles @($Files)) }
    $out = Invoke-NodeUtf8 { & node $shipTargets --local --files --base $Base --repo-root $repoRoot }
    # Unknown only on a node/git failure or its `*` answer; a clean tree is an empty list, not "unknown".
    if ($LASTEXITCODE -ne 0 -or @($out) -contains $unknown) { return @($unknown) }
    return @(Remove-ParkedFiles @($out | Where-Object { $_ }))
}

# The CI flags (windows, android, dinoapp, dinowin) for these files, as device runs.
function Get-ShipRuns([string[]]$Changed) {
    $flags = @{}
    $lines = @(Invoke-NodeUtf8 { $Changed | & node $shipTargets --local --stdin })   # names go in as UTF-8 (ship-targets.mjs reads only standard input)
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
# Slice 699 part B: the test lines come from the one list (.claude/test-map.json) through `test-map.mjs pick --json`; each picked group's `command` is printed.
$testMapScript = Join-Path $repoRoot '.github\scripts\test-map.mjs'
$testMapList = Join-Path $repoRoot '.claude\test-map.json'
$buildCommands = [ordered]@{
    'dino-android' = 'dotnet build src/Dino/DinoReader.App/DinoReader.App.csproj -f net11.0-android'
    'dino-windows' = 'dotnet build src/Dino/DinoReader.App/DinoReader.App.csproj -f net11.0-windows10.0.19041.0 -p:IncludeAndroid=false -p:Platform=x64'
}

# The list is UTF-8 without a BOM; Windows PowerShell 5.1 reads such a file as ANSI unless told (Slice 704 part D).
function Read-TestList { return Get-Content -Raw -Encoding UTF8 -LiteralPath $testMapList | ConvertFrom-Json }

# Every group's command, in the list's own order: what this script prints for an unknown file or a failed pick (everything except a `manual` group, a check that needs a PC run, Slice 699 part C). `test-map.mjs run` itself stops on an unknown file.
function Get-AllTestCommands {
    $list = Read-TestList
    return @($list.groups.PSObject.Properties | Where-Object { $_.Value.command -and -not $_.Value.manual } | ForEach-Object { $_.Value.command })
}

# The test lines for these files: @{ Commands = <the picked groups' commands>; Note = <a line to say, or $null> }.
function Get-FastCheckTests([string[]]$Changed) {
    if ($Changed -contains $unknown) { return @{ Commands = @(Get-AllTestCommands); Note = 'the changed files could not be read, so every test group runs.' } }
    if ($Changed.Count -eq 0) { return @{ Commands = @(); Note = $null } }
    # Any failure (node missing, pick exits non-zero, bad JSON) must mean "test more": $ErrorActionPreference = 'Stop' makes a native failure throw, so it is caught here.
    try {
        $picked = Invoke-Pick $Changed
        $list = Read-TestList
        $commands = @($picked.Groups | ForEach-Object { $list.groups.($_).command } | Where-Object { $_ })
    } catch {
        return @{ Commands = @(Get-AllTestCommands); Note = "test-map.mjs pick failed ($($_.Exception.Message)), so every test group runs." }
    }
    if ($picked.Unknown.Count -gt 0) {
        return @{ Commands = @(Get-AllTestCommands); Note = "UNKNOWN files (no line in .claude/test-map.json matches: $($picked.Unknown -join ', ')), so every test group runs. Add a line for them." }
    }
    return @{ Commands = $commands; Note = $null }
}

# `pick` reads the files from a UTF-8 file, one a line: a comma in a name would split a --files argument, and a long change set passes the length of a Windows command line.
# Not a pipe: Windows PowerShell 5.1 takes only the global $OutputEncoding for one, so a non-ASCII name would arrive as `?` (Slice 704 part D). Returns @{ Groups; Unknown }.
function Invoke-Pick([string[]]$Changed) {
    $fileList = [System.IO.Path]::GetTempFileName()
    try {
        [System.IO.File]::WriteAllLines($fileList, $Changed)
        $json = Invoke-NodeUtf8 { & node $testMapScript pick --json --root $repoRoot --files-from $fileList }
        $pickExit = $LASTEXITCODE
    } finally { Remove-Item -LiteralPath $fileList -Force }
    $result = if ($json) { ($json | Out-String) | ConvertFrom-Json }
    # Exit 1 with files under `unknown` is an answer: those files have no line. Any other non-zero exit is a failed pick.
    if ($pickExit -ne 0 -and -not ($pickExit -eq 1 -and $result.unknown)) { throw "exit code $pickExit" }
    return @{ Groups = @($result.groups | ForEach-Object { $_.group } | Sort-Object -Unique); Unknown = @($result.unknown | Where-Object { $_ }) }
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

# Slice 743 part A: the commands of dino-own and shared-own hold `{changed}`; printed as it is, the program runs nothing. Filled as `test-map.mjs run` does (each file quoted).
$changedToken = '{changed}'
$unreadableChange = if ($Base -match '^[\w./-]+$') { "--base $Base" } else { "--base `"$Base`"" }   # Slice 780: a value with a space or shell character is quoted in the printed command; origin/main by default, what ship-targets.mjs hands CI; the script's own -Base otherwise (Slice 769 B1)
$maxCommandLength = 8000   # cmd.exe takes 8191 characters

# A list too long for one command line is printed as several lines: the program works file by file, so together they pick the same classes.
function Expand-Changed([string]$Command, [string[]]$Changed) {
    if (-not $Command.Contains($changedToken)) { return $Command }
    if ($Changed -contains $unknown) { return $Command.Replace($changedToken, $unreadableChange) }
    $batch = ''
    foreach ($file in $Changed) {
        $quoted = '"' + $file + '"'
        if ($batch -and ($Command.Length + $batch.Length + $quoted.Length) -gt $maxCommandLength) { $Command.Replace($changedToken, $batch); $batch = '' }
        $batch = if ($batch) { "$batch $quoted" } else { $quoted }
    }
    $Command.Replace($changedToken, $batch)
}

function Write-FastChecks([string[]]$Changed) {
    $builds = @(Get-FastCheckBuilds $Changed)
    $picked = Get-FastCheckTests $Changed
    $tests = @($picked.Commands)
    $selfTests = @(Get-FastCheckSelfTests $Changed)
    foreach ($app in $builds) { Write-Output $buildCommands[$app] }
    foreach ($command in $tests) { Expand-Changed $command $Changed }
    foreach ($command in $selfTests) { Write-Output $command }
    if ($script:rtstParked) { Write-Host $rtstParkedLine }
    if ($picked.Note) { Write-Host "note: $($picked.Note)" }
    if ($builds.Count + $tests.Count + $selfTests.Count -eq 0) { if (-not $script:rtstParked) { Write-Host 'No build or unit-test project is touched by this change (docs, or files the list says need no test).' } }
    elseif ($builds | Where-Object { $_ -like '*-android' }) { Write-Host 'note: where only the maui-android workload is installed, add -p:IncludeWindows=false to the Android builds.' }
}

# @(...) keeps an emptied list (every file was an RTST one) an empty array; a bare $null would pipe as one null file and name everything.
# Slice 750 L2: a list that cannot be read (malformed JSON) used to end the script with no line at all; it now says so on the error stream and ends with exit code 1.
if ($Checks) {
    try { Write-FastChecks @(Get-ChangedFiles) } catch {
        [Console]::Error.WriteLine("ERROR: test-targets.ps1 -Checks could not name the checks: $($_.Exception.Message) (is .claude/test-map.json valid JSON?)")
        exit 1
    }
    return
}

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
