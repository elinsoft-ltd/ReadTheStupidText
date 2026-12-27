# after: dino-launch
# Slice 739 part D (D1, D2, verification points 1, 2 and 3 on Windows): Cancel on the book page while a book downloads, by keyboard and by mouse. Opt-in (not in the default Dino list); written by the builder, run by the device stage.
#   .\Invoke-DesktopTest.ps1 -App dino -Check dino-store-cancel -CopyOut <host folder>
# The VM is offline and the package is a Release build with the test books, so the download is held by the test store: the store-fake request takes "downloads=ok|stall|retrywait" (Testing/StoreFakeRequestPlan.cs) and says it back in its
# outcome line. A package without that word fails here at the first request ("cannot hold a download"), before anything is pressed.
# Asserted: 1 keyboard: with the book held part way a part file lies on the disk; Tab reaches Cancel from the page's Back button, Space presses it, the buy or get button is back, no Try again shows and no part file is left.
# 2 mouse: with the download standing in its retry pauses (about 37 s) a click on Cancel ends it at once; with the store answering again nothing is fetched in the 45 s that follow. 3 the next press brings the book to the shelf.
# Not shown: the audio's Cancel and the purchase wait (their hooks are Debug only; the Android flows store-cancel-audio.yaml and store-cancel-purchase-wait.yaml show them).
# Designed to finish inside 5 minutes; the one long wait is the 45 s that proves no late retry.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$VkTab = 0x09
$VkSpace = 0x20
$MaxTabs = 60
$CancelledSec = 15   # far under the 30 s a held piece takes and the 37 s of retry pauses
$QuietSec = 45       # longer than all the retry pauses together
$ShelfSec = 60
$TraceFileName = 'window-trace.log'
$StoreFakeFileName = 'store-fake.request'   # FullShelfRequest.StoreFakeFileName on the app side
$PartFolderName = 'store-downloads'   # StoreClient.DownloadFolder
$CancelId = 'StoreRowCancelWait'
$ResultsDir = Split-Path $ResultFile
$PackageFolder = $null

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'FAIL Dino Reader has no window' }
    return $w
}

function Wait-VisibleId {
    # An element scrolled off the page has empty bounds in UIA: it gets the keyboard focus, which scrolls it into view, and the wait goes on.
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    return Wait-Until {
        $element = Find-UiaById (Get-DinoWindow) $Id
        if (-not $element) { return $null }
        if (-not $element.Current.BoundingRectangle.IsEmpty) { return $element }
        try { $element.SetFocus() } catch { Write-Verbose "$Id takes no focus" }
        return $null
    } $TimeoutSec $Failure
}

function Wait-GoneId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) $Id) } $TimeoutSec $Failure | Out-Null
}

function Send-Downloads {
    # Sets the pretend store (every test book sold, no subscription) and how its downloads behave; waits for the outcome line stamped after the request.
    param([string] $Mode)
    $state = Join-Path $script:PackageFolder 'LocalState'
    $trace = Join-Path $state $TraceFileName
    $sentAt = (Get-Date).TimeOfDay
    Set-Content -Path (Join-Path $state $StoreFakeFileName) -Value "paid=all state=none price=`$2.99 downloads=$Mode"
    $line = Wait-Until {
        if (-not (Test-Path $trace)) { return $null }
        @(Get-Content $trace) | Where-Object { $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d+) HOOK store-fake (ok|failed)' -and ([TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4].PadRight(3, '0').Substring(0, 3)) -ge $sentAt) } | Select-Object -Last 1
    } 30 'FAIL the store-fake hook wrote no outcome line (is the package a -p:DinoTestBooks=true build?)'
    if ($line -notmatch 'HOOK store-fake ok') { throw "FAIL $line" }
    if ($line -notmatch "downloads=$Mode\b") { throw "FAIL this package cannot hold a download: the store-fake outcome does not say downloads=$Mode ($line)" }
}

function Get-PartFiles {
    # The files of the app's download folder, wherever Windows keeps the package's cache.
    $folders = @(Get-ChildItem $script:PackageFolder -Recurse -Directory -Filter $PartFolderName -ErrorAction SilentlyContinue)
    return @($folders | ForEach-Object { Get-ChildItem $_.FullName -File -Recurse } | ForEach-Object Name)
}

