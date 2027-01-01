<#
.SYNOPSIS
  Self-test for ClaudeSkills Slice 111 item 10: run-flows.ps1 -Budget <minutes> ends the run at its budget, also in the middle of a nested wait (run-budget.ps1, budget-watchdog.ps1).
  A stand-in run with a fake child tree is cut and cleans up; processes the run must not touch survive; the time left, the build shift and the hand-down are checked.
  Needs no emulator and touches none. Run in pwsh and powershell 5.1.
#>
$ErrorActionPreference = 'Stop'
if (-not $env:ANDROID_HOME -and -not $env:ANDROID_SDK_ROOT) { $env:ANDROID_HOME = [IO.Path]::GetTempPath() }   # common.ps1 only needs it to build paths
$priorDeadline = $env:RTST_CHECK_DEADLINE_UTC
$env:RTST_CHECK_DEADLINE_UTC = $null
. (Join-Path $PSScriptRoot 'run-budget.ps1')
$script:failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ("$Expected" -ne "$Actual") { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

# ---- which processes the watchdog may end (pure)
$start = [datetime]'2026-01-01T12:00:00'
$end = $start.AddMinutes(1)
function New-Proc([int]$Id, [int]$Parent, [string]$Name, [double]$AtSeconds, [string]$CommandLine = 'x') {
    return [pscustomobject]@{ ProcessId = $Id; ParentProcessId = $Parent; Name = $Name; CommandLine = $CommandLine; CreationDate = $start.AddSeconds($AtSeconds) }
}
$table = @(
    (New-Proc 100 1 'pwsh.exe' -5),
    (New-Proc 101 100 'cmd.exe' 10), (New-Proc 102 101 'java.exe' 11), (New-Proc 103 102 'conhost.exe' 11),   # a Maestro tree
    (New-Proc 110 100 'cmd.exe' 5 'cmd /c start-warm.ps1'), (New-Proc 111 110 'emulator.exe' 6), (New-Proc 112 111 'qemu-system-x86_64.exe' 7), (New-Proc 113 112 'crashpad_handler.exe' 8),
    (New-Proc 120 100 'adb.exe' 3 'adb -L tcp:5037 fork-server server --reply-fd 584'),
    (New-Proc 121 100 'adb.exe' 55 'adb -s emulator-5554 shell svc wifi enable'),
    (New-Proc 122 100 'adb.exe' 4 'adb -s emulator-5554 logcat'),
    (New-Proc 130 100 'cmd.exe' 20 'cmd /c pwsh -File D:\x\run-flows.ps1 -Instance 2'), (New-Proc 131 130 'java.exe' 21),
    (New-Proc 140 100 'pwsh.exe' 1 'budget-watchdog.ps1'),
    (New-Proc 150 100 'node.exe' -60),   # the calling session's own child from before the run
    (New-Proc 160 102 'notepad.exe' -500),   # its parent id was reused by the java above
    (New-Proc 200 1 'java.exe' 10),   # another session's
    (New-Proc 170 100 'git.exe' 61)   # started by the cleanup
)
function Get-Ids([double]$AtSeconds) { return (@(Get-BudgetTargets $table 100 $start $end $start.AddSeconds($AtSeconds) @(140)) | ForEach-Object { $_.ProcessId } | Sort-Object) -join ',' }
Assert-Equal 'at the deadline: the Maestro tree, the boot wrapper and an old adb call' '101,102,110,122' (Get-Ids 62)
Assert-Equal 'a cleanup call that hangs is ended too' '101,102,110,121,122,170' (Get-Ids 85)

# ---- the time left
Assert-Equal 'no budget, no deadline: none' '' (Resolve-RunDeadline 0 $start $null)
Assert-Equal 'the budget counts from the start of the run' $start.AddMinutes(10) (Resolve-RunDeadline 10 $start $null)
Assert-Equal 'an earlier deadline from the parent wins' $start.AddMinutes(4) (Resolve-RunDeadline 10 $start $start.AddMinutes(4))
Assert-Equal 'a later deadline from the parent does not' $start.AddMinutes(10) (Resolve-RunDeadline 10 $start $start.AddMinutes(40))
Assert-Equal 'only a parent deadline: that one' $start.AddMinutes(4) (Resolve-RunDeadline 0 $start $start.AddMinutes(4))
$null = Assert-RunBudget 'nothing'   # without a budget the checks do nothing
Assert-Equal 'no budget: a wait is not shortened' 15 (Limit-MinutesToRunBudget 15)

# ---- the hand-down, the build shift and putting the caller's values back (in this process)
$work = Join-Path ([IO.Path]::GetTempPath()) ('rtst-budget-' + [guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Force $work
$engine = (Get-Process -Id $PID).Path
$startedIds = @()
try {
    Assert-Equal 'no budget: nothing is started' $true ($null -eq (Start-RunBudget 0 (Get-Date) $work))
    $runStart = Get-Date
    $budget = Start-RunBudget 10 $runStart $work
    $watchdogId = $budget.Watchdog.Id
    Assert-Equal 'the deadline is handed down in the environment' $runStart.AddMinutes(10) (ConvertFrom-DeadlineText $env:RTST_CHECK_DEADLINE_UTC)
    Assert-Equal 'a nested run in this process uses the same budget' $true ($null -eq (Start-RunBudget 0 (Get-Date) $work))
    $left = Limit-MinutesToRunBudget 15
    Assert-Equal 'a wait gets the time left' $true ($left -gt 9 -and $left -le 10)
    Assert-Equal 'a wait under 30 s is not rounded away' 0.25 (Limit-MinutesToRunBudget 0.25)
    Suspend-RunBudget
    Assert-Equal 'paused for a build: no deadline is handed down' '' $env:RTST_CHECK_DEADLINE_UTC
    Assert-Equal 'paused for a build: the watchdog reads no deadline' 'paused' ([IO.File]::ReadAllText($budget.StateFile))
    Resume-RunBudget ([TimeSpan]::FromMinutes(7))
    Assert-Equal 'the build time is added to the end' $runStart.AddMinutes(17) (Get-ActiveDeadline)
    Assert-Equal 'the watchdog reads the new end' $runStart.AddMinutes(17) (ConvertFrom-DeadlineText ([IO.File]::ReadAllText($budget.StateFile)))
    Stop-RunBudget $budget
    Assert-Equal 'the watchdog is gone after the run' $true ($null -eq (Get-Process -Id $watchdogId -ErrorAction SilentlyContinue))
    Assert-Equal 'the environment is put back' '' $env:RTST_CHECK_DEADLINE_UTC
    Assert-Equal 'no active deadline is left' '' (Get-ActiveDeadline)

    # A run that got its deadline from a parent run never moves it.
    $parentEnd = (Get-Date).AddMinutes(5)
    $env:RTST_CHECK_DEADLINE_UTC = ConvertTo-DeadlineText $parentEnd
    $budget = Start-RunBudget 0 (Get-Date) $work
    Suspend-RunBudget
    Resume-RunBudget ([TimeSpan]::FromMinutes(7))
    Assert-Equal 'a deadline from a parent run is not moved by a build' $parentEnd (Get-ActiveDeadline)
    Stop-RunBudget $budget
    Assert-Equal 'the parent deadline is put back' $parentEnd (ConvertFrom-DeadlineText $env:RTST_CHECK_DEADLINE_UTC)

    # Its own, earlier end does move with a build, but never past the parent's (ClaudeSkills Slice 616).
    $runStart = Get-Date
    $parentEnd = $runStart.AddMinutes(6)
    $env:RTST_CHECK_DEADLINE_UTC = ConvertTo-DeadlineText $parentEnd
    $budget = Start-RunBudget 5 $runStart $work
    Assert-Equal 'its own earlier end counts first' $runStart.AddMinutes(5) (Get-ActiveDeadline)
    Suspend-RunBudget
    $said = Resume-RunBudget ([TimeSpan]::FromMinutes(7)) 6>&1 | Out-String
    Assert-Equal 'a build moves its own end to the end of the parent run at most' $parentEnd (Get-ActiveDeadline)
    Assert-Equal "the line names the wait for the build locks too [$said]" $true ($said -match 'the build and its wait for the build locks took 420 s')
    Stop-RunBudget $budget
    $env:RTST_CHECK_DEADLINE_UTC = $null

    # ---- the logcat of a flow the budget cuts is kept (run-flows.ps1's own Invoke-FlowBody, everything around it a stub)
    & {
        $ast = [System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'run-flows.ps1'), [ref]$null, [ref]$null)
        . ([scriptblock]::Create($ast.Find({ param($node) $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Invoke-FlowBody' }, $true).Extent.Text))
        function Invoke-StubAdb { }
        function Invoke-MaestroWatched($m, $f) { $global:RtstRunBudget.Deadline = (Get-Date).AddSeconds(-1); return [pscustomobject]@{ ExitCode = $stubExit; Stderr = ''; Stdout = '' } }
        function Get-FlowPhasesLine { }
        function Format-MaestroFailure { 'failed' }
        function Save-MaestroOutput { }
        function Get-ExpectedLogs { 'a marker' }
        function Wait-LogMarkers { Assert-RunBudget 'the log markers were waited for' }
        function Save-FlowLogcat($name) { $kept.Add($name) }
        $script:Adb = 'Invoke-StubAdb'
        $file = [IO.FileInfo](Join-Path $work 'some-flow.yaml')
        foreach ($stubExit in 1, 0) {
            $kept = New-Object System.Collections.Generic.List[string]
            $global:RtstRunBudget = [pscustomobject]@{ Deadline = $null; CleaningUp = $false; Message = 'CUT while {0}' }
            $thrown = ''
            try { $null = Invoke-FlowBody 'maestro' $file } catch { $thrown = $_.Exception.Message } finally { $global:RtstRunBudget = $null }
            Assert-Equal "a flow cut by the budget (Maestro exit $stubExit) still ends as cut" $true $thrown.StartsWith('CUT while ')
            Assert-Equal "a flow cut by the budget (Maestro exit $stubExit) keeps its logcat" 'some-flow' ($kept -join ',')
        }
    }

    # ---- a real run, cut in the middle of a wait for a child: cmd -> shell (a stand-in for maestro.bat -> java), next to a stand-in for the emulator
    $fakeEmulator = Join-Path $work 'qemu-fake.exe'
    Copy-Item (Join-Path $env:SystemRoot 'System32\PING.EXE') $fakeEmulator
    $fixture = Join-Path $work 'fixture.ps1'
    Set-Content $fixture @'
param([string]$Lib, [string]$Work, [double]$Minutes)
$ErrorActionPreference = 'Stop'
$runStart = Get-Date
. $Lib
trap { if (Test-RunBudgetOver $_.Exception.Message) { Write-Host "CUT: $($_.Exception.Message)"; exit $script:ExitBudgetEnded }; Write-Host "ERROR: $($_.Exception.Message)"; exit 1 }
$budget = Start-RunBudget $Minutes $runStart $Work
try {
    $shell = (Get-Process -Id $PID).Path
    $emulator = Start-Process (Join-Path $Work 'qemu-fake.exe') '-n 120 127.0.0.1' -WindowStyle Hidden -PassThru
    Set-Content (Join-Path $Work 'emulator.pid') $emulator.Id
    $leaf = "Set-Content '$Work\leaf.pid' `$PID; Start-Sleep -Seconds 120"
    $flow = Start-Process $env:ComSpec "/d /s /c `"`"$shell`" -NoProfile -Command `"$leaf`"`"" -WindowStyle Hidden -PassThru
    Set-Content (Join-Path $Work 'flow.pid') $flow.Id
    $null = $flow.WaitForExit(100000)
    Assert-RunBudget 'a flow ran'
    Set-Content (Join-Path $Work 'went-on') 'x'
} finally {
    Stop-RunBudget $budget
    & $env:ComSpec /d /c "echo cleaned> `"$Work\cleaned`""
}
'@
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $out = (& $engine -NoProfile -File $fixture -Lib (Join-Path $PSScriptRoot 'run-budget.ps1') -Work $work -Minutes 0.25 2>&1 | Out-String)
    $code = $LASTEXITCODE
    $took = $sw.Elapsed.TotalSeconds
    foreach ($name in 'emulator', 'flow', 'leaf') { if (Test-Path (Join-Path $work "$name.pid")) { $startedIds += [int](Get-Content (Join-Path $work "$name.pid")) } }
    Assert-Equal 'cut run: exit code' 9 $code
    Assert-Equal "cut run: says so [$out]" $true ($out -match 'CUT: BUDGET: the time budget ran out while a flow ran')
    Assert-Equal "cut run: ended at its 15 s budget (took $([int]$took) s)" $true ($took -ge 14 -and $took -lt 35)
    Assert-Equal 'cut run: the cleanup ran' $true (Test-Path (Join-Path $work 'cleaned'))
    Assert-Equal 'cut run: nothing after the cut ran' $false (Test-Path (Join-Path $work 'went-on'))
    Assert-Equal 'cut run: three processes were started' 3 $startedIds.Count
    if ($startedIds.Count -eq 3) {
        Assert-Equal 'cut run: the flow process is dead' $true ($null -eq (Get-Process -Id $startedIds[1] -ErrorAction SilentlyContinue))
        Assert-Equal 'cut run: its child is dead' $true ($null -eq (Get-Process -Id $startedIds[2] -ErrorAction SilentlyContinue))
        Assert-Equal 'cut run: the emulator lives on' $true ($null -ne (Get-Process -Id $startedIds[0] -ErrorAction SilentlyContinue))
    }
    Assert-Equal 'cut run: no state file is left' 0 @(Get-ChildItem $work -Filter 'run-budget-*').Count

    # ---- the summary of a cut run
    $done = @([pscustomobject]@{ Name = 'a'; Problem = $null; NotRun = $null }, [pscustomobject]@{ Name = 'b'; Problem = 'x'; NotRun = $null })
    $lines = @(Format-BudgetSummary 'dino' @('a', 'b', 'c', 'd', 'e') $done 'c' 61)
    Assert-Equal 'summary: the cut flow' 'TIMEOUT c (budget)' $lines[0]
    Assert-Equal 'summary: a flow that never started' 'NOTRUN d (budget)' $lines[1]
    Assert-Equal 'summary: the counts' 'dino: 1 passed, 1 failed, 1 timed out (budget), 2 not run (budget) in 61.0 s.' $lines[-1].Replace(',0 s', '.0 s')
    Assert-Equal 'summary: with no flow list known' 'dino: 0 passed, 0 failed, 0 timed out (budget), 0 not run (budget) in 5.0 s.' @(Format-BudgetSummary 'dino' @() @() $null 5)[-1].Replace(',0 s', '.0 s')

    # ---- -App auto: one code for all apps
    Assert-Equal 'auto: a cut app is 9' 9 (Join-AutoExitCode 0 9)
    Assert-Equal 'auto: a cut app after a cache miss is 9' 9 (Join-AutoExitCode 6 9)
    Assert-Equal 'auto: a failed app stays 1' 1 (Join-AutoExitCode 1 9)
    Assert-Equal 'auto: a cache miss is 6' 6 (Join-AutoExitCode 0 6)
    Assert-Equal 'auto: a pass changes nothing' 6 (Join-AutoExitCode 6 0)
    Assert-Equal 'auto: any other code is a failure' 1 (Join-AutoExitCode 6 4)

    # ---- a cache miss under a budget: only waiting for the build locks and building are outside it, not install-debug.ps1's wait to start the build
    # run-flows.ps1's own Build-BeforeLease and the real install-debug.ps1 run in a copy of the folder; the libraries around them are stubs, so nothing is built and no emulator is used.
    $copy = Join-Path $work 'copy\tools'
    $null = New-Item -ItemType Directory -Force (Join-Path $copy 'emulator'), (Join-Path $copy 'phone')
    foreach ($name in 'install-debug.ps1', 'run-budget.ps1', 'budget-watchdog.ps1') { Copy-Item (Join-Path $PSScriptRoot $name) (Join-Path $copy 'emulator') }
    Copy-Item (Join-Path $PSScriptRoot '..\phone\deadline.ps1') (Join-Path $copy 'phone')
    Set-Content (Join-Path $copy 'rtst-maintenance.ps1') 'function Assert-RtstTestsAllowed($App) { }'
    Set-Content (Join-Path $copy 'emulator\build-cache.ps1') ''
    Set-Content (Join-Path $copy 'emulator\common.ps1') @'
$script:RepoRoot = $global:StubWork
$script:EmulatorPackages = @{ rtst = 'r'; dino = 'd' }
$script:DinoDevPackage = 'd'
$script:MeasuredDinoEmulatorIntermediateChars = 1
function Write-Stage([string]$Name) { $counted = if ($global:RtstRunBudget.Deadline) { 'counted' } else { 'paused' }; Write-Host "STAGE $Name $counted" }
function Resolve-EmulatorInstance($i) { $i }
function Set-EmulatorInstance($i) { }
function Get-EmulatorBuildPlatform($a) { 'android' }
function Get-TestBuildScope($p, $a) { "$p-$a" }
function Get-TestBuildArtifactsPath($s) { Join-Path $global:StubWork 'artifacts' }
function Get-BuildKey { 'key' }
function Get-BuildDir($a, $p, $k) { Join-Path $global:StubWork 'cache' }
function Get-NoBuildLookupDir($d) { $d }
function Find-CachedBuild($d, $f) { Get-ChildItem $d -Filter $f -ErrorAction SilentlyContinue | Select-Object -First 1 }
function Test-NoBuildRequested($n) { $false }
function Start-Activity($kind) { Write-Stage 'activity'; Start-BudgetSleep $global:StubActivitySeconds 'waiting to start the build'; 'activity' }
function Stop-Activity($p) { }
function Enter-BuildLocks { Write-Stage 'locks'; Start-Sleep -Seconds 1 }
function Exit-BuildLocks($l) { }
function Set-BuildPriority { }
function Restore-ProcessPriority($p) { }
function Assert-BuildPathLength { }
function dotnet { Write-Stage 'build'; Start-Sleep -Seconds 1; $bin = Join-Path $global:StubWork 'artifacts\bin'; $null = New-Item -ItemType Directory -Force $bin; Set-Content (Join-Path $bin 'x-Signed.apk') 'x'; $global:LASTEXITCODE = 0 }
function New-BuildTempDir($d) { $null = New-Item -ItemType Directory -Force "$d.tmp"; "$d.tmp" }
function Save-BuildMeta { }
function Publish-BuildDir($t, $d) { Move-Item $t $d }
function Remove-OldBuilds { }
'@
    $missFixture = Join-Path $copy 'emulator\miss.ps1'
    Set-Content $missFixture @'
param([string]$RunFlows, [string]$Work, [double]$Minutes, [int]$ActivitySeconds, [switch]$Installed, [switch]$SplitPlanned, [switch]$NoBuild)
$ErrorActionPreference = 'Stop'
$global:StubWork = $Work
$global:StubActivitySeconds = $ActivitySeconds
. (Join-Path $PSScriptRoot 'run-budget.ps1')
$ast = [System.Management.Automation.Language.Parser]::ParseFile($RunFlows, [ref]$null, [ref]$null)
$function = $ast.Find({ param($node) $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Build-BeforeLease' }, $true)
Set-Content (Join-Path $PSScriptRoot 'before-lease.ps1') $function.Extent.Text   # a file of its own, so the function has a $PSScriptRoot
. (Join-Path $PSScriptRoot 'before-lease.ps1')
function Get-BuildKey { 'key' }
function Read-InstalledRecord($a) { if ($Installed) { [pscustomobject]@{ Identity = 'x' } } }
function Get-InstalledKey($a) { if ($Installed) { 'key' } else { '' } }
function Get-EmulatorBuildPlatform($a) { 'android' }
function Get-BuildDir($a, $p, $k) { Join-Path $global:StubWork 'cache' }
function Get-NoBuildLookupDir($d) { $d }
function Find-CachedBuild($d, $f) { }
function Test-NoBuildRequested($n) { [bool]$n }
function Write-EmulatorNoBuildMiss { Write-Host 'CACHE MISSED' }
function Test-EmulatorPresent { $false }
function Start-EmulatorBootInBackground { 'boot' }
function Wait-EmulatorBoot($b) { Write-Host 'BOOT waited for' }
function Stop-BackgroundBoot($b, $i) { Write-Host 'BOOT stopped' }
$App = 'dino'; $Instance = '1'
$budget = Start-RunBudget $Minutes (Get-Date) $Work
$end = $budget.Deadline
try { Build-BeforeLease; Write-Host ('SHIFT {0}' -f [int](1000 * ($budget.Deadline - $end).TotalSeconds)) }
catch { Write-Host "CUT $($_.Exception.Message)" }
finally { Stop-RunBudget $budget }
'@
    function Invoke-CacheMiss([string]$Name, [double]$Minutes, [int]$ActivitySeconds, [string[]]$Switches = @()) {
        $dir = Join-Path $work "miss-$Name"
        $null = New-Item -ItemType Directory -Force $dir
        return (& $engine -NoProfile -File $missFixture -RunFlows (Join-Path $PSScriptRoot 'run-flows.ps1') -Work $dir -Minutes $Minutes -ActivitySeconds $ActivitySeconds @Switches 2>&1 | Out-String)
    }
    $out = Invoke-CacheMiss 'built' 10 5
    Assert-Equal "cache miss: the wait to start the build counts [$out]" $true ($out -match 'STAGE activity counted')
    Assert-Equal "cache miss: the wait for the build locks does not [$out]" $true ($out -match 'STAGE locks paused')
    Assert-Equal "cache miss: the build does not [$out]" $true ($out -match 'STAGE build paused')
    $shift = if ($out -match 'SHIFT (\d+)') { [int]$Matches[1] } else { -1 }
    Assert-Equal "cache miss: the end moves by the locks and the build only (moved $shift ms) [$out]" $true ($shift -ge 1900 -and $shift -lt 5000)
    Assert-Equal "cache miss: the boot is waited for [$out]" $true ($out -match 'BOOT waited for')
    # The installed app matches, the cached APK is gone: only a split, whose emulator 2 installs from the cache, needs the build (ClaudeSkills Slice 616).
    $out = Invoke-CacheMiss 'installed' 10 0 @('-Installed')
    Assert-Equal "installed app: nothing is built [$out]" 'False True' "$($out -match 'STAGE') $($out -match 'SHIFT 0')"
    $out = Invoke-CacheMiss 'split' 10 0 @('-Installed', '-SplitPlanned')
    Assert-Equal "installed app, split: the build runs outside the budget [$out]" $true ($out -match 'STAGE build paused')
    $out = Invoke-CacheMiss 'split-nobuild' 10 0 @('-Installed', '-SplitPlanned', '-NoBuild')
    Assert-Equal "installed app, split, -NoBuild: goes on as before [$out]" 'False False True' "$($out -match 'STAGE') $($out -match 'CACHE MISSED') $($out -match 'SHIFT 0')"
    $out = Invoke-CacheMiss 'cut' 0.1 60
    Assert-Equal "cache miss: the budget ends the wait to start the build [$out]" $true ($out -match 'CUT BUDGET: .* while waiting to start the build')
    Assert-Equal "cache miss: nothing is built after the cut [$out]" $false ($out -match 'STAGE (locks|build)')
    Assert-Equal "cache miss: the cut stops the background boot [$out]" $true ($out -match 'BOOT stopped')

    # ---- run-flows.ps1 itself: a deadline already past ends it at its flow lint however fast the lint is, before a build or an emulator (-NoBuild and an empty cache keep it off both even if the cut failed)
    $flows = Join-Path $PSScriptRoot 'run-flows.ps1'
    $priorLookup = $env:RTST_BUILD_CACHE_LOOKUP_ROOT
    $priorState = $env:RTST_EMULATOR_STATE_DIR
    $env:RTST_BUILD_CACHE_LOOKUP_ROOT = $work
    $env:RTST_EMULATOR_STATE_DIR = Join-Path $work 'state'
    $ErrorActionPreference = 'Continue'   # 5.1 turns a line on a child's error stream into a terminating error under Stop
    try {
        $env:RTST_CHECK_DEADLINE_UTC = ConvertTo-DeadlineText (Get-Date).AddSeconds(-1)
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $flowName = @(Get-ChildItem (Join-Path $PSScriptRoot '..\..\.maestro\dino') -Filter '*.yaml' -File)[0].BaseName
        $out = (& $engine -NoProfile -File $flows -App dino -NoBuild -Flow $flowName 2>&1 | Out-String)
        Assert-Equal "run-flows: cut before its flows: exit code [$out]" 9 $LASTEXITCODE
        Assert-Equal "run-flows: the flow is reported as not run [$out]" $true ($out -match "NOTRUN $([regex]::Escape($flowName)) \(budget\)")
        Assert-Equal "run-flows: nothing passed [$out]" $true ($out -match 'dino: 0 passed, 0 failed, 0 timed out \(budget\), 1 not run \(budget\)')
        Assert-Equal "run-flows: ends soon after its budget (took $([int]$sw.Elapsed.TotalSeconds) s)" $true ($sw.Elapsed.TotalSeconds -lt 60)
        $env:RTST_CHECK_DEADLINE_UTC = $null
        foreach ($bad in 0, 121) {
            $out = (& $engine -NoProfile -File $flows -App dino -NoBuild -Budget $bad 2>&1 | Out-String)
            Assert-Equal "run-flows: -Budget $bad is refused" $true ($LASTEXITCODE -ne 0 -and $out -match 'Budget')
        }
    } finally {
        $env:RTST_BUILD_CACHE_LOOKUP_ROOT = $priorLookup
        $env:RTST_EMULATOR_STATE_DIR = $priorState
    }
} finally {
    $env:RTST_CHECK_DEADLINE_UTC = $priorDeadline
    foreach ($id in $startedIds) { Stop-Process -Id $id -Force -ErrorAction SilentlyContinue }   # only what the fixture above started
    Start-Sleep -Milliseconds 300
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
if ($script:failed -gt 0) { Write-Host "$($script:failed) check(s) failed."; exit 1 }
Write-Host 'test-budget: all passed.'
exit 0
