# after: dino-launch
# Slice 775 part D (D1 to D5), batch 3: the book page of a sold book on Windows, its price, Buy and "Thank you!". Opt-in (not in the default Dino list); written by the builder, run by the device stage.
#   .\Invoke-DesktopTest.ps1 -App dino -Check dino-book-page -CopyOut <host folder>
# The pretend store is the one dino-store.ps1 drives: the store-fake request (Testing/StoreFakeHook.cs) makes the four test books paid at $2.99 with no subscription. No network is used.
# Asserted: the page of a sold book has its title, its facts, the Preview button, the blurb (the window is wide: it stands beside the cover, no heading), the "This book" card and the Dino Plus card; the price
# text is not cut (see Assert-PriceNotCut: the width the price element is drawn at against the width its text needs, measured with GDI at the element's own height; a cut of one of five characters fails it); Buy ends on
# "Thank you!" with its two buttons (a Release build needs no thanks=1); "Keep looking in the store" leaves the store unlocked; a second book bought the same way and "Back to the shelf" locks Dino and the shelf has that book first.
# Screenshots (book-page-<nn>-<name>.png in the results folder): 01 the page, 02 the cards, 03 Thank you, 04 the shelf after Back to the shelf. Designed to finish inside 3 minutes (every wait is 10 to 30 s, no fixed sleep over 1 s).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$WindowWidth = 1280
$WindowHeight = 720
$TraceFileName = 'window-trace.log'
$StoreFakeFileName = 'store-fake.request'   # FullShelfRequest.StoreFakeFileName on the app side
$ResultsDir = Split-Path $ResultFile
$Price = '$2.99'
$BuyTimeoutSec = 45
$MinPriceShare = 0.88   # the drawn width must be at least this share of the width the text needs; a font that is not the app's moves the estimate by under 10 per cent
$LineHeightPerPoint = 1.33   # a line of text is about this many times its font size high
$BookPageMark = 'StoreBookBack'
# Windows UI Automation lists no AutomationId set on a MAUI layout (the cards, the flags line): the ids below are labels and buttons, the two cards are told by the names of their titles.
$PageIds = 'StoreBookTitle', 'StoreBookInfo', 'StoreBookBlurb', 'StoreBookPreview', 'StoreRowBuy', 'StoreBookPlus'
$CardNames = 'This book', 'Dino Plus'   # BookPage_ThisBook, BookPage_PlusName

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

function Open-NextBookPage {
    # All books, then the first card of the grid whose book is not bought yet (every card of a fresh store is such a book); the book page opens over All books.
    if (-not (Find-UiaVisibleById (Get-DinoWindow) 'AllBooksBack')) {
        Invoke-Uia (Wait-VisibleId 'StoreAllBooks' 15 'FAIL no All books button')
        Wait-VisibleId 'AllBooksBack' 15 'FAIL All books did not open' | Out-Null
    }
    $grid = Wait-Until { Find-UiaById (Get-DinoWindow) 'AllBooksGrid' } 15 'FAIL All books has no grid'
    $card = Wait-Until { Find-UiaById $grid 'StoreCard' } 15 'FAIL the grid has no card'
    Invoke-Uia $card
    Wait-VisibleId $BookPageMark 15 'FAIL the book page did not open' | Out-Null
}

function Get-BookTitle {
    return Wait-Until { $title = Find-UiaById (Get-DinoWindow) 'StoreBookTitle'; if ($title) { $title.Current.Name } } 10 'FAIL the book page shows no title'
}

function Assert-PriceNotCut {
    # The price label's drawn width against the width its text needs. The text needs what GDI measures for it in the app's weight (bold) at the label's own line height; a price cut by one of its five characters is about 20 per
    # cent short, and the estimate is good to under 10 per cent. Both numbers are in the pass and the failure message, so a font that moves the estimate shows at once.
    Add-Type -AssemblyName System.Windows.Forms
    $label = Wait-Until { Find-UiaExact (Get-DinoWindow) $Price } 10 "FAIL no element with the price text '$Price' on the book page"
    $rect = $label.Current.BoundingRectangle
    if ($rect.IsEmpty) { throw "FAIL the price element '$Price' has no bounds" }
    $points = [math]::Round($rect.Height / $LineHeightPerPoint, 1)
    $font = New-Object System.Drawing.Font('Segoe UI', [single]$points, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Point)
    $needs = [System.Windows.Forms.TextRenderer]::MeasureText($Price, $font).Width
    if ($rect.Width -lt $needs * $MinPriceShare) { throw "FAIL the price '$Price' is cut: drawn $([int]$rect.Width) wide, its text needs about $needs at line height $([int]$rect.Height) (limit $MinPriceShare of it)" }
    return "price '$Price' drawn $([int]$rect.Width) wide, text needs about $needs"
}

function Assert-PageParts {
    foreach ($id in $PageIds) {
        Wait-VisibleId $id 15 "FAIL the book page has no $id" | Out-Null
    }
    foreach ($name in $CardNames) {
        Wait-Until { Find-UiaExact (Get-DinoWindow) $name } 15 "FAIL the book page has no card titled '$name'" | Out-Null
    }
    foreach ($id in 'StoreBookAboutTitle', 'StoreBookLanguagesTitle') {
        if (Find-UiaVisibleById (Get-DinoWindow) $id) { throw "FAIL the book page shows a heading of its own ($id): the flags and the blurb carry none" }
    }
    return 'title, facts, Preview, blurb, This book and Dino Plus cards, no extra headings'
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

Invoke-Check -ResultFile $ResultFile -Body {
    Restart-Dino
    $notes = @("window $(Set-ClientSize $WindowWidth $WindowHeight)")
    $notes += Send-StoreFake "paid=all state=none price=$Price"
    Open-StoreTab
    Open-NextBookPage
    $first = Get-BookTitle
    $notes += Assert-PageParts
    $notes += Assert-PriceNotCut
    $notes += Save-PageShot '01-page'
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
    Open-NextBookPage
    $second = Get-BookTitle
    if ($second -eq $first) { throw "FAIL the next book page is '$first' again, a bought book never lists as the next card" }
    $notes += Test-BuyAndThanks $second
    Invoke-Uia (Wait-VisibleId 'StoreThankYouShelf' 10 'FAIL no Back to the shelf button')
    Wait-Until { -not (Test-UnlockedCornerShown (Get-DinoWindow)) } 15 'FAIL Back to the shelf did not lock Dino' | Out-Null
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'StoryTile' } 20 'FAIL the shelf shows no book after Back to the shelf' | Out-Null
    $tile = Find-UiaVisibleById (Get-DinoWindow) 'StoryTile'
    if ($tile.Current.Name -notmatch [regex]::Escape($second)) { throw "FAIL the first book on the shelf is '$($tile.Current.Name)', not the bought '$second'" }
    $notes += Save-PageShot '04-shelf'
    $notes += "Back to the shelf locked Dino and '$second' stands first"
    "Windows book page: $($notes -join '; ')"
}