function Open-StoreTab {
    # Unlocks through the gate when the shelf is locked (hold, then the sum's right answer key), then presses the corner's Store row.
    if (-not (Find-UiaVisibleById (Get-DinoWindow) 'LockChip')) {
        Invoke-Uia (Wait-VisibleId 'GalleryLock' 15 'FAIL the lock is not on the shelf')
        $sum = Invoke-GateHold -FindRing { Find-UiaExact (Get-DinoWindow) 'Press and hold for 2 seconds' } -PackageName $PackageName
        Invoke-Uia (Wait-Until { Find-UiaExact (Get-DinoWindow) ([string]$sum) } 10 "FAIL no answer key $sum")
        Wait-VisibleId 'LockChip' 15 'FAIL the right answer did not unlock the shelf' | Out-Null
    }
    Invoke-Uia (Wait-VisibleId 'GalleryStore' 15 'FAIL no Store row on the rail')
}

function Find-FirstCard {
    # The first laid out card of the All books grid only: the home's cards under it have the same id.
    $grid = Find-UiaById (Get-DinoWindow) 'AllBooksGrid'
    if (-not $grid) { return $null }
    return Find-UiaVisibleById $grid 'StoreCard'
}

function Open-UnownedBook {
    # Opens the first book that is not on the shelf from All books; returns its title.
    Invoke-Uia (Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 20 'FAIL the Store tab shows no All books button')
    $before = (Wait-VisibleId 'AllBooksCount' 15 'FAIL no count line').Current.Name
    Invoke-Uia (Wait-VisibleId 'FilterPanelNotOnShelf' 15 'FAIL the panel has no "Not on my shelf" chip')
    Wait-Until { $line = Find-UiaVisibleById (Get-DinoWindow) 'AllBooksCount'; $line -and $line.Current.Name -ne $before } 10 "FAIL the count line stayed '$before' after the Not on my shelf chip" | Out-Null
    Invoke-Uia (Wait-Until { Find-FirstCard } 15 'FAIL All books shows no book that is not on the shelf')
    Wait-VisibleId 'StoreBookBack' 15 'FAIL the book page did not open' | Out-Null
    return (Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreBookTitle' } 10 'FAIL the book page shows no title').Current.Name
}

function Find-MainButton {
    # Buy for a book not bought yet, Get once the pretend store has sold it.
    foreach ($id in 'StoreRowBuy', 'StoreRowGet') {
        $button = Find-UiaVisibleById (Get-DinoWindow) $id
        if ($button) { return $button }
    }
    return $null
}

function Start-Download {
    param([string] $What)
    Invoke-Uia (Wait-Until { Find-MainButton } 15 "FAIL no Buy or Get button before $What")
    return Wait-VisibleId $CancelId 15 "FAIL no Cancel button during $What"
}

function Assert-Cancelled {
    # The page is back where it was: Buy or Get, no Cancel, no Try again, not on the shelf, and nothing of the book on the disk.
    param([string] $What)
    $since = Get-Date
    Wait-Until { Find-MainButton } $CancelledSec "FAIL Buy or Get did not come back after Cancel during $What" | Out-Null
    $took = [math]::Round(((Get-Date) - $since).TotalSeconds, 1)
    Assert-Idle "after Cancel during $What"
    Wait-Until { @(Get-PartFiles).Count -eq 0 } 5 "FAIL a part file is left after Cancel during $What" | Out-Null
    return "$What cancelled in $took s, no part file left"
}

function Assert-Idle {
    param([string] $When)
    foreach ($id in $CancelId, 'StoreRowTryAgain') {
        if (Find-UiaVisibleById (Get-DinoWindow) $id) { throw "FAIL $id shows $When" }
    }
    if (Find-UiaExact (Get-DinoWindow) 'On the shelf') { throw "FAIL the book is on the shelf $When" }
    if (-not (Find-MainButton)) { throw "FAIL no Buy or Get button $When" }
}

function Send-Key {
    param([byte] $Vk)
    [NativeKeys]::keybd_event($Vk, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 100   # fixed-wait: a real key press lasts about 100 ms
    [NativeKeys]::keybd_event($Vk, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 200   # fixed-wait: the key reaches the page
}

function Invoke-CancelByKeyboard {
    # Tab from the page's Back button until Cancel has the focus, then Space. Returns the number of Tab presses.
    [NativeKeys]::SetForegroundWindow([IntPtr](Get-DinoWindow).Current.NativeWindowHandle) | Out-Null
    (Wait-VisibleId 'StoreBookBack' 10 'FAIL no back button on the book page').SetFocus()
    for ($tabs = 1; $tabs -le $MaxTabs; $tabs++) {
        Send-Key $VkTab
        if ($script:AutomationElement::FocusedElement.Current.AutomationId -eq $CancelId) {
            Send-Key $VkSpace
            return $tabs
        }
    }
    throw "FAIL Tab did not reach Cancel in $MaxTabs presses"
}

function Invoke-CancelByMouse {
    $r = (Wait-VisibleId $CancelId 5 'FAIL no Cancel button to click').Current.BoundingRectangle
    $x = [int]($r.X + $r.Width / 2)
    $y = [int]($r.Y + $r.Height / 2)
    Move-MouseTo $x $y
    Click-Screen $x $y
}

function Test-KeyboardCancel {
    Send-Downloads 'stall'
    Start-Download 'the held download' | Out-Null
    # Without this the "no part file left" below could never fail.
    Wait-Until { @(Get-PartFiles).Count -gt 0 } 15 "FAIL no part file lies in $PartFolderName while the download is held, so nothing would show that Cancel removes it" | Out-Null
    $tabs = Invoke-CancelByKeyboard
    return "keyboard: Cancel reached with $tabs Tab presses; $(Assert-Cancelled 'the held download')"
}

function Test-MouseCancel {
    Send-Downloads 'retrywait'
    Start-Download 'the retry pauses' | Out-Null
    Invoke-CancelByMouse
    $note = Assert-Cancelled 'the retry pauses'
    # The store answers again and nobody presses anything: a retry that lived on would bring Cancel, Try again or the shelf line.
    Send-Downloads 'ok'
    $until = (Get-Date).AddSeconds($QuietSec)
    while ((Get-Date) -lt $until) {
        Assert-Idle "though nobody pressed anything after the cancelled retry pauses"
        Start-Sleep -Milliseconds 1000
    }
    return "mouse: $note; nothing fetched in the $QuietSec s after it"
}

function Test-GetAgain {
    param([string] $Title)
    Invoke-Uia (Wait-Until { Find-MainButton } 10 'FAIL no Buy or Get button for the last try')
    Wait-Until { Find-UiaExact (Get-DinoWindow) 'On the shelf' } $ShelfSec "FAIL '$Title' did not reach the shelf after the two cancelled downloads" | Out-Null
    Wait-GoneId $CancelId 10 'FAIL Cancel still shows on the page of a book on the shelf'
    return "'$Title' is on the shelf after the next press"
}

Invoke-Check -ResultFile $ResultFile -Body {
    try {
        Initialize-NativeWindow
        $script:PackageFolder = Join-Path $env:LOCALAPPDATA "Packages\$((Get-InstalledPackage $PackageName).PackageFamilyName)"
        Set-ScreenResolution 1920 1080 | Out-Null
        Send-Downloads 'ok'
        Open-StoreTab
        $title = Open-UnownedBook
        $notes = @(Test-KeyboardCancel)
        $notes += Test-MouseCancel
        $notes += Test-GetAgain $title
        "Cancel during a book download: $($notes -join '; ')"
    } catch {
        # What the window held when a step failed: its picture (store-cancel-failed.png, copied out) and its first names.
        $failure = $_.Exception.Message
        try {
            Save-Screen (Join-Path $ResultsDir 'store-cancel-failed.png') | Out-Null
            $failure += ' | UI: ' + ((Get-VisibleNames (Get-DinoWindow) 60) -join ' / ')
        } catch { $failure += " | no picture or names of the window: $($_.Exception.Message)" }
        throw $failure
    }
}
