# after: dino-onboarding-keys
# The way from the end of setup to a shelf with books on the Windows head (Slice 701 part A): dino-onboarding-keys leaves the app in the unlocked Store, because the shelf of a fresh install is empty. This check gets the two free
# test books its later checks need (the package's own test store, no network), then locks the corner and lands on the kids' shelf (the lock reads locked).
# A second launch is not part of this check (the flow onboarding-phone.yaml proves later launches open on the shelf).
# Slice 701 part E (boards win_T1 to win_T5): it walks the five-step tour on the way. T1: a tap on a free book in the ringed row shelves it. Then the tour is set done while the second book comes from All books, and goes on at T2: the dots button opens
# the menu, Ctrl+2 is Playlists, Ctrl+4 is Settings, and Ctrl+L on the last step ends the tour and locks. On every step from T2 on Esc does nothing; the pop-up is under its target (T1, T2) or right of the rail's item (T3 to T5), never over it.
# Screenshots: <results>\tour-win-T1.png to tour-win-T5.png, and onboarding-shelf.png (the locked shelf). The text is ASCII on purpose (Windows PowerShell 5.1 reads a BOM-less file as ANSI).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$BooksToGet = 2   # the shelf checks after this one (dino-launch, dino-reorder) need more than one book
$OnShelfText = 'On the shelf'
$VkEscape = 0x1B; $VkControl = 0x11
$DinoWindow = { Get-DinoWindow }

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'Dino Reader is not running (dino-onboarding-keys leaves it in the Store)' }
    return $w
}

function Save-Shot {
    param([string] $Name)
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path (Split-Path $script:ResultPath) $Name)
}

function Test-Present {
    param([string] $Id)
    return [bool](Find-UiaVisibleById (Get-DinoWindow) $Id)
}

function Wait-Present {
    param([string] $Id, [int] $Seconds, [string] $Failure)
    Wait-Until { Test-Present $Id } $Seconds $Failure | Out-Null
}

function Press-Present {
    # Slice 750 P1: the button must be on screen (non-empty bounds) when it is pressed, so the check proves a person can reach it. One below the fold is scrolled into view with the ScrollItem pattern first; if it still has no bounds the check fails.
    param([string] $Id, [string] $Failure)
    $el = Wait-Until { Find-UiaById (Get-DinoWindow) $Id } 30 $Failure
    if ($el.Current.BoundingRectangle.IsEmpty) {
        try { $el.GetCurrentPattern([System.Windows.Automation.ScrollItemPattern]::Pattern).ScrollIntoView() } catch { $null = $_ }
        Wait-Until { -not $el.Current.BoundingRectangle.IsEmpty } 5 "FAIL $Id is in the tree but has no place on screen (not reachable)" | Out-Null
    }
    Invoke-Uia $el
}

function Find-GridCards {
    # The cards of the All books grid only: the home's cards under it have the same id.
    $grid = Find-UiaById (Get-DinoWindow) 'AllBooksGrid'
    if (-not $grid) { return @() }
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, 'StoreCard')
    return @($grid.FindAll($script:TreeScope::Descendants, $cond) | Where-Object { -not $_.Current.BoundingRectangle.IsEmpty })
}

function Get-OnShelfCount {
    # A card behind the book page can carry the same words, so the wait below looks for one more of them, not for any.
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::NameProperty, $OnShelfText)
    return (Get-DinoWindow).FindAll($script:TreeScope::Descendants, $cond).Count
}

function Get-StoreBook {
    # Opens one card, presses Get and waits until the book page says the book is on the shelf.
    param([int] $Index)
    Wait-Until { @(Find-GridCards).Count -gt $Index } 20 "FAIL All books draws fewer than $($Index + 1) cards" | Out-Null
    Invoke-Uia @(Find-GridCards)[$Index]
    Wait-Present 'StoreBookBack' 15 "FAIL the page of book card $($Index + 1) did not open"
    if (-not (Find-UiaById (Get-DinoWindow) 'StoreRowGet')) {
        Invoke-Uia (Find-UiaVisibleById (Get-DinoWindow) 'StoreBookBack')   # the book the tour's first step put on the shelf: nothing to get
        Wait-Until { -not (Test-Present 'StoreBookBack') } 15 'FAIL the book page did not close' | Out-Null
        return
    }
    $before = Get-OnShelfCount
    Press-Present 'StoreRowGet' "FAIL book card $($Index + 1) has no Get button (the test store's books are free)"
    # The button leaves the tree once the book is on the shelf; one below the fold is never "visible", so presence is what counts.
    Wait-Until { (Get-OnShelfCount) -gt $before -and -not (Find-UiaById (Get-DinoWindow) 'StoreRowGet') } 45 "FAIL book card $($Index + 1) did not reach the shelf" | Out-Null
    Invoke-Uia (Find-UiaVisibleById (Get-DinoWindow) 'StoreBookBack')
    Wait-Until { -not (Test-Present 'StoreBookBack') } 15 'FAIL the book page did not close' | Out-Null
}

function Get-FirstBooks {
    Press-Present 'StoreAllBooks' 'FAIL the Store is not showing (dino-onboarding-keys should have left the app in it)'
    Wait-Present 'AllBooksBack' 15 'FAIL All books did not open'
    for ($i = 0; $i -lt $BooksToGet; $i++) { Get-StoreBook $i }
    Invoke-Uia (Find-UiaVisibleById (Get-DinoWindow) 'AllBooksBack')
    Wait-Until { -not (Test-Present 'AllBooksBack') } 15 'FAIL All books did not close' | Out-Null
}

