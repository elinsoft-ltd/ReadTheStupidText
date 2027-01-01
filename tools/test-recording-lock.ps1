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

# Slice 480 item 2g: a busy node that runs a session watcher does not hold a recording off; every other busy candidate does. The command lines are in the form Windows shows them.
$nodeExe = '"C:\Program Files\nodejs\node.exe"'
$watcher = 'C:/Users/me/.claude/skills/run-wave/watch-agents.mjs'
function Test-CountedNode([string]$CommandLine) { return Test-ForeignCounted 'node' { $CommandLine } }
Assert-Equal 'a session watcher is not counted' $false (Test-CountedNode "$nodeExe $watcher --until-attention --wave slice-744")
Assert-Equal 'a watcher with no arguments, quoted, under a bare node is not counted' $false (Test-CountedNode 'node "C:\Users\my name\run-wave\watch-agents.mjs"')
Assert-Equal 'the agent board''s usage tick is not counted' $false (Test-CountedNode "$nodeExe C:\Users\me\.claude\plugins\cache\agent-board\07d5\scripts\usage-tick.mjs --run --force")
Assert-Equal 'a test-map run is counted' $true (Test-CountedNode "$nodeExe D:/ClaudeSkills/skills/test-map/test-map.mjs run --base origin/main")
Assert-Equal 'a node that names the watcher in another argument is counted' $true (Test-CountedNode "$nodeExe build.mjs $watcher")
Assert-Equal 'a node with an option before the watcher is counted' $true (Test-CountedNode "$nodeExe --test $watcher")
Assert-Equal 'the watcher''s own test file is counted' $true (Test-CountedNode "$nodeExe C:/skills/run-wave/watch-agents.mjs.test.mjs")
Assert-Equal 'a script whose name only ends like the watcher is counted' $true (Test-CountedNode "$nodeExe my-watch-agents.mjs")
Assert-Equal 'a node with no script is counted' $true (Test-CountedNode $nodeExe)
Assert-Equal 'an empty command line is counted' $true (Test-ForeignCounted 'node' { $null })
Assert-Equal 'a command line that cannot be read is counted' $true (Test-ForeignCounted 'node' { throw 'access denied' })
$script:commandLineReads = 0
foreach ($name in 'MSBuild', 'qemu-system-x86_64') { Assert-Equal "$name is counted whatever its command line" $true (Test-ForeignCounted $name { $script:commandLineReads++; "$nodeExe $watcher" }) }
Assert-Equal 'only a node has its command line read' 0 $script:commandLineReads
Assert-Equal 'the real reader returns this process''s command line' $true ("$(Get-ProcessCommandLine $PID)" -match 'powershell|pwsh')
Assert-Equal 'the probe asks for a busy process only, after the CPU test' $true (${function:Get-BusyForeignProcess}.ToString() -match '\(Test-ForeignBusy .+\) -and \(Test-ForeignCounted \$before\[\$id\]\.Name \{ Get-ProcessCommandLine \$id \}\)')

# Slice 480 item 2b: a clip only copies pixels while it records and writes its PNGs after the last frame. The clip functions of the check run here on fake frames, so no screen is read.
foreach ($name in 'Get-ClipOrigin', 'New-ClipFrame', 'New-ClipFrames', 'Remove-ClipFrames', 'Save-FramePng', 'Send-KeyDown', 'Send-KeyUp', 'New-KeyPresses', 'Read-ClipFrames','Save-ClipFrames', 'Measure-GrabSeconds', 'Save-Clip',
    'Add-PictureFault', 'Get-FrameSamples', 'Measure-ChangedPart', 'Test-ClipMotion', 'Test-StillsMotion', 'Install-ShelfAudio', 'Get-ReadingState', 'Set-ReadingState', 'Suspend-Reading', 'Set-ReadingMark', 'Test-BeingRead', 'Save-ReadingShot') {
    $clipFn = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name }.GetNewClosure(), $true)
    Assert-Equal "$name exists in the check" $true ($null -ne $clipFn)
    if ($clipFn) { Invoke-Expression $clipFn.Extent.Text }
}
$TargetWidth = 1920; $TargetHeight = 1080; $FootageFps = 10; $MaxRepeatedFrameFraction = 0.02
$ResultsDir = Join-Path $script:ActivityDir 'clips'
$null = New-Item -ItemType Directory -Force $ResultsDir
if (Get-Command New-ClipFrame -ErrorAction SilentlyContinue) {   # the real frame, in this PowerShell's System.Drawing
    $real = New-ClipFrame
    Save-FramePng $real (Join-Path $ResultsDir 'real.png')
    Assert-Equal 'a frame is 32 bits per pixel (the screen''s depth) at the clip size' '1920x1080 Format32bppRgb'"$($real.Bitmap.Width)x$($real.Bitmap.Height) $($real.Bitmap.PixelFormat)"
    Assert-Equal 'a frame is written as a PNG' '137 80 78 71' (([IO.File]::ReadAllBytes((Join-Path $ResultsDir 'real.png'))[0..3]) -join ' ')
    Remove-ClipFrames $real
}

