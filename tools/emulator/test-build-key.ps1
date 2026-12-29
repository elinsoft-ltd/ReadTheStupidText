<#
.SYNOPSIS
  Self-test for Slice 294: install-debug.ps1 -BuildOnly's caller and run-flows.ps1 -NoBuild compute ONE build key for one tree. Needs no device, no build, no emulator.
  Both scripts are run through the -NoBuild cache miss (an empty lookup root), which prints the key each one computed; the keys must be equal to each other,
  to Get-BuildKey in this process, and stable across repeated calls. Also checks that only build-cache.ps1 builds a key. Run in pwsh and powershell 5.1.
#>
$ErrorActionPreference = 'Stop'
if (-not $env:ANDROID_HOME -and -not $env:ANDROID_SDK_ROOT) { $env:ANDROID_HOME = [IO.Path]::GetTempPath() }
. (Join-Path $PSScriptRoot 'common.ps1')
. (Join-Path $PSScriptRoot 'build-cache.ps1')
$script:failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ("$Expected" -ne "$Actual") { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

function Get-KeyFromMissLine([string]$Output) {
    if ($Output -match 'cache missed for \w+, key ([0-9a-f]{12}):') { return $Matches[1] }
    return ''
}

$expected = Get-BuildKey
Assert-Equal 'key is 12 hex characters' $true ($expected -match '^[0-9a-f]{12}$')
for ($i = 0; $i -lt 3; $i++) { Assert-Equal "Get-BuildKey call $($i + 2) equals the first" $expected (Get-BuildKey) }

# By construction: no other script under tools computes a key of its own (code only: comment text is stripped first).
$toolsRoot = Split-Path $PSScriptRoot -Parent
foreach ($script in Get-ChildItem $toolsRoot -Filter '*.ps1' -Recurse | Where-Object { $_.Name -notin @('build-cache.ps1', 'test-build-key.ps1') }) {
    $code = (Get-Content $script.FullName) -replace '(^|\s)#.*$', ''
    $own = [bool]($code | Select-String -Pattern 'Get-BuildInputTree|Get-BuildKeyInputs|BuildInputPaths|BuildKeyResults|ls-tree|write-tree' -Quiet)
    Assert-Equal "$($script.Name) computes no key of its own" $false $own
}

# Behaviour on a throw-away repo: a git failure throws, an unrelated file leaves the key alone, an input change gives a new key.
function Invoke-TempGit([string]$Repo, [string[]]$GitArguments) {
    & git -C $Repo -c user.name=t -c user.email=t@t -c commit.gpgsign=false @GitArguments 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "temp git $($GitArguments -join ' ') failed." }
}

function New-TempKeyRepo {
    $repo = Join-Path ([IO.Path]::GetTempPath()) ('rtst-keyrepo-' + [guid]::NewGuid().ToString('N'))
    $null = New-Item -ItemType Directory -Force (Join-Path $repo 'src'), (Join-Path $repo 'docs')
    Set-Content (Join-Path $repo 'src\a.txt') 'one'
    Set-Content (Join-Path $repo 'docs\notes.md') 'one'
    Invoke-TempGit $repo @('init', '-q')
    Invoke-TempGit $repo @('add', '-A')
    Invoke-TempGit $repo @('commit', '-q', '-m', 'init')
    return $repo
}