function Focus-DinoWindow {
    $w = Get-DinoWindow
    [NativeKeys]::SetForegroundWindow([IntPtr]$w.Current.NativeWindowHandle) | Out-Null
    try { $w.SetFocus() } catch { $null = $_ }
    Start-Sleep -Milliseconds 400
}

function Press-Keys {
    param([byte[]] $Keys)
    Focus-DinoWindow
    [NativeKeys]::Chord($Keys)
    Start-Sleep -Milliseconds 400
}

function Assert-EscDoesNothing {
    # Esc is swallowed while a step is up: the same pop-up stays, and no close question opens.
    param([string] $Title)
    Press-Keys @($VkEscape)
    Start-Sleep -Milliseconds 1200
    Wait-TourTitle $DinoWindow $Title 5 | Out-Null
}

function Test-TourFreeBook {
    # Board win_T1: a tap on a free book in the ringed row shelves it with no detail page, and the tour goes on on the shelf (board win_T2: the pop-up under the first book's dots button).
    Wait-TourTitle $DinoWindow $TourT1Title 30 | Out-Null
    Save-Shot 'tour-win-T1.png'
    Focus-DinoWindow
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'StoreCard' } 20 'FAIL the Free books row has no card')
    $title = Wait-TourTitle $DinoWindow $TourT2Title 60
    Assert-TourUnder $title (Wait-Until { Find-FirstTileMore (Get-DinoWindow) } 15 'FAIL the free book has no dots button on the shelf')
}

function Test-TourMenu {
    # Board win_T2: the ringed dots button opens the book's menu; Esc closes the menu and the tour is at Playlists.
    Wait-TourTitle $DinoWindow $TourT2Title 20 | Out-Null
    Assert-EscDoesNothing $TourT2Title
    Save-Shot 'tour-win-T2.png'
    Focus-DinoWindow
    Invoke-Uia (Find-FirstTileMore (Get-DinoWindow))
    Wait-Present 'BookSheetClose' 15 'FAIL the ringed dots button did not open the menu of the book'
    Press-Keys @($VkEscape)
    Wait-Until { -not (Test-Present 'BookSheetClose') } 10 'FAIL Esc did not close the menu of the book' | Out-Null
}

function Test-TourRail {
    # Boards win_T3 to win_T5: the pop-up stands right of the rail's item and level with it. The steps go on by the keys that press those items: Ctrl+2 (Playlists), Ctrl+4 (Settings), Ctrl+L (the lock).
    param([string] $Title, [string] $ItemId, [string] $Shot, [byte] $Key)
    $pop = Wait-TourTitle $DinoWindow $Title 20
    Assert-TourBesideRail $pop (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) $ItemId } 10 "FAIL the rail has no $ItemId")
    Assert-EscDoesNothing $Title
    Save-Shot $Shot
    Press-Keys @($VkControl, $Key)
}

function Test-TourToTheLock {
    param($Package)
    Set-TourMode $Package 'step2'   # the second book was fetched with the tour set done; it goes on where it stopped
    Test-TourMenu
    Test-TourRail 'Playlists' 'GalleryPlaylists' 'tour-win-T3.png' 0x32
    Test-TourRail 'Settings' 'GallerySettings' 'tour-win-T4.png' 0x34
    Test-TourRail $TourT5Title 'GalleryLock' 'tour-win-T5.png' 0x4C
    Wait-NoTour $DinoWindow
    Wait-Until { Test-LockedShelfShown (Get-DinoWindow) } 15 'FAIL Ctrl+L on the last tour step did not lock the shelf' | Out-Null
}

function Test-LockedShelf {
    Enter-KidsShelf
    Wait-Until { Find-UiaById (Get-DinoWindow) 'GalleryTitle' } 60 'FAIL locking the corner in the Store did not land on the shelf' | Out-Null
    Wait-Until { Test-LockedShelfShown (Get-DinoWindow) } 20 'FAIL the shelf after setup is not locked (the lock does not read locked)' | Out-Null
    Start-Sleep -Seconds 1   # fixed-wait: the shelf finishes laying out before the screenshot
    Save-Shot 'onboarding-shelf.png'
}

Invoke-Check -ResultFile $ResultFile -Body {
    $script:ResultPath = $ResultFile
    $package = Get-InstalledPackage $PackageName   # proves the package is installed before the UI is touched
    Assert-NoNotificationsStep (Get-DinoWindow)   # setup went from its fourth step, the voice, straight to the Store
    Test-TourFreeBook
    Set-TourMode $package 'done'   # the second book comes from All books, which the tour's layer keeps out of reach
    Wait-NoTour $DinoWindow
    Press-Keys @($VkControl, 0x33)   # Ctrl+3: the Store
    Get-FirstBooks
    Test-TourToTheLock $package
    Test-LockedShelf
    $title = Find-UiaById (Get-DinoWindow) 'GalleryTitle'
    "the tour: a free book from its row, the dots button, Ctrl+2, Ctrl+4 and Ctrl+L, Esc did nothing; $BooksToGet books from the Store; the locked shelf shows '$($title.Current.Name)'; screenshots tour-win-T1 to T5 and onboarding-shelf.png"
}
