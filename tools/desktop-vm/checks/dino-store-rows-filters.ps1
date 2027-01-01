# after: dino-launch
# Slice 776 part C: the On offer and Paperbacks rows of the Windows store home, the 1-5 and 6-9 age filters and the author list behind the one Author row. Opt-in (not in the default Dino list), like dino-store-search.
#   .\Invoke-DesktopTest.ps1 -App dino -Check dino-store-rows-filters -CopyOut <host folder>
# Data: the store-fake request with books=rich (Testing/TestStore.cs, RichOf) and offer= sells The Three Little Pigs and The Gingerbread Man (both have a paperback; The Gingerbread Man is on offer: the VM's shelf already
# holds The Three Little Pigs and Good Enough, taken by dino-onboarding, and an owned book is never on offer); "Test Author One" wrote those two and "Test Author Two" the other two; one book is for ages 6-8, three for 3-5.
# The store loads its books once per process, so the app is started again first. The story-language request file makes English, Spanish and Japanese the story languages, so the author list has its language button. The
# guest is 1920 x 1080 and the Dino window has a client area of 1280 x 720, where the filters are the docked panel (FilterPanel<id>). No network.
# Steps, each asserted and photographed (store-rows-<nn>-<name>.png): 01 the home's On offer row; 02 its See all is All books with one book; 03 Paperbacks' See all is All books with two; 04 1-5 leaves three books and
# 05 6-9 one; 06 the Author row opens the list of both writers; 07 the list's language list is open and the first Esc closes only it; the next Esc closes only the author list, the filter panel stays; opened again, its
# Back returns with nothing picked; 08 a search narrows the list and its x brings both writers back; 09 the picked writer is named in the panel's row and gives two books; 10 Clear all brings all four back.
# A page that lies under another one still has its elements in the UI Automation tree on Windows (Slice 780). So "closed" is asserted by the page's own elements being gone, never by the page under it being found.
# Every wait is on a condition; the check is meant to end well inside the harness's 240 s.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"
$script:UiaRetryGuard = { Assert-AppAlive }

$FullWidth = 1920
$FullHeight = 1080
$WindowWidth = 1280
$WindowHeight = 720
$VkEscape = 0x1B
$HomeScrollStep = 5     # per cent of the home's scroll range
$EdgeClearance = 4      # pixels between a shown row and the scroll view's lower edge
$TraceFileName = 'window-trace.log'
$LanguageRequestFileName = 'story-language.request'   # FullShelfRequest.LanguageFileName on the app side
$StoreFakeFileName = 'store-fake.request'
$StoreFakeRequest = 'paid=three-little-pigs,gingerbread-man state=none price=$2.99 books=rich offer=gingerbread-man:1'
$ResultsDir = Split-Path $ResultFile
$AuthorOne = 'Test Author One'
$AuthorTwo = 'Test Author Two'
$OtherLanguageName = 'Espa' + [char]0x00F1 + 'ol'   # written with a code point: Windows PowerShell reads this BOM-less file as ANSI
$script:App = $null

function Start-AppWatch {
    $window = Wait-Until { Get-AppWindows 'DinoReader.App' | Select-Object -First 1 } 10 'FAIL Dino Reader is not running, or has no window'
    $script:App = Get-Process -Id $window.Current.ProcessId
    $script:App.Handle | Out-Null
    return "process $($script:App.Id)"
}

function Assert-AppAlive {
    if ($script:App -and $script:App.HasExited) { throw "FAIL the app died: process $($script:App.Id) ended" }
}

function Get-DinoWindow {
    Assert-AppAlive
    return Wait-Until { Get-AppWindows 'DinoReader.App' | Select-Object -First 1 } 5 'FAIL Dino Reader has no window'
}

function Restart-Dino {
    # The Store loads its books once per process, and an earlier check may have opened it, so a sale sent to that process would never reach the cards.
    Get-Process -Name DinoReader.App -ErrorAction SilentlyContinue | Stop-Process -Force
    Wait-Until { -not (Get-Process -Name DinoReader.App -ErrorAction SilentlyContinue) } 15 'FAIL the old Dino Reader process did not end' | Out-Null
    Start-PackagedApp (Get-InstalledPackage $PackageName)
    Wait-Until {
        try { $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1; $w -and (Find-UiaVisibleById $w 'GalleryTitle') -and (Find-UiaVisibleById $w 'StoryTile') } catch { $false }
    } 30 'FAIL the shelf did not show after the restart' | Out-Null
}

