# after: dino-launch
# Slice 775 part D (D1 to D5), batch 3: the book page of a sold book on Windows, its price, Buy and "Thank you!". Opt-in (not in the default Dino list); written by the builder, run by the device stage.
#   .\Invoke-DesktopTest.ps1 -App dino -Check dino-book-page -CopyOut <host folder>
# The pretend store is the one dino-store.ps1 drives: the store-fake request (Testing/StoreFakeHook.cs) makes the four test books paid at $2.99 with no subscription, and books=rich gives them the blurb a real list has. No network is used.
# The screen is set to 1920 x 1080 first (the VM starts at 1024 x 768, smaller than the window the check asks for). The two books bought are the ones dino-onboarding did not get (All books, "Not on my shelf").
# Asserted: the page of a sold book has its title, its facts, the Preview button, the blurb (the window is wide: it stands beside the cover, no heading), the "This book" card and the Dino Plus card; the price
# text is not cut (see Assert-PriceNotCut: the width the price element is drawn at against its own line height; a cut of one of five characters fails it); Buy ends on
# "Thank you!" with its two buttons (a Release build needs no thanks=1); "Keep looking in the store" leaves the store unlocked; a second book bought the same way and "Back to the shelf" locks Dino and the shelf has that book first.
# Screenshots (book-page-<nn>-<name>.png in the results folder): 01 the page, 02 the cards, 03 Thank you, 04 the shelf after Back to the shelf. Designed to finish inside 3 minutes (every wait is 10 to 30 s, no fixed sleep over 1 s).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$WindowWidth = 1280
$WindowHeight = 720
$FullWidth = 1920; $FullHeight = 1080   # the display the window is set on, as in dino-store.ps1
$TraceFileName = 'window-trace.log'
$StoreFakeFileName = 'store-fake.request'   # FullShelfRequest.StoreFakeFileName on the app side
$ResultsDir = Split-Path $ResultFile
$Price = '$2.99'
$BuyTimeoutSec = 45
$PriceWidthPerHeight = 1.9   # '$2.99' in the app's price font (Fredoka SemiBold) is this many times its line height wide; with one character less it is about 1.5
$MinPriceShare = 0.88   # the drawn width must be at least this share of that
$NotOnShelfText = 'Not on my shelf'   # the All books chip, and the words its count line then ends with
$BookPageMark = 'StoreBookBack'
# Windows UI Automation lists no AutomationId set on a MAUI layout (the cards, the flags line): the ids below are labels and buttons, the two cards are told by the names of their titles.
$HeaderIds = 'StoreBookTitle', 'StoreBookInfo', 'StoreBookBlurb'
$ThisBookName = 'This book'; $PlusName = 'Dino Plus'   # BookPage_ThisBook, BookPage_PlusName

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'FAIL Dino Reader has no window' }
    return $w
}

