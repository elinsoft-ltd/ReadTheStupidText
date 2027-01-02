# after: dino-launch
# Slice 826 part G (Windows): the page after the update ("New: choose how you unlock Dino") for people who already have the app, in English. Written in a cloud session that could not run it: the first run is the PC's.
# The VM has no Windows Hello and the Release test package no hook dispatcher, so the check writes the request files of dino-lock-ways.ps1 (device-unlock.request: the answer a pretend Hello box gives; passcode.request: lock-ways on=... and seed-old-install mode=old|skip)
# and reads the outcome in window-trace.log. dino-onboarding-keys set the page to skip (so the checks before this one never met it); this check lifts it with seed-old-install mode=old and puts skip back at the end.
# Flow: the real hold and sum -> the page covers the shelf (its title, the three cards, the warning's last sentence) -> Esc leaves with nothing saved -> lock, unlock, the page again -> Continue with the Hello box cancelled keeps the page -> Hello matched, a passcode made (1 2 3 4 twice) -> saved, the page is gone
# -> the lock now asks by Windows Hello (the default). Windows has no usage lines in the trace (they are Debug only), so what is checked is on the screen.
# Not built here: the Persian page. Its gate shows Persian digits, which Get-GateAnswerOf does not read; the Persian words are checked by LockWays.fa.resx and lock-update-fa.yaml on the phones.
# Opt-in: Invoke-DesktopTest.ps1 -App dino -Check dino-lock-update -CopyOut <host folder>. Pictures 826g-<screen>-en.png are saved next to the result file, for the comparison with the board UpgradeLock and PassMake.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$TestPasscode = '1234'      # DinoTestCommands.TestPasscode
$HoldRingName = 'Press and hold for 1 second'   # Gate_HoldDescription on the HoldRing
$HoldMs = 3500
$PageTitle = 'New: choose how you unlock Dino'   # LockWays_UpdateTitle
$ContinueId = 'LockWaysUpdateContinue'

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'Dino Reader is not running' }
    return $w
}

function Wait-VisibleId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    return Wait-Until { Find-UiaVisibleById (Get-DinoWindow) $Id } $TimeoutSec $Failure
}

function Wait-NoId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) $Id) } $TimeoutSec $Failure | Out-Null
}

function Focus-DinoWindow {
    $w = Get-DinoWindow
    [NativeKeys]::SetForegroundWindow([IntPtr]$w.Current.NativeWindowHandle) | Out-Null
    try { $w.SetFocus() } catch { }
    Start-Sleep -Milliseconds 400   # fixed-wait: the focus settles
}

