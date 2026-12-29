<#
.SYNOPSIS
  Self-test for Slice 317 item 4: a `# needs: voice` flow is skipped (before it runs) only when adb's TTS query contains "No services found";
  a flow without the need, or an emulator with an engine or an unknown answer, is never skipped. Pure logic, no device. Run in pwsh and powershell 5.1.
#>
$ErrorActionPreference = 'Stop'
if (-not $env:ANDROID_HOME -and -not $env:ANDROID_SDK_ROOT) { $env:ANDROID_HOME = [IO.Path]::GetTempPath() }
. (Join-Path $PSScriptRoot 'common.ps1')
$script:failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ("$Expected" -ne "$Actual") { $script:failed++; Write-Host "FAIL: $Name expected [$Expected] got [$Actual]" }
}

Assert-Equal 'voice flow, no TTS engine: skipped' $true (Test-NoVoiceSkip @('voice') $true)
Assert-Equal 'voice flow, the emulator HAS a TTS engine: runs' $false (Test-NoVoiceSkip @('voice') $false)
Assert-Equal 'flow without the need: not skipped' $false (Test-NoVoiceSkip @('cellular-only') $true)
Assert-Equal 'no needs at all: not skipped' $false (Test-NoVoiceSkip @() $true)
Assert-Equal 'several needs including voice, no engine: skipped' $true (Test-NoVoiceSkip @('voice', 'screen-cycle') $true)
Assert-Equal 'one helper decides skipped: a result with a typed skip reason' $true (Test-FlowSkipped ([pscustomobject]@{ NotRun = 'SKIP a: x'; SkipReason = 'no voice' }))
Assert-Equal 'Slice 533: a message that starts with SKIP but has no typed reason is not a skip' $false (Test-FlowSkipped ([pscustomobject]@{ NotRun = 'SKIP a: no voice' }))
Assert-Equal 'one helper decides skipped: another not-run reason is not a skip' $false (Test-FlowSkipped ([pscustomobject]@{ NotRun = 'app crashed in x' }))
Assert-Equal 'one helper decides skipped: a pass is not a skip' $false (Test-FlowSkipped ([pscustomobject]@{ NotRun = $null }))
Assert-Equal 'extra adb line before the answer still counts' $true (Test-NoTtsEngine "WARNING: linker something`r`nNo services found`r`n")
Assert-Equal 'unknown (adb timeout or empty output): no skip' $false (Test-NoTtsEngine '')
Assert-Equal 'unknown (adb timeout returns null): no skip' $false (Test-NoTtsEngine $null)
$script:answers = @('No services found', 'No services found')
$script:probeCount = 0
$twice = { $script:probeCount++; $script:answers[[Math]::Min($script:probeCount - 1, $script:answers.Count - 1)] }
Assert-Equal 'two probes both say no engine: confirmed' $true (Test-NoTtsEngineConfirmed $twice 0)
Assert-Equal 'both probes were made' 2 $script:probeCount
$script:answers = @('No services found', 'priority=0 com.google.android.tts/.service.GoogleTTSService'); $script:probeCount = 0
Assert-Equal 'a transient first answer, an engine on the second probe: not confirmed, flows run' $false (Test-NoTtsEngineConfirmed $twice 0)
$script:answers = @('com.google.android.tts/.S'); $script:probeCount = 0
Assert-Equal 'an engine on the first probe: no second probe, not confirmed' $false (Test-NoTtsEngineConfirmed $twice 0)
Assert-Equal 'only one probe was made' 1 $script:probeCount
Assert-Equal 'the summary line says two probes' $true ((Format-NoVoiceProbeLine) -match 'two probes')
Assert-Equal 'adb error text: no skip' $false (Test-NoTtsEngine 'error: device offline')
Assert-Equal 'adb error text with word/word: no skip' $false (Test-NoTtsEngine 'error: and/or closed')
Assert-Equal 'no TTS engine: adb answered "No services found"' $true (Test-NoTtsEngine "No services found`r`n")
Assert-Equal 'TTS engine present: a component line' $false (Test-NoTtsEngine "Services:`n  priority=0 com.google.android.tts/.service.GoogleTTSService")
Assert-Equal 'TTS engine present: bare component' $false (Test-NoTtsEngine 'com.google.android.tts/.service.GoogleTTSService')
$mixed = Format-FlowsSummary 'rtst' @([pscustomobject]@{ Problem = 'x'; NotRun = $null }, [pscustomobject]@{ Problem = 'x'; NotRun = $null }, [pscustomobject]@{ Problem = $null; NotRun = 'SKIP a: no voice'; SkipReason = 'no voice' }) 1.0
Assert-Equal 'failures next to a skip keep the crash label and the real counts' 'rtst: 0 passed, 2 failed, 1 not run (app crashed; 1 skipped, no voice) in 1.0 s.' $mixed
$summary = Format-FlowsSummary 'rtst' @([pscustomobject]@{ Problem = $null; NotRun = 'SKIP sentence-highlight: no voice'; SkipReason = 'no voice' }, [pscustomobject]@{ Problem = $null; NotRun = $null }) 1.0
Assert-Equal 'a skipped flow counts as not run, never passed' 'rtst: 1 passed, 0 failed, 1 not run (skipped, no voice) in 1.0 s.' $summary
Assert-Equal 'the skip line names the flow and says no voice' $true ((Format-NoVoiceSkipLine 'sentence-highlight') -match '^SKIP sentence-highlight: no voice on this emulator')

