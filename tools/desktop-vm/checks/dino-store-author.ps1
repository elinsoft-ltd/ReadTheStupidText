# after: dino-launch
# Slice 776 part B (B1 to B3): a writer's page in the store on Windows, reached from the search and from a book's page. Opt-in (not in the default Dino list), like dino-store-search.
#   .\Invoke-DesktopTest.ps1 -App dino -Check dino-store-author -CopyOut <host folder>
# Data: the plain test store names no writers, so the store-fake request with books=rich (Testing/TestStore.cs, RichOf) gives "Test Author One" The Three Little Pigs and The Gingerbread Man, and "Test Author Two" the
# other two books. The store loads its books once per process, so the app is started again first. The story-language request file makes English, Spanish and Japanese the story languages, so the header has its language
# button. The guest is 1920 x 1080 and the Dino window has a client area of 1280 x 720. No network.
# Steps, each asserted and photographed (store-author-<nn>-<name>.png): 01 the writer's name typed in the search shows the author row; 02 the row opens the writer's page with the name, the count line and the two books;
# 03 Newest and 04 A-Z can be chosen; 05 the language list is open over the page; 06 the first Esc closed only the list; 07 the second Esc is back on the search results; 08 the page of The Three Little Pigs has
# "More by Test Author One" with the other book; 09 "See all" opens the writer's page; 10 Esc is back on the book's page.
# Not told apart: the order of Newest and of A-Z is the same for these two books (the test books have no date), so a sort is told by its chip being the chosen one; the order is asserted for A-Z.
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
$TraceFileName = 'window-trace.log'
$LanguageRequestFileName = 'story-language.request'   # FullShelfRequest.LanguageFileName on the app side
$StoreFakeFileName = 'store-fake.request'
$StoreFakeRequest = 'paid=all state=none price=$2.99 books=rich'
$ResultsDir = Split-Path $ResultFile
$Author = 'Test Author One'
$PigsTitle = 'The Three Little Pigs'
$OtherTitle = 'The Gingerbread Man'
$PigsStart = 'thr'
# Written with a code point: Windows PowerShell reads this BOM-less file as ANSI.
$CountLine = 'Author ' + [char]0x00B7 + ' 2 books'
$OtherLanguageName = 'Espa' + [char]0x00F1 + 'ol'   # a row of the language list; nothing else on the page has exactly this name
$MoreByHeading = "More by $Author"
$LikeHeading = 'If you like this one'
$SortIds = 'StoreAuthorSortPopular', 'StoreAuthorSortNewest', 'StoreAuthorSortAZ'
$ScrollStepPercent = 10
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
    # The Store loads its books once per process, and an earlier check already opened it, so a sale sent to that process would never reach the cards.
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

function Set-HomeScroll {
    # The store home keeps its scroll position (dino-onboarding, run before this check, leaves it scrolled down), and what is off the page has no bounds to click.
    # Moves the scroll view that holds the element $Id: 0 is the top (the search field), 100 the bottom (the All books row). Nothing to do when the whole home fits.
    param([string] $Id, [double] $Percent)
    $element = Wait-Until { Find-UiaById (Get-DinoWindow) $Id } 20 "FAIL $Id is not on the store home"
    $walker = [System.Windows.Automation.TreeWalker]::RawViewWalker
    $node = $walker.GetParent($element)
    while ($node) {
        $pattern = $null
        if ($node.TryGetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern, [ref]$pattern) -and $pattern.Current.VerticallyScrollable) {
            $pattern.SetScrollPercent([System.Windows.Automation.ScrollPattern]::NoScroll, $Percent)
            return
        }
        $node = $walker.GetParent($node)
    }
}

