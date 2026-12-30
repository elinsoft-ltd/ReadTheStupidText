# after: dino-launch
# Slice 648 part F1 (W12): every Windows screen of the store, photographed, and the rail, panel and preview rules asserted. Opt-in (not in the default Dino list); written by the builder, run by the device stage.
#   .\Invoke-DesktopTest.ps1 -App dino -Check dino-store -CopyOut <host folder>
# The guest is set to 1920 x 1080 (Set-ScreenResolution) and the Dino window to a client area 1280 x 720 (the boards' window, with the 210 rail), so the shots are the window and never the desktop.
# Store data: the DINO_TEST_BOOKS package lists the four test books; the store-fake request file (Testing/StoreFakeHook.cs, same pattern as full-shelf.request) makes them all paid at a price and, in its second request, makes the
# account a Dino Plus member, through the same pretend store as the Debug fake-purchases and fake-subscription hooks. No network is used.
# Screens photographed (store-<nn>-<name>.png in the results folder): 01 home, 02 All books with no filter, 03 All books with two filters, 04 the book page, 05 the Dino Plus page, 06 the free preview with its rail,
# 07 the end-of-preview pop-up, 08 the member sheet, 09 All books at 1024 wide. Asserted: the rail's Store row is selected on the home and in the preview; the filter panel (345 wide) is docked with no "Add filter" chip, at 1280 and at 1024;
# two chips pressed change the count line; a book with a free preview shows its button (a card without one is a FAIL, never skipped); Next sentence through the two preview pages shows the end pop-up, which has its two
# buttons and no Buy, Dino Plus or price (Slice 775 C3), and Esc closes it; a press on the rail's Books row closes the preview and shows the Books tab.
# Slice 775 C3, the two exits of the preview's end pop-up, both back to the book page the preview was opened from: "Back to my books" ten times in a row (five from All books, five from the store home), each round on a book page
# with cards in its "If you like this one" row, and the book page's own Back then leaves the store (Slice 720 part A: the pops that killed the app); "For grown-ups" once.
# Dino Plus is opened from the book page (Back returns to it), and Buy on the book page puts the book on the shelf (last, since a bought book has no preview).
# Every round takes the same book: the first round looks for it, and a later page of it that lacks the preview button or the row cards is a FAIL with that page still open, never another book.
# The app must stay the same live process from start to end: a dead or replaced one is a FAIL that says "the app died" and names the step and the round.
# Designed to finish inside 10 minutes (each wait is 10 to 45 s, no fixed sleeps over 1 s).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"
$script:UiaRetryGuard = { Assert-AppAlive }   # Slice 780: a failed search on a dead app names the death at once, with no retries

$FullWidth = 1920
$FullHeight = 1080
$WindowWidth = 1280
$WindowHeight = 720
$NarrowWidth = 1024
$PanelWidth = 345
$Tolerance = 14
$MaxCards = 6
$MaxNext = 40
$VkEscape = 0x1B
$TraceFileName = 'window-trace.log'
$StoreFakeFileName = 'store-fake.request'   # FullShelfRequest.StoreFakeFileName on the app side
$ResultsDir = Split-Path $ResultFile
$BackRounds = 10
$LikeTitle = 'If you like this one'   # BookPage_IfYouLike
$BuyTimeoutSec = 45
$MaxWheelTurns = 15
$WheelFlag = 0x0800
$WheelDown = [uint32]4294966936   # -360 as an unsigned number: three notches down
$WheelUp = [uint32]360   # three notches up
$WheelHeights = 0.5, 0.25, 0.8   # where over the window the wheel turns, as a part of its height
$DyingSec = 15  # Windows writes the crash dump before a dead app's process ends
$WindowLookSec = 5  # Slice 780: one empty UI Automation look at a live app is not a lost window
$script:EmptyWindowLooks = 0   # first looks that found no window, told in the pass message
$script:App = $null   # the process every step must still find alive
$script:StoreStep = 'opening the store'

function Restart-Dino {
    # Slice 750 S1: the Store loads its books once per process, and an earlier check already opened it, so a sale sent to that process never reaches the cards.
    Get-Process -Name DinoReader.App -ErrorAction SilentlyContinue | Stop-Process -Force
    Wait-Until { -not (Get-Process -Name DinoReader.App -ErrorAction SilentlyContinue) } 15 'FAIL the old Dino Reader process did not end' | Out-Null
    Start-PackagedApp (Get-InstalledPackage $PackageName)
    Wait-Until {
        try { $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1; $w -and (Find-UiaVisibleById $w 'GalleryTitle') -and (Find-UiaVisibleById $w 'StoryTile') } catch { $false }   # the tree can throw while it is drawn
    } 30 'FAIL the shelf did not show after the restart' | Out-Null
}

function Start-AppWatch {
    # Remembers the process that owns the Dino window; every later look at the window goes through Assert-AppAlive.
    $window = Wait-Until { Get-AppWindows 'DinoReader.App' | Select-Object -First 1 } $WindowLookSec 'Dino Reader is not running, or has no window'
    $script:App = Get-Process -Id $window.Current.ProcessId
    $script:App.Handle | Out-Null   # held open, so HasExited stays true for this process even when its id is given out again
    return "process $($script:App.Id)"
}

function Assert-AppAlive {
    if (-not $script:App -or -not $script:App.HasExited) { return }
    $others = @(Get-Process -Name DinoReader.App -ErrorAction SilentlyContinue | ForEach-Object Id | Where-Object { $_ -ne $script:App.Id })   # a dead app can stay listed while Windows finishes with it
    $now = if ($others.Count -gt 0) { "replaced by process $($others -join ', ')" } else { 'no other process took its place' }
    throw "FAIL the app died: process $($script:App.Id) ended during $script:StoreStep ($now)"
}