function Restart-Dino {
    # The Store loads its books once per process, and an earlier check already opened it, so a sale sent to that process would never reach the cards.
    Get-Process -Name DinoReader.App -ErrorAction SilentlyContinue | Stop-Process -Force
    Wait-Until { -not (Get-Process -Name DinoReader.App -ErrorAction SilentlyContinue) } 15 'FAIL the old Dino Reader process did not end' | Out-Null
    Start-PackagedApp (Get-InstalledPackage $PackageName)
    Wait-Until {
        try { $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1; $w -and (Find-UiaVisibleById $w 'GalleryTitle') -and (Find-UiaVisibleById $w 'StoryTile') } catch { $false }
    } 30 'FAIL the shelf did not show after the restart' | Out-Null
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

function Set-ClientSize {
    param([int] $Width, [int] $Height)
    Initialize-NativeWindow
    $handle = [IntPtr](Get-DinoWindow).Current.NativeWindowHandle
    [NativeWindow]::Restore($handle)
    $now = [NativeWindow]::SizeClient($handle, 0, 0, $Width, $Height)
    if ($now[2] -ne $Width -or $now[3] -ne $Height) { throw "FAIL the window client area is $($now[2])x$($now[3]), not ${Width}x${Height}" }
    return "$($now[2])x$($now[3])"
}

function Save-PageShot {
    param([string] $Name)
    $file = "book-page-$Name.png"
    Save-ClientScreenshot -Window (Get-DinoWindow) -Path (Join-Path $ResultsDir $file) -Width $WindowWidth -Height $WindowHeight | Out-Null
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
    # Unlocks through the gate when the shelf is locked (hold, then the question's answer on the number pad), then presses the corner's Store row.
    if (-not (Test-UnlockedCornerShown (Get-DinoWindow))) {
        [NativeKeys]::SetForegroundWindow([IntPtr](Get-DinoWindow).Current.NativeWindowHandle) | Out-Null
        [NativeKeys]::Chord([byte[]](0x11, 0x4C))   # Ctrl+L
        Wait-Until { Find-UiaExact (Get-DinoWindow) 'Press and hold for 1 second' } 10 'FAIL Ctrl+L did not open the gate' | Out-Null
        Send-GateAnswer (Invoke-GateHold -FindRing { Find-UiaExact (Get-DinoWindow) 'Press and hold for 1 second' } -PackageName $PackageName)
        Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 'FAIL the right answer did not unlock the shelf' | Out-Null
    }
    Invoke-Uia (Wait-VisibleId 'GalleryStore' 15 'FAIL no Store row on the rail')
    Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 20 'FAIL the Store tab shows no All books button' | Out-Null
}

function Show-AllBooksNotOnShelf {
    # All books with "Not on my shelf" on, opened from the store home when it is not open already. The chip is pressed only when the count line does not name it yet: a second press would switch the filter off.
    for ($look = 0; $look -lt 10 -and -not (Find-UiaVisibleById (Get-DinoWindow) 'AllBooksBack'); $look++) { Start-Sleep -Milliseconds 200 }
    if (-not (Find-UiaVisibleById (Get-DinoWindow) 'AllBooksBack')) {
        Invoke-Uia (Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 15 'FAIL no All books button')
        Wait-VisibleId 'AllBooksBack' 15 'FAIL All books did not open' | Out-Null
    }
    if ((Read-CountLine) -match $NotOnShelfText) { return }
    Invoke-Uia (Wait-VisibleId 'FilterPanelNotOnShelf' 15 "FAIL All books has no '$NotOnShelfText' chip")
    Wait-Until { (Read-CountLine) -match $NotOnShelfText } 10 "FAIL the count line does not name '$NotOnShelfText' after its chip" | Out-Null
}

function Read-CountLine {
    return Wait-Until { (Wait-VisibleId 'AllBooksCount' 15 'FAIL All books has no count line').Current.Name } 15 'FAIL the count line has no words'
}

function Find-GridCards {
    # The laid-out cards of the All books grid only: the home's cards under it have the same id.
    $grid = Find-UiaById (Get-DinoWindow) 'AllBooksGrid'
    if (-not $grid) { return @() }
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, 'StoreCard')
    return @($grid.FindAll($script:TreeScope::Descendants, $cond) | Where-Object { -not $_.Current.BoundingRectangle.IsEmpty })
}

function Open-NextBookPage {
    # All books "Not on my shelf", then the first card that is not the book named in $Skip (a just bought one may still be listed while it downloads). The grid is read once it draws every book the count line names.
    param([string] $Skip = '')
    Show-AllBooksNotOnShelf
    $card = Wait-Until {
        $cards = @(Find-GridCards)
        if ($cards.Count -ne [int]((Read-CountLine) -replace '^\D*(\d+).*$', '$1')) { return $null }
        $cards | Where-Object { $name = $_.Current.Name; $name -and $name -ne $Skip -and -not $name.StartsWith("$Skip, ") } | Select-Object -First 1
    } 15 "FAIL All books, '$NotOnShelfText', draws no card of a book other than '$Skip'"
    Invoke-Uia $card
    Wait-VisibleId $BookPageMark 15 'FAIL the book page did not open' | Out-Null
}

