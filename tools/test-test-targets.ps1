<#
.SYNOPSIS
  Self-test for test-targets.ps1 -Checks (Slice 207, Slice 699 part B): which build, test and check lines a diff names. The test lines come from
  .claude/test-map.json through .github/scripts/test-map.mjs. Needs node and no device.
  Run it in both `powershell` (5.1) and `pwsh`.
#>
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'test-targets.ps1'
$failed = 0

function Get-CheckLines([string[]]$Files) {
    $lines = @(& $script -Checks -Files $Files 6>$null | ForEach-Object { "$_" })
    if ($lines -match '\{changed\}') { $script:failed++; Write-Host "FAIL: a printed line holds {changed}, so typed as printed it runs nothing: $($lines -match '\{changed\}' -join ' | ')" }
    return $lines
}

function Assert-Lines([string]$Name, [string[]]$Files, [string[]]$Expected) {
    $actual = Get-CheckLines $Files
    $Expected = @(Expand-Expected $Expected $Files)
    if (($actual -join "`n") -ne ($Expected -join "`n")) {
        $script:failed++
        Write-Host "FAIL: $Name`n  expected: $($Expected -join ' | ')`n  got:      $($actual -join ' | ')"
    }
}

$dinoAndroid = 'dotnet build src/Dino/DinoReader.App/DinoReader.App.csproj -f net11.0-android'
$dinoWindows = 'dotnet build src/Dino/DinoReader.App/DinoReader.App.csproj -f net11.0-windows10.0.19041.0 -p:IncludeAndroid=false -p:Platform=x64'
# The test commands are the `command` of each group in .claude/test-map.json; the lines come out in the order pick prints the groups (by group name).
$sharedTests = 'dotnet test tests/Shared/Shared.Tests/Shared.Tests.csproj'
$sharedWinTests = 'dotnet test tests/Shared/Shared.Windows.Tests/Shared.Windows.Tests.csproj'
$scriptsNode = 'node --test ".github/scripts/*.test.mjs"'
$scriptsNodeOwner = 'node --test .github/scripts/store-writes-list.test.mjs'   # Slice 726d: comes with every scripts-node line
$workerNode = 'node --test "worker/*.test.mjs"'
$toolsNode = 'node --test "tools/**/*.test.mjs" ".claude/skills/**/*.test.mjs" tests/skill-size.test.mjs'
$desktopOpenBook = 'pwsh -NoProfile -File tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check dino-open-book'   # Slice 699 part D: desktop checks
$desktopPageTurn = 'pwsh -NoProfile -File tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check dino-page-turn'
$dinoContent = 'dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj --filter-class "DinoReader.Tests.AudioClipManifestTests" --filter-class "DinoReader.Tests.FarsiGlossaryTests" --filter-class "DinoReader.Tests.TranslationOnlyLanguageTests" --filter-class "DinoReader.Tests.GentleTextTests" --filter-class "DinoReader.Tests.AuthoredVoiceTests"'   # Slice 697 / 699 part C: a book pin (content.lock) runs this and tools-python; Slice 750 part F: it runs the Farsi glossary check too; Slice 750 part T: and the voice-per-translation check; then the harm-word check (GentleTextTests) and the authored-voice check (AuthoredVoiceTests)
# Slice 699 part E: many groups' commands are long class lists, so they are read from the list by name.
$testList = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $PSScriptRoot '../.claude/test-map.json') | ConvertFrom-Json
# A group that is not in the list stops this script: an empty command would silently drop out of an expected list (Slice 743 part A removed the area groups).
function Get-GroupCommand([string]$Group) {
    $command = $testList.groups.$Group.command
    if (-not $command) { throw "test-test-targets.ps1: no group '$Group' with a command in .claude/test-map.json" }
    return $command
}
# ClaudeSkills Slice 601 part C: a fork's pull request gets no key, so no test picker (.github/actions/test-picker sets this); every check below reads the picker's answer.
if ($env:TEST_PICKER_FORK -eq 'true') { Write-Host '::notice::the test-targets self-test is skipped: a pull request from a fork has no test picker'; exit 0 }
# A printed `{changed}` is filled with the changed files, quoted (an RTST file is dropped from the change), or `--base origin/main` for an unreadable change.
function Expand-Expected([string[]]$Commands, [string[]]$Files) {
    $argument = if ($Files -contains '*') { '--base origin/main' } else { @($Files | Where-Object { $_ -notmatch '^(src|tests)/Rtst/' } | ForEach-Object { '"' + $_ + '"' }) -join ' ' }
    return @($Commands | ForEach-Object { $_.Replace('{changed}', $argument) })
}
$toolsPython = Get-GroupCommand 'tools-python'   # Slice 633 item 21: a pin can move a book's audio-cast.json, which the premade-audio test reads
# The self-tests run as one group per folder (the emulator folder as five, the phone folder as two) and shell, because one group passed the 10-minute cap; in the order pick prints them.
$selftestFolders = @('desktop-vm', 'emulator-build', 'emulator-lint', 'emulator-lintselftest', 'emulator-nobuild', 'emulator-rest', 'phone', 'phonerun', 'root', 'scan')
# Slice 726: a line picks only the groups whose tests read its files (the readers: READERS in .github/scripts/test-map-selftests.test.mjs), in pwsh only; in the order pick prints them.
function Get-SelftestCommands([string[]]$Folders) { return @($Folders | ForEach-Object { Get-GroupCommand "tools-selftests-$_-pwsh" }) }
$allSelftests = @($selftestFolders | ForEach-Object { Get-GroupCommand "tools-selftests-$_-powershell"; Get-GroupCommand "tools-selftests-$_-pwsh" })   # an unknown file still picks both shells
$sharedDino = Get-GroupCommand 'shared-dino'
# Slice 718: the whole Dino project is three groups (letters A-L, M-T, and every class they leave out), each under the 600 s cap of one group.
$dinoTests1 = Get-GroupCommand 'dino-tests-1'
$dinoTests2 = Get-GroupCommand 'dino-tests-2'
$dinoTests3 = Get-GroupCommand 'dino-tests-3'
$dinoScanners = Get-GroupCommand 'dino-scanners'
$sharedGuards = Get-GroupCommand 'shared-guards'   # the Shared.Tests classes that scan src/: they run with every Dino source file
$sharedDebug = Get-GroupCommand 'shared-debug-hooks'   # Slice 705b: the Debug-only hook tests GitHub's Release run leaves out; with every shared-tests line
# Slice 743 part A: a Dino source file runs its own tests and the scanners (dino-own), the Shared.Tests classes that read it (shared-own) and the guards; the flows and word lists run dino-file-readers.
$dinoOwn = Get-GroupCommand 'dino-own'
$sharedOwn = Get-GroupCommand 'shared-own'
$dinoUsage = Get-GroupCommand 'dino-usage'
$dinoFileReaders = Get-GroupCommand 'dino-file-readers'
$dinoWired = @($dinoOwn, $sharedGuards, $sharedOwn)   # registration and startup files
$dinoSource = $dinoWired + @($sharedWinTests)   # every other file of DinoReader.App and DinoReader.Core
$sharedSource = @($dinoOwn, $sharedDebug, $sharedGuards, $sharedOwn)   # Slice 743 part B: a src/Shared source file runs its own tests, never a whole test project
# Slice 703 part A: the Python tests, and the download hold self-test that any tools/emulator/ change adds (it sorts before the other tool groups).
$toolsPython = Get-GroupCommand 'tools-python'
$downloadHold = @(Get-GroupCommand 'tools-download-hold-powershell'; Get-GroupCommand 'tools-download-hold-pwsh')
$sherpaPins = Get-GroupCommand 'shared-sherpa-pins'   # Slice 707 C1: the small groups a workflow or CI script line picks
$packsWorkflow = Get-GroupCommand 'shared-packs-workflow'
$noTestBooks = Get-GroupCommand 'dino-no-test-books'
$skillSize = Get-GroupCommand 'skill-size'   # Slice 707 B3: the group a SKILL.md edit picks
# The list's own order: what an unknown or unreadable change prints. The two desktop-VM groups are `manual` (a check that needs a PC run), so an unknown file never selects them (Slice 699 part C).
$allGroups = @($dinoTests1, $dinoTests2, $dinoTests3, $dinoOwn, $sharedOwn, $dinoUsage, $dinoFileReaders, $sharedTests, $sharedDebug, $sharedGuards, $sharedDino, $sharedWinTests, $scriptsNode, $scriptsNodeOwner, $workerNode, $toolsNode, $skillSize, $toolsPython) + $downloadHold + $allSelftests + @($sherpaPins, $packsWorkflow, $dinoContent, $noTestBooks, $dinoScanners)

