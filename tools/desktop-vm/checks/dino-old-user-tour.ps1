# after: dino-launch
# Slice 701 part F2 (Windows): an install that never ran the new setup (an old-app user: no tour state) gets the same two-stop tour (Slice 778) at its first grown-up unlock. Windows has no push, so there is no notifications page before it:
# the first unlock goes straight to the tour from the Store (T1, the card "Start with a free book"). Opt-in (not in the default Dino list); run it with -Check dino-old-user-tour after dino-launch.
# Flow: tour.request `reset` (dino-onboarding-keys leaves the tour at T1, not done; `reset` sets the never-started state this check needs) -> the lock puts the shelf in kids' mode -> the real grown-up gate (no bypass) -> the Store tab and the layer's T1 title (TourTitle, "Start with a free book"; the card's Border has no automation id on Windows).
# At T1 only the Store's tab key acts (Core TourSteps.TabKeyAllowed): after the title shows, Ctrl+Tab and the Ctrl+digits of the other tabs (DinoKeyMap.ResolveShortcut: 1 Books, 2 Playlists, 4 Settings; 3 is the Store) are pressed, and the T1 title and the Store must still be on screen after each (Slice 750 part Q).
# The end of the tour (the dots button locks) is not reached from here: that is dino-onboarding's. Slice 778: tour.request `step3` to `step5` (a retired step) is finished at the next look, which dino-onboarding does not cover either, so it stays in the slice's Not yet verified list.
# Then tour.request `done` ends the tour, so a later check sees the shelf as before. The Release VM build writes no [Tour] log lines: the check reads the layer's own automation ids.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$HoldRingName = 'Press and hold for 1 second'   # Gate_HoldDescription on the HoldRing
$HoldMs = 3500
$TourFile = 'tour.request'

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'Dino Reader is not running' }
    return $w
}

function Wait-VisibleId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    return Wait-Until { Find-UiaVisibleById (Get-DinoWindow) $Id } $TimeoutSec $Failure
}

function Wait-VisibleName {
    param([string] $Name, [int] $TimeoutSec, [string] $Failure)
    return Wait-Until { Find-UiaExact (Get-DinoWindow) $Name } $TimeoutSec $Failure
}

function Send-TourRequest {
    param([string] $Mode)
    $pkg = Get-InstalledPackage $PackageName
    Set-Content -Path (Join-Path (Join-Path $env:LOCALAPPDATA "Packages\$($pkg.PackageFamilyName)\LocalState") $TourFile) -Value $Mode
}

$NoEffectWaitMs = 1500   # fixed-wait: how long a key that must do nothing is given to show an effect (as dino-onboarding-keys.ps1)
$VkControl = 0x11
$VkTab = 0x09
$StoreIds = @('StoreHome', 'StoreLoading', 'StoreOfflineTitle', 'StoreEmpty')   # what the Store tab shows (dino-keyboard.ps1 Test-CornerKeys)

function Focus-DinoWindow {
    $w = Get-DinoWindow
    [NativeKeys]::SetForegroundWindow([IntPtr]$w.Current.NativeWindowHandle) | Out-Null
    try { $w.SetFocus() } catch { }
    Start-Sleep -Milliseconds 400   # fixed-wait: the focus settles
}

function Test-StoreShown {
    foreach ($id in $StoreIds) { if (Find-UiaVisibleById (Get-DinoWindow) $id) { return $true } }
    return $false
}

function Test-WrongTabKeysIgnored {
    # T1 allows the Store's tab key only: each other tab key must leave the T1 title and the Store as they were.
    param([string[]] $Log)
    $keys = @(@('Ctrl+Tab', $VkTab), @('Ctrl+1 (Books)', 0x31), @('Ctrl+2 (Playlists)', 0x32), @('Ctrl+4 (Settings)', 0x34))
    foreach ($key in $keys) {
        Focus-DinoWindow
        [NativeKeys]::Chord([byte]$VkControl, [byte]$key[1])
        Start-Sleep -Milliseconds $NoEffectWaitMs
        $title = Find-UiaVisibleById (Get-DinoWindow) 'TourTitle'
        if (-not $title -or $title.Current.Name -cne $TourT1Title) { throw "FAIL $($key[0]) at the T1 step changed the tour (the T1 title is gone)" }
        if (-not (Test-StoreShown)) { throw "FAIL $($key[0]) at the T1 step left the Store (a tab key other than the Store's must be ignored)" }
    }
    return "$($keys.Count) wrong tab keys ignored at T1 (" + (($keys | ForEach-Object { $_[0] }) -join ', ') + ')'
}

function Pass-Gate {
    $answer = [string](Invoke-GateHold -FindRing { Wait-VisibleName $HoldRingName 5 'FAIL no hold ring' } -PackageName $PackageName -HoldMs $HoldMs)
    $answerKey = Find-UiaExact (Get-DinoWindow) $answer 'Button'
    if ($answerKey) {
        Invoke-Uia $answerKey
    } else {
        foreach ($ch in $answer.ToCharArray()) {
            Invoke-Uia (Wait-Until { Find-UiaExact (Get-DinoWindow) ([string]$ch) 'Button' } 5 "FAIL no keypad key $ch")
            Start-Sleep -Milliseconds 300   # fixed-wait: one key press at a time on the digit pad
        }
        Invoke-Uia (Wait-Until { Find-UiaExact (Get-DinoWindow) 'OK' 'Button' } 5 'FAIL no OK key')
    }
    return $answer
}

Invoke-Check -ResultFile $ResultFile -Body {
    $log = @()
    try {
        Enter-KidsShelf   # a tap on the lock locks an unlocked shelf (Slice 418)
        Send-TourRequest 'reset'; $log += 'tour reset (an old-app install has no tour state)'
        Start-Sleep -Seconds 2   # fixed-wait: the app polls its request files about once a second
        Invoke-Uia (Wait-VisibleId 'GalleryLock' 15 'FAIL the lock is not on the shelf')
        Wait-VisibleName $HoldRingName 15 'FAIL the gate did not open from the lock' | Out-Null
        $answer = Pass-Gate; $log += "gate passed (answer $answer)"
        try { Wait-TourTitle { Get-DinoWindow } $TourT1Title 60 | Out-Null }
        catch { throw 'FAIL no tour card after the first unlock (an old-app install must get the tour; Windows has no notifications page before it; waited 60 s for the T1 title)' }
        $log += 'the tour card shows at the first unlock (T1 title found)'
        if (Find-UiaVisibleById (Get-DinoWindow) 'NotifyAskPage') { throw 'FAIL the notifications page showed on Windows (it has no push)' }
        if (-not (Test-StoreShown)) { throw 'FAIL the Store is not on screen at T1' }
        $log += Test-WrongTabKeysIgnored $log
    } catch {
        $dump = Get-VisibleNames (Get-DinoWindow)
        throw ('[' + ($log -join ' | ') + '] ' + $_.Exception.Message + ' UI: ' + ($dump -join ' / '))
    } finally {
        Send-TourRequest 'done'   # the tour is over for the checks that follow
    }
    $log -join ' | '
}