function Get-BookTitle {
    return Wait-Until { $title = Find-UiaById (Get-DinoWindow) 'StoreBookTitle'; if ($title) { $title.Current.Name } } 10 'FAIL the book page shows no title'
}

function Find-BuyCardPrice {
    # The price of the "This book" card: the lowest text reading exactly $Price that stands above Buy, in Buy's own column. Other books' cards on the page and under it carry the same price.
    $buy = Find-UiaById (Get-DinoWindow) 'StoreRowBuy'
    if (-not $buy) { return $null }
    $under = $buy.Current.BoundingRectangle
    if ($under.IsEmpty) { return $null }
    $isText = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)
    $texts = (Get-DinoWindow).FindAll($script:TreeScope::Descendants, $isText)
    return $texts | Where-Object {
        $rect = $_.Current.BoundingRectangle
        $_.Current.Name -ceq $Price -and -not $rect.IsEmpty -and $rect.Bottom -le $under.Top -and $rect.Left -lt $under.Right -and $rect.Right -gt $under.Left
    } | Sort-Object { $_.Current.BoundingRectangle.Bottom } | Select-Object -Last 1
}

function Assert-PriceNotCut {
    # The price label's drawn width against its own line height, which holds at every screen scale: a price cut or wrapped by one of its five characters is at least 20 per cent short of it.
    # Both numbers are in the pass and the failure message, so a changed font shows at once.
    $label = Wait-Until { Find-BuyCardPrice } 10 "FAIL no price '$Price' above the Buy button"
    $rect = $label.Current.BoundingRectangle
    $drawn = "drawn $([int]$rect.Width) wide at line height $([int]$rect.Height)"
    if ($rect.Width -lt $rect.Height * $PriceWidthPerHeight * $MinPriceShare) { throw "FAIL the price '$Price' is cut: $drawn (needs $PriceWidthPerHeight times the height, limit $MinPriceShare of it)" }
    return "price '$Price' $drawn"
}

function Show-Card {
    # Gives the button the keyboard focus, which scrolls it into view with what stands above it.
    param([string] $Id)
    (Wait-VisibleId $Id 15 "FAIL the book page has no $Id").SetFocus()
    Start-Sleep -Milliseconds 400   # fixed-wait: the scroll settles
}

function Assert-PageHeader {
    # Read as the page opens, before anything scrolls it: what stands under the header, and that neither block has a heading of its own.
    foreach ($id in $HeaderIds) {
        Wait-VisibleId $id 15 "FAIL the book page has no $id" | Out-Null
    }
    foreach ($id in 'StoreBookAboutTitle', 'StoreBookLanguagesTitle') {
        if (Find-UiaVisibleById (Get-DinoWindow) $id) { throw "FAIL the book page shows a heading of its own ($id): the flags and the blurb carry none" }
    }
    return 'title, facts, blurb, no extra headings'
}

function Assert-BuyCards {
    # The "This book" card with its uncut price, then the Dino Plus card; ends with the two cards on screen.
    Show-Card 'StoreBookPreview'
    Show-Card 'StoreRowBuy'
    Wait-Until { Find-UiaExact (Get-DinoWindow) $ThisBookName } 15 "FAIL the book page has no card titled '$ThisBookName'" | Out-Null
    $price = Assert-PriceNotCut
    Show-Card 'StoreBookPlus'
    Wait-Until { Find-UiaExact (Get-DinoWindow) $PlusName } 15 "FAIL the book page has no card titled '$PlusName'" | Out-Null
    return "Preview, This book and Dino Plus cards, $price"
}