function Get-FailureWithAppState {
    # The failure text, led by "the app died" when the app is dead or dies within the time Windows needs to write its crash dump (until then a crashed app only stops answering).
    param([string] $Message)
    if (-not $script:App -or $Message -match 'the app died') { return $Message }
    $deadline = (Get-Date).AddSeconds($DyingSec)
    while (-not $script:App.HasExited -and (Get-Date) -lt $deadline) {
        $script:App.Refresh()
        if ($script:App.MainWindowHandle -ne [IntPtr]::Zero -and $script:App.Responding) { break }   # without a window, Responding is always true
        Start-Sleep -Milliseconds 500
    }
    try { Assert-AppAlive } catch { return "$($_.Exception.Message) | $Message" }
    return "$Message | during $script:StoreStep"
}

function Find-DinoWindow {
    # One look for the watched app's window; a dead app is named at once, also when it dies during the look.
    Assert-AppAlive
    $w = Get-AppWindows 'DinoReader.App' | Where-Object { -not $script:App -or $_.Current.ProcessId -eq $script:App.Id } | Select-Object -First 1
    if (-not $w) { Assert-AppAlive }
    return $w
}

function Get-DinoWindow {
    # Slice 780: an empty first look is counted and looked at again for up to $WindowLookSec before the check fails.
    $w = Find-DinoWindow
    if ($w) { return $w }
    $script:EmptyWindowLooks++
    return Wait-Until { Find-DinoWindow } $WindowLookSec 'Dino Reader is running but has no window'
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

# A page's or sheet's own id sits on a MAUI Grid, which has no UI Automation element on Windows: each is told by a button of its own that nothing else has.
$BookPageMark = 'StoreBookBack'
$PlusPageMark = 'StorePlusBack'
$PreviewEndMark = 'PreviewEndBackToBooks'
$MemberSheetMark = 'StoreMemberClose'
# What the end pop-up must never carry (Slice 775 C3): the old sheet's and the book page's selling buttons, and any name that says Buy, Dino Plus or a price (Get-VisibleNames gives "Type:Name").
$SellingIds = 'PreviewEndBuy', 'PreviewEndPlus', 'StoreRowBuy', 'StoreBookPlus'
$SellingName = '^[^:]+:Buy\b|Dino Plus|[$\u00a3\u20ac]\s?\d'   # escapes: Windows PowerShell reads this BOM-less file as ANSI
$MaxNames = 500

function Find-Preview {
    # The free preview's page: the only one with a "Next sentence" button.
    return Find-UiaByName -Root (Get-DinoWindow) -Name 'Next sentence'
}

function Wait-StoreHome {
    # The "All books" button closes the store home, below the fold of a 720 high window: it only has to be there, scrolled or not (the home is not scrolled, so its picture shows the top).
    param([string] $Failure)
    return Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 20 $Failure
}

function Wait-GoneId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) $Id) } $TimeoutSec $Failure | Out-Null
}

function Find-AllById {
    param($Root, [string] $Id)
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, $Id)
    return @(Invoke-UiaSearch -What "all of element $Id" { $Root.FindAll($script:TreeScope::Descendants, $cond) | Where-Object { -not $_.Current.BoundingRectangle.IsEmpty } })
}

