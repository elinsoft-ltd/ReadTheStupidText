<#
.SYNOPSIS
  Slice 480 self-test: the recording lock (tools/recording-lock.ps1) and the choppy-clip check (Assert-ClipSmooth in tools/desktop-vm/checks/dino-store-shots.ps1). Host only, no VM, no device, no recording.
  Run it in both `powershell` (5.1) and `pwsh`, the way CI does (tools-selftests.yml): pwsh -NoProfile -Command ./tools/test-recording-lock.ps1
.DESCRIPTION
  - a build started while the recording lock is held waits (here: gives up after 0 minutes naming the lock), and starts once the lock is released;
  - a recording started while a build is registered waits (throws after 0 minutes naming the busy job);
  - a run of the dino-store-shots check takes the lock, other checks do not;
  - Invoke-DesktopTest.ps1 takes the lock before its own Start-Activity and releases it in its finally;
  - Assert-ClipSmooth passes 0 and up to 2% repeated frames and fails more, naming the clip.
  The lock under test uses its own mutex name, so a real recording or timing run on this PC is never touched.
#>
$ErrorActionPreference = 'Stop'
$script:failed = 0
$engine = (Get-Process -Id $PID).Path

function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ($Expected -ne $Actual) { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

. (Join-Path $PSScriptRoot 'recording-lock.ps1')
$script:QuietMutexName = 'Local\RTST_RecordingLockSelfTest_' + [guid]::NewGuid().ToString('N')   # Local: no other process of a real run can see it
$script:ActivityDir = Join-Path ([IO.Path]::GetTempPath()) ('rtst-recording-test-' + [guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Force $script:ActivityDir
$script:ForeignProcessProbe = { @() }   # the host's own busy node or MSBuild must not decide these tests; the foreign-load wait is tested below with a stub probe

# Runs Start-Activity for a build in a second process (the mutex is per process there) that shares the test's mutex name and activity folder; returns its exit code and text.
function Invoke-ChildBuildStart([int]$WaitMinutes) {
    $activityScript = (Join-Path $PSScriptRoot 'emulator\activity.ps1')
    $body = ". '$activityScript'; `$script:QuietMutexName = '$($script:QuietMutexName)'; `$script:ActivityDir = '$($script:ActivityDir)'; `$p = Start-Activity 'build-dino-windows' $WaitMinutes; Stop-Activity `$p; Write-Host 'started'"
    $ErrorActionPreference = 'Continue'   # Windows PowerShell 5.1 turns a child's stderr line into a terminating error under 'Stop'
    $out = & $engine -NoProfile -Command $body 2>&1 | Out-String
    return [pscustomobject]@{ Code = $LASTEXITCODE; Text = $out }
}

# A Local\ mutex is shared by processes of one session, which holds for the child started here.
$lock = Enter-RecordingLock 1
try {
    $child = Invoke-ChildBuildStart 0
    Assert-Equal 'a build started while the recording lock is held does not start' $true ($child.Code -ne 0)
    Assert-Equal 'the build says a quiet-machine run is in progress' $true ($child.Text -match 'quiet-machine')
    Assert-Equal 'the build did not print started' $false ($child.Text -match 'started')
}
finally { Exit-RecordingLock $lock }
$after = Invoke-ChildBuildStart 0
Assert-Equal 'a build starts once the recording lock is released' 0 $after.Code
Assert-Equal 'the build printed started' $true ($after.Text -match 'started')

# A recording that starts while a build is registered waits for it (and here gives up at once, naming the busy job).
$sleeper = Start-Process -FilePath $engine -ArgumentList '-NoProfile', '-Command', 'Start-Sleep -Seconds 60' -PassThru -WindowStyle Hidden
try {
    @{ pid = $sleeper.Id; kind = 'build-dino-windows'; started = (Get-Date).ToString('o') } | ConvertTo-Json | Set-Content (Join-Path $script:ActivityDir "build-dino-windows-$($sleeper.Id).json")
    $message = $null
    try { $lock2 = Enter-RecordingLock 0; Exit-RecordingLock $lock2 } catch { $message = $_.Exception.Message }
    Assert-Equal 'a recording started while a build runs waits' $true ([bool]$message)
    Assert-Equal 'it says the build is still busy' $true ("$message" -match 'still busy')
}
finally {
    Stop-Process -Id $sleeper.Id -Force -ErrorAction SilentlyContinue
    Get-ChildItem $script:ActivityDir -Filter '*.json' -ErrorAction SilentlyContinue | Remove-Item -Force
}
$free = Enter-RecordingLock 1
Assert-Equal 'the lock can be taken again after a refused wait released it' $true ($null -ne $free)
Exit-RecordingLock $free

# A second recording queued behind a first one names a recording or timing run (not only a timing run), and gives up at its one deadline.
$holderBody = ". '$(Join-Path $PSScriptRoot 'recording-lock.ps1')'; `$script:QuietMutexName = '$($script:QuietMutexName)'; `$script:ActivityDir = '$($script:ActivityDir)'; `$script:ForeignProcessProbe = { @() }; `$l = Enter-RecordingLock 1; Write-Host 'HELD'; Start-Sleep -Seconds 120"
$holder = Start-Process -FilePath $engine -ArgumentList '-NoProfile', '-Command', $holderBody -PassThru -WindowStyle Hidden
try {
    $probe = [System.Threading.Mutex]::new($false, $script:QuietMutexName)   # polls until the holder has the lock
    $held = $false
    for ($i = 0; $i -lt 100 -and -not $held; $i++) {
        $got = $probe.WaitOne(0)
        if ($got) { $probe.ReleaseMutex(); Start-Sleep -Milliseconds 200 } else { $held = $true }
    }
    $probe.Dispose()
    Assert-Equal 'the holder process took the recording lock' $true $held
    $queued = $null
    try { $x = Enter-RecordingLock 0; Exit-RecordingLock $x } catch { $queued = $_.Exception.Message }
    Assert-Equal 'a recording queued behind a recording says a recording or a timing run' $true ("$queued" -match 'a recording or a timing run')
    # A holder killed while holding leaves an abandoned mutex: the next recording still gets the lock.
    Stop-Process -Id $holder.Id -Force
    $holder.WaitForExit()
    $afterKill = Enter-RecordingLock 1
    Assert-Equal 'the lock is taken after its holder was killed' $true ($null -ne $afterKill)
    Exit-RecordingLock $afterKill
}
finally { Stop-Process -Id $holder.Id -Force -ErrorAction SilentlyContinue }

# Exit-RecordingLock never throws: a mutex this thread does not own must not replace the error of the run that is ending.
$notOwned = [System.Threading.Mutex]::new($false)
$exitError = $null
try { Exit-RecordingLock $notOwned 3>$null } catch { $exitError = $_.Exception.Message }
Assert-Equal 'Exit-RecordingLock swallows a release failure' $null $exitError
$notOwned.Dispose()

# Unregistered MSBuild, qemu or busy node processes: the recording waits for them (bounded), then goes; at the deadline it gives up naming them and frees the lock.
$script:ProbeCalls = 0
$script:ForeignProcessProbe = { $script:ProbeCalls++; if ($script:ProbeCalls -lt 3) { @('MSBuild') } else { @() } }
Wait-ForeignLoadGone ((Get-Date).AddMinutes(1)) 0
Assert-Equal 'the wait polls until the foreign process is gone' 3 $script:ProbeCalls
$script:ForeignProcessProbe = { @('qemu-system-x86_64', 'node') }
$foreign = $null
try { Wait-ForeignLoadGone ((Get-Date).AddSeconds(-1)) 0 } catch { $foreign = $_.Exception.Message }
Assert-Equal 'a foreign process still busy at the deadline fails the wait' $true ("$foreign" -match 'qemu-system-x86_64, node')
$lockedOut = $null
try { $l3 = Enter-RecordingLock 0; Exit-RecordingLock $l3 } catch { $lockedOut = $_.Exception.Message }
Assert-Equal 'Enter-RecordingLock gives up on a foreign process, naming it' $true ("$lockedOut" -match 'still busy at the deadline')
$script:ForeignProcessProbe = { @() }
$again = Enter-RecordingLock 1
Assert-Equal 'the lock was freed when the foreign wait gave up' $true ($null -ne $again)
Exit-RecordingLock $again
$script:ForeignProcessProbe = $null
$realProbe = $null
try { $null = @(Get-BusyForeignProcess) } catch { $realProbe = $_.Exception.Message }
Assert-Equal 'the real probe runs without error' $null $realProbe

# Which runs take the lock.
Assert-Equal 'dino-store-shots records' $true (Test-RecordingRun @('dino-onboarding-skip', 'dino-store-shots'))
Assert-Equal 'other checks do not' $false (Test-RecordingRun @('dino-onboarding-skip', 'dino-record'))
Assert-Equal 'no checks do not' $false (Test-RecordingRun @())

# The runner wires it: taken before its own Start-Activity, released in the finally.
$runner = Get-Content (Join-Path $PSScriptRoot 'desktop-vm\Invoke-DesktopTest.ps1') -Raw
$takeAt = $runner.IndexOf('Enter-RecordingLock')
$activityAt = $runner.IndexOf('Start-Activity "vm-$App"')
Assert-Equal 'Invoke-DesktopTest takes the recording lock' $true ($takeAt -gt 0)
Assert-Equal 'it takes the lock before its own Start-Activity' $true ($takeAt -lt $activityAt)
$runnerAst = [System.Management.Automation.Language.Parser]::ParseInput($runner, [ref]$null, [ref]$null)
$mainTries = @($runnerAst.FindAll({ param($n) $n -is [System.Management.Automation.Language.TryStatementAst] -and $null -ne $n.Finally -and $n.Finally.Extent.Text -match 'Exit-VmLock' }, $true))
Assert-Equal 'the runner has one try whose finally releases the VM lock' 1 $mainTries.Count
Assert-Equal 'it releases the lock in that finally' $true ($mainTries.Count -eq 1 -and $mainTries[0].Finally.Extent.Text -match 'Exit-RecordingLock \$recordingLock')

# Assert-ClipSmooth, taken out of the check file (the check runs in the guest and cannot be dot-sourced here).
$checkPath = Join-Path $PSScriptRoot 'desktop-vm\checks\dino-store-shots.ps1'
$tokens = $null; $errors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile($checkPath, [ref]$tokens, [ref]$errors)
$fn = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Assert-ClipSmooth' }, $true)
Assert-Equal 'Assert-ClipSmooth exists in the check' $true ($null -ne $fn)
Invoke-Expression $fn.Extent.Text
$fpsFn = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Measure-ClipFps' }, $true)
Assert-Equal 'Measure-ClipFps exists in the check' $true ($null -ne $fpsFn)
Invoke-Expression $fpsFn.Extent.Text
Assert-Equal 'a fast grab keeps 10 fps' 10 (Measure-ClipFps -MaxFps 10 -GrabSeconds 0.05)
Assert-Equal 'a grab of 80 ms (100 ms with the 25% margin) keeps 10 fps' 10 (Measure-ClipFps -MaxFps 10 -GrabSeconds 0.08)
Assert-Equal 'a grab of exactly 100 ms lowers to 8 fps (no full rate without the margin)' 8 (Measure-ClipFps -MaxFps 10 -GrabSeconds 0.1)
Assert-Equal 'a 150 ms grab lowers to 5 fps' 5 (Measure-ClipFps -MaxFps 10 -GrabSeconds 0.15)
$slowHost = ''
try { Measure-ClipFps -MaxFps 10 -GrabSeconds 1 | Out-Null } catch { $slowHost = $_.Exception.Message }
Assert-Equal 'a 1 s grab fails the clip instead of recording a slideshow' $true ($slowHost -match 'too slow to record' -and $slowHost -match 'under the 5 fps minimum')
$runnerSource = Get-Content (Join-Path $PSScriptRoot 'desktop-vm\Invoke-DesktopTest.ps1') -Raw
Assert-Equal 'the host encodes a clip at its captured rate' $true ($runnerSource -match '-framerate \$clipFps')
function Test-Throws([scriptblock]$Block) { try { & $Block | Out-Null; return $null } catch { return $_.Exception.Message } }
Assert-Equal '0 repeated frames pass' $null (Test-Throws { Assert-ClipSmooth -Clip 'shelf' -Total 30 -Repeated 0 -MaxFraction 0.02 })
Assert-Equal '1 of 60 (1.7%) passes' $null (Test-Throws { Assert-ClipSmooth -Clip 'page' -Total 60 -Repeated 1 -MaxFraction 0.02 })
Assert-Equal 'exactly 2% passes' $null (Test-Throws { Assert-ClipSmooth -Clip 'page' -Total 50 -Repeated 1 -MaxFraction 0.02 })
Assert-Equal 'an empty clip passes' $null (Test-Throws { Assert-ClipSmooth -Clip 'none' -Total 0 -Repeated 0 -MaxFraction 0.02 })
$choppy = Test-Throws { Assert-ClipSmooth -Clip 'voices' -Total 30 -Repeated 2 -MaxFraction 0.02 }
Assert-Equal '2 of 30 (6.7%) fails' $true ([bool]$choppy)
Assert-Equal 'the failure names the clip' $true ("$choppy" -match 'the voices clip is choppy')
Assert-Equal 'the failure shows the count' $true ("$choppy" -match '2 of 30 frames')
Assert-Equal 'the return line is the CLIP line, printed by nobody else' 'CLIP shelf 30 frames (0 repeated for speed)' (Assert-ClipSmooth -Clip 'shelf' -Total 30 -Repeated 0 -MaxFraction 0.02)
$informationRecords = @(& { Assert-ClipSmooth -Clip 'shelf' -Total 30 -Repeated 0 -MaxFraction 0.02 6>&1 } | Where-Object { $_ -is [System.Management.Automation.InformationRecord] })
Assert-Equal 'the CLIP line is not also written to the console' 0 $informationRecords.Count
$source = Get-Content $checkPath -Raw
Assert-Equal 'Save-Clip collects a choppy clip instead of throwing' $true ($source -match 'catch \{ \$script:ChoppyClips \+= ')
Assert-Equal 'the check fails once after every clip is recorded' $true ($source.LastIndexOf('$script:ChoppyClips.Count') -gt $source.IndexOf('$notes += Save-AgesShot'))
Assert-Equal 'one repeated frame in a 40 or 30 frame clip is over the limit (zero repeats allowed)' $true ((Test-Throws { Assert-ClipSmooth -Clip 'record' -Total 40 -Repeated 1 -MaxFraction 0.02 }) -match 'choppy')
Assert-Equal 'the limit is 2%' $true ($source -match '\$MaxRepeatedFrameFraction = 0\.02')

$t0 = [datetime]'2026-12-17T10:00:00'
Assert-Equal 'the same process over the CPU limit is busy' $true (Test-ForeignBusy 1.0 $t0 2.0 $t0)
Assert-Equal 'the same process under the CPU limit is not busy' $false (Test-ForeignBusy 1.0 $t0 1.2 $t0)
Assert-Equal 'a reused PID (another start time) is not busy even with a large CPU difference' $false (Test-ForeignBusy 1.0 $t0 50.0 $t0.AddSeconds(1))
$shotsSource = Get-Content $checkPath -Raw
Assert-Equal 'the probe grab file is removed in a finally' $true ($shotsSource -match '(?s)finally \{ Remove-Item \$probe')

Remove-Item $script:ActivityDir -Recurse -Force -ErrorAction SilentlyContinue
if ($script:failed) { Write-Host "$($script:failed) recording-lock checks failed (PowerShell $($PSVersionTable.PSVersion))."; exit 1 }
Write-Host "All recording-lock checks pass (PowerShell $($PSVersionTable.PSVersion))."
exit 0