function Press-Key {
    param([byte] $Vk)
    [NativeKeys]::keybd_event($Vk, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 120   # fixed-wait: a key press is a down and an up
    [NativeKeys]::keybd_event($Vk, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 200   # fixed-wait: the app takes the key
}

function Get-LocalStatePath {
    $pkg = Get-InstalledPackage $PackageName
    return Join-Path $env:LOCALAPPDATA "Packages\$($pkg.PackageFamilyName)\LocalState"
}

function Get-TraceText {
    $path = Join-Path (Get-LocalStatePath) 'window-trace.log'
    if (-not (Test-Path $path)) { return '' }
    try { return [IO.File]::ReadAllText($path) } catch { return '' }
}

function Get-TraceCount { return @((Get-TraceText).TrimEnd() -split "`r?`n").Count }

function Wait-TraceLine {
    param([string] $Text, [int] $Before, [int] $Seconds = 15)
    Wait-Until {
        @((Get-TraceText) -split "`r?`n") | Select-Object -Skip $Before | Where-Object { $_.Contains($Text) } | Select-Object -First 1
    } $Seconds "FAIL window-trace.log has no new line with '$Text'" | Out-Null
}

function Send-Request {
    param([string] $File, [string] $Text, [string] $Outcome)
    $before = Get-TraceCount
    Set-Content -Path (Join-Path (Get-LocalStatePath) $File) -Value $Text
    Wait-TraceLine $Outcome $before
}

function Set-Lock {
    param([string] $Box, [string] $On, [string] $Default, [string] $Code)
    Send-Request 'device-unlock.request' $Box "HOOK device-unlock ok $Box"
    Send-Request 'passcode.request' "lock-ways on=$On default=$Default code=$Code" 'HOOK lock-ways saved'
}

function Set-Seed {
    param([ValidateSet('old', 'skip')] [string] $Mode)
    Send-Request 'passcode.request' "seed-old-install mode=$Mode" "seed-old-install ok $Mode"
}

function Save-Shot {
    param([string] $Name)
    $r = (Get-DinoWindow).Current.BoundingRectangle
    Move-MouseTo ([int]($r.Right - 12)) ([int]($r.Bottom - 12))
    Start-Sleep -Milliseconds 400   # fixed-wait: a hover fades
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path (Split-Path $script:ResultPath) "826g-$Name-en.png")
}

function Click-Id {
    param([string] $Id, [string] $Failure)
    Invoke-Uia (Wait-VisibleId $Id 10 $Failure)
}

function Open-UpdatePage {
    # From the locked shelf: the lock, the real hold and sum, then the page covers the shelf.
    $button = Wait-VisibleId 'GalleryLock' 15 'FAIL the lock is not on the shelf'
    Invoke-Uia $button
    $gate = $null
    try { $gate = Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 5 'gate not up' } catch { $gate = $null }
    if (-not $gate) {
        Invoke-Uia (Wait-VisibleId 'GalleryLock' 5 'FAIL the lock vanished before the retry')
        Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 15 'FAIL the gate did not open from the lock' | Out-Null
    }
    $answer = [string](Invoke-GateHold -FindRing { Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 5 'FAIL no hold ring' } -PackageName $PackageName -HoldMs $HoldMs)
    Send-GateAnswer $answer
    Wait-VisibleId $ContinueId 20 'FAIL the page after the update did not cover the shelf after the gate' | Out-Null
}

function Test-PageLook {
    if (-not (Wait-Until { Find-UiaExact (Get-DinoWindow) $PageTitle } 10 "FAIL the page has no '$PageTitle' title")) { throw 'FAIL no title' }
    foreach ($id in 'LockWaysSwitch_face', 'LockWaysSwitch_passcode', 'LockWaysSwitch_sum') { Wait-VisibleId $id 5 "FAIL $id is not on the page" | Out-Null }   # a card is a Border, which UI Automation does not see: its switch stands for it
    Save-Shot 'update'
}

function Test-UpdatePage {
    Enter-KidsShelf
    Set-Seed 'old'
    Set-Lock 'cancelled' 'none' 'sum' 'clear'
    Open-UpdatePage
    Test-PageLook
    # Esc leaves with nothing saved; the shelf is still unlocked under it. Locking and unlocking again shows the page again.
    Focus-DinoWindow
    Press-Key 0x1B
    Wait-NoId $ContinueId 10 'FAIL Esc did not leave the page'
    Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 'FAIL the corner is not unlocked after leaving the page' | Out-Null
    Enter-KidsShelf
    Open-UpdatePage
    # Continue with the Hello box cancelled: the page stays (nothing saved).
    Click-Id $ContinueId 'FAIL no Continue on the page'
    Start-Sleep -Seconds 3   # fixed-wait: the pretend Hello box answers Cancelled at once; this is how long a wrong "page gone" would need to show
    Wait-VisibleId $ContinueId 5 'FAIL the page left after the Hello box was cancelled' | Out-Null
    Save-Shot 'update-face-cancelled'
    # The box matches now; Hello on again, then Continue: Make a passcode (1 2 3 4 twice), then it is saved.
    Set-Lock 'matched' 'none' 'sum' 'clear'
    Click-Id 'LockWaysSwitch_face' 'FAIL no Windows Hello switch'
    Click-Id 'LockWaysDefault_face' 'FAIL Windows Hello cannot be made the default again'
    Click-Id $ContinueId 'FAIL no Continue on the page'
    Wait-VisibleId 'PasscodeTitle' 20 'FAIL Make a passcode did not open after Continue' | Out-Null
    Save-Shot 'update-passcode-make'
    foreach ($round in 1..2) { foreach ($d in $TestPasscode.ToCharArray()) { Click-Id "PasscodeKey$d" "FAIL no key $d" } }
    Click-Id 'PasscodeContinue' 'FAIL no Continue on Make a passcode'
    Wait-NoId $ContinueId 20 'FAIL the page stayed after the ways were saved'
    Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 'FAIL the corner is not unlocked after Continue' | Out-Null
    # The lock now opens by the default, Windows Hello; its pretend box waits.
    Enter-KidsShelf
    Send-Request 'device-unlock.request' 'waits' 'HOOK device-unlock ok waits'
    Click-Id 'GalleryLock' 'FAIL the lock is not on the shelf'
    Wait-VisibleId 'GateWayAsk' 15 'FAIL the lock did not open on Windows Hello after Continue saved the ways' | Out-Null
    Click-Id 'GateCardBack' 'FAIL no Back on the gate'
}

$script:ResultPath = $ResultFile
Invoke-Check -ResultFile $ResultFile -Body {
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    Initialize-NativeWindow
    try {
        Test-UpdatePage
        $leaked = Get-TraceText | Select-String -Pattern $TestPasscode
        if ($leaked) { throw 'FAIL a typed number reached window-trace.log' }
        if ($watch.Elapsed.TotalMinutes -gt 10) { throw 'FAIL the check took over 10 minutes' }
    } catch {
        $seen = try { (Get-VisibleNames (Get-DinoWindow)) -join ' / ' } catch { 'not readable' }
        throw "at $([int]$watch.Elapsed.TotalSeconds) s: $($_.Exception.Message) UI: $seen"
    } finally {
        try { Set-Lock 'off' 'none' 'sum' 'clear'; Set-Seed 'skip' } catch { }
    }
    'The page after the update in English (pictures 826g-*.png); Esc left it with nothing saved; Continue saved and the lock then asked by Windows Hello; no number in window-trace.log. The Persian page is not checked on Windows.'
}