function Send-Escape {
    [NativeKeys]::SetForegroundWindow([IntPtr](Get-DinoWindow).Current.NativeWindowHandle) | Out-Null
    [NativeKeys]::keybd_event($VkEscape, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 120   # fixed-wait: a real key press lasts about 100 ms
    [NativeKeys]::keybd_event($VkEscape, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 300   # fixed-wait: the key reaches the page
}

function Set-ClientSize {
    # The client area of the Dino window at $Width x $Height (Windows adds the frame); throws when it is not reached.
    param([int] $Width, [int] $Height)
    Initialize-NativeWindow
    $handle = [IntPtr](Get-DinoWindow).Current.NativeWindowHandle
    [NativeWindow]::Restore($handle)
    $now = [NativeWindow]::SizeClient($handle, 0, 0, $Width, $Height)
    if ($now[2] -ne $Width -or $now[3] -ne $Height) { throw "FAIL the window client area is $($now[2])x$($now[3]), not ${Width}x${Height}" }
    return "$($now[2])x$($now[3])"
}

function Save-StoreShot {
    # The client area as a PNG (store-<nn>-<name>.png); returns the file name.
    param([string] $Name, [int] $Width, [int] $Height)
    $file = "store-$Name.png"
    Save-ClientScreenshot -Window (Get-DinoWindow) -Path (Join-Path $ResultsDir $file) -Width $Width -Height $Height | Out-Null
    return $file
}

function Send-StoreFake {
    # Writes the store-fake request and waits for its outcome line in window-trace.log (only lines stamped after the request count).
    param([string] $Text)
    $package = Get-InstalledPackage $PackageName
    $state = Join-Path $env:LOCALAPPDATA "Packages\$($package.PackageFamilyName)\LocalState"
    $trace = Join-Path $state $TraceFileName
    $sentAt = (Get-Date).TimeOfDay
    Set-Content -Path (Join-Path $state $StoreFakeFileName) -Value $Text
    $line = Wait-Until {
        if (-not (Test-Path $trace)) { return $null }
        @(Get-Content $trace) | Where-Object { $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d+) HOOK store-fake (ok|failed)' -and ([TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4].PadRight(3, '0').Substring(0, 3)) -ge $sentAt) } | Select-Object -Last 1
    } 30 'FAIL the store-fake hook wrote no outcome line (is the package a -p:DinoTestBooks=true build?)'
    if ($line -notmatch 'HOOK store-fake ok') { throw "FAIL $line" }
    return ($line -replace '^.*(HOOK store-fake)', '$1')
}

function Open-StoreTab {
    # Unlocks through the gate when the shelf is locked (hold, then the sum's right answer key), then presses the corner's Store row.
    if (-not (Test-WaitMet { Test-UnlockedCornerShown (Get-DinoWindow) } 3)) {   # Slice 750 P1: the Windows Store hides the lock chip, so the corner's lock row is what says unlocked; looked for over 3 s, since Ctrl+L on an unlocked shelf would lock it
        [NativeKeys]::SetForegroundWindow([IntPtr](Get-DinoWindow).Current.NativeWindowHandle) | Out-Null
        [NativeKeys]::Chord([byte[]](0x11, 0x4C))   # Ctrl+L, not the lock row: a restarted shelf can lack that row (Slice 763)
        Wait-Until { Find-UiaExact (Get-DinoWindow) 'Press and hold for 1 second' } 10 'FAIL Ctrl+L did not open the gate' | Out-Null
        $sum = Invoke-GateHold -FindRing { Find-UiaExact (Get-DinoWindow) 'Press and hold for 1 second' } -PackageName $PackageName
        Invoke-Uia (Wait-Until { Find-UiaExact (Get-DinoWindow) ([string]$sum) } 10 "FAIL no answer key $sum")
        Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 'FAIL the right answer did not unlock the shelf' | Out-Null
    }
    Invoke-Uia (Wait-VisibleId 'GalleryStore' 15 'FAIL no Store row on the rail')
    Wait-StoreHome 'FAIL the Store tab shows no All books button' | Out-Null
}

function Assert-RowSelected {
    # A rail row's accessible name says "selected" for the current tab (CornerTabs). The page can be redrawn under one look: the row is looked for, in a window fetched anew, until it is there and reads as expected.
    param([string] $Id, [bool] $Expected, [string] $What, [int] $TimeoutSec = 10)
    $script:RowName = $null   # $null: no row at the last look
    if (Test-WaitMet { $row = Find-UiaById (Get-DinoWindow) $Id; $script:RowName = if ($row) { "$($row.Current.Name)" } else { $null }; $script:RowName -and (($script:RowName -match 'selected') -eq $Expected) } $TimeoutSec) { return }
    $lastError = if ($script:LastWaitError) { "; the last read failed: $script:LastWaitError" } else { '' }
    if ($null -eq $script:RowName) { throw "FAIL $What : no rail row $Id (waited $TimeoutSec s)$lastError" }
    throw "FAIL $What : row $Id name '$script:RowName', selected expected $Expected (waited $TimeoutSec s)$lastError"
}

# The panel offers only chips that at least one of the listed books has: with every test book paid there is no Free and no New chip, so the two highlights the test books do have are pressed.
$FirstChip = 'FilterPanelKidsFavourite'
$SecondChip = 'FilterPanelPopular'
$PanelInset = 23   # the panel's own line (1) and padding (22), left of its first chip

function Assert-FilterPanel {
    param([int] $Width)
    $chip = Wait-Until { (Wait-VisibleId $FirstChip 15 "FAIL no filter panel in All books at $Width wide").Current.BoundingRectangle } 15 "FAIL the first chip of the filter panel has no bounds at $Width wide"
    $client = [NativeWindow]::Client([IntPtr](Get-DinoWindow).Current.NativeWindowHandle)   # x, y, width, height on the screen
    $w = $client[0] + $client[2] - $chip.Left + $PanelInset
    if ([math]::Abs($w - $PanelWidth) -gt $Tolerance) { throw "FAIL the filter panel is $([int]$w) wide, not $PanelWidth at $Width wide" }
    if (Find-UiaVisibleById (Get-DinoWindow) 'AllBooksAddFilter') { throw 'FAIL the "Add filter" chip shows beside the docked panel' }
    return "panel $([int]$w) at $Width"
}

function Find-GridCards {
    # The cards of the All books grid only: the home's cards under it have the same id.
    $grid = Find-UiaById (Get-DinoWindow) 'AllBooksGrid'
    if (-not $grid) { return @() }
    return @(Find-AllById $grid 'StoreCard')
}

function Test-TransientUiaError {
    # A UI Automation read that failed because the page was being drawn: the element went away (ElementNotAvailableException) or the call failed in COM. Looks through the wrappers PowerShell adds.
    param($Exception)
    for ($e = $Exception; $e; $e = $e.InnerException) {
        if ($e -is [System.Windows.Automation.ElementNotAvailableException] -or $e -is [System.Runtime.InteropServices.COMException]) { return $true }
    }
    return $false
}

function Test-WaitMet {
    # Waits for the condition: $false only when the wait itself times out, "the app died" when the app is gone. A one-off ElementNotAvailableException or COMException while the page is drawn is polled again;
    # when the time runs out the last one is in $script:LastWaitError (empty when the last poll had none). Any other error is thrown on.
    param([scriptblock] $Condition, [int] $TimeoutSec)
    $script:LastWaitError = ''
    $deadline = (Get-Date).AddSeconds($TimeoutSec)
    while ((Get-Date) -lt $deadline) {
        try {
            if (& $Condition) { return $true }
            $script:LastWaitError = ''
        } catch {
            Assert-AppAlive
            if (-not (Test-TransientUiaError $_.Exception)) { throw }
            $script:LastWaitError = $_.Exception.Message
        }
        Start-Sleep -Milliseconds 500
    }
    Assert-AppAlive
    return $false
}

function Get-CountLineBooks {
    # The number of books the All books count line names ("4 books, Not on my shelf").
    param([string] $Line)
    return [int]($Line -replace '^\D*(\d+).*$', '$1')
}

function Wait-GridCards {
    # The grid draws the number of books its count line says (both test-book filters fit one row).
    param([int] $Expected)
    $script:GridSeen = 'none read'
    if (-not (Test-WaitMet { $script:GridSeen = @(Find-GridCards).Count; $script:GridSeen -eq $Expected } 10)) {
        $lastError = if ($script:LastWaitError) { "; the last read failed: $script:LastWaitError" } else { '' }
        throw "FAIL the grid last showed $script:GridSeen cards, its count line names $Expected books (waited 10 s)$lastError"
    }
    Start-Sleep -Milliseconds 600   # fixed-wait: the cards' fade-in ends
    return "$Expected cards drawn"
}

function Read-CountLine {
    # The All books count line's words. A line redrawn between the find and the read gives none: looked at again, never taken as a line.
    return Wait-Until { (Wait-VisibleId 'AllBooksCount' 15 'FAIL no count line').Current.Name } 15 'FAIL the count line has no words'
}

function Test-AllBooks {
    # Home -> All books with no filter, then two chips in the panel change the count line; clears and goes back.
    $notes = @()
    Invoke-Uia (Wait-StoreHome 'FAIL no All books button')
    Wait-VisibleId 'AllBooksBack' 15 'FAIL All books did not open' | Out-Null
    $notes += Save-StoreShot '02-all-books' $WindowWidth $WindowHeight
    $notes += Assert-FilterPanel $WindowWidth
    $before = Read-CountLine
    Invoke-Uia (Wait-VisibleId $FirstChip 10 'FAIL no first highlight chip in the panel')
    Wait-Until { $line = Find-UiaVisibleById (Get-DinoWindow) 'AllBooksCount'; $line -and $line.Current.Name -and $line.Current.Name -ne $before } 10 "FAIL the count line stayed '$before' after the first chip" | Out-Null
    Invoke-Uia (Wait-VisibleId $SecondChip 10 'FAIL no second highlight chip in the panel')
    $after = Wait-Until { $line = Find-UiaVisibleById (Get-DinoWindow) 'AllBooksCount'; if ($line) { $words = $line.Current.Name; if ($words -match ',') { $words } } } 10 'FAIL the count line names no two filters'
    $notes += "count '$before' -> '$after' with two chips"
    $notes += Wait-GridCards (Get-CountLineBooks $after)
    $notes += Save-StoreShot '03-all-books-two-filters' $WindowWidth $WindowHeight
    Invoke-Uia (Wait-VisibleId 'FilterPanelClearAll' 10 'FAIL no Clear all in the panel with filters on')
    Invoke-Uia (Wait-VisibleId 'AllBooksBack' 10 'FAIL no back button in All books')
    Wait-GoneId 'AllBooksBack' 15 'FAIL All books did not close'
    return $notes
}

function Test-NarrowAllBooks {
    $notes = @("window $(Set-ClientSize $NarrowWidth $WindowHeight)")
    Invoke-Uia (Wait-StoreHome 'FAIL no All books button at 1024 wide')
    Wait-VisibleId 'AllBooksBack' 15 'FAIL All books did not open at 1024 wide' | Out-Null
    $notes += Save-StoreShot '09-all-books-1024' $NarrowWidth $WindowHeight
    $notes += Assert-FilterPanel $NarrowWidth
    Invoke-Uia (Wait-VisibleId 'AllBooksBack' 10 'FAIL no back button in All books at 1024 wide')
    Wait-GoneId 'AllBooksBack' 15 'FAIL All books did not close at 1024 wide'
    $notes += "window $(Set-ClientSize $WindowWidth $WindowHeight)"
    Wait-StoreHome 'FAIL the store lost its page on a resize' | Out-Null   # resizing never rebuilds the open page
    return $notes
}

function Open-BookWithPreview {
    # The home's own books are on the shelf already (no preview, no buy button), so this goes through All books with "Not on my shelf" on, and opens the cards in turn until one shows its free preview button;
    # no card with one is a FAIL (the test package's paid books all list a preview). The book page stays open over All books; leaving the Store tab closes both.
    Show-AllBooksNotOnShelf
    for ($i = 0; $i -lt $MaxCards; $i++) {
        $cards = @(Read-GridCards)
        if ($i -ge $cards.Count) { break }
        Open-GridCard $cards[$i]
        if (Test-WaitMet { Find-UiaVisibleById (Get-DinoWindow) 'StoreBookPreview' } 3) { return "book card $($i + 1) has the free preview button" }
        Invoke-Uia (Wait-VisibleId 'StoreBookBack' 10 'FAIL no back button on the book page')
        Wait-GoneId $BookPageMark 15 'FAIL the store did not come back from the book page'
    }
    throw "FAIL none of the first $MaxCards cards shows a free preview button (StoreBookPreview): the paid test books must list a preview"
}

function Test-PlusPage {
    Invoke-Uia (Wait-VisibleId 'StoreBookPlus' 10 'FAIL the paid book page has no Dino Plus button')
    Wait-VisibleId $PlusPageMark 15 'FAIL the Dino Plus page did not open' | Out-Null
    Wait-VisibleId 'StorePlusYearly' 15 'FAIL the Dino Plus page shows no yearly plan (the pretend store has plans)' | Out-Null
    $shot = Save-StoreShot '05-dino-plus' $WindowWidth $WindowHeight
    Invoke-Uia (Wait-VisibleId 'StorePlusBack' 10 'FAIL no back button on the Dino Plus page')
    Wait-VisibleId $BookPageMark 15 'FAIL the book page did not come back from the Dino Plus page' | Out-Null
    return $shot
}

function Show-PreviewButton {
    # Turns the wheel up over the open book page, at least once, until its preview button is in view: focus alone does not scroll it back. At the top the turn moves nothing, but it still counts as the grown-up's touch,
    # so every preview starts with the full two minutes of the lock.
    for ($turn = 0; $turn -lt $MaxWheelTurns; $turn++) {
        Send-Wheel $WheelUp $WheelHeights[$turn % $WheelHeights.Count]
        $button = Find-UiaById (Get-DinoWindow) 'StoreBookPreview'
        if ($button -and (Test-CardInView $button)) { return }
    }
    throw "FAIL no preview button in view on the book page after $MaxWheelTurns wheel turns up"
}

function Open-Preview {
    Show-PreviewButton
    Invoke-Uia (Wait-VisibleId 'StoreBookPreview' 10 'FAIL no preview button on the book page')
    Wait-Until { Find-Preview } 30 'FAIL the free preview did not open' | Out-Null
}

function Step-ToPreviewEnd {
    # Presses Next sentence until the end pop-up shows; returns the number of presses.
    $presses = 0
    while (-not (Find-UiaVisibleById (Get-DinoWindow) $PreviewEndMark)) {
        if ($presses -ge $MaxNext) { throw "FAIL no end pop-up after $MaxNext presses of Next sentence" }
        $next = Find-UiaByName -Root (Get-DinoWindow) -Name 'Next sentence'
        if ($next -and $next.Current.IsEnabled) { Invoke-Uia $next }
        $presses++
        Start-Sleep -Milliseconds 400   # fixed-wait: the page turns
    }
    return $presses
}

function Assert-EndSheetSellsNothing {
    # The open end pop-up offers its two ways on and nothing to buy: no Buy, Dino Plus or price control anywhere in the window.
    Wait-VisibleId 'PreviewEndForGrownUps' 10 'FAIL the end pop-up has no "For grown-ups" button' | Out-Null
    foreach ($id in $SellingIds) {
        if (Find-UiaVisibleById (Get-DinoWindow) $id) { throw "FAIL the end pop-up shows the selling button $id" }
    }
    $selling = @(Get-VisibleNames (Get-DinoWindow) $MaxNames | Where-Object { $_ -match $SellingName })
    if ($selling.Count -gt 0) { throw "FAIL the end pop-up shows Buy, Dino Plus or a price: $($selling -join ' / ')" }
}

function Test-Preview {
    $notes = @()
    Open-Preview
    Wait-VisibleId 'GalleryStore' 10 'FAIL the free preview shows no rail' | Out-Null
    Assert-RowSelected 'GalleryStore' $true 'the preview rail'
    $notes += Save-StoreShot '06-preview' $WindowWidth $WindowHeight
    $presses = Step-ToPreviewEnd
    $notes += Save-StoreShot '07-preview-end' $WindowWidth $WindowHeight
    Assert-EndSheetSellsNothing
    Send-Escape
    Wait-GoneId $PreviewEndMark 10 'FAIL Esc did not close the end pop-up'
    Wait-Until { Find-Preview } 5 'FAIL Esc on the end pop-up left the preview' | Out-Null
    $notes += "end pop-up after $presses presses sells nothing, Esc closed it"
    return $notes
}

function Test-BooksRow {
    # A press on the preview rail's Books row closes the preview and shows the Books tab.
    Invoke-Uia (Wait-VisibleId 'CornerTabBooks' 10 'FAIL the preview rail has no Books row')
    Wait-Until { -not (Find-Preview) } 20 'FAIL the preview did not close after a press on the Books row' | Out-Null
    Wait-Until { $row = Find-UiaVisibleById (Get-DinoWindow) 'CornerTabBooks'; $row -and $row.Current.Name -match 'selected' } 15 'FAIL the Books tab is not selected after the Books row press' | Out-Null
    return 'Books row closed the preview and showed the Books tab'
}

function Invoke-EndExit {
    # Walks the open book page's preview to its end sheet and leaves by one of the sheet's buttons; the reading page must be gone and the app the same live process. Returns the presses of Next sentence.
    param([string] $ButtonId)
    Open-Preview
    $presses = Step-ToPreviewEnd
    Invoke-Uia (Wait-VisibleId $ButtonId 10 "FAIL the end pop-up has no $ButtonId button")
    Wait-Until { -not (Find-Preview) } 20 "FAIL the preview did not close after a press on $ButtonId" | Out-Null
    Assert-AppAlive
    return $presses
}

function Test-GrownUpsExit {
    # "For grown-ups" on the end sheet of a preview opened from the book page lands on that same book page (Slice 775 C3): nothing locks, and no Dino Plus page opens over it.
    $title = Get-BookTitle
    $presses = Invoke-EndExit 'PreviewEndForGrownUps'
    Wait-VisibleId $BookPageMark 15 'FAIL the book page did not come back after "For grown-ups"' | Out-Null
    Wait-VisibleId 'StoreBookPreview' 10 'FAIL the book page has no preview button after "For grown-ups"' | Out-Null
    if ((Get-BookTitle) -ne $title) { throw "FAIL after ""For grown-ups"" the open book page is '$(Get-BookTitle)', not '$title'" }
    if (Find-UiaVisibleById (Get-DinoWindow) $PlusPageMark) { throw 'FAIL "For grown-ups" opened the Dino Plus page' }
    return "For grown-ups after $presses presses returned to the page of '$title'"
}

function Test-Buy {
    # Buy on the book page: the pretend store sells the book and it lands on the shelf, so its Buy and preview buttons go. The book has no preview any more, so this
    # comes after every step that needs one. It starts and ends on the Books tab (leaving the Store tab closes the open pages).
    Open-StoreTab
    Open-BookWithPreview | Out-Null
    $title = Get-BookTitle
    Invoke-Uia (Wait-VisibleId 'StoreRowBuy' 10 "FAIL the page of '$title' has no Buy button")
    Wait-Until { Find-UiaExact (Get-DinoWindow) 'On the shelf' } $BuyTimeoutSec "FAIL '$title' is not on the shelf after Buy on its page" | Out-Null
    foreach ($id in 'StoreRowBuy', 'StoreBookPreview') { Wait-GoneId $id 10 "FAIL $id still shows on the page of the bought book '$title'" }
    if ((Get-BookTitle) -ne $title) { throw "FAIL after Buy the open book page is '$(Get-BookTitle)', not '$title'" }
    Invoke-Uia (Wait-VisibleId 'CornerTabBooks' 10 'FAIL no Books row on the rail after Buy')
    Wait-Until { $row = Find-UiaVisibleById (Get-DinoWindow) 'CornerTabBooks'; $row -and $row.Current.Name -match 'selected' } 15 'FAIL the Books tab is not selected after Buy' | Out-Null
    return "Buy on the book page put '$title' on the shelf"
}

function Get-BookTitle {
    # The title is in the tree only while the book page is open; it may be scrolled off the top.
    return Wait-Until { $title = Find-UiaById (Get-DinoWindow) 'StoreBookTitle'; if ($title) { $title.Current.Name } } 10 'FAIL the book page shows no title'
}

function Find-LikeCards {
    # The cards of the open book page's "If you like this one" row, scrolled into view or not. Every page under the book page draws the same card id, but comes before it in the tree: only cards after the row's
    # title count. The title is hidden with an empty row. (The "More by the same author" row is always empty here: the test books name no author.)
    # Find-UiaExact cannot do this: it returns one element and no tree order, and the order of the title against the cards is the whole test, so one FindAll (a single call, in tree order) takes both ids' elements.
    $byCard = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, 'StoreCard')
    $byTitle = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::NameProperty, $LikeTitle)
    $either = New-Object System.Windows.Automation.OrCondition($byCard, $byTitle)
    $window = Get-DinoWindow
    return @(Invoke-UiaSearch -What 'the "If you like this one" cards' {
        $inRow = $false
        foreach ($element in $window.FindAll($script:TreeScope::Descendants, $either)) {
            if ($element.Current.AutomationId -eq 'StoreCard') { if ($inRow) { $element } } else { $inRow = $true }
        }
    })
}