# Slice 480 item 2e: a clip that must move is checked for a changed frame. The constants are the check's own; the pictures here are real bitmaps of the clip size with grey boxes drawn on them.
foreach ($name in '$SamplePixels', '$ChangedGrey', '$ClipMotion', '$PauseName', '$PlayName', '$SoundNoteIds') {
    $constant = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -eq $name }.GetNewClosure(), $true)
    Assert-Equal "$name is set in the check" $true ($null -ne $constant)
    if ($constant) { Invoke-Expression $constant.Extent.Text }
}
$script:PictureFaults = @()
$pictures = @{}
foreach ($picture in @{ Name = 'plain' }, @{ Name = 'words'; Box = 700, 200, 400, 100 }, @{ Name = 'picture'; Box = 24, 96, 592, 712 }, @{ Name = 'tile'; Box = 300, 300, 60, 60 }) {
    $frame = New-ClipFrame
    if ($picture.Box) { $frame.Graphics.FillRectangle([System.Drawing.Brushes]::White, $picture.Box[0], $picture.Box[1], $picture.Box[2], $picture.Box[3]) }
    $pictures[$picture.Name] = $frame
}
function Get-MotionFaults([string]$Clip, [string[]]$Names) { $script:PictureFaults = @(); Test-ClipMotion $Clip @($Names | ForEach-Object { $pictures[$_] }); return ($script:PictureFaults -join ' | ') }
foreach ($clip in 'shelf', 'page', 'voices', 'languages', 'pick', 'recording', 'playlist') { Assert-Equal "a $clip clip that stands still is a fault naming the clip" $true ((Get-MotionFaults $clip 'plain', 'plain', 'plain') -match "^FAIL the $clip clip has no changed frame: ") }
Assert-Equal 'a record clip that stands still is no fault (a still screen by design)' '' (Get-MotionFaults 'record' 'plain', 'plain')
Assert-Equal 'a shelf clip whose marked tile moves passes' '' (Get-MotionFaults 'shelf' 'plain', 'tile')
Assert-Equal 'a playlist clip that stays on its first story is a fault' $true ((Get-MotionFaults 'playlist' 'plain', 'picture', 'picture', 'picture') -match 'the second story does not open')
Assert-Equal 'a playlist clip that moves on to its second story passes' '' (Get-MotionFaults 'playlist' 'plain', 'picture', 'picture', 'plain')
Assert-Equal 'a page clip whose picture changes passes' '' (Get-MotionFaults 'page' 'plain', 'picture')
Assert-Equal 'a page clip where only the lit words move has no page turn' $true ((Get-MotionFaults 'page' 'plain', 'words') -match 'the page does not turn')
Assert-Equal 'a voices clip whose lit words move passes' '' (Get-MotionFaults 'voices' 'plain', 'words')
Assert-Equal 'a voices clip whose change is only in the middle passes' '' (Get-MotionFaults 'voices' 'plain', 'words', 'plain')
Assert-Equal 'a voices clip where only the picture changes has no moving words' $true ((Get-MotionFaults 'voices' 'plain', 'picture') -match 'the lit words do not move on')
Assert-Equal 'a difference at the limit is not a change, one over it is' '0.25' ([string]::Format([cultureinfo]::InvariantCulture, '{0}', (Measure-ChangedPart @(0, 0, 100, 100) @(24, 25, 100, 76))))
foreach ($name in 'plain', 'words') { Save-FramePng $pictures[$name] (Join-Path $ResultsDir "still-$name.png") }
$script:PictureFaults = @()
Test-StillsMotion 'languages' @('plain', 'words' | ForEach-Object { Join-Path $ResultsDir "still-$_.png" })
Assert-Equal 'language stills with other words pass' 0 $script:PictureFaults.Count
Test-StillsMotion 'languages' @('plain', 'plain' | ForEach-Object { Join-Path $ResultsDir "still-$_.png" })
Assert-Equal 'three equal language stills are a fault naming the clip' $true ("$($script:PictureFaults)" -match '^FAIL the languages clip has no changed frame')
Remove-ClipFrames @($pictures.Values)

# Slice 480 D4: the recording clip leaves out the frames with the keyboard box and the ones with the bare shelf.
foreach ($name in 'Test-FocusBox', 'Test-ShelfFrame') {
    $frameFn = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name }.GetNewClosure(), $true)
    Assert-Equal "$name exists in the check" $true ($null -ne $frameFn)
    if ($frameFn) { Invoke-Expression $frameFn.Extent.Text }
}
$page = New-ClipFrame
$page.Graphics.Clear([System.Drawing.Color]::FromArgb(241, 237, 227))
$page.Graphics.FillEllipse([System.Drawing.Brushes]::Firebrick, 924, 914, 112, 112)
Assert-Equal 'a round button without the box has none' $false (Test-FocusBox $page @(980, 912))
Assert-Equal 'a recording page is not the shelf' $false (Test-ShelfFrame $page)
$boxPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(27, 27, 27)), 3
$page.Graphics.DrawRectangle($boxPen, 925, 913, 112, 112)
Assert-Equal 'the box round the button is seen' $true (Test-FocusBox $page @(980, 912))
foreach ($slid in 17, 221, 400) { Assert-Equal "the box is seen while the page is still $slid pixels to the right" $true (Test-FocusBox $page @((980 - $slid), 912) 420) }
Assert-Equal 'a box further right is another button''s without a slide' $false (Test-FocusBox $page @(759, 912))
$page.Graphics.FillRectangle([System.Drawing.Brushes]::Black, 800, 700, 400, 300)
Assert-Equal 'a dark picture is no box' $false (Test-FocusBox $page @(980, 912))
$page.Graphics.FillRectangle([System.Drawing.Brushes]::White, 0, 0, 312, 1080)
Assert-Equal 'a plain white rail is the shelf' $true (Test-ShelfFrame $page)
$boxPen.Dispose()
Remove-ClipFrames @($page)