function Get-SeenAutomationIds {
    # Every automation id of the window, for a failure message; one with no bounds is marked.
    $window = Get-DinoWindow
    return @(Invoke-UiaSearch -What 'the automation ids' {
        $ids = foreach ($e in $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
            # An element that vanished mid-read is skipped: PowerShell reads its properties as $null, and a COM error throws.
            try {
                $id = $e.Current.AutomationId
                $bounds = $e.Current.BoundingRectangle
                if (-not $id -or $null -eq $bounds) { continue }
                if ($bounds.IsEmpty) { "$id (off screen)" } else { $id }
            } catch { continue }
        }
        $ids | Select-Object -Unique -First 80
    })
}

function Wait-GoneId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) $Id) } $TimeoutSec $Failure | Out-Null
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

function Send-Letters {
    # Real key presses, one per letter (ASCII letters only: the virtual key is the capital letter).
    param([string] $Text)
    Set-Foreground
    foreach ($letter in $Text.ToUpperInvariant().ToCharArray()) {
        [NativeKeys]::Chord([byte[]]([int]$letter))
        Start-Sleep -Milliseconds 60
    }
}

function Get-SearchText {
    $entry = Find-UiaById (Get-DinoWindow) 'StoreSearchEntry'
    if (-not $entry) { return $null }
    return $entry.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
}

function Wait-SearchText {
    param([string] $Expected, [string] $Step)
    try { Wait-Until { (Get-SearchText) -ieq $Expected } 10 'x' | Out-Null }
    catch {
        $held = [string](Get-SearchText)
        throw "FAIL $Step : the field holds '$held' (code points $((($held.ToCharArray() | ForEach-Object { [int]$_ }) -join ','))), not the $($Expected.Length) characters typed"
    }
}

function Get-StoryRows {
    $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'StoreSearchStory')
    $window = Get-DinoWindow
    return @(Invoke-UiaSearch -What 'the story rows' { $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition) | ForEach-Object { $_.Current.Name } })
}

function Get-FocusedElementText {
    # Who has the keyboard focus, for a failure message.
    try {
        $focused = [System.Windows.Automation.AutomationElement]::FocusedElement
        if (-not $focused) { return 'no element' }
        $current = $focused.Current
        return "automation id '$($current.AutomationId)', name '$($current.Name)', control type $($current.ControlType.ProgrammaticName)"
    } catch { return "an element that could not be read: $($_.Exception.Message)" }
}

function Wait-SearchFocus {
    param([string] $Failure)
    try {
        Wait-Until {
            $focused = [System.Windows.Automation.AutomationElement]::FocusedElement
            $focused -and $focused.Current.AutomationId -eq 'StoreSearchEntry'
        } 10 $Failure | Out-Null
    } catch {
        throw "$($_.Exception.Message); the focus is on $(Get-FocusedElementText)"
    }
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

function Test-WaitMet {
    # Waits for the condition as dino-store does: $false when the time runs out; a read that failed because the page was being drawn is polled again.
    param([scriptblock] $Condition, [int] $TimeoutSec)
    $deadline = (Get-Date).AddSeconds($TimeoutSec)
    while ((Get-Date) -lt $deadline) {
        try { if (& $Condition) { return $true } }
        catch {
            Assert-AppAlive
            $inner = $_.Exception
            while ($inner -and $inner -isnot [System.Windows.Automation.ElementNotAvailableException] -and $inner -isnot [System.Runtime.InteropServices.COMException]) { $inner = $inner.InnerException }
            if (-not $inner) { throw }
        }
        Start-Sleep -Milliseconds 500
    }
    return $false
}

function Open-StoreTab {
    # Unlocks through the gate when the shelf is locked, then presses the corner's Store row.
    if (-not (Test-WaitMet { Test-UnlockedCornerShown (Get-DinoWindow) } 3)) {
        Set-Foreground
        [NativeKeys]::Chord([byte[]](0x11, 0x4C))   # Ctrl+L
        Wait-Until { Find-UiaExact (Get-DinoWindow) 'Press and hold for 1 second' } 10 'FAIL Ctrl+L did not open the gate' | Out-Null
        Send-GateAnswer (Invoke-GateHold -FindRing { Find-UiaExact (Get-DinoWindow) 'Press and hold for 1 second' } -PackageName $PackageName)
        Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 'FAIL the gate did not unlock' | Out-Null
    }
    Invoke-Uia (Wait-VisibleId 'GalleryStore' 15 'FAIL no Store row on the rail')
    Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 20 'FAIL the store home did not show' | Out-Null
}

function Save-AuthorShot {
    param([string] $Name)
    $file = "store-author-$Name.png"
    Set-Foreground
    Save-ClientScreenshot -Window (Get-DinoWindow) -Path (Join-Path $ResultsDir $file) -Width $WindowWidth -Height $WindowHeight | Out-Null
    return $file
}

function Open-SearchFromHome {
    # A real mouse click on the field; the code focuses the text field itself, so no second click is made.
    $field = Wait-VisibleId 'StoreSearchHomeOpen' 15 'FAIL no search field on the store home'
    Set-Foreground
    $rect = $field.Current.BoundingRectangle
    Click-Screen ([int]($rect.X + $rect.Width / 2)) ([int]($rect.Y + $rect.Height / 2))
    Wait-VisibleId 'StoreSearchEntry' 10 'FAIL a click on the search field of the store home did not open the search' | Out-Null
    Wait-SearchFocus 'FAIL the search opened without the keyboard focus in its field'
}

function Find-Cards {
    # The laid-out book cards inside $Root only: the store home's cards, under the page, have the same id.
    param($Root)
    if (-not $Root) { return @() }
    $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'StoreCard')
    return @(Invoke-UiaSearch -What 'the book cards' { $Root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition) | Where-Object { -not $_.Current.BoundingRectangle.IsEmpty } })
}