function Find-HomeCards {
    # Every card in the window, scrolled into view or not: the home's own ones while no page is open over it.
    $byCard = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, 'StoreCard')
    $window = Get-DinoWindow
    return @(Invoke-UiaSearch -What 'the store cards' { $window.FindAll($script:TreeScope::Descendants, $byCard) })
}

function Select-CardOf {
    # The card of one book: a card's name is its title, alone or followed by ", " and its price or state.
    param($Cards, [string] $Book)
    return @($Cards) | Where-Object { $_ -and ($_.Current.Name -eq $Book -or "$($_.Current.Name)".StartsWith("$Book, ")) } | Select-Object -First 1   # an empty row arrives as $null; a card redrawn under the look has no name
}

function Send-Wheel {
    # A real wheel turn ($WheelUp or $WheelDown) over the window, $Down of its height from the top: scrolls the page under it and counts as the grown-up's touch (a press made through UI Automation does not).
    param([uint32] $Turn, [double] $Down)
    $r = (Get-DinoWindow).Current.BoundingRectangle
    Move-MouseTo ([int]($r.X + $r.Width / 2)) ([int]($r.Y + $r.Height * $Down))
    Start-Sleep -Milliseconds 100   # fixed-wait: the pointer move settles before the wheel
    [Win32.Mouse]::mouse_event($WheelFlag, 0, 0, $Turn,[UIntPtr]::Zero)
    Start-Sleep -Milliseconds 400   # fixed-wait: the page scrolls
}