if (-not ('NativeWindow' -as [type])) { Add-Type -TypeDefinition 'public static class NativeWindow { public static int[] Size = { 0, 0, 1920, 1080 }; public static int[] Client(System.IntPtr h) { return Size; } }' }
if (-not ('NativeKeys' -as [type])) {   # no key reaches this PC: each one is only written down, as "<virtual key> down" or "<virtual key> up"
    Add-Type -TypeDefinition @'
public static class NativeKeys {
  public const uint KeyUp = 2;
  public static System.Collections.Generic.List<string> Events = new System.Collections.Generic.List<string>();
  public static void keybd_event(byte vk, byte scan, uint flags, System.UIntPtr extra) { Events.Add(vk + (flags == KeyUp ? " up" : " down")); }
  public static void Chord(params byte[] vks) { Events.Add(string.Join("+", vks) + " chord"); }
}
'@
}
function Initialize-NativeWindow { }
function Get-DinoWindow { return [pscustomobject]@{ Current = [pscustomobject]@{ NativeWindowHandle = 1 } } }
function Add-FakeDispose($Target) { return ($Target | Add-Member -MemberType ScriptMethod -Name Dispose -Value { $script:disposed++ } -PassThru) }
function New-ClipFrame {
    $script:made++
    if ($script:made -eq $script:failFrameAt) { throw 'no memory for a frame' }
    return [pscustomobject]@{ Id = 0; Bitmap = (Add-FakeDispose ([pscustomobject]@{})); Graphics = (Add-FakeDispose ([pscustomobject]@{})) }
}
# Slice 769 A5: the clips run on a virtual clock. A real 60 ms spin per grab and real 5 ms pacing sleeps made "four key presses repeat no frame" depend on how busy the PC was (it failed once and passed on a rerun).
# Get-ClipSeconds (the check's only clock read, asserted below) answers the virtual time; the fake grab and Start-Sleep advance it, so nothing here depends on the real clock while a clip is recorded.
$script:virtualClock = $false
$script:virtualNow = 0.0
function Get-ClipSeconds([System.Diagnostics.Stopwatch]$Watch) { if ($script:virtualClock) { return $script:virtualNow }; return $Watch.Elapsed.TotalSeconds }
function Start-Sleep {
    param([Parameter(Position = 0)][double]$Seconds, [int]$Milliseconds)
    if ($script:virtualClock) { $script:virtualNow += $Seconds + $Milliseconds / 1000.0; return }
    if ($PSBoundParameters.ContainsKey('Milliseconds')) { Microsoft.PowerShell.Utility\Start-Sleep -Milliseconds $Milliseconds } else { Microsoft.PowerShell.Utility\Start-Sleep -Seconds $Seconds }
}
$clockFn = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Get-ClipSeconds' }, $true)
Assert-Equal 'the check has Get-ClipSeconds, its one clock read' $true ($null -ne $clockFn)
foreach ($name in 'Read-ClipFrames', 'Measure-GrabSeconds') {
    $reader = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name }.GetNewClosure(), $true)
    Assert-Equal "$name reads the clock through Get-ClipSeconds only" $true ($reader.Extent.Text -match 'Get-ClipSeconds' -and $reader.Extent.Text -notmatch '\$watch\.Elapsed')
}
function Invoke-FakeGrab {
    $script:grabs++
    $script:steps += 'grab'
    if ($script:slowProbe -and $script:grabs -le $probeGrabs) { Start-Sleep -Milliseconds 110 }
    if ($script:grabMs) { $script:virtualNow += $script:grabMs / 1000.0 }   # the grab takes grabMs of virtual time
    if ($script:grabs -eq $script:failGrabAt) { throw 'the grab failed' }
    if ($script:grabs -eq $script:slowGrabAt) { Start-Sleep -Milliseconds 350 }
}
function Copy-ScreenToFrame($Frame, $Origin) { Invoke-FakeGrab; $Frame.Id = $script:grabs }
function Save-FramePng($Frame, $Path) {
    $script:steps += 'encode'
    if ($script:failEncode) { throw 'the disk is full' }
    Set-Content -Path $Path -Value $Frame.Id
}
function Get-FrameSamples($Frame, $Area) { $script:steps += 'look'; return , [int[]](@($(if ($script:frozen) { 0 } else { $Frame.Id * 30 })) * 10) }   # the fake frames have no pixels: each grab is another grey, or all the same
function Save-ClientScreenshot($Window, $Path, $Width, $Height) { Invoke-FakeGrab; $script:steps += 'encode'; Set-Content -Path $Path -Value $script:grabs }   # what a clip must no longer call
function Reset-Clip([int]$SlowGrabAt = 0, [int]$FailGrabAt = 0, [int]$FailFrameAt = 0, [bool]$FailEncode = $false, [bool]$SlowProbe = $false, [int]$GrabMs = 0, [bool]$Frozen = $false) {
    $script:virtualClock = $true   # from the first Reset-Clip on, every clip of this test runs on the virtual clock
    $script:slowProbe = $SlowProbe; $script:grabMs = $GrabMs; $script:frozen = $Frozen; $script:PictureFaults = @()
    $script:HeldKeys = @(); [NativeKeys]::Events.Clear()
    $script:slowGrabAt = $SlowGrabAt;$script:failGrabAt = $FailGrabAt; $script:failFrameAt = $FailFrameAt; $script:failEncode = $FailEncode
    $script:grabs = 0; $script:made = 0; $script:disposed = 0; $script:steps = @(); $script:ChoppyClips = @()
    Remove-Item (Join-Path $ResultsDir '*') -Force
}
function Get-ClipFiles { return @(Get-ChildItem $ResultsDir -Filter 'footage-shelf-*.png' | Sort-Object Name) }
$probeGrabs = 4   # one warm-up and three timed grabs before every clip
function Get-SmoothTake([scriptblock]$Take) {   # up to 3 takes until one repeats no frame: the clip runs on the real clock, so a busy PC can stall one take; a clip that is late by itself repeats frames in every take
    for ($try = 1; $try -le 3; $try++) { $lines = @(& $Take); if ("$($lines[-1])" -match '\(0 repeated for speed\)') { break } }
    return $lines
}

Reset-Clip -SlowGrabAt ($probeGrabs + 3)
$output = @(Save-Clip 'shelf' 1 @{ 0.3 = { $script:steps += 'action'; 'action output' } } -After { $script:steps += 'after' } 6>&1 | ForEach-Object { "$_" })
$clipGrabs = $script:grabs - $probeGrabs
$repeats = 10 - $clipGrabs
$files = Get-ClipFiles
Assert-Equal 'no frame is encoded before the last grab' $true ($script:steps -contains 'encode' -and [array]::IndexOf($script:steps, 'encode') -gt [array]::LastIndexOf($script:steps, 'grab'))
Assert-Equal 'the after block runs between the last grab and the first encode' 'grab after encode' ($script:steps[([array]::IndexOf($script:steps, 'after') - 1)..([array]::IndexOf($script:steps, 'after') + 1)] -join ' ')
Assert-Equal 'a due action runs once' 1 @($script:steps | Where-Object { $_ -eq 'action' }).Count
Assert-Equal 'a slow grab repeats at least one frame' $true ($repeats -ge 1)
Assert-Equal 'a clip with a slow grab still has every file' 10 $files.Count
Assert-Equal 'the files show each grabbed frame, the late ones the frame before' $clipGrabs @($files | ForEach-Object { (Get-Content $_.FullName) } | Select-Object -Unique).Count
$times = 'grab \d+ ms, encode \d+ ms per frame'   # the guest's console is lost: only the returned string and the choppy message reach the host
Assert-Equal 'every repeated frame is counted, and the returned line carries the times' $true ($output[-1] -match "^CLIP shelf 10 frames \($repeats repeated for speed\) CHOPPY, $times`$")
Assert-Equal 'the choppy clip is collected for the end of the run' 1 $script:ChoppyClips.Count
Assert-Equal 'the choppy message carries the times' $true ($script:ChoppyClips[0] -match "the shelf clip is choppy.*; $times`$")
Assert-Equal 'nothing else is returned or printed' 1 $output.Count
Assert-Equal 'the captured rate is written for the host' '10' (Get-Content (Join-Path $ResultsDir 'footage-shelf.fps.txt'))
Assert-Equal 'a clip makes its ten frames and the probe up front' 11 $script:made
Assert-Equal 'every bitmap and graphics is disposed' ($script:made * 2) $script:disposed