function Wait-VisibleId {
    # An element scrolled off the page has empty bounds: the keyboard focus scrolls it into view, and the wait goes on.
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

function Press-Id {
    param([string] $Id, [string] $Failure)
    Invoke-Uia (Wait-VisibleId $Id 15 $Failure)
}

function Find-HomeScroller {
    # The scroll view that holds the element $Id; nothing when the whole home fits.
    param([string] $Id)
    $element = Wait-Until { Find-UiaById (Get-DinoWindow) $Id } 20 "FAIL $Id is not on the store home"
    $walker = [System.Windows.Automation.TreeWalker]::RawViewWalker
    $node = $walker.GetParent($element)
    while ($node) {
        $pattern = $null
        if ($node.TryGetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern, [ref]$pattern) -and $pattern.Current.VerticallyScrollable) {
            return [pscustomobject]@{ Element = $node; Pattern = $pattern }
        }
        $node = $walker.GetParent($node)
    }
}

function Set-HomeScroll {
    # The store home keeps its scroll position, and what is off the page has no bounds to click. Moves the scroll view that holds the element $Id: 0 is the top, 100 the bottom. Nothing to do when the whole home fits.
    param([string] $Id, [double] $Percent)
    $scroller = Find-HomeScroller $Id
    if ($scroller) { $scroller.Pattern.SetScrollPercent([System.Windows.Automation.ScrollPattern]::NoScroll, $Percent) }
}

function Show-OnHome {
    # Scrolls the store home down from the top, a step at a time, until element $Id is clear of the scroll view's lower edge: the lower rows lie under a 1280 x 720 window, and a keyboard focus does not bring a "See all" (a label) up.
    param([string] $Id, [string] $Failure)
    for ($percent = 0; $percent -le 100; $percent += $HomeScrollStep) {
        Set-HomeScroll 'StoreAllBooks' $percent
        Start-Sleep -Milliseconds 500
        $element = Find-UiaVisibleById (Get-DinoWindow) $Id
        $scroller = Find-HomeScroller 'StoreAllBooks'
        $view = if ($scroller) { $scroller.Element } else { Get-DinoWindow }
        # A cut-off element may report only its visible part, which ends on the edge itself.
        if ($element -and ($element.Current.BoundingRectangle.Bottom -le $view.Current.BoundingRectangle.Bottom - $EdgeClearance)) { return }
        Assert-AppAlive
    }
    throw $Failure
}

function Set-Foreground {
    [NativeKeys]::SetForegroundWindow([IntPtr](Get-DinoWindow).Current.NativeWindowHandle) | Out-Null
}

function Send-Escape {
    Set-Foreground
    [NativeKeys]::keybd_event($VkEscape, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 120
    [NativeKeys]::keybd_event($VkEscape, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero)
}

function Set-ThreeStoryLanguages {
    $package = Get-InstalledPackage $PackageName
    $state = Join-Path $env:LOCALAPPDATA "Packages\$($package.PackageFamilyName)\LocalState"
    $trace = Join-Path $state $TraceFileName
    $sentAt = (Get-Date).TimeOfDay   # only trace lines stamped after the request count
    Set-Content -Path (Join-Path $state $LanguageRequestFileName) -Value 'en'
    $line = Wait-Until {
        if (-not (Test-Path $trace)) { return $null }
        @(Get-Content $trace) | Where-Object { $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d+) HOOK story-language' -and ([TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4].PadRight(3, '0').Substring(0, 3)) -ge $sentAt) } | Select-Object -Last 1
    } 30 'FAIL the story-language hook wrote no line (is the package a -p:DinoTestBooks=true build?)'
    if ($line -notmatch 'HOOK story-language ok en') { throw "FAIL $line" }
    return 'story languages en, es, ja'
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
    # Unlocks through the gate when the shelf is locked, then presses the corner's Store row.
    $unlocked = $false
    try { Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 3 'locked' | Out-Null; $unlocked = $true } catch { Assert-AppAlive }
    if (-not $unlocked) {
        Set-Foreground
        [NativeKeys]::Chord([byte[]](0x11, 0x4C))   # Ctrl+L
        Wait-Until { Find-UiaExact (Get-DinoWindow) 'Press and hold for 1 second' } 10 'FAIL Ctrl+L did not open the gate' | Out-Null
        Send-GateAnswer (Invoke-GateHold -FindRing { Find-UiaExact (Get-DinoWindow) 'Press and hold for 1 second' } -PackageName $PackageName)
        Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 'FAIL the gate did not unlock' | Out-Null
    }
    Press-Id 'GalleryStore' 'FAIL no Store row on the rail'
    Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 20 'FAIL the store home did not show' | Out-Null
}

function Save-RowsShot {
    param([string] $Name)
    $file = "store-rows-$Name.png"
    Set-Foreground
    Save-ClientScreenshot -Window (Get-DinoWindow) -Path (Join-Path $ResultsDir $file) -Width $WindowWidth -Height $WindowHeight | Out-Null
    return $file
}

function Wait-CountLine {
    # The All books count line: "4 books", or the number and the names of the filters that are on.
    param([string] $Pattern, [string] $Step)
    $script:CountSeen = 'none read'
    try {
        Wait-Until { $line = Find-UiaVisibleById (Get-DinoWindow) 'AllBooksCount'; if ($line) { $script:CountSeen = [string]$line.Current.Name; $script:CountSeen -match $Pattern } } 10 'x' | Out-Null
    } catch { throw "FAIL $Step : the count line is '$script:CountSeen', not /$Pattern/" }
    return "$Step '$script:CountSeen'"
}

function Open-RowAllBooks {
    # "See all" of a top row of the home.
    param([string] $SeeAll, [string] $Pattern, [string] $Step)
    Show-OnHome $SeeAll "FAIL no $SeeAll on the store home, at any scroll of it"
    Press-Id $SeeAll "FAIL no $SeeAll on the store home"
    Wait-VisibleId 'AllBooksBack' 15 "FAIL $Step : All books did not open" | Out-Null
    return Wait-CountLine $Pattern $Step
}

function Close-AllBooks {
    Press-Id 'AllBooksBack' 'FAIL no back button in All books'
    Wait-GoneId 'AllBooksBack' 15 'FAIL All books did not close'
}

function Get-PickRows {
    # The names of the writers' rows of the author list.
    $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'StoreAuthorPickRow')
    $window = Get-DinoWindow
    return @(Invoke-UiaSearch -What 'the writers rows' { $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition) | Where-Object { -not $_.Current.BoundingRectangle.IsEmpty } | ForEach-Object { $_.Current.Name } })
}