function Test-CardInView {
    # Whether the middle of the element, where a card is pressed, lies inside the window.
    param($Element)
    $r = $Element.Current.BoundingRectangle
    if ($r.IsEmpty) { return $false }
    $client = [NativeWindow]::Client([IntPtr](Get-DinoWindow).Current.NativeWindowHandle)
    $x = $r.X + $r.Width / 2 - $client[0]
    $y = $r.Y + $r.Height / 2 - $client[1]
    return $x -gt 0 -and $x -lt $client[2] -and $y -gt 0 -and $y -lt $client[3]
}

function Invoke-ScrolledCard {
    # Presses a card that may be scrolled out of view: the wheel turns down, then back up past the start, until it is in view, at three heights in turn because a sideways row under the pointer may keep the wheel for itself.
    param([scriptblock] $FindCard, [string] $What)
    for ($turn = 0; $turn -lt $MaxWheelTurns; $turn++) {
        $card = & $FindCard
        if ($card -and (Test-CardInView $card)) { Invoke-Uia $card; return }
        Send-Wheel $(if ($turn -lt $MaxWheelTurns / 3) { $WheelDown } else { $WheelUp }) $WheelHeights[$turn % $WheelHeights.Count]
    }
    throw "FAIL $What did not come into view after $MaxWheelTurns wheel turns"
}