$smooth = @(Get-SmoothTake { Reset-Clip; Save-Clip 'shelf' 1 6>&1 | ForEach-Object { "$_" } })
Assert-Equal 'a smooth clip returns the CLIP line followed by the times, and nothing else' $true ($smooth.Count -eq 1 -and $smooth[0] -match "^CLIP shelf 10 frames \(0 repeated for speed\), $times`$")
Reset-Clip
$null = Save-Clip 'shelf' 1
Set-Content (Join-Path $ResultsDir 'footage-shelfmate-0001.png') 'another clip'
$null = Save-Clip 'shelf' 0.6
Assert-Equal 'a shorter second take leaves no frame of the first one' '6 0006' "$((Get-ClipFiles).Count) $((Get-ClipFiles)[-1].BaseName -replace '^footage-shelf-')"
Assert-Equal 'another clip''s frames stay' $true (Test-Path (Join-Path $ResultsDir 'footage-shelfmate-0001.png'))

$MaxCutFrames = 3
Reset-Clip
$script:PictureFaults = @()
$cutLine = "$(Save-Clip 'shelf' 1 -Cut { param($Frame) $Frame.Id -in ($probeGrabs + 2), ($probeGrabs + 3) })"
Assert-Equal 'frames to leave out are not written, and the line says how many' $true ((Get-ClipFiles).Count -eq 8 -and $cutLine -match ', 2 frames left out, grab ')
Assert-Equal 'the frames after a cut close up' "$($probeGrabs + 1) $($probeGrabs + 4)" ((Get-ClipFiles | Select-Object -First 2 | ForEach-Object { Get-Content $_.FullName }) -join ' ')
Assert-Equal 'a few frames left out are no fault' 0 $script:PictureFaults.Count
$null = Save-Clip 'shelf' 1 -Cut { $true }
Assert-Equal 'a clip that shows the keyboard box too long is a fault' $true ("$($script:PictureFaults)" -match '^FAIL the shelf clip leaves out 10 frames, more than 3')
$script:PictureFaults = @()
Reset-Clip -SlowProbe $true
$lowered =[string](Save-Clip 'shelf' 1)
$loweredFps = Get-Content (Join-Path $ResultsDir 'footage-shelf.fps.txt')
Assert-Equal 'a lowered capture rate is in the returned line' $true ([int]$loweredFps -lt 10 -and $lowered -match "^CLIP shelf $loweredFps frames \(\d+ repeated for speed\)( CHOPPY)?, capture lowered to $loweredFps fps, $times`$")

# Slice 480, run 5: a key press inside a clip slept 150 ms in the frame loop, so with a 59 ms grab every press of the shelf clip repeated a frame. The key now goes down and up as two actions, with no sleep.
$rightKey = 0x27   # 39
$presses = New-KeyPresses $rightKey 0.5, 1.2, 1.9, 2.5
Assert-Equal 'each press is a key down at its second and a key up 0.15 s later' '0.50 Send-KeyDown 39, 0.65 Send-KeyUp 39, 1.20 Send-KeyDown 39, 1.35 Send-KeyUp 39, 1.90 Send-KeyDown 39, 2.05 Send-KeyUp 39, 2.50 Send-KeyDown 39, 2.65 Send-KeyUp 39' (@($presses.Keys | Sort-Object | ForEach-Object { [string]::Format([cultureinfo]::InvariantCulture, '{0:0.00} {1}', $_, $presses[$_]) }) -join ', ')
$pressed = [string](Get-SmoothTake { Reset-Clip -GrabMs 60; Save-Clip 'shelf' 3 $presses })
Assert-Equal 'four key presses at a 60 ms grab repeat no frame' $true ($pressed -match "^CLIP shelf 30 frames \(0 repeated for speed\), $times`$")
Assert-Equal 'every press sends its key down and up once, in order' ((@('39 down', '39 up') * 4) -join ', ') ([NativeKeys]::Events -join ', ')
Assert-Equal 'no key is held after the clip' 0 $script:HeldKeys.Count
$blocking = @{}
foreach ($second in 0.5, 1.2, 1.9, 2.5) { $blocking[$second] = { Start-Sleep -Milliseconds 150 } }
$blocked = [string](Get-SmoothTake { Reset-Clip -GrabMs 60; Save-Clip 'shelf' 3 $blocking })
Assert-Equal 'the same clip with presses that block 150 ms, as before, is choppy in every take (so the test above can fail)' $true ($blocked -match '^CLIP shelf 30 frames \([1-9]\d* repeated for speed\) CHOPPY')
Reset-Clip
$null = Save-Clip 'shelf' 1 (New-KeyPresses $rightKey 0.75) -After { [NativeKeys]::Events.Add('after') }   # the last action check is at about 0.8 s, before the key up at 0.9 s
Assert-Equal 'a key still down after the last frame is released before the after block' '39 down, 39 up, after' ([NativeKeys]::Events -join ', ')
Reset-Clip -FailGrabAt ($probeGrabs + 4)   # the grab at 0.3 s, after the key down at 0.15 s and before its key up at 0.95 s
Assert-Equal 'a grab that throws while a key is down fails the clip' 'the grab failed' (Test-Throws { Save-Clip 'shelf' 1 (New-KeyPresses $rightKey 0.15 -HoldSeconds 0.8) })
Assert-Equal 'the key is released when a grab throws' '39 down, 39 up' ([NativeKeys]::Events -join ', ')
Assert-Equal 'no key is held when a grab throws' 0 $script:HeldKeys.Count
Assert-Equal 'the shelf, page and voices clips press their keys through New-KeyPresses' $true ($source -match "Save-Clip 'shelf' 3 \(New-KeyPresses 0x27 0\.5, 1\.2, 1\.9, 2\.5\)" -and $source -match "Save-Clip 'page' 3 \(New-KeyPresses 0x27 1\.0\)" -and $source -match "Save-Clip 'voices' 3 \(New-KeyPresses 0x27 1\.0\) -Before")