function Wait-PickRows {
    param([string[]] $Expected, [string] $Step)
    $wanted = $Expected -join ' | '
    $script:RowsSeen = 'none read'
    try { Wait-Until { $script:RowsSeen = @(Get-PickRows) -join ' | '; $script:RowsSeen -ceq $wanted } 10 'x' | Out-Null }
    catch { throw "FAIL $Step : the author list shows '$script:RowsSeen', not '$wanted'" }
}

function Find-PickRow {
    param([string] $Name)
    $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'StoreAuthorPickRow')
    $window = Get-DinoWindow
    return Invoke-UiaSearch -What 'a writer row' { $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition) | Where-Object { $_.Current.Name -ceq $Name } | Select-Object -First 1 }
}

function Open-AuthorPick {
    Press-Id 'FilterPanelAuthor' 'FAIL no Author row in the filter panel'
    Wait-VisibleId 'StoreAuthorPickEntry' 10 'FAIL the Author row did not open the author list' | Out-Null
}

function Set-PickSearch {
    param([string] $Text)
    $entry = Wait-VisibleId 'StoreAuthorPickEntry' 10 'FAIL no search field in the author list'
    $entry.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Text)
}

function Test-PickLanguageList {
    # The button is a MAUI Border, which UI Automation lists on Windows; it is clicked at its middle. The first Esc closes only the list of languages.
    $rect = (Wait-VisibleId 'StoreLanguageAuthorPick' 5 'FAIL no story-language button in the author list').Current.BoundingRectangle
    Set-Foreground
    Click-Screen ([int]($rect.X + $rect.Width / 2)) ([int]($rect.Y + $rect.Height / 2))
    Wait-Until { Find-UiaExact (Get-DinoWindow) $OtherLanguageName } 10 'FAIL the story-language button of the author list opened no list' | Out-Null
    $shot = Save-RowsShot '07-pick-languages'
    Send-Escape
    Wait-Until { -not (Find-UiaExact (Get-DinoWindow) $OtherLanguageName) } 10 'FAIL Esc did not close the language list' | Out-Null
    Wait-VisibleId 'StoreAuthorPickEntry' 3 'FAIL Esc left the author list together with the language list' | Out-Null
    return $shot
}