function Wait-LikeCards {
    # Gives the open book page's "If you like this one" row a short while to be drawn: $false only when it stays empty (no failure), "the app died" when the app is gone, any other error is thrown on.
    return Test-WaitMet { @(Find-LikeCards).Count -gt 0 } 3
}

function Get-RoundBookLack {
    # What the open book page lacks for a round, '' when nothing: the free preview button (scrolled into view or not), or cards in its "If you like this one" row (the cards CloseBookPage lets go of).
    if (-not (Test-WaitMet { Find-UiaById (Get-DinoWindow) 'StoreBookPreview' } 3)) { return 'no free preview button' }
    if (-not (Wait-LikeCards)) { return 'no cards in its "If you like this one" row' }
    return ''
}

function Close-BookPageByBack {
    # Back goes to the book the page was opened from, when there is one, else to the store: pressed until no book page is left.
    for ($i = 0; $i -lt $MaxCards; $i++) {
        $script:Back = $null
        if (-not (Test-WaitMet { $script:Back = Find-UiaVisibleById (Get-DinoWindow) 'StoreBookBack'; $script:Back } 2)) { return }   # one empty look can be a redraw, not a closed page
        Invoke-Uia $script:Back
        Start-Sleep -Milliseconds 700   # fixed-wait: the page before it is drawn
    }
    Wait-GoneId $BookPageMark 5 'FAIL the store did not come back from the book page'
}