Reset-Clip -FailGrabAt ($probeGrabs + 3)
Assert-Equal 'a grab that throws fails the clip' 'the grab failed' (Test-Throws { Save-Clip 'shelf' 1 })
Assert-Equal 'every frame is disposed when a grab throws' '11 made, 22 disposed' "$($script:made) made, $($script:disposed) disposed"
Assert-Equal 'no file is left when a grab throws' 0 (Get-ClipFiles).Count
Reset-Clip -FailGrabAt 2
Assert-Equal 'a probe grab that throws fails the clip' 'the grab failed' (Test-Throws { Save-Clip 'shelf' 1 })
Assert-Equal 'the probe frame is disposed when its grab throws' '1 made, 2 disposed' "$($script:made) made, $($script:disposed) disposed"
Reset-Clip -FailEncode $true
Assert-Equal 'an encode that throws fails the clip' 'the disk is full' (Test-Throws { Save-Clip 'shelf' 1 })
Assert-Equal 'every frame is disposed when an encode throws' '11 made, 22 disposed' "$($script:made) made, $($script:disposed) disposed"
Reset-Clip -FailFrameAt 5
Assert-Equal 'a frame that cannot be made fails the clip' 'no memory for a frame' (Test-Throws { Save-Clip 'shelf' 1 })
Assert-Equal 'the frames made before it are disposed' 8 $script:disposed   # the probe and three clip frames
Reset-Clip
[NativeWindow]::Size = 0, 0, 1280, 720
Assert-Equal 'a window of the wrong size fails the clip' 'FAIL the window client area is 1280x720, not 1920x1080' (Test-Throws { Save-Clip 'shelf' 1 })
[NativeWindow]::Size = 0, 0, 1920, 1080

# Slice 480 item 2e: what a clip shows is looked at outside the frame loop.
Reset-Clip
$null = Save-Clip 'voices' 1 -Before { $script:steps += "before with $($script:made) made" } -After { $script:steps += 'after' }
Assert-Equal 'the before block runs once the frames are made, right before the first grab' "$probeGrabs before with 11 made" "$(@($script:steps -like 'before*' | ForEach-Object { [array]::IndexOf($script:steps, $_) })) $($script:steps -like 'before*')"
Assert-Equal 'no frame is looked at before the last frame is encoded' $true ([array]::IndexOf($script:steps, 'look') -gt [array]::LastIndexOf($script:steps, 'encode'))
Assert-Equal 'a moving clip is no fault' 0 $script:PictureFaults.Count
Reset-Clip -Frozen $true
$null = Save-Clip 'voices' 1
Assert-Equal 'a frozen clip is a fault naming the clip' $true ("$($script:PictureFaults)" -match '^FAIL the voices clip has no changed frame')
Reset-Clip -Frozen $true
$null = Save-Clip 'record' 1
Assert-Equal 'a frozen record clip is no fault' 0 $script:PictureFaults.Count
$loop = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Read-ClipFrames' }, $true).Extent.Text
Assert-Equal 'the frame loop looks at no pixel, window or button' $false ($loop -match 'Get-FrameSamples|Test-ClipMotion|Test-BeingRead|Get-ReadingState|Find-Uia|Get-DinoWindow|GetPixel')

$script:virtualClock = $false; Remove-Item Function:\Start-Sleep -ErrorAction SilentlyContinue   # Slice 769 A5: the shadow of Start-Sleep goes with the virtual clock; the clips are done; the reading-state tests below wait on a real stopwatch (Start-Sleep and the clock are the real ones again)

# Slice 480 item 2e: the script reads the play button before it presses Space. Here Space (32) flips a pretend book between Pause and Play; $script:playsAfter makes it start by itself, $script:loading shows neither.
function Find-UiaExact($Root, $Name) {
    if ($script:loading) { return $null }
    $playing = $script:playing -or ($null -ne $script:playsAfter -and $script:clock.Elapsed.TotalSeconds -ge $script:playsAfter)
    if (@([NativeKeys]::Events | Where-Object { $_ -eq '32 chord' }).Count % 2) { $playing = -not $playing }
    if ($Name -eq $(if ($playing) { 'Pause' } else { 'Play' })) { return 'the button' }
}
function Find-UiaVisibleById($Root, $Id) { if ($script:chip -eq $Id) { return [pscustomobject]@{ Current = [pscustomobject]@{ Name = 'This part has no sound' } } } }
function Save-Shot($Name) { return "$Name saved" }
function Reset-Book([bool]$Playing = $false, $PlaysAfter = $null, [bool]$Loading = $false, [string]$Chip = '') {
    [NativeKeys]::Events.Clear(); $script:PictureFaults = @(); $script:clock = [System.Diagnostics.Stopwatch]::StartNew()
    $script:playing = $Playing; $script:playsAfter = $PlaysAfter; $script:loading = $Loading; $script:chip = $Chip
}
function Get-Keys { return ([NativeKeys]::Events -join ', ') }
Reset-Book -Playing $true
Assert-Equal 'a book that is being read gets no Space' 'True ' "$(Set-ReadingState 'reading') $(Get-Keys)"
Reset-Book
Assert-Equal 'a paused book gets one Space' 'True 32 chord' "$(Set-ReadingState 'reading') $(Get-Keys)"
Reset-Book -PlaysAfter 0.5
Assert-Equal 'a just opened book that starts by itself gets no Space' 'True ' "$(Set-ReadingState 'reading' 5) $(Get-Keys)"
Reset-Book -Loading $true
Assert-Equal 'a book that only loads gets no Space, and the wait ends' 'False ' "$(Set-ReadingState 'reading' 0 0.5) $(Get-Keys)"
Reset-Book -Playing $true
Suspend-Reading
Assert-Equal 'pausing a book that is being read is one Space' '32 chord' (Get-Keys)
Reset-Book
Suspend-Reading
Assert-Equal 'pausing a paused book is no key' '' (Get-Keys)
Reset-Book -Playing $true
Set-ReadingMark 2
Assert-Equal 'the mark is set on a paused book: back to the first sentence, then on' ((@('32 chord') + @('37 chord') * 12 + @('39 chord') * 2) -join ', ') (Get-Keys)
Reset-Book -Playing $true
Test-BeingRead 'the page clip'
Assert-Equal 'a book that is being read with sound is no fault' 0 $script:PictureFaults.Count
Reset-Book
Test-BeingRead 'the voices clip'
Assert-Equal 'a paused book is a fault naming the clip' "FAIL the voices clip does not show a book being read: the play button says 'stopped', not Pause" "$($script:PictureFaults)"
foreach ($id in 'ReadingAudioStatus', 'ReadingSoundNote') {
    Reset-Book -Playing $true -Chip $id
    Assert-Equal "a shot with $id on screen is still saved" 'store-02-reading.png saved' (Save-ReadingShot 'store-02-reading.png')
    Assert-Equal "$id is one fault naming the shot" "FAIL store-02-reading.png shows the no-sound chip: 'This part has no sound'" "$($script:PictureFaults)"
}
$setState = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Set-ReadingState' }, $true).Extent.Text
Assert-Equal 'Space is pressed in Set-ReadingState and nowhere else' '1 1' "$([regex]::Matches($source, 'Chord\(0x20\)').Count) $([regex]::Matches($setState, 'Chord\(0x20\)').Count)"
foreach ($clip in 'page', 'voices') { Assert-Equal "the $clip clip is checked at its start and end and leaves the book paused" $true ($source -match "Save-Clip '$clip' 3 .*-Before \{.*Test-BeingRead 'the $clip clip' \} -After \{ Test-BeingRead 'the $clip clip'; Suspend-Reading \}") }
Assert-Equal 'the check fails on picture faults too' $true ($source -match 'if \(\$script:ChoppyClips\.Count \+ \$script:PictureFaults\.Count\) \{ throw')

