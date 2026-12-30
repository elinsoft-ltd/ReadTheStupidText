# after: dino-launch
# Slice 701 part F2 (Windows): an install that never ran the new setup (an old-app user: no tour state) gets the same two-stop tour (Slice 778) at its first grown-up unlock. Windows has no push, so there is no notifications page before it:
# the first unlock goes straight to the tour from the Store (T1, the card "Start with a free book"). Opt-in (not in the default Dino list); run it with -Check dino-old-user-tour after dino-launch.
# Flow: tour.request `reset` (dino-onboarding-keys leaves the tour at T1, not done; `reset` sets the never-started state this check needs) -> the lock puts the shelf in kids' mode -> the real grown-up gate (no bypass) -> the Store tab and the layer's T1 title (TourTitle, "Start with a free book"; the card's Border has no automation id on Windows).
# Slice 778, the hidden Store: before that flow the tour is set `done`, the Store is opened, its home wheeled down past the Free books row, the Books tab put in front and the shelf locked, so stop 1 prepares while the Store is built but hidden; at T1 the home's first card must stand where it stood at the top.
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

$WheelFlag = 0x0800
$WheelDown = [uint32]4294966936   # -360 as an unsigned number: three notches down (as dino-store.ps1)
$WheelUp = [uint32]360   # three notches up
$WheelHeights = 0.5, 0.25, 0.8   # where over the window the wheel turns: a sideways row under the pointer may keep the wheel for itself
$MaxWheelTurns = 15
$TopTurns = 6   # wheel turns up that bring a home an earlier check left scrolled back to its start

function Send-Wheel {
    param([uint32] $Turn, [double] $Down)
    $r = (Get-DinoWindow).Current.BoundingRectangle
    Move-MouseTo ([int]($r.X + $r.Width / 2)) ([int]($r.Y + $r.Height * $Down))
    Start-Sleep -Milliseconds 100   # fixed-wait: the pointer move settles before the wheel
    [Win32.Mouse]::mouse_event($WheelFlag, 0, 0, $Turn, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 400   # fixed-wait: the page scrolls
}

function Find-AnyStoreCard {
    # Any card with a place on screen: a home left scrolled down has its first StoreCard off screen, with an empty rectangle.
    $root = Get-DinoWindow
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, 'StoreCard')
    return Invoke-UiaSearch -What 'the Store cards' -Search {
        foreach ($card in $root.FindAll($script:TreeScope::Descendants, $cond)) {
            if (-not $card.Current.BoundingRectangle.IsEmpty) { return $card }
        }
        return $null
    }
}

function Set-StoreScrolledBehindBooks {
    # Slice 778: leaves the Store built, its home scrolled down, the Books tab in front and the shelf locked. Returns the Top of the home's first card (the Free books row) at the start of the home.
    Send-TourRequest 'done'   # no tour while the Store is opened and scrolled
    Start-Sleep -Seconds 2   # fixed-wait: the app polls its request files about once a second
    Invoke-Uia (Wait-VisibleId 'GalleryLock' 15 'FAIL the lock is not on the shelf')
    Wait-VisibleName $HoldRingName 15 'FAIL the gate did not open from the lock' | Out-Null
    Pass-Gate | Out-Null
    Invoke-Uia (Wait-VisibleId 'GalleryStore' 15 'FAIL no Store row on the unlocked shelf')
    Wait-Until { Find-AnyStoreCard } 30 'FAIL the Store home shows no book card' | Out-Null
    Focus-DinoWindow
    for ($turn = 0; $turn -lt $TopTurns; $turn++) { Send-Wheel $WheelUp $WheelHeights[$turn % $WheelHeights.Count] }
    $top = (Wait-VisibleId 'StoreCard' 10 'FAIL the Store home shows no book card at its start').Current.BoundingRectangle.Top
    for ($turn = 0; $turn -lt $MaxWheelTurns; $turn++) {
        $card = Find-UiaVisibleById (Get-DinoWindow) 'StoreCard'
        if (-not $card -or $card.Current.BoundingRectangle.Bottom -le $top) { break }
        Send-Wheel $WheelDown $WheelHeights[$turn % $WheelHeights.Count]
    }
    if ($turn -ge $MaxWheelTurns) { throw "FAIL the Store home did not scroll its free books out of view in $MaxWheelTurns wheel turns" }
    Invoke-Uia (Wait-VisibleId 'CornerTabBooks' 10 'FAIL no Books row on the unlocked corner')
    Wait-Until { -not (Test-StoreShown) } 15 'FAIL the Store stayed in front after the Books row' | Out-Null
    Enter-KidsShelf
    return $top
}

Invoke-Check -ResultFile $ResultFile -Body {
    $log = @()
    try {
        Enter-KidsShelf   # a tap on the lock locks an unlocked shelf (Slice 418)
        $homeTop = Set-StoreScrolledBehindBooks; $log += 'the Store left scrolled down behind the Books tab, shelf locked'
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
        # Half a card is the margin: T1 may lay the rail and header out a little differently, and a home still scrolled down has the card a whole height higher (or gone).
        Wait-Until { $card = Find-UiaVisibleById (Get-DinoWindow) 'StoreCard'; $card -and [Math]::Abs($card.Current.BoundingRectangle.Top - $homeTop) -le $card.Current.BoundingRectangle.Height / 2 } 10 'FAIL the Store that was hidden and scrolled down is not back at the top of its home at T1' | Out-Null
        $log += 'PASS hidden Store: left scrolled down behind the Books tab, it came to the front at the top of its home with the T1 card'
        $log += Test-WrongTabKeysIgnored $log
    } catch {
        $dump = Get-VisibleNames (Get-DinoWindow)
        throw ('[' + ($log -join ' | ') + '] ' + $_.Exception.Message + ' UI: ' + ($dump -join ' / '))
    } finally {
        Send-TourRequest 'done'   # the tour is over for the checks that follow
    }
    $log -join ' | '
}