function Show-AllBooksNotOnShelf {
    # All books with "Not on my shelf" on: opened from the store home when it is not open already.
    if (Test-WaitMet { Find-UiaVisibleById (Get-DinoWindow) 'AllBooksBack' } 2) { return }   # taken as closed only after 2 s: a second press of the chip would switch the filter off again
    Invoke-Uia (Wait-StoreHome 'FAIL no All books button')
    $before = Read-CountLine
    Invoke-Uia (Wait-VisibleId 'FilterPanelNotOnShelf' 15 'FAIL the panel has no "Not on my shelf" chip')
    Wait-Until { $line = Find-UiaVisibleById (Get-DinoWindow) 'AllBooksCount'; $line -and $line.Current.Name -and $line.Current.Name -ne $before } 10 "FAIL the count line stayed '$before' after the Not on my shelf chip" | Out-Null
}

function Read-GridCards {
    # A card not laid out yet is not in Find-GridCards' list, so the cards are read only once the grid draws every book the count line names.
    $expected = Get-CountLineBooks (Read-CountLine)
    Wait-GridCards $expected | Out-Null
    return @(Wait-Until { $cards = @(Find-GridCards); if ($cards.Count -eq $expected) { $cards } } 10 "FAIL the grid stopped showing the $expected cards of its count line")
}

function Open-GridCard {
    param($Card)
    Invoke-Uia $Card
    Wait-VisibleId $BookPageMark 15 'FAIL the book page did not open' | Out-Null
}

function Find-RoundBook {
    # The first round's search: the cards in turn until one's page can take a round, and that page stays open. Good Enough has a preview but no row of cards: it is passed over.
    $tried = @()
    for ($i = 0; $i -lt $MaxCards; $i++) {
        $cards = @(Read-GridCards)
        if ($i -ge $cards.Count) { break }
        Open-GridCard $cards[$i]
        $title = Get-BookTitle
        $lack = Get-RoundBookLack
        if (-not $lack) { return }
        $tried += "'$title' had $lack"
        Close-BookPageByBack
    }
    throw "FAIL no book in All books has both a free preview and cards in its ""If you like this one"" row (tried: $($tried -join '; '))"
}

function Open-RoundBookFromAllBooks {
    # All books stays open between these rounds. With no book yet (the first round) the cards are searched; after that only that book's card is pressed, and Invoke-BackToBooksRound judges its page.
    param([string] $Book)
    Show-AllBooksNotOnShelf
    if (-not $Book) { Find-RoundBook; return }
    $cards = @(Read-GridCards)
    $card = Select-CardOf $cards $Book
    if (-not $card) { throw "FAIL All books draws no card of '$Book' (cards: $(@($cards | ForEach-Object { $_.Current.Name }) -join ' / '))" }
    Open-GridCard $card
    $script:Opened = 'no title read'
    if (-not (Test-WaitMet { $script:Opened = Get-BookTitle; $script:Opened -eq $Book } 10)) {
        throw "FAIL the card of '$Book' in All books opened the book page of '$script:Opened', not '$Book'"
    }
}

function Open-RoundBookFromHome {
    # The round's book from the store home, All books closed: its own card there, or (a home book is mostly on the shelf already) the "If you like this one" row of a home book.
    param([string] $Book)
    $names = @(Wait-Until { Find-HomeCards | ForEach-Object { $_.Current.Name } | Where-Object { $_ } | Select-Object -Unique } 10 'FAIL the store home draws no cards')
    if (Select-CardOf (Find-HomeCards) $Book) { $names = @($Book) }
    foreach ($name in $names) {
        Invoke-ScrolledCard { @(Find-HomeCards) | Where-Object { $_.Current.Name -eq $name -or $_.Current.Name.StartsWith("$name, ") } | Select-Object -First 1 } "the home card '$name'"
        Wait-VisibleId $BookPageMark 15 "FAIL the book page did not open from the home card '$name'" | Out-Null
        if ((Get-BookTitle) -eq $Book) { return 'its home card' }
        $script:Row = @()   # the row is judged from the same look that found it drawn
        if ((Test-WaitMet { $script:Row = @(Find-LikeCards); $script:Row.Count -gt 0 } 3) -and (Select-CardOf $script:Row $Book)) {
            Invoke-ScrolledCard { Select-CardOf (Find-LikeCards) $Book } "the card of '$Book' on the page of '$name'"
            Wait-Until { (Get-BookTitle) -eq $Book } 15 "FAIL the card of '$Book' on the page of '$name' did not open its book page" | Out-Null
            return "the page of home book '$name'"
        }
        Close-BookPageByBack
    }
    throw "FAIL the store home leads to no page of '$Book' (home cards: $($names -join ' / '))"
}

function Invoke-BackToBooksRound {
    # One round on the open book page: preview, end sheet, "Back to my books", which lands on that book page again, then the page's own Back; the same process lives, the preview and the book page are gone and
    # the store is there. Returns the number of row cards the page held.
    param([string] $StoreMark, [string] $RoundName, [string] $Book)
    $lack = Get-RoundBookLack
    if ($lack) { throw "FAIL the page of '$Book' has $lack" }
    $count = @(Find-LikeCards).Count
    $script:StoreStep = "$RoundName, the preview and Back to my books"
    Invoke-EndExit $PreviewEndMark | Out-Null
    Wait-VisibleId $BookPageMark 15 'FAIL the book page did not come back after "Back to my books"' | Out-Null
    if ((Get-BookTitle) -ne $Book) { throw "FAIL after ""Back to my books"" the open book page is '$(Get-BookTitle)', not '$Book'" }
    $script:StoreStep = "$RoundName, leaving the book page"
    Close-BookPageByBack
    Wait-Until { Find-UiaById (Get-DinoWindow) $StoreMark } 15 "FAIL the store is not there (no $StoreMark)" | Out-Null
    Start-Sleep -Milliseconds 1000   # fixed-wait: a crash in the closing page may come a moment after the store is drawn
    Wait-Until { Find-UiaById (Get-DinoWindow) $StoreMark } 5 "FAIL the store went away again (no $StoreMark)" | Out-Null
    return $count
}