# Slice 480 D1: shots 07 and 08, a character's own line lit while it is read. The lit words of a drawn page are cut out and read back; Windows' text recognition is replaced here (a CI machine may have none, pwsh cannot reach it).
foreach ($name in 'Get-LitStrips', 'Save-LitWords', 'ConvertTo-PlainLetters', 'Test-LitSentence', 'Save-CharacterShot') {
    $shotFn = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name }.GetNewClosure(), $true)
    Assert-Equal "$name exists in the check" $true ($null -ne $shotFn)
    if ($shotFn) { Invoke-Expression $shotFn.Extent.Text }
}
foreach ($name in '$CharacterLines', '$FeatureLines', '$CharacterShotTries', '$LitColor', '$LitTolerance', '$LitStep', '$WordsArea') {
    $constant = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -eq $name }.GetNewClosure(), $true)
    Assert-Equal "$name is set in the check" $true ($null -ne $constant)
    if ($constant) { Invoke-Expression $constant.Extent.Text }
}
$fill = [regex]::Match((Get-Content (Join-Path $PSScriptRoot '..\src\Dino\DinoReader.App\App.xaml') -Raw), 'x:Key="SentenceFill">#([0-9A-F]{6})<').Groups[1].Value
Assert-Equal 'the lit colour is the app''s own' $fill (($LitColor | ForEach-Object { $_.ToString('X2') }) -join '')
Reset-Clip
# A page of 1920 x 1080: unlit words (black) left of the lit box on its first row, and below it; the lit box spans two rows.
$page = New-Object System.Drawing.Bitmap 1920, 1080
$draw = [System.Drawing.Graphics]::FromImage($page)
$draw.Clear([System.Drawing.Color]::White)
$litBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb($LitColor[0], $LitColor[1], $LitColor[2]))
$draw.FillRectangle($litBrush, 1200, 112, 600, 68); $draw.FillRectangle($litBrush, 712, 180, 300, 68)
foreach ($word in @(720, 130), @(1300, 130), @(800, 200), @(1300, 200), @(800, 400)) { $draw.FillRectangle([System.Drawing.Brushes]::Black, $word[0], $word[1], 80, 30) }
$page.Save((Join-Path $ResultsDir 'page.png')); $draw.Dispose(); $page.Dispose()
Assert-Equal 'the page has lit words' $true (Save-LitWords (Join-Path $ResultsDir 'page.png') (Join-Path $ResultsDir 'lit.png'))
$litPicture = New-Object System.Drawing.Bitmap (Join-Path $ResultsDir 'lit.png')
Assert-Equal 'only the lit words are kept, on both rows' 'white, black, black, white, white' (@(@(730, 140), @(1310, 140), @(810, 210), @(1310, 210), @(810, 410) | ForEach-Object { if ($litPicture.GetPixel($_[0], $_[1]).R -lt 128) { 'black' } else { 'white' } }) -join ', ')
$litPicture.Dispose()
Assert-Equal 'the letters are compared without case, quotes and the l and I mix-up' 'iittiepigietmein' (ConvertTo-PlainLetters '"Little pig, |et me 1n!"')
function Read-PictureWords([string]$Path) { if ($script:readFails) { throw 'no recognition' }; $script:reads++; return @($script:words)[[math]::Min($script:reads, @($script:words).Count) - 1] }
function Clear-FocusVisual { $script:clears += Get-ReadingState }
function Save-ClientScreenshot($Window, $Path, $Width, $Height) { $script:shotStates += Get-ReadingState; Copy-Item $script:pagePath $Path; return "${Width}x$Height" }
$script:pagePath = Join-Path $script:ActivityDir 'page.png'
Move-Item (Join-Path $ResultsDir 'page.png') $script:pagePath
function Reset-CharacterShot([string[]]$Words, [string]$Chip = '') { Reset-Book -Playing $true -Chip $Chip; $script:words = $Words; $script:reads = 0; $script:readFails = $false; $script:clears = @(); $script:shotStates = @() }
$pip = $CharacterLines[0]; $wolf = $CharacterLines[1]
Reset-CharacterShot '"Yay! Now l can play all day!" said Pip.'
Assert-Equal 'a shot that lights Pip''s line passes on its first try and says what it read' $true ((Save-CharacterShot $pip) -match '^store-07-voice-pip\.png 1920x1080 lights ''.*said Pip\.'' \(try 1\)$' -and $script:PictureFaults.Count -eq 0)
Assert-Equal 'the shot is taken while the book is read, the focus ring cleared while it is paused, and the book is left paused' 'reading stopped stopped' "$($script:shotStates) $($script:clears) $(Get-ReadingState)"
Assert-Equal 'the mark goes back to the first sentence and on to Pip''s' "24 5" "$(@([NativeKeys]::Events | Where-Object { $_ -eq '37 chord' }).Count) $(@([NativeKeys]::Events | Where-Object { $_ -eq '39 chord' }).Count)"
Assert-Equal 'the lit words are kept beside the shot' $true (Test-Path (Join-Path $ResultsDir 'lit-store-07-voice-pip.png'))
Reset-CharacterShot '"Yay! Now I can play all day!" said Pop.'
$null = Save-CharacterShot $pip
Assert-Equal 'Pop''s same words after three tries are one fault naming the shot and what it lights' $true ("$($script:PictureFaults)" -match '^FAIL store-07-voice-pip\.png lights ''.*said Pop\.'', not ' -and $script:PictureFaults.Count -eq 1 -and $script:reads -eq 3)
Reset-CharacterShot 'Knock, knock, knock!', $wolf.Words
Assert-Equal 'a try on the neighbour''s line is taken again and leaves no fault' $true ((Save-CharacterShot $wolf) -match '\(try 2\)$' -and $script:PictureFaults.Count -eq 0)
Reset-CharacterShot $wolf.Words 'ReadingAudioStatus'
$null = Save-CharacterShot $wolf
Assert-Equal 'the no-sound chip is a fault in a character shot too' "FAIL store-08-voice-wolf.png shows the no-sound chip: 'This part has no sound'" "$($script:PictureFaults)"
Reset-CharacterShot $wolf.Words; $script:readFails = $true
$null = Save-CharacterShot $wolf
Assert-Equal 'words that cannot be read are a fault, never a pass' 'FAIL the lit words of store-08-voice-wolf.png could not be read: no recognition' "$($script:PictureFaults)"
Reset-CharacterShot $FeatureLines[0].Words
$null = Save-CharacterShot $FeatureLines[0]
Assert-Equal 'Freddy''s line is reached from any sentence of his book' '100 81' "$(@([NativeKeys]::Events | Where-Object { $_ -eq '37 chord' }).Count) $(@([NativeKeys]::Events | Where-Object { $_ -eq '39 chord' }).Count)"
Reset-CharacterShot $pip.Words
(New-Object System.Drawing.Bitmap 1920, 1080).Save($script:pagePath)
$null = Save-CharacterShot $pip
Assert-Equal 'a shot with nothing lit is a fault' 'FAIL store-07-voice-pip.png has no lit words' "$($script:PictureFaults)"
$voicePack = [regex]::Matches($source, '\$CharacterLines \| ForEach-Object \{ Save-CharacterShot \$_').Count
Assert-Equal 'the full run and the shots-only run both take them' 2 $voicePack
$onlyAt = $source.IndexOf("if (`$Only -eq 'character-shots')")
Assert-Equal 'the shots-only run ends before the first clip' $true ($onlyAt -gt $source.IndexOf('$notes += Install-ShelfAudio $pkg') -and $source.IndexOf("return `$notes -join '; '", $onlyAt) -lt $source.IndexOf("Save-Clip 'shelf' 3"))
Assert-Equal 'the runner passes -CharacterShotsOnly to this check only' $true ($runner -match "if \(\`$check -eq 'dino-store-shots' -and \`$CharacterShotsOnly\) \{ \`$checkArgs \+= 'character-shots' \}" -and $runner -match "if \(\`$CharacterShotsOnly -and \`$Check -ne 'dino-store-shots'\) \{ throw")