function Test-CardTitle {
    # A card's name is its title, with its pill after a comma when it has one.
    param($Card, [string] $Title)
    $name = $Card.Current.Name
    return $name -ceq $Title -or $name.StartsWith("$Title, ", [StringComparison]::Ordinal)
}

function Get-AuthorCards {
    # The cards of the writer's page in reading order.
    return @(Find-Cards (Find-UiaById (Get-DinoWindow) 'StoreAuthorBooks') | Sort-Object { [int]$_.Current.BoundingRectangle.Top }, { [int]$_.Current.BoundingRectangle.Left })
}

function Wait-AuthorPage {
    # The writer's name and exactly the writer's two books.
    param([string] $Step)
    Wait-Until { $name = Find-UiaVisibleById (Get-DinoWindow) 'StoreAuthorName'; $name -and $name.Current.Name -ceq $Author } 10 "FAIL $Step : the page of '$Author' did not show" | Out-Null
    try {
        Wait-Until {
            $cards = @(Get-AuthorCards)
            $cards.Count -eq 2 -and @($cards | Where-Object { Test-CardTitle $_ $PigsTitle }).Count -eq 1 -and @($cards | Where-Object { Test-CardTitle $_ $OtherTitle }).Count -eq 1
        } 10 'x' | Out-Null
    } catch { throw "FAIL $Step : the page of '$Author' shows '$((Get-AuthorCards | ForEach-Object { $_.Current.Name }) -join "', '")', not its two books" }
}

function Assert-CountLine {
    $shown = [string](Wait-VisibleId 'StoreAuthorCount' 5 'FAIL the page of the writer has no count line').Current.Name
    if ($shown -cne $CountLine) {
        throw "FAIL the count line is '$shown' (code points $((($shown.ToCharArray() | ForEach-Object { [int]$_ }) -join ','))), not '$CountLine'"
    }
    return "count line '$shown'"
}

function Select-Sort {
    # Presses a sort chip; the chosen chip, and no other, has a help text.
    param([string] $Id)
    Invoke-Uia (Wait-VisibleId $Id 10 "FAIL no sort chip $Id")
    Wait-Until {
        $chosen = @($SortIds | Where-Object { $chip = Find-UiaVisibleById (Get-DinoWindow) $_; $chip -and $chip.Current.HelpText })
        $chosen.Count -eq 1 -and $chosen[0] -eq $Id
    } 10 "FAIL $Id is not the one chosen sort after it was pressed" | Out-Null
    Wait-AuthorPage "after $Id"
}