# Slice 533: a tablet-only skip is labelled "needs tablet", never "no voice", and the probe line follows the typed reason, not the message text.
$tabletSkip = [pscustomobject]@{ Problem = $null; NotRun = 'SKIP high-res: no voice in this wording on purpose'; SkipReason = 'needs tablet' }
$voiceSkip = [pscustomobject]@{ Problem = $null; NotRun = 'SKIP read: needs the tablet'; SkipReason = 'no voice' }
$pass = [pscustomobject]@{ Problem = $null; NotRun = $null }
Assert-Equal 'tablet skip only: summary says needs tablet' 'dino: 1 passed, 0 failed, 1 not run (skipped, needs tablet) in 1.0 s.' (Format-FlowsSummary 'dino' @($pass, $tabletSkip) 1.0)
Assert-Equal 'tablet skip next to a failure: crash label plus needs tablet' 'dino: 0 passed, 1 failed, 1 not run (app crashed; 1 skipped, needs tablet) in 1.0 s.' (Format-FlowsSummary 'dino' @([pscustomobject]@{ Problem = 'x'; NotRun = $null }, $tabletSkip) 1.0)
Assert-Equal 'both reasons: both named' 'dino: 1 passed, 0 failed, 2 not run (skipped, no voice and needs tablet) in 1.0 s.' (Format-FlowsSummary 'dino' @($pass, $voiceSkip, $tabletSkip) 1.0)
Assert-Equal 'probe line: a tablet skip whose text says no voice does not trigger it' $false (Test-AnySkipReason @($pass, $tabletSkip) 'no voice')
Assert-Equal 'probe line: a no-voice skip triggers it even when the text names the tablet' $true (Test-AnySkipReason @($pass, $voiceSkip) 'no voice')
Assert-Equal 'run-flows no longer matches the skip message text for the probe line' $false ((Get-Content (Join-Path $PSScriptRoot 'run-flows.ps1') -Raw) -match [regex]::Escape("-like '*no voice*'"))
$fakeFile = [System.IO.FileInfo]::new((Join-Path $PSScriptRoot 'x-flow.yaml'))
$fnSource = (Get-Content (Join-Path $PSScriptRoot 'run-flows.ps1') -Raw)
foreach ($fn in 'New-NoVoiceSkipResult', 'New-TabletSkipResult') { if ($fnSource -match "(?s)(function $fn\(.*?\r?\n\})") { . ([scriptblock]::Create($Matches[1])) } }
Assert-Equal 'New-TabletSkipResult carries the needs tablet reason' 'needs tablet' (New-TabletSkipResult $fakeFile '1').SkipReason
Assert-Equal 'New-TabletSkipResult is a skip' $true (Test-FlowSkipped (New-TabletSkipResult $fakeFile '1'))
Assert-Equal 'New-NoVoiceSkipResult carries the no voice reason' 'no voice' (New-NoVoiceSkipResult $fakeFile).SkipReason

