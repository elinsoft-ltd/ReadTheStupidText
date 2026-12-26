# after: dino-onboarding-keys
# The way from the end of setup to a shelf with books on the Windows head (Slice 701 part A): dino-onboarding-keys leaves the app in the unlocked Store, because the shelf of a fresh install is empty. This check gets the two free
# test books its later checks need (the package's own test store, no network), then locks the corner and lands on the kids' shelf (the lock reads locked).
# A second launch is not part of this check (the flow onboarding-phone.yaml proves later launches open on the shelf).
# Screenshot: <results>\onboarding-shelf.png (the locked shelf). The text is ASCII on purpose (Windows PowerShell 5.1 reads a BOM-less file as ANSI).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$BooksToGet = 2   # the shelf checks after this one (dino-launch, dino-reorder) need more than one book
$OnShelfText = 'On the shelf'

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
    # A button below the fold is in the UIA tree with empty bounds (keyboard focus did not scroll it into view in the VM): its invoke pattern presses it where it is.
    param([string] $Id, [string] $Failure)
    Invoke-Uia (Wait-Until { Find-UiaById (Get-DinoWindow) $Id } 30 $Failure)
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

function Test-LockedShelf {
    Enter-KidsShelf
    Wait-Until { Find-UiaById (Get-DinoWindow) 'GalleryTitle' } 60 'FAIL locking the corner in the Store did not land on the shelf' | Out-Null
    Wait-Until { Test-LockedShelfShown (Get-DinoWindow) } 20 'FAIL the shelf after setup is not locked (the lock does not read locked)' | Out-Null
    Start-Sleep -Seconds 1   # fixed-wait: the shelf finishes laying out before the screenshot
    Save-Shot 'onboarding-shelf.png'
}

Invoke-Check -ResultFile $ResultFile -Body {
    $script:ResultPath = $ResultFile
    $null = Get-InstalledPackage $PackageName   # proves the package is installed before the UI is touched
    Assert-NoNotificationsStep (Get-DinoWindow)   # setup went from its fourth step, the voice, straight to the Store
    Get-FirstBooks
    Test-LockedShelf
    $title = Find-UiaById (Get-DinoWindow) 'GalleryTitle'
    "got $BooksToGet books in the Store setup ended in; the locked shelf shows '$($title.Current.Name)'; screenshot onboarding-shelf.png"
}