function Open-AuthorLanguageList {
    # The button is a MAUI Border with no id, and the search page under this one has the same button at the same place: it is pressed by its place, the header's right end, level with this page's Back.
    $entry = Find-UiaById (Get-DinoWindow) 'StoreSearchEntry'
    $back = (Wait-VisibleId 'StoreAuthorBack' 5 'FAIL no back button on the page of the writer').Current.BoundingRectangle
    $right = if ($entry -and -not $entry.Current.BoundingRectangle.IsEmpty) { $entry.Current.BoundingRectangle.Right - 27 } else { $WindowWidth - 40 }
    $x = [int]$right
    $y = [int]($back.Y + $back.Height / 2)
    Set-Foreground
    Click-Screen $x $y
    Wait-Until { Find-UiaExact (Get-DinoWindow) $OtherLanguageName } 10 "FAIL the language button of the writer's page (pressed at $x,$y) opened no list" | Out-Null
    return "language button pressed at $x,$y"
}

function Wait-BookPage {
    param([string] $Step)
    Wait-VisibleId 'StoreBookBack' 15 "FAIL $Step : no book page" | Out-Null
    Wait-Until { $title = Find-UiaById (Get-DinoWindow) 'StoreBookTitle'; $title -and $title.Current.Name -ceq $PigsTitle } 10 "FAIL $Step : the book page is not the one of '$PigsTitle'" | Out-Null
}

function Get-ScrollHolder {
    # The nearest scroll view around an element.
    param($Element)
    $walker = [System.Windows.Automation.TreeWalker]::RawViewWalker
    $node = $walker.GetParent($Element)
    while ($node) {
        $pattern = $null
        if ($node.TryGetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern, [ref]$pattern)) { return $node }
        $node = $walker.GetParent($node)
    }
    throw 'FAIL the "More by" row is in no scroll view'
}

function Find-MoreByCard {
    # The other book's card, whole on the screen in the "More by" row: under that heading and above the next one. $null while it is not.
    param($Page)
    $heading = Find-UiaExact $Page $MoreByHeading
    if (-not $heading) { return $null }
    $pageBounds = $Page.Current.BoundingRectangle
    $next = Find-UiaExact $Page $LikeHeading
    $top = $heading.Current.BoundingRectangle.Bottom
    $bottom = if ($next) { $next.Current.BoundingRectangle.Top } else { $pageBounds.Bottom }
    return Find-Cards $Page | Where-Object { $r = $_.Current.BoundingRectangle; (Test-CardTitle $_ $OtherTitle) -and $r.Top -ge $top -and $r.Bottom -le $bottom -and $r.Bottom -lt $pageBounds.Bottom } | Select-Object -First 1
}