Invoke-Check -ResultFile $ResultFile -Body {
    try {
        Restart-Dino
        $notes = @(Start-AppWatch)
        $notes += "display $FullWidth x $FullHeight (ChangeDisplaySettings returned $(Set-ScreenResolution $FullWidth $FullHeight))"
        Initialize-NativeWindow
        $handle = [IntPtr](Get-DinoWindow).Current.NativeWindowHandle
        [NativeWindow]::Restore($handle)
        $size = [NativeWindow]::SizeClient($handle, 0, 0, $WindowWidth, $WindowHeight)
        if ($size[2] -ne $WindowWidth -or $size[3] -ne $WindowHeight) { throw "FAIL the window client area is $($size[2])x$($size[3])" }
        $notes += Set-ThreeStoryLanguages
        $notes += Send-StoreFake $StoreFakeRequest
        Open-StoreTab

        Set-HomeScroll 'StoreAllBooks' 0
        Wait-VisibleId 'StoreSeeAllOnOffer' 20 'FAIL the home shows no On offer row' | Out-Null
        $notes += Save-RowsShot '01-home-rows'
        $notes += Open-RowAllBooks 'StoreSeeAllOnOffer' '^1 book\b.+' 'On offer See all'
        $notes += Save-RowsShot '02-on-offer'
        Close-AllBooks
        $notes += Open-RowAllBooks 'StoreSeeAllPaperbacks' '^2 books\b.+' 'Paperbacks See all'
        $notes += Save-RowsShot '03-paperbacks'
        Press-Id 'FilterPanelClearAll' 'FAIL no Clear all in the panel with a filter on'
        $notes += Wait-CountLine '^4 books$' 'Clear all'

        Press-Id 'FilterPanelAge1to5' 'FAIL no 1-5 age chip in the panel'
        $notes += Wait-CountLine '^3 books\b.+' 'ages 1-5'
        $notes += Save-RowsShot '04-age-1-5'
        Press-Id 'FilterPanelAge1to5' 'FAIL the 1-5 age chip is gone'
        Wait-CountLine '^4 books$' 'ages 1-5 off' | Out-Null
        Press-Id 'FilterPanelAge6to9' 'FAIL no 6-9 age chip in the panel'
        $notes += Wait-CountLine '^1 book\b.+' 'ages 6-9'
        $notes += Save-RowsShot '05-age-6-9'
        Press-Id 'FilterPanelAge6to9' 'FAIL the 6-9 age chip is gone'
        Wait-CountLine '^4 books$' 'ages 6-9 off' | Out-Null

        Open-AuthorPick
        Wait-PickRows @("$AuthorOne, 2 books", "$AuthorTwo, 2 books") 'opening the author list'
        $notes += Save-RowsShot '06-author-list'
        $notes += Test-PickLanguageList
        Send-Escape
        Wait-GoneId 'StoreAuthorPickEntry' 10 'FAIL Esc did not close the author list'
        Wait-VisibleId 'FilterPanelAuthor' 5 'FAIL Esc in the author list closed the filter panel with it' | Out-Null
        Wait-CountLine '^4 books$' 'after Esc' | Out-Null

        Open-AuthorPick
        Press-Id 'StoreAuthorPickBack' 'FAIL no Back in the author list'
        Wait-GoneId 'StoreAuthorPickEntry' 10 'FAIL Back did not close the author list'
        Wait-CountLine '^4 books$' 'after Back' | Out-Null

        Open-AuthorPick
        Set-PickSearch 'two'
        Wait-PickRows @("$AuthorTwo, 2 books") 'a search for two'
        $notes += Save-RowsShot '08-author-search'
        Press-Id 'StoreAuthorPickClear' 'FAIL no x in the search field of the author list'
        Wait-PickRows @("$AuthorOne, 2 books", "$AuthorTwo, 2 books") 'after the x of the search field'
        Invoke-Uia (Wait-Until { Find-PickRow "$AuthorTwo, 2 books" } 10 "FAIL no row of $AuthorTwo")
        Wait-GoneId 'StoreAuthorPickEntry' 10 'FAIL picking a writer did not close the author list'
        $notes += Wait-CountLine "^2 books\b.+$AuthorTwo" 'picked writer'
        Wait-VisibleId 'FilterPanelAuthor' 10 'FAIL no Author row in the filter panel after picking a writer' | Out-Null   # brings it back if the panel scrolled
        Wait-Until { $row = Find-UiaVisibleById (Get-DinoWindow) 'FilterPanelAuthor'; $row -and$row.Current.Name -ceq "author, $AuthorTwo" } 10 "FAIL the Author row of the panel does not say 'author, $AuthorTwo'" | Out-Null
        $notes += Save-RowsShot '09-picked'
        Press-Id 'FilterPanelClearAll' 'FAIL no Clear all with a writer picked'
        $notes += Wait-CountLine '^4 books$' 'Clear all'
        $notes += Save-RowsShot '10-cleared'
        Close-AllBooks

        Assert-AppAlive
        "Windows store rows and filters: $($notes -join '; ')"
    } catch {
        $failure = $_.Exception.Message
        try {
            Save-Screen (Join-Path $ResultsDir 'store-rows-failed.png') | Out-Null
            $failure += ' | UI: ' + ((Get-VisibleNames (Get-DinoWindow) 60) -join ' / ')
        } catch { $failure += " | no picture or names of the window: $($_.Exception.Message)" }
        throw $failure
    }
}