# Slice 480 D4: the feature video's parts.
foreach ($name in 'New-KeyPresses', 'New-Clicks', 'Get-PickKeys', 'Save-FeatureClip', 'Save-FeatureParts') {
    $partFn = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name }.GetNewClosure(), $true)
    Assert-Equal "$name exists in the check" $true ($null -ne $partFn)
    if ($partFn) { Invoke-Expression $partFn.Extent.Text }
}
Assert-Equal 'only Freddy is ticked for the recording clip' $true ($source -match "RecordSpeakers = \[ordered\]@\{ Storyteller = \`$false; Freddy = \`$true; Mummy = \`$false; Tummy = \`$false \}")
Assert-Equal 'the recording clip leaves out the shelf and the box on both buttons' $true ($source -match "Save-Clip 'recording' [\d.]+ \`$actions -Cut \{ param\(\`$Frame\) \(Test-ShelfFrame \`$Frame\) -or \(Test-FocusBox \`$Frame \`$readNow\) -or \(Test-FocusBox \`$Frame \`$record 420\) \}")
foreach ($name in 'Save-RecordingClip', 'Save-PlaylistClip') {
    $clipPart = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name }.GetNewClosure(), $true).Extent.Text
    Assert-Equal "$name unlocks the shelf in each take" $true ($clipPart -match 'return Save-FeatureClip \{\s+Unlock-Shelf ')
}
Assert-Equal 'the feature parts get 600 s, dino-store 400, every other check the usual 240' $true ($runner -match "-TimeoutSec \`$\(if \(\`$check -eq 'dino-store-shots' -and \`$FeatureClips\) \{ 600 \} elseif \(\`$check -eq 'dino-store'\) \{ 400 \} else \{ 240 \}\)")
foreach ($name in '$FeatureClipTakes', '$MaxCutFrames') {
    $constant = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -eq $name }.GetNewClosure(), $true)
    Assert-Equal "$name is set in the check" $true ($null -ne $constant)
    if ($constant) { Invoke-Expression $constant.Extent.Text }
}
function Get-KeysAt([hashtable]$Actions) { return (@($Actions.Keys | Sort-Object | ForEach-Object { "$($Actions[$_])" } | Where-Object { $_ -like 'Send-KeyDown*' } | ForEach-Object { $_ -replace 'Send-KeyDown ' }) -join ' ') }
Assert-Equal 'the pick clip goes right to the fourth book, back to the first and opens it' '39 39 39 37 37 37 13' (Get-KeysAt (Get-PickKeys))
Assert-Equal 'the keyboard is put on Freddy before the pick clip' $true ($source.IndexOf('if (-not (Set-MarkOnFreddy))') -gt 0 -and $source.IndexOf('if (-not (Set-MarkOnFreddy))') -lt $source.IndexOf("Save-Clip 'pick'"))
$clicks = New-Clicks @{ 1.6 = @(200, 300) }
$clickSteps = @($clicks.Keys | Sort-Object | ForEach-Object { "$($clicks[$_])".Trim() })
Assert-Equal 'a click brings the pointer first and takes it away after' 'Move-MouseTo 200 300 | click | Move-MouseTo 1916 1076' ((@($clickSteps | ForEach-Object { if ($_ -match 'mouse_event') { 'click' } else { $_ } })) -join ' | ')
$script:PictureFaults = @('an older fault'); $script:ChoppyClips = @(); $script:takes = 0
Assert-Equal 'a clip with a fault is taken again and the good take counts' 'taken (take 2)' (Save-FeatureClip { $script:takes++; if ($script:takes -eq 1) { $script:PictureFaults += 'FAIL first take' }; 'taken' })
Assert-Equal 'the older fault stays, the first take''s goes' 'an older fault' ($script:PictureFaults -join ' | ')
$script:takes = 0
$null = Save-FeatureClip { $script:takes++; $script:ChoppyClips += "FAIL choppy $($script:takes)"; 'taken' }
Assert-Equal 'a clip that stays choppy is one failure after two takes' '2 FAIL choppy 2' "$($script:takes) $($script:ChoppyClips -join ' | ')"
$script:PictureFaults = @(); $script:ChoppyClips = @(); $script:shelves = 0
function Save-PickClip { 'pick taken' }
function Save-FeatureShots($Package) { throw 'no page' }
function Save-RecordingClip { 'recording taken' }
function Save-PlaylistClip { 'playlist taken' }
function Save-WindowScreenshot($Window, $Path) { }
function Reset-ToShelf { $script:shelves++ }
Assert-Equal 'a part that fails does not stop the later ones' 'pick taken, recording taken, playlist taken' (@(Save-FeatureParts 'pkg' 'all') -join ', ')
Assert-Equal 'the failed part is one fault naming it, and the app goes back to the shelf' '1 FAIL part voices: no page' "$($script:shelves) $($script:PictureFaults -join ' | ')"
Assert-Equal 'one part alone' 'playlist taken' (@(Save-FeatureParts 'pkg' 'playlist') -join ', ')
$partNames = [regex]::Match($runner, "\[ValidateSet\(([^)]*)\)\] \[string\] \`$FeatureClips").Groups[1].Value -replace "'" -split ', '
Assert-Equal 'the check takes every part the runner offers' '' (@($partNames | Where-Object { $source -notmatch "\[ValidateSet\([^)]*'feature-$_'" }) -join ', ')
Assert-Equal 'the runner passes -FeatureClips to this check only' $true ($runner -match "if \(\`$check -eq 'dino-store-shots' -and \`$FeatureClips\) \{ \`$checkArgs \+= ""feature-\`$FeatureClips"" \}" -and $runner -match "if \(\`$FeatureClips -and \(\`$Check -ne 'dino-store-shots' -or \`$CharacterShotsOnly\)\) \{ throw")
$featureAt = $source.IndexOf("if (`$Only -like 'feature-*')")
Assert-Equal 'the parts run after the shelf is full and end before the store shots' $true ($featureAt -gt $source.IndexOf('$notes += Install-ShelfAudio $pkg') -and $source.IndexOf("return `$notes -join '; '", $featureAt) -lt $source.IndexOf("Save-Clip 'shelf' 3"))