try { $null = Get-GroupCommand 'dino-other'; $failed++; Write-Host 'FAIL: Get-GroupCommand accepted a group that is not in the list' } catch { $null = $_ }

# Slice 616: no check line, for any change, ever names RTST (a build under src/Rtst/ or the ReadTheStupidText.Tests project).
function Assert-NoRtst([string]$Name, [string[]]$Files) {
    # A path, project or solution of RTST: the shared tests' own namespace is ReadTheStupidText.Tests, and shared-dino names it in its filters.
    $rtstLines = @(Get-CheckLines $Files | Where-Object { $_ -match 'Rtst[/\\.]|ReadTheStupidText\.(App|Mobile|Windows)\b|ReadTheStupidText\.Tests\.csproj' })
    if ($rtstLines.Count -gt 0) { $script:failed++; Write-Host "FAIL: $Name names RTST: $($rtstLines -join ' | ')" }
}

# Mobile.Shared always names the Dino Android app, even for iOS-only code (which CI maps to iOS alone).
Assert-Lines 'Slice 743 part B: a Mobile.Shared iOS file runs the Dino Android build and its own tests, with no Windows-only tests' @('src/Shared/Sirous.Reading.Mobile.Shared/Platforms/iOS/X.cs') (@($dinoAndroid) + $sharedSource)
Assert-NoRtst 'a Mobile.Shared file' @('src/Shared/Sirous.Reading.Mobile.Shared/PackDownloadHost.cs')
Assert-NoRtst 'a Domain file' @('src/Shared/Sirous.Reading.Domain/A.cs')
Assert-NoRtst 'a DinoReader.Core file' @('src/Dino/DinoReader.Core/A.cs')
Assert-NoRtst 'a shared build input' @('Directory.Build.props')
Assert-NoRtst 'the shared fake files' @('tests/Shared/Shared.Tests/TestFakes.cs', 'tests/Shared/Shared.Tests/TranslationFakes.cs')
Assert-NoRtst 'an unreadable change' @('*')
Assert-NoRtst 'an unknown file (every group runs)' @('weird/never-listed.bin')
Assert-Lines 'Slice 743: a Dino.Core file runs its own tests and the scanners, the shared guards and readers, the Windows-only shared tests, and the Dino builds' @('src/Dino/DinoReader.Core/A.cs') (@($dinoAndroid, $dinoWindows) + $dinoSource)
foreach ($core in 'PlaybackSteps', 'HighlightMarks', 'StorySegmenter', 'SegmentSlicer') {
    Assert-Lines "Slice 704 D3: $core.cs adds the two desktop checks to what every DinoReader.Core file runs" @("src/Dino/DinoReader.Core/$core.cs") (@($dinoAndroid, $dinoWindows, $desktopOpenBook, $desktopPageTurn) + $dinoSource)
}
$purchases = 'src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs'
Assert-Lines 'Slice 699 E3 / 743: a store file runs its own tests, the scanners and the Shared source guard and Windows-only classes, not a whole test project' @($purchases) (@($dinoAndroid) + $dinoSource)
foreach ($startup in 'src/Dino/DinoReader.App/Registration/PurchasesRegistration.cs', 'src/Dino/DinoReader.App/MauiProgram.cs') {
    Assert-Lines "Slice 699 E4 / 743: $startup runs only the scanner and source guard classes and the classes naming it" @($startup) (@($dinoAndroid, $dinoWindows) + $dinoWired)
}
Assert-Lines 'Slice 616: an RTST tray file prints nothing to run (RTST is dropped)' @('src/Rtst/ReadTheStupidText.Windows.Tray/A.cs') @()
Assert-Lines 'Slice 616: an RTST App file prints nothing to run' @('src/Rtst/ReadTheStupidText.App/A.xaml.cs') @()
Assert-Lines 'Slice 616: the RTST solution file prints nothing to run' @('ReadTheStupidText.Rtst.slnx') @()
Assert-Lines 'Slice 616: an RTST file next to a Dino file leaves only the Dino checks' @('src/Rtst/ReadTheStupidText.Mobile/A.cs', 'src/Dino/DinoReader.Core/A.cs') (@($dinoAndroid, $dinoWindows) + $dinoSource)
Assert-Lines 'Slice 616: TestFakes.cs (a Shared.Tests file) runs only the shared tests, with no build' @('tests/Shared/Shared.Tests/TestFakes.cs') @($sharedDebug, $sharedTests, $sharedWinTests)
Assert-Lines 'Slice 616: MainThreadStub.cs runs only the shared tests, with no build' @('tests/Shared/Shared.Tests/MainThreadStub.cs') @($sharedDebug, $sharedTests, $sharedWinTests)
Assert-Lines 'the Android sherpa packaging props run the script tests and the Shared classes that read them (SherpaVersionPinTests), with no Dino build (Slice 633 item 5, 743 part B)' @('src/Shared/AndroidSherpaPackaging.props') @($scriptsNode, $sharedOwn)
Assert-Lines 'a Shared.Tests file runs the shared tests with no build' @('tests/Shared/Shared.Tests/A.cs') @($sharedDebug, $sharedTests, $sharedWinTests)
Assert-Lines 'Slice 615: a Shared.Windows.Tests file runs only the Windows-only shared tests, with no build' @('tests/Shared/Shared.Windows.Tests/A.cs') @($sharedWinTests)
Assert-Lines 'a Dino test file runs the Dino tests with no build' @('tests/Dino/DinoReader.Tests/A.cs') @($dinoTests1, $dinoTests2, $dinoTests3)
Assert-Lines 'Slice 704 D1: a file name with a comma is one file, not an unknown half that names every group' @('tests/Dino/DinoReader.Tests/Last, first.cs') @($dinoTests1, $dinoTests2, $dinoTests3)
Assert-Lines 'Slice 616: an RTST test file prints nothing to run (RTST is dropped)' @('tests/Rtst/ReadTheStupidText.Tests/A.cs') @()
Assert-Lines 'test tooling alone names no build line and runs the self-tests that load it' @('tools/lease-common.ps1') ($downloadHold + (Get-SelftestCommands @('emulator-build', 'emulator-lint', 'emulator-lintselftest', 'emulator-nobuild', 'emulator-rest', 'phone', 'phonerun', 'root', 'scan')))
Assert-Lines 'Slice 719: a SKILL.md runs only the skill size test' @('.claude/skills/create-dino-story/SKILL.md') @($skillSize)
Assert-Lines 'Slice 719: a change of only the test list runs the Node tests that read it and this self-test' @('.claude/test-map.json') (@($scriptsNode) + (Get-SelftestCommands @('root')))
foreach ($words in 'create-dino-story/fa-forbidden.json', 'create-dino-story/fa-glossary.md', 'dino-storytelling/farsi-vowel-glossary.md') {
    Assert-Lines "Slice 719: $words runs the Dino group that reads it" @(".claude/skills/$words") @($dinoFileReaders)
}
Assert-Lines 'Slice 726: a Windows check script runs the self-tests that read it, not the emulator or phone ones' @('tools/desktop-vm/checks/dino-store.ps1') (Get-SelftestCommands @('desktop-vm', 'root', 'scan'))
Assert-Lines 'Slice 726: a phone self-test runs the phone groups, the emulator-rest one that reads the folder and the scanners' @('tools/phone/test-run-checks.ps1') (Get-SelftestCommands @('emulator-rest', 'phone', 'phonerun', 'scan'))
$lintFlows = 'pwsh -NoProfile -Command ./tools/emulator/lint-flows.ps1'
$lintSelfTest = 'pwsh -NoProfile -Command ./tools/emulator/test-lint-flows.ps1'
$contactSheet = 'pwsh -NoProfile -Command ./tools/emulator/test-contact-sheet.ps1'
$selfTests = @($lintFlows, $lintSelfTest, $contactSheet)
# Slice 708: a flow picks only the self-test groups that read it (Slice 726: no emulator-build and no emulator-nobuild).
$dinoFlowSelftests = Get-SelftestCommands @('emulator-lint', 'emulator-lintselftest', 'emulator-rest')
$rtstFlowSelftests = Get-SelftestCommands @('emulator-lint', 'emulator-lintselftest', 'phonerun')
Assert-Lines 'Slice 376 item 4: a flow edit names the flow lint and the self-tests, no build' @('.maestro/dino/back-cover.yaml') (@($dinoFlowSelftests) + $selfTests)
Assert-Lines 'Slice 719: an ios-* flow also runs the Dino group and the Node test (queue.test.mjs reads its header)' @('.maestro/dino/ios-back-cover.yaml') (@($dinoFileReaders, $toolsNode) + $dinoFlowSelftests + $selfTests)
Assert-Lines 'Slice 750 K2: the subscription flip flow also runs the scanners, where IosFlipBaselineGuardTests is' @('.maestro/dino/ios-subscription-flip.yaml') (@($dinoFileReaders, $dinoScanners, $toolsNode) + $dinoFlowSelftests + $selfTests)
Assert-Lines 'Slice 719: a store-shot flow also runs the Dino group whose tests read it' @('.maestro/dino/store-shot-ios-1-picture.yaml') (@($dinoFileReaders) + $dinoFlowSelftests + $selfTests)
Assert-Lines 'Slice 719: the Duo record flow also runs the Node test that reads it' @('.maestro/dino/store-shot-ios-duo-3-record.yaml') (@($dinoFileReaders, $toolsNode) + $dinoFlowSelftests + $selfTests)
Assert-Lines 'Slice 376 item 4: an RTST flow edit names them too' @('.maestro/rtst/speed.yaml') (@($rtstFlowSelftests) + $selfTests)
Assert-Lines 'Slice 376 item 4: a manifest edit names them' @('tools/emulator/screenshot-frames.json') ($downloadHold + (Get-SelftestCommands @('emulator-lint', 'emulator-lintselftest', 'emulator-rest')) + $selfTests)
Assert-Lines 'Slice 376 item 8: a lint fixture names them' @('tools/emulator/fixtures/lint/shot-listed.yaml') ($downloadHold + (Get-SelftestCommands @('emulator-lintselftest')) + $selfTests)
Assert-Lines 'Slice 376 item 8: the lint self-test names them' @('tools/emulator/test-lint-flows.ps1') ($downloadHold + (Get-SelftestCommands @('emulator-lintselftest', 'scan')) + $selfTests)
Assert-Lines 'Slice 376 item 8: common.ps1 (dot-sourced by the lint) names them' @('tools/emulator/common.ps1') ($downloadHold + (Get-SelftestCommands @('emulator-build', 'emulator-lint', 'emulator-lintselftest', 'emulator-nobuild', 'emulator-rest', 'phonerun', 'root', 'scan')) + $selfTests)
$publicName = 'node tools/dino/check-public-name.mjs'
Assert-Lines 'Slice 699: a store-listing note reaches no test, and still names the public-name check, no build' @('docs/store-listings/dino/app-review-notes.md') @($publicName)
Assert-Lines 'Slice 635 item 65: a site page names the Worker tests and the public-name check, no build' @('site/index.html') @($workerNode, $publicName)
Assert-Lines 'Slice 635 item 65: PRIVACY.md names the public-name check' @('PRIVACY.md') @($publicName)
Assert-Lines 'Slice 635 item 65, Slice 750 K1: the Alexa skill package names the Worker tests and the public-name check' @('alexa/skill-package/skill.json') @($workerNode, $publicName)
Assert-Lines 'Slice 635 item 65: a slice file names the public-name check' @('docs/plan/slices/635-feedback-loop-2026-12-12-0955-leftovers.md') @($publicName)
Assert-Lines 'Slice 675 part D: a new pin (content.lock) names only the orphan-clip test (Slice 697), the Farsi glossary check (Slice 750 part F), the voice-per-translation check (Slice 750 part T), the authored-voice check (AuthoredVoiceTests), the Python tool tests (Slice 633 item 21) and the public-name check, never the full Dino suite' @('content.lock') @($dinoContent, $toolsPython, $publicName)
Assert-Lines 'Slice 704 D1: a book file (content/dino, git-ignored) reaches no test group, only the public-name check' @('content/dino/some-book/book.json') @($publicName)
Assert-Lines 'Slice 635 item 65: a Worker source file names the Worker tests and the public-name check' @('worker/sonos.ts') @($workerNode, $publicName)
Assert-Lines 'Slice 635 item 65: the check itself names the tool tests and the public-name check' @('tools/dino/check-public-name.mjs') @($toolsNode, $publicName)
Assert-Lines 'Slice 635 item 65: a flow file and a store-listing note name both the flow checks and the public-name check' @('.maestro/dino/back-cover.yaml', 'docs/store-listings/dino/app-review-notes.md') (@($dinoFlowSelftests) + $selfTests + @($publicName))
Assert-Lines 'Slice 635 item 65: a non-Dino store-listing file names no public-name check' @('docs/store-listings/other/notes.txt') @()
Assert-Lines 'a shared build input names every Dino build and the Dino, shared and script tests' @('Directory.Build.props') @($dinoAndroid, $dinoWindows, $dinoTests1, $dinoTests2, $dinoTests3, $scriptsNode, $sharedDebug,$sharedTests, $sharedWinTests)
Assert-Lines 'an unreadable change names every Dino build, every test group and every self-check' @('*') (@($dinoAndroid, $dinoWindows) + $allGroups + $selfTests + @($publicName))
Assert-Lines 'Slice 699: a file no line matches (UNKNOWN) names every test group, the program rule' @('weird/never-listed.bin') $allGroups
Assert-Lines 'Slice 699: a docs-only change names no test' @('docs/notes/x.txt') @()