# Slice 769 A3: the rotation settings a flow's setOrientation changes are put back (pure helpers in common.ps1; the adb calls are in run-flows.ps1).
Assert-Equal 'reading: digits' '1' (ConvertTo-RotationReading "1`r`n")
Assert-Equal 'reading: null means never set' 'null' (ConvertTo-RotationReading "null`n")
Assert-Equal 'reading: an error text is unreadable' '' (ConvertTo-RotationReading 'error: device offline')
Assert-Equal 'reading: empty is unreadable' '' (ConvertTo-RotationReading '')
$before = @{ accelerometer_rotation = '1'; user_rotation = '0' }
Assert-Equal 'nothing changed: no restore command' 0 @(Get-RotationRestoreArguments $before @{ accelerometer_rotation = '1'; user_rotation = '0' }).Count
$flipped = @(Get-RotationRestoreArguments $before @{ accelerometer_rotation = '0'; user_rotation = '1' })
Assert-Equal 'both changed: two commands' 2 $flipped.Count
Assert-Equal 'the fixed rotation is put back first' 'shell settings put system user_rotation 0' ($flipped[0] -join ' ')
Assert-Equal 'auto-rotate is put back second' 'shell settings put system accelerometer_rotation 1' ($flipped[1] -join ' ')
$onlyOne = @(Get-RotationRestoreArguments $before @{ accelerometer_rotation = '1'; user_rotation = '1' })
Assert-Equal 'only the changed key is written' 1 $onlyOne.Count
$unset = @(Get-RotationRestoreArguments @{ accelerometer_rotation = '1'; user_rotation = 'null' } @{ accelerometer_rotation = '1'; user_rotation = '1' })
Assert-Equal 'a key that was never set is deleted' 'shell settings delete system user_rotation' ($unset[0] -join ' ')
Assert-Equal 'a key that could not be read before is never touched' 0 @(Get-RotationRestoreArguments @{ accelerometer_rotation = $null; user_rotation = $null } @{ accelerometer_rotation = '0'; user_rotation = '1' }).Count
Assert-Equal 'a key unreadable after is restored (value unknown now)' 1 @(Get-RotationRestoreArguments @{ accelerometer_rotation = '1'; user_rotation = '0' } @{ accelerometer_rotation = $null; user_rotation = '0' }).Count

# Slice 769 F1: loop over the result EXACTLY as Restore-RotationSettings does (no wrapping of our own): each item is a whole adb argument list, never a word.
function Get-LoopedRestore($Before, $After) {
    $items = @()
    foreach ($command in @(Get-RotationRestoreArguments $Before $After)) { $items += , $command }
    return , $items
}
$loop0 = Get-LoopedRestore $before @{ accelerometer_rotation = '1'; user_rotation = '0' }
Assert-Equal 'loop as the runner: 0 commands, 0 items' 0 $loop0.Count
$loop1 = Get-LoopedRestore $before @{ accelerometer_rotation = '1'; user_rotation = '1' }
Assert-Equal 'loop as the runner: 1 command, 1 item' 1 $loop1.Count
Assert-Equal 'loop as the runner: the one item is a whole argument list' 'shell settings put system user_rotation 0' ($loop1[0] -join ' ')
$loop2 = Get-LoopedRestore $before @{ accelerometer_rotation = '0'; user_rotation = '1' }
Assert-Equal 'loop as the runner: 2 commands, 2 items' 2 $loop2.Count
foreach ($item in $loop2) { Assert-Equal 'loop as the runner: each item starts with shell' 'shell' $item[0] }

if ($script:failed) { Write-Host "$($script:failed) check(s) failed."; exit 1 }
Write-Host 'test-no-voice-skip: all checks passed.'
exit 0