function Test-BuyAndThanks {
    # Buy on the open book page ends on "Thank you!" with its two buttons; a Release build shows the page without thanks=1.
    param([string] $Title)
    Invoke-Uia (Wait-VisibleId 'StoreRowBuy' 10 "FAIL the page of '$Title' has no Buy button")
    Wait-VisibleId 'StoreThankYouShelf' $BuyTimeoutSec "FAIL no 'Thank you!' (no Back to the shelf button) after Buy on '$Title'" | Out-Null
    Wait-VisibleId 'StoreThankYouStore' 10 'FAIL Thank you! has no Keep looking in the store button' | Out-Null
    Wait-Until { Find-UiaExact (Get-DinoWindow) 'Thank you!' } 10 'FAIL the page does not say Thank you!' | Out-Null
    return "Buy on '$Title' ended on Thank you!"
}

function Get-ShelfTitles {
    # The titles under the shelf's books in reading order (rows by Y, then X): a book the child owns has no name on its tile, only on this label.
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, 'StoryTileTitle')
    $labels = (Get-DinoWindow).FindAll($script:TreeScope::Descendants, $cond)
    $shown = @($labels | Where-Object { -not $_.Current.BoundingRectangle.IsEmpty })
    return @($shown | Sort-Object { [int]($_.Current.BoundingRectangle.Y / 20) }, { $_.Current.BoundingRectangle.X } | ForEach-Object { $_.Current.Name })
}

function Assert-FirstOnShelf {
    # The download goes on behind "Thank you!", so the just bought book gets 30 s to arrive at the front.
    param([string] $Title)
    $script:ShelfSeen = 'no title'
    try {
        Wait-Until { $titles = @(Get-ShelfTitles); $script:ShelfSeen = $titles -join ' / '; $titles.Count -gt 0 -and $titles[0] -eq $Title } 30 | Out-Null
    } catch { throw "FAIL the first book on the shelf is not the bought '$Title' (shelf: $script:ShelfSeen): $($_.Exception.Message)" }
}

Invoke-Check -ResultFile $ResultFile -Body {
    Restart-Dino
    $notes = @("display $FullWidth x $FullHeight (ChangeDisplaySettings returned $(Set-ScreenResolution $FullWidth $FullHeight))")
    $notes += "window $(Set-ClientSize $WindowWidth $WindowHeight)"
    $notes += Send-StoreFake "paid=all state=none price=$Price books=rich"
    Open-StoreTab
    Open-NextBookPage
    $first = Get-BookTitle
    $notes += Assert-PageHeader
    $notes += Save-PageShot '01-page'
    $notes += Assert-BuyCards
    $notes += Save-PageShot '02-cards'
    $notes += Test-BuyAndThanks $first
    $notes += Save-PageShot '03-thank-you'
    Invoke-Uia (Wait-VisibleId 'StoreThankYouStore' 10 'FAIL no Keep looking in the store button')
    Wait-GoneId 'StoreThankYouStore' 10 'FAIL Thank you! did not close after Keep looking in the store'
    if (-not (Test-UnlockedCornerShown (Get-DinoWindow))) { throw 'FAIL Keep looking in the store locked Dino' }
    Wait-VisibleId $BookPageMark 10 'FAIL the book page is not there after Keep looking in the store' | Out-Null
    $notes += "Keep looking in the store left Dino unlocked on the page of '$first'"
    Invoke-Uia (Wait-VisibleId 'StoreBookBack' 10 'FAIL no back button on the book page')
    Wait-GoneId $BookPageMark 15 'FAIL the store did not come back from the book page'
    Open-NextBookPage -Skip $first
    $second = Get-BookTitle
    if ($second -eq $first) { throw "FAIL the next book page is '$first' again" }
    $notes += Test-BuyAndThanks $second
    Invoke-Uia (Wait-VisibleId 'StoreThankYouShelf' 10 'FAIL no Back to the shelf button')
    Wait-Until { -not (Test-UnlockedCornerShown (Get-DinoWindow)) } 15 'FAIL Back to the shelf did not lock Dino' | Out-Null
    Assert-FirstOnShelf $second
    $notes += Save-PageShot '04-shelf'
    $notes += "Back to the shelf locked Dino and '$second' stands first"
    "Windows book page: $($notes -join '; ')"
}