# Slice 743 part A: the line as typed, spelled out; and a file list too long for one command line is split, each line short enough for cmd.exe, every file named.
$spelledOut = 'node .github/scripts/dino-own-tests.mjs --run --scanners "src/Dino/DinoReader.App/MauiProgram.cs"'
$mauiLines = Get-CheckLines @('src/Dino/DinoReader.App/MauiProgram.cs')
if ($mauiLines -notcontains $spelledOut) { $failed++; Write-Host "FAIL: the dino-own line should be [$spelledOut]; got: $($mauiLines -join ' | ')" }
$bigCore = 1..300 | ForEach-Object { 'src/Dino/DinoReader.Core/' + ('Long' * 15) + "$_.cs" }
$ownLines = @(Get-CheckLines $bigCore | Where-Object { $_.StartsWith($dinoOwn.Replace('{changed}', '"')) })
$longest = ($ownLines | ForEach-Object { $_.Length } | Measure-Object -Maximum).Maximum
$named = @($ownLines | ForEach-Object { [regex]::Matches($_, '"([^"]+)"') | ForEach-Object { $_.Groups[1].Value } })
if ($ownLines.Count -lt 2 -or $longest -gt 8191 -or ($named -join "`n") -ne ($bigCore -join "`n")) { $failed++; Write-Host "FAIL: 300 Dino files should give several dino-own lines of at most 8191 characters naming each file once; got $($ownLines.Count) line(s), longest $longest, $($named.Count) file(s)" }