function Invoke-RoundByRoute {
    # Opens the round's book by All books or by the store home and runs the round on it. Returns the book, the route taken and the number of row cards.
    param([bool] $FromHome, [string] $Book, [string] $RoundName)
    if ($FromHome) {
        if (Test-WaitMet { Find-UiaVisibleById (Get-DinoWindow) 'AllBooksBack' } 2) {
            Invoke-Uia (Wait-VisibleId 'AllBooksBack' 10 'FAIL no back button in All books')
            Wait-GoneId 'AllBooksBack' 15 'FAIL All books did not close'
        }
        $route = Open-RoundBookFromHome $Book
        return @{ Book = $Book; Route = $route; Cards = (Invoke-BackToBooksRound 'StoreAllBooks' $RoundName $Book) }
    }
    Open-RoundBookFromAllBooks $Book
    if (-not $Book) { $Book = Get-BookTitle }
    return @{ Book = $Book; Route = 'All books'; Cards = (Invoke-BackToBooksRound 'AllBooksBack' $RoundName $Book) }
}

function Test-BackToBooksRounds {
    # Slice 720 A1: the pops from the end sheet back to the store killed the app on Windows. Ten rounds in a row of "Back to my books" and then the book page's Back, the first half from All books, the rest from the store home.
    # Starts and ends on the store home with no page open over it.
    $seen = @()
    $book = $null
    for ($round = 1; $round -le $BackRounds; $round++) {
        $fromHome = $round -gt $BackRounds / 2
        $roundName = "Back to my books round $round of $BackRounds from $(if ($fromHome) { 'the home' } else { 'All books' })"
        $script:StoreStep = "$roundName, opening the book page"
        $watch = [System.Diagnostics.Stopwatch]::StartNew()
        try { $done = Invoke-RoundByRoute $fromHome $book $roundName }
        catch { throw "$($_.Exception.Message) [$script:StoreStep, failed after $([math]::Round($watch.Elapsed.TotalSeconds, 1)) s; rounds done: $($seen -join ', ')]" }
        $book = $done.Book
        $seen += "$round via $($done.Route) $($done.Cards) cards $([math]::Round($watch.Elapsed.TotalSeconds, 1)) s"
    }
    return "Back to my books $BackRounds of $BackRounds with '$book' in process $($script:App.Id) ($($seen -join ', '))"
}

function Get-LookCounts {
    # Told in the pass and the failure message: how often a look at the app had to be made again.
    return "empty window looks: $script:EmptyWindowLooks; UI Automation search retries: $script:UiaRetries"
}

function Test-Member {
    # The second request makes the account a Dino Plus member; the home shows the badge and its sheet opens.
    $notes = @(Send-StoreFake 'paid=all state=active')
    Open-StoreTab
    Invoke-Uia (Wait-VisibleId 'StoreMemberBadge' 20 'FAIL a member sees no Dino Plus badge on the store home')
    Wait-VisibleId $MemberSheetMark 15 'FAIL the member sheet did not open' | Out-Null
    $notes += Save-StoreShot '08-member-sheet' $WindowWidth $WindowHeight
    Invoke-Uia (Wait-VisibleId 'StoreMemberClose' 10 'FAIL no close button on the member sheet')
    Wait-GoneId $MemberSheetMark 10 'FAIL the member sheet did not close'
    return $notes
}

Invoke-Check -ResultFile $ResultFile -Body {
    try {
        Restart-Dino
        $notes = @(Start-AppWatch)
        $notes += "display $FullWidth x $FullHeight (ChangeDisplaySettings returned $(Set-ScreenResolution $FullWidth $FullHeight))"
        $notes += "window $(Set-ClientSize $WindowWidth $WindowHeight)"
        $notes += Send-StoreFake 'paid=all state=none price=$2.99'
        Open-StoreTab
        Assert-RowSelected 'GalleryStore' $true 'the corner rail'
        $notes += Save-StoreShot '01-home' $WindowWidth $WindowHeight
        $script:StoreStep = 'All books and its filters'
        $notes += Test-AllBooks
        $notes += Test-BackToBooksRounds
        $script:StoreStep = 'the book page and the Dino Plus page'
        $notes += Open-BookWithPreview
        $notes += Save-StoreShot '04-book-page' $WindowWidth $WindowHeight
        $notes += Test-PlusPage
        $script:StoreStep = 'the "For grown-ups" exit of the preview end sheet'
        $notes += Test-GrownUpsExit
        $script:StoreStep = 'the free preview and Esc on its end pop-up'
        $notes += Test-Preview
        $script:StoreStep = 'the Books row of the preview rail'
        $notes += Test-BooksRow
        $script:StoreStep = 'Buy on the book page'
        $notes += Test-Buy
        $script:StoreStep = 'the Dino Plus member'
        $notes += Test-Member
        $script:StoreStep = 'All books at 1024 wide'
        $notes += Test-NarrowAllBooks
        Assert-AppAlive
        "Windows store: $($notes -join '; '); $(Get-LookCounts)"
    } catch {
        # What the window held when a step failed: its picture (store-failed.png, copied out with the others) and its first names. A dead app is named first, whatever error it caused.
        $failure = "$(Get-FailureWithAppState $_.Exception.Message) | $(Get-LookCounts)"
        try {
            Save-Screen (Join-Path $ResultsDir 'store-failed.png') | Out-Null
            $failure += ' | UI: ' + ((Get-VisibleNames (Get-DinoWindow) 60) -join ' / ')
        } catch { $failure += " | no picture or names of the window: $($_.Exception.Message)" }
        throw $failure
    }
}