# Slice 480 item 2e: the sound packs. The runner checks and stages them, the check moves them into audio-packs once the books are on the shelf.
$packsFn = $runnerAst.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Get-ShelfAudioPacks' }, $true)
Assert-Equal 'Get-ShelfAudioPacks exists in the runner' $true ($null -ne $packsFn)
if ($packsFn) { Invoke-Expression $packsFn.Extent.Text }
$bookId = '966400017c494fb5b045786f53852c9e'
function New-PackFolder([string]$Root, [string]$Pack, [bool]$Manifest = $true) {
    $dir = Join-Path (Join-Path $script:ActivityDir $Root) $Pack
    $null = New-Item -ItemType Directory -Force $dir
    if ($Manifest) { Set-Content (Join-Path $dir 'manifest.json') '{}' }
}
New-PackFolder 'good' "$bookId\en-v1"; New-PackFolder 'good' "$bookId\zh-Hans-v12"
Assert-Equal 'the packs of a good folder are found' 'en-v1, zh-Hans-v12' (@(Get-ShelfAudioPacks (Join-Path $script:ActivityDir 'good') | ForEach-Object { $_.Name } | Sort-Object) -join ', ')
New-PackFolder 'state\LocalState' 'x' $false
Assert-Equal 'a folder with no pack is refused' $true ((Test-Throws { Get-ShelfAudioPacks (Join-Path $script:ActivityDir 'state') }) -match 'is not <book id>')
$null = New-Item -ItemType Directory -Force (Join-Path $script:ActivityDir 'empty')
Assert-Equal 'an empty folder is refused' $true ((Test-Throws { Get-ShelfAudioPacks (Join-Path $script:ActivityDir 'empty') }) -match 'no sound pack in it')
New-PackFolder 'store' "$bookId\en"
Assert-Equal 'a pack folder without a version is refused' $true ((Test-Throws { Get-ShelfAudioPacks (Join-Path $script:ActivityDir 'store') }) -match 'is not <book id>\\<language>-v<n>')
New-PackFolder 'bare' "$bookId\en-v1" $false
Assert-Equal 'a pack without a manifest is refused' $true ((Test-Throws { Get-ShelfAudioPacks (Join-Path $script:ActivityDir 'bare') }) -match 'has no manifest\.json')
Assert-Equal 'the runner checks the folder before the package and the VM, and stages it after the install' $true ($runner.IndexOf('$null = Get-ShelfAudioPacks $WithShelfAudio') -gt 0 -and $runner.IndexOf('$null = Get-ShelfAudioPacks $WithShelfAudio') -lt $runner.IndexOf('$msix = Find-Package') -and $runner.LastIndexOf('Copy-ShelfAudioToGuest -Session') -gt $runner.IndexOf('$version = Install-InGuest'))
$appState = Join-Path $script:ActivityDir 'app'
function Get-LocalState($Package) { return $appState }
Assert-Equal 'a run without staged packs fails and names the parameter' $true ((Test-Throws { Install-ShelfAudio 'pkg' }) -match '^FAIL no sound pack was staged.*-WithShelfAudio')
New-PackFolder 'app\shelf-audio' "$bookId\en-v1"; New-PackFolder 'app\shelf-audio' "$bookId\ja-v1"
Assert-Equal 'the staged packs are named in the result' 'sound packs en-v1, ja-v1' (Install-ShelfAudio 'pkg')
Assert-Equal 'the packs are in audio-packs, where the app looks' $true ((Test-Path (Join-Path $appState "audio-packs\$bookId\en-v1\manifest.json")) -and (Test-Path (Join-Path $appState "audio-packs\$bookId\ja-v1\manifest.json")))
Assert-Equal 'they are moved after the books are on the shelf and before a book opens' $true ($source.IndexOf('$notes += Install-ShelfAudio $pkg') -gt $source.IndexOf('$notes += Request-FullShelf $pkg') -and $source.IndexOf('$notes += Install-ShelfAudio $pkg') -lt $source.IndexOf('    Open-FirstBook $pkg' + "`r`n"))

Remove-Item $script:ActivityDir -Recurse -Force -ErrorAction SilentlyContinue
if ($script:failed) { Write-Host "$($script:failed) recording-lock checks failed (PowerShell $($PSVersionTable.PSVersion))."; exit 1 }
Write-Host "All recording-lock checks pass (PowerShell $($PSVersionTable.PSVersion))."
exit 0