# The unknown-file note is printed (host output, not part of the lines): it names the file so a person adds a line.
$unknownNote = (& $script -Checks -Files @('weird/never-listed.bin') 6>&1 | Where-Object { $_ -is [System.Management.Automation.InformationRecord] } | ForEach-Object { "$_" }) -join "`n"
if ($unknownNote -notmatch 'UNKNOWN files.*weird/never-listed\.bin') { $failed++; Write-Host "FAIL: the unknown-file note is missing; got: $unknownNote" }

# Review finding 1: a change set too long for one command line (600 paths of about 100 characters) still gives the right lines (pick reads the paths from a file).
$bigDino = 1..300 | ForEach-Object { 'tests/Dino/DinoReader.Tests/' + ('Long' * 15) + "$_.cs" }
$bigShared = 1..300 | ForEach-Object { 'tests/Shared/Shared.Windows.Tests/' + ('Long' * 15) + "$_.cs" }
Assert-Lines 'Slice 699 review 1: a 600-path change set (over one command line) picks the Dino and Windows-only shared tests' (@($bigDino) + @($bigShared)) @($dinoTests1, $dinoTests2, $dinoTests3, $sharedWinTests)

# Review finding 1: a pick that fails prints every group with a note, even with $ErrorActionPreference = 'Stop'. The fixture repo has a test-map.mjs that exits 3.
$fixture = Join-Path (Join-Path $PSScriptRoot '..') ('tmp/selftest-pick-fail-' + [guid]::NewGuid().ToString('N'))
$fixtureScripts = Join-Path $fixture '.github/scripts'
$fixtureClaude = Join-Path $fixture '.claude'
New-Item -ItemType Directory -Force -Path $fixtureScripts, $fixtureClaude | Out-Null
try {
    Set-Content -LiteralPath (Join-Path $fixtureScripts 'test-map.mjs') -Value 'process.exit(3);'
    Set-Content -LiteralPath (Join-Path $fixtureScripts 'ship-targets.mjs') -Value 'process.exit(0);'
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot '../.claude/test-map.json') -Destination (Join-Path $fixtureClaude 'test-map.json')
    $notGroups = @($dinoAndroid, $dinoWindows, $publicName) + $selfTests   # everything else must be a known group, so a group missing from $allGroups shows (Slice 719)
    $failLines = @(& $script -Checks -RepoRoot $fixture -Files @('tests/Dino/DinoReader.Tests/A.cs') 6>$null | ForEach-Object { "$_" } | Where-Object { $notGroups -notcontains $_ })
    if (($failLines -join "`n") -ne ((Expand-Expected $allGroups @('tests/Dino/DinoReader.Tests/A.cs')) -join "`n")) { $failed++; Write-Host "FAIL: a failing pick should print every group; got: $($failLines -join ' | ')" }
    $failNote = (& $script -Checks -RepoRoot $fixture -Files @('tests/Dino/DinoReader.Tests/A.cs') 6>&1 | Where-Object { $_ -is [System.Management.Automation.InformationRecord] } | ForEach-Object { "$_" }) -join "`n"
    if ($failNote -notmatch 'test-map\.mjs pick failed.*every test group runs') { $failed++; Write-Host "FAIL: the pick-failure note is missing; got: $failNote" }
    # Slice 704 D1: the list is UTF-8 without a BOM, which Windows PowerShell 5.1 reads as ANSI unless told; the character is built here so this file stays ASCII.
    $accented = 'node caf' + [char]0x00E9 + '.mjs'
    [System.IO.File]::WriteAllText((Join-Path $fixtureClaude 'test-map.json'), '{ "groups": { "accented": { "command": "' + $accented + '" } } }')
    $accentedLines = (& $script -Checks -RepoRoot $fixture -Files @('tests/Dino/DinoReader.Tests/A.cs') 6>$null | ForEach-Object { "$_" }) -join "`n"
    if (-not $accentedLines.Contains($accented)) { $failed++; Write-Host "FAIL: a command with a non-ASCII character is not printed as the list has it; got: $accentedLines" }
    # Slice 750 L2 item 9: node prints UTF-8; the pick's answer must be decoded as UTF-8 in Windows PowerShell 5.1 as well as pwsh. The names are JSON and JavaScript escapes, so this file stays ASCII.
    $eacute = [string][char]0x00E9
    Set-Content -LiteralPath (Join-Path $fixtureScripts 'test-map.mjs') -Value 'console.log(JSON.stringify({ groups: [{ group: "caf\u00e9" }], unknown: [] }));'
    [System.IO.File]::WriteAllText((Join-Path $fixtureClaude 'test-map.json'), '{ "groups": { "caf\u00e9": { "command": "node decoded.mjs" } } }')
    $decoded = (& $script -Checks -RepoRoot $fixture -Files @('tests/Dino/DinoReader.Tests/A.cs') 6>$null | ForEach-Object { "$_" }) -join "`n"
    if (-not $decoded.Contains('node decoded.mjs')) { $failed++; Write-Host "FAIL: a pick answer with a non-ASCII group name was not decoded as UTF-8; got: $decoded" }
    # Item 10: a non-ASCII file name reaches ship-targets.mjs through its standard input as UTF-8 (the fixture answers dinoapp=true only when it reads the name intact).
    Set-Content -LiteralPath (Join-Path $fixtureScripts 'ship-targets.mjs') -Value 'import { readFileSync } from "node:fs"; console.log("dinoapp=" + readFileSync(0, "utf8").includes("caf\u00e9"));'
    $raw = @(& $script -Raw -RepoRoot $fixture -Files @("docs/caf$eacute.txt") 6>$null | ForEach-Object { "$_" })
    if ($raw -notcontains 'dino') { $failed++; Write-Host "FAIL: a non-ASCII file name did not reach ship-targets.mjs intact; got: $($raw -join ' | ')" }
    # Item 8: a list that is not JSON must say so and end with a non-zero exit code, not print nothing.
    [System.IO.File]::WriteAllText((Join-Path $fixtureClaude 'test-map.json'), '{ this is not json')
    $hostExe = (Get-Process -Id $PID).Path
    # Windows PowerShell 5.1 turns a child's redirected stderr into a terminating error under 'Stop', and may wrap a long line into several.
    $previousPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        $bad = @(& $hostExe -NoProfile -File $script -Checks -RepoRoot $fixture -Files @('tests/Dino/DinoReader.Tests/A.cs') 2>&1 | ForEach-Object { "$_" })
        $badExit = $LASTEXITCODE
    } finally { $ErrorActionPreference = $previousPreference }
    if ($badExit -ne 1) { $failed++; Write-Host "FAIL: a malformed list should end with exit code 1; got $badExit" }
    if ((($bad -join '') -replace '\s', '') -notmatch 'ERROR:test-targets\.ps1-Checkscouldnotnamethechecks') { $failed++; Write-Host "FAIL: a malformed list should say so; got: $($bad -join ' | ')" }
} finally {
    Remove-Item -LiteralPath (Join-Path $fixtureScripts 'test-map.mjs'), (Join-Path $fixtureScripts 'ship-targets.mjs'), (Join-Path $fixtureClaude 'test-map.json') -Force
    Remove-Item -LiteralPath $fixtureScripts, $fixtureClaude, (Join-Path $fixture '.github'), $fixture -Force
}

Assert-Lines "Slice 743 part B: an Infrastructure file (Dino's Windows head reads with it) runs the Dino Windows build and its own tests" @('src/Shared/Sirous.Reading.Infrastructure/A.cs') (@($dinoWindows) + $sharedSource + @($sharedWinTests))
Assert-Lines 'Slice 743 part B: a Domain file runs both Dino builds and its own tests' @('src/Shared/Sirous.Reading.Domain/A.cs') (@($dinoAndroid, $dinoWindows) + $sharedSource + @($sharedWinTests))

if ($failed) { Write-Host "$failed check(s) failed."; exit 1 }
Write-Host "All test-targets -Checks checks pass (PowerShell $($PSVersionTable.PSVersion))."
exit 0