function Test-KeyBehaviour {
    $realRoot = $script:ToolsRepoRoot
    $repo = New-TempKeyRepo
    try {
        $script:ToolsRepoRoot = $repo
        $base = Get-BuildKey
        Set-Content (Join-Path $repo 'docs\notes.md') 'changed'
        Assert-Equal 'an unrelated (docs) change keeps the key' $base (Get-BuildKey)
        Set-Content (Join-Path $repo 'src\a.txt') 'changed'
        $changed = Get-BuildKey
        Assert-Equal 'an input change gives a new key' $true ($changed -ne $base)
        Set-Content (Join-Path $repo 'src\b.txt') 'new untracked input'
        Assert-Equal 'an untracked input file gives a new key' $true ((Get-BuildKey) -ne $changed)
        # Slice 760 item 8: a note under src is no input; a .md under a Resources folder still is (a wildcard can pack it into the app).
        $beforeNote = Get-BuildKey
        Set-Content (Join-Path $repo 'src\CLAUDE.md') 'a note'
        Assert-Equal 'Slice 760: a new Markdown note under src keeps the key' $beforeNote (Get-BuildKey)
        $null = New-Item -ItemType Directory -Force (Join-Path $repo 'src\Resources\Raw')
        Set-Content (Join-Path $repo 'src\Resources\Raw\packed.md') 'packed'
        $withPacked = Get-BuildKey
        Assert-Equal 'Slice 760: a Markdown file under Resources gives a new key' $true ($withPacked -ne $beforeNote)
        Set-Content (Join-Path $repo 'src\CLAUDE.md') 'a changed note'
        Assert-Equal 'Slice 760: editing a Markdown note under src keeps the key' $withPacked (Get-BuildKey)
        Assert-Equal 'the recorded inputs are the ones the key was hashed from' $true (@($script:BuildKeyResults[(Get-BuildKey)].Inputs).Count -gt 0)
        Assert-Equal 'the Dino emulator display version is a key input line' $true (@($script:BuildKeyResults[(Get-BuildKey)].Inputs) -contains "build-arg:ApplicationDisplayVersion=$($script:EmulatorDinoDisplayVersion)")
        Assert-Equal 'Slice 448: the extra-input hook is empty by default (emulator keys unchanged)' 0 @($script:ExtraBuildKeyInputs).Count
        $withoutExtra = Get-BuildKey
        $script:ExtraBuildKeyInputs = @('phone-build-args=one')
        $withOne = Get-BuildKey
        $script:ExtraBuildKeyInputs = @('phone-build-args=two')
        Assert-Equal 'Slice 448: an extra input line gives a new key' $true (($withOne -ne $withoutExtra) -and ((Get-BuildKey) -ne $withOne))
        Assert-Equal 'Slice 448: the extra line is among the recorded inputs' $true (@($script:BuildKeyResults[(Get-BuildKey)].Inputs) -contains 'phone-build-args=two')
        $script:ExtraBuildKeyInputs = @()
        Assert-Equal 'Slice 448: clearing the hook gives the old key back' $withoutExtra (Get-BuildKey)
        Test-SimulatedGitFailureThrows
        Test-NotARepoThrows
    } finally {
        $script:ToolsRepoRoot = $realRoot
        Remove-Item $repo -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Test-SimulatedGitFailureThrows {
    $threw = $false
    function Invoke-Git([string[]]$GitArguments) { throw 'simulated git failure' }   # local to this function: shadows build-cache's only while it runs
    try { $null = Get-BuildKey } catch { $threw = $true }
    Assert-Equal 'a git failure makes Get-BuildKey throw' $true $threw
}

# Runs the real Invoke-Git (no shadow in scope), so a swallowed git failure would make this fail.
function Test-NotARepoThrows {
    $threw = $false
    $null = New-Item -ItemType Directory -Force ($notRepo = Join-Path ([IO.Path]::GetTempPath()) ('rtst-notrepo-' + [guid]::NewGuid().ToString('N')))
    $script:ToolsRepoRoot = $notRepo
    $message = ''
    try { $null = Get-BuildKey } catch { $threw = $true; $message = $_.Exception.Message }
    Remove-Item $notRepo -Recurse -Force -ErrorAction SilentlyContinue
    Assert-Equal 'a directory that is not a git repo makes Get-BuildKey throw' $true $threw
    Assert-Equal 'the throw is Invoke-Git reporting the git failure (not a later empty-input error)' $true ($message -match '^git .* failed\.$')
}
Test-KeyBehaviour

# Zero input lines (a tree with no input path) is an error, not the key of the empty string.
function Test-EmptyInputsThrow {
    $realRoot = $script:ToolsRepoRoot
    $repo = Join-Path ([IO.Path]::GetTempPath()) ('rtst-emptyrepo-' + [guid]::NewGuid().ToString('N'))
    $null = New-Item -ItemType Directory -Force (Join-Path $repo 'docs')
    Set-Content (Join-Path $repo 'docs\notes.md') 'one'
    try {
        Invoke-TempGit $repo @('init', '-q'); Invoke-TempGit $repo @('add', '-A'); Invoke-TempGit $repo @('commit', '-q', '-m', 'init')
        $script:ToolsRepoRoot = $repo
        $threw = $false
        try { $null = Get-BuildKey } catch { $threw = $true }
        Assert-Equal 'a tree with no build input makes Get-BuildKey throw' $true $threw
    } finally {
        $script:ToolsRepoRoot = $realRoot
        Remove-Item $repo -Recurse -Force -ErrorAction SilentlyContinue
    }
}
Test-EmptyInputsThrow

# Slice 752: the installed side of a refusal never shows a record's key and worktree as the installed build when the device shows another identity.
function Test-ForeignInstallText([string]$IdA, [string]$IdB) {
    $rec = [pscustomobject]@{ Key = 'aaaaaaaaaaaa'; Worktree = 'C:\trees\mine'; Identity = $IdA }
    $foreign = Format-InstalledBuildText $rec $IdB
    Assert-Equal 'Slice 752: a device identity that differs from the record is unknown, installed outside install-debug' $true ($foreign -match '^unknown, installed outside install-debug; device shows ' -and $foreign -match 'lastUpdateTime=2026-12-11_23:59:59')
    Assert-Equal 'Slice 752: the foreign text does not repeat the record key or worktree' $false ($foreign -match 'aaaaaaaaaaaa' -or $foreign -match 'trees')
    Assert-Equal 'Slice 752: the same identity keeps the record key and worktree' $true ((Format-InstalledBuildText $rec $IdA) -match '^key aaaaaaaaaaaa, worktree C:\\trees\\mine; device shows ')
    Assert-Equal 'Slice 752: an unreadable device identity keeps the record key and worktree' $true ((Format-InstalledBuildText $rec '') -match '^key aaaaaaaaaaaa, worktree C:\\trees\\mine; device shows identity unreadable')
    $old = [pscustomobject]@{ Key = 'aaaaaaaaaaaa'; Worktree = ''; Identity = '' }
    Assert-Equal 'Slice 752: an old record with no identity keeps its key' $true ((Format-InstalledBuildText $old $IdB) -match '^key aaaaaaaaaaaa, worktree unknown worktree; device shows ')
    $full = Get-InstalledBuildProblem ([pscustomobject]@{ Key = 'bbbbbbbbbbbb'; Worktree = 'C:\trees\other'; Identity = $IdA }) 'aaaaaaaaaaaa' 'C:\trees\mine' $IdB
    Assert-Equal 'Slice 752: the whole refusal for a foreign install names only the build under test by key' $false ($full -match 'Installed: key')
}

# Slice 752: a refused build is "build mismatch" in the summary, not "app crashed"; a result without the property still works.
function Test-MismatchSummary {
    $pass = [pscustomobject]@{ Problem = $null; NotRun = $null }
    $stop = [pscustomobject]@{ Problem = $null; NotRun = 'BUILD MISMATCH: x'; BuildMismatch = $true }
    $text = Format-FlowsSummary 'dino' @($pass, $stop) 1.0
    Assert-Equal 'Slice 752: a build mismatch is named in the summary' 'dino: 1 passed, 0 failed, 1 not run (build mismatch) in 1.0 s.' $text
    $tablet = [pscustomobject]@{ Problem = $null; NotRun = 'SKIP t: needs tablet'; SkipReason = 'needs tablet' }
    $withSkip = Format-FlowsSummary 'dino' @($pass, $tablet, $stop) 1.0
    Assert-Equal 'Slice 752: a mismatch next to a skip is still a build mismatch, with the skip label' 'dino: 1 passed, 0 failed, 2 not run (build mismatch; 1 skipped, needs tablet) in 1.0 s.' $withSkip
    $withFail = Format-FlowsSummary 'dino' @([pscustomobject]@{ Problem = 'p'; NotRun = $null }, $stop) 1.0
    Assert-Equal 'Slice 752: a failed flow next to a mismatch still says build mismatch' 'dino: 0 passed, 1 failed, 1 not run (build mismatch) in 1.0 s.' $withFail
    $plain = Format-FlowsSummary 'dino' @($pass, [pscustomobject]@{ Problem = 'p'; NotRun = $null }) 1.0
    Assert-Equal 'Slice 752: results without BuildMismatch still say app crashed' 'dino: 1 passed, 1 failed, 0 not run (app crashed) in 1.0 s.' $plain
}
Test-MismatchSummary

# Slice 752: the install record and the build-under-test check, on fake device text and the state dir seam (no device).
function Test-InstalledRecordChecks {
    $priorDir = $script:StateDir
    $script:StateDir = Join-Path ([IO.Path]::GetTempPath()) ('rtst-record-' + [guid]::NewGuid().ToString('N'))
    try {
        $idA = Get-InstalledBuildIdentity "versionCode=41 minSdk=24`n    lastUpdateTime=2026-12-11 22:30:31"
        $idB = Get-InstalledBuildIdentity "versionCode=41 minSdk=24`n    lastUpdateTime=2026-12-11 23:59:59"
        Save-InstalledKey 'dino' 'aaaaaaaaaaaa' 'C:\trees\mine' $idA
        $record = Read-InstalledRecord 'dino'
        Assert-Equal 'Slice 752: Get-InstalledKey returns only the key' 'aaaaaaaaaaaa' (Get-InstalledKey 'dino')
        Assert-Equal 'Slice 752: the record keeps the worktree' 'C:\trees\mine' $record.Worktree
        Assert-Equal 'Slice 752: the record keeps the identity' $idA $record.Identity
        Assert-Equal 'Slice 752: same key and identity passes' $null (Get-InstalledBuildProblem $record 'aaaaaaaaaaaa' 'C:\trees\mine' $idA)
        $other = Get-InstalledBuildProblem $record 'bbbbbbbbbbbb' 'C:\trees\mine' $idA
        Assert-Equal 'Slice 752: another key is refused, naming both keys' $true ($other -match 'key bbbbbbbbbbbb' -and $other -match 'key aaaaaaaaaaaa' -and $other -match 'C:\\trees\\mine')
        $moved = Get-InstalledBuildProblem $record 'aaaaaaaaaaaa' 'C:\trees\mine' $idB
        Assert-Equal 'Slice 752: another lastUpdateTime is refused, naming the device build' $true ($moved -match 'lastUpdateTime=2026-12-11_23:59:59' -and $moved -match 'versionCode=41')
        Assert-Equal 'Slice 752: an unreadable device identity is not a match' $true ([bool](Get-InstalledBuildProblem $record 'aaaaaaaaaaaa' 'C:\trees\mine' ''))
        Save-InstalledKey 'dino' 'aaaaaaaaaaaa'
        Assert-Equal 'Slice 752: a record with no identity is refused' $true ([bool](Get-InstalledBuildProblem (Read-InstalledRecord 'dino') 'aaaaaaaaaaaa' 'C:\trees\mine' $idA))
        Set-Content (Get-InstalledKeyFile 'dino') 'cccccccccccc'
        Assert-Equal 'Slice 752: an old one-line record still gives its key' 'cccccccccccc' (Get-InstalledKey 'dino')
        Remove-InstalledKey 'dino'
        $none = Get-InstalledBuildProblem (Read-InstalledRecord 'dino') 'aaaaaaaaaaaa' 'C:\trees\mine' $idA
        Assert-Equal 'Slice 752: no record says installed outside install-debug' $true ($none -match 'unknown, installed outside install-debug')
        Test-ForeignInstallText $idA $idB
        $lines = Get-Content (Join-Path $PSScriptRoot 'run-flows.ps1') -Raw
        Assert-Equal 'Slice 752: the cache check before the lease also covers an old record with no identity' $true ($lines -match '(?s)function Build-BeforeLease.*\$record\.Identity')
        Assert-Equal 'Slice 752: run-flows checks the build around every flow' $true ($lines -match 'Invoke-FlowOnBuildUnderTest \$file')
    } finally {
        $script:StateDir = $priorDir
    }
}
Test-InstalledRecordChecks

# Slice 752: a change found after a flow gives no PASS, and no reinstall (run-flows.ps1's own functions, with a fake record and device).
function Test-MismatchAfterFlow {
    $text = Get-Content (Join-Path $PSScriptRoot 'run-flows.ps1') -Raw
    foreach ($name in 'Get-RunBuildProblem', 'New-BuildMismatchResult', 'Invoke-FlowOnBuildUnderTest') {
        $match = [regex]::Match($text, "(?ms)^function $name\b.*?^\}")
        if (-not $match.Success) { $script:failed++; Write-Host "FAIL: run-flows.ps1 has no function $name"; return }
        . ([scriptblock]::Create($match.Value))
    }
    $script:UnderTestKey = 'aaaaaaaaaaaa'
    $script:RepoRoot = 'C:\trees\mine'
    $script:packages = @{ dino = 'uk.sirous.dinoreader.dbg' }
    $script:App = 'dino'
    $script:FakeIdentity = 'versionCode=1 lastUpdateTime=T1'
    function Read-InstalledRecord([string]$App) { return [pscustomobject]@{ Key = 'aaaaaaaaaaaa'; Worktree = 'C:\trees\mine'; Identity = 'versionCode=1 lastUpdateTime=T1' } }
    function Get-DeviceBuildIdentity([string]$Package) { return $script:FakeIdentity }
    $script:HealthCalls = 0
    function Confirm-EmulatorHealthy([string]$When) { $script:HealthCalls++; $script:FakeIdentity = 'versionCode=1 lastUpdateTime=T1'; return $true }
    $file = [IO.FileInfo]'C:\x\flow-one.yaml'
    $script:FakeIdentity = ''
    $recovered = Get-RunBuildProblem
    Assert-Equal 'Slice 752: an unreadable identity asks the health guard, then matches once the emulator answers' $true ($null -eq $recovered -and $script:HealthCalls -eq 1)
    function Confirm-EmulatorHealthy([string]$When) { return $true }
    $script:FakeIdentity = ''
    Assert-Equal 'Slice 752: an identity that stays unreadable is a mismatch' $true ([bool](Get-RunBuildProblem))
    $script:FakeIdentity = 'versionCode=1 lastUpdateTime=T1'
    $ran = $false
    $ok = Invoke-FlowOnBuildUnderTest $file { $script:ran = $true; [pscustomobject]@{ Name = 'flow-one'; Problem = $null; NotRun = $null; RunnerStuck = $false } }
    Assert-Equal 'Slice 752: an unchanged build gives the flow result' 'flow-one' $ok.Name
    $result = Invoke-FlowOnBuildUnderTest $file { $script:FakeIdentity = 'versionCode=1 lastUpdateTime=T2'; [pscustomobject]@{ Name = 'flow-one'; Problem = $null; NotRun = $null; RunnerStuck = $false } }
    Assert-Equal 'Slice 752: a build replaced during the flow gives a mismatch result' $true ([bool]$result.PSObject.Properties['BuildMismatch'])
    Assert-Equal 'Slice 752: a flow result with no Crash property adds no crash line and does not throw' $false ($result.NotRun -match 'itself crashed')
    $script:FakeIdentity = 'versionCode=1 lastUpdateTime=T1'
    $failedFlow = Invoke-FlowOnBuildUnderTest $file { $script:FakeIdentity = 'versionCode=1 lastUpdateTime=T3'; [pscustomobject]@{ Name = 'flow-one'; Problem = "assert failed`nmore"; Crash = @(); NotRun = $null; RunnerStuck = $false } }
    Assert-Equal 'Slice 752: the flow own failure stays in the mismatch text' $true ($failedFlow.NotRun -match 'The flow itself reported: assert failed' -and $failedFlow.NotRun -match 'lastUpdateTime=T3')
    Assert-Equal 'Slice 752: that result is not a pass or a failure' $true ($null -eq $result.Problem -and [bool]$result.NotRun)
    Assert-Equal 'Slice 752: the refusal names the installed build' $true ($result.NotRun -match 'lastUpdateTime=T2')
    $script:ran = $false
    $blocked = Invoke-FlowOnBuildUnderTest $file { $script:ran = $true; $null }
    Assert-Equal 'Slice 752: a flow does not start on a changed build' $false $script:ran
    Assert-Equal 'Slice 752: and is reported not run' $true ([bool]$blocked.PSObject.Properties['BuildMismatch'])
}
Test-MismatchAfterFlow

$engine = (Get-Process -Id $PID).Path
$emptyRoot = Join-Path ([IO.Path]::GetTempPath()) ('rtst-buildkey-' + [guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Force $emptyRoot
$priorRoot = $env:RTST_BUILD_CACHE_LOOKUP_ROOT
$priorState = $env:RTST_EMULATOR_STATE_DIR
$priorAllowTests = $env:RTST_ALLOW_TESTS
$env:RTST_ALLOW_TESTS = '1'   # Slice 510: the -App rtst runs below stop at the cache-miss line, before any device call, so the RTST maintenance guard is lifted for them only
$env:RTST_BUILD_CACHE_LOOKUP_ROOT = $emptyRoot
$env:RTST_EMULATOR_STATE_DIR = Join-Path $emptyRoot 'state'   # no installed-key file, so run-flows looks in the cache
try {
    foreach ($app in @('dino', 'rtst')) {
        $installOut = (& $engine -NoProfile -File (Join-Path $PSScriptRoot 'install-debug.ps1') -App $app -NoBuild 2>&1 | Out-String)
        $installExit = $LASTEXITCODE
        $flowsOut = (& $engine -NoProfile -File (Join-Path $PSScriptRoot 'run-flows.ps1') -App $app -NoBuild -Flow no-such-flow 2>&1 | Out-String)
        $flowsExit = $LASTEXITCODE
        Assert-Equal "$app install-debug reached the cache-miss line (exit code)" 6 $installExit
        Assert-Equal "$app run-flows reached the cache-miss line (exit code)" 6 $flowsExit
        Assert-Equal "$app install-debug reached the cache-miss line" $true ($installOut -match 'cache missed for')
        Assert-Equal "$app run-flows reached the cache-miss line" $true ($flowsOut -match 'cache missed for')
        if ($installOut -notmatch 'cache missed for') { Write-Host "install-debug output:`n$installOut" }
        if ($flowsOut -notmatch 'cache missed for') { Write-Host "run-flows output:`n$flowsOut" }
        Assert-Equal "$app install-debug key equals Get-BuildKey" $expected (Get-KeyFromMissLine $installOut)
        Assert-Equal "$app run-flows key equals Get-BuildKey" $expected (Get-KeyFromMissLine $flowsOut)
        Assert-Equal "$app install-debug miss prints the key's inputs" $true ($installOut -match "Build key $expected is made of \(git tree [0-9a-f]{40}\)")
        Assert-Equal "$app run-flows miss prints the key's inputs" $true ($flowsOut -match "Build key $expected is made of \(git tree [0-9a-f]{40}\)")
    }
} finally {
    $env:RTST_BUILD_CACHE_LOOKUP_ROOT = $priorRoot
    $env:RTST_EMULATOR_STATE_DIR = $priorState
    $env:RTST_ALLOW_TESTS = $priorAllowTests
    Remove-Item $emptyRoot -Recurse -Force -ErrorAction SilentlyContinue
}

if ($script:failed -gt 0) { Write-Host "$($script:failed) check(s) failed."; exit 1 }
Write-Host 'test-build-key: all checks passed.'
exit 0   # the child scripts above end with exit 6 (cache miss) on purpose; without this a CI wrapper that reads $LASTEXITCODE would fail the step