function Show-MoreByRow {
    # Scrolls the book's page down in small steps until the row is whole on screen. By the scroll view itself: the mouse wheel over a sideways row would turn that row.
    $seeAll = Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreBookAuthorSeeAll' } 10 "FAIL the page of '$PigsTitle' has no See all beside '$MoreByHeading'"
    $page = Get-ScrollHolder $seeAll
    $scroll = $page.GetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern)
    for ($percent = 0; $percent -le 100; $percent += $ScrollStepPercent) {
        if ($scroll.Current.VerticallyScrollable) { $scroll.SetScrollPercent([System.Windows.Automation.ScrollPattern]::NoScroll, $percent) }
        if (Test-WaitMet { Find-MoreByCard $page } 1) { return }
    }
    throw "FAIL the page of '$PigsTitle' shows no '$MoreByHeading' row with a card of '$OtherTitle'"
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
        Open-SearchFromHome
        Send-Letters $Author
        Wait-SearchText $Author 'typing the name of the writer'
        Wait-Until { $row = Find-UiaVisibleById (Get-DinoWindow) 'StoreSearchAuthor'; $row -and $row.Current.Name -ceq $Author } 10 "FAIL typing '$Author' did not show the writer's row" | Out-Null
        $notes += Save-AuthorShot '01-author-row'

        Invoke-Uia (Wait-VisibleId 'StoreSearchAuthor' 5 'FAIL the row of the writer is gone')
        Wait-AuthorPage 'from the search'
        $notes += Save-AuthorShot '02-author-page'
        $notes += Assert-CountLine

        Select-Sort 'StoreAuthorSortNewest'
        $notes += Save-AuthorShot '03-newest'
        Select-Sort 'StoreAuthorSortAZ'
        Wait-Until { $first = Get-AuthorCards | Select-Object -First 1; $first -and (Test-CardTitle $first $OtherTitle) } 10 "FAIL sorted by title, '$OtherTitle' is not the first book" | Out-Null
        $notes += Save-AuthorShot '04-a-z'

        $notes += Open-AuthorLanguageList
        $notes += Save-AuthorShot '05-language-list'
        Send-Escape
        Wait-Until { -not (Find-UiaExact (Get-DinoWindow) $OtherLanguageName) } 10 'FAIL the first Esc did not close the language list' | Out-Null
        if (Test-WaitMet { -not (Find-UiaVisibleById (Get-DinoWindow) 'StoreAuthorName') } 2) { throw 'FAIL the first Esc left the page of the writer together with the language list' }
        $notes += Save-AuthorShot '06-esc-list'

        Send-Escape
        Wait-GoneId 'StoreAuthorName' 10 'FAIL the second Esc did not leave the page of the writer'
        Wait-VisibleId 'StoreSearchAuthor' 10 'FAIL the search results are not there after Esc left the page of the writer' | Out-Null
        Wait-SearchText $Author 'after the second Esc'
        $notes += Save-AuthorShot '07-esc-search'

        # The search finds a story by its title only, so the book is looked up by its own.
        Invoke-Uia (Wait-VisibleId 'StoreSearchClear' 5 'FAIL no Clear button with text in the field')
        Wait-SearchText '' 'Clear'
        Wait-SearchFocus 'FAIL Clear did not give the field the keyboard focus back'
        Send-Letters $PigsStart
        Wait-SearchText $PigsStart 'typing a title'
        Wait-Until { $rows = @(Get-StoryRows); $rows.Count -eq 1 -and $rows[0].StartsWith($PigsTitle, [StringComparison]::Ordinal) } 10 "FAIL typing '$PigsStart' did not show the one story row of '$PigsTitle'" | Out-Null
        Invoke-Uia (Wait-VisibleId 'StoreSearchStory' 5 'FAIL the story row is gone')
        Wait-BookPage 'from the search'
        Show-MoreByRow
        $notes += Save-AuthorShot '08-more-by'

        Set-Foreground
        Invoke-Uia (Wait-VisibleId 'StoreBookAuthorSeeAll' 5 'FAIL See all is not on screen')
        Wait-AuthorPage 'from See all'
        Wait-GoneId 'StoreBookBack' 10 'FAIL the book page is still open after See all'
        $notes += Save-AuthorShot '09-see-all'

        Send-Escape
        Wait-GoneId 'StoreAuthorName' 10 'FAIL Esc did not leave the page of the writer opened from See all'
        Wait-BookPage 'after Esc left the page of the writer'
        $notes += Save-AuthorShot '10-esc-book'

        Assert-AppAlive
        "Windows store author page: $($notes -join '; ')"
    } catch {
        $failure = $_.Exception.Message
        try {
            Save-Screen (Join-Path $ResultsDir 'store-author-failed.png') | Out-Null
            $failure += ' | UI: ' + ((Get-VisibleNames (Get-DinoWindow) 60) -join ' / ')
            $failure += ' | automation ids: ' + ((Get-SeenAutomationIds) -join ', ')
        } catch { $failure += " | no picture or names of the window: $($_.Exception.Message)" }
        throw $failure
    }
}
