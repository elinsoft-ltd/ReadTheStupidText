# after: dino-launch
# Slice 769 item A7: does the Left arrow turn back from the second story page to the first? Opt-in, not in the default list. Run it with:
#   pwsh -NoProfile -File tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check dino-left-back
# In one run on 2026-12-28 eight Left presses about 1.3 s apart were all logged as used, yet The Three Little Pigs still showed the Pip page (story page 2). This check only reproduces that.
# Left goes back one SENTENCE. Every case starts on the last sentence of the Pip page (the third), so three steps back show page 1. Each case opens the book again, so one case never decides the next.
# Four cases, each with its own PASS or FAIL line: reading, slow presses; reading, quick presses; paused; and just opened, with the first Left sent while the read is being started.
# A book always opens on page 1, so the last case first sends quick Right presses to get to the Pip page; each of them starts the read again, which is what keeps it loading.
# A case passes when page 1's words show at any moment after a Left press. A failure prints every press: when it was sent, and the page and the play button as last seen before the next press.
# The app writes no current-sentence line (window-trace.log holds only keyboard lines and no Debug hook gives the sentence), and no product hook is added for it, so a failure lists the page and play button instead.
# The VM has no sound pack: each piece of text is shown for a moment instead of spoken, and the read goes on by itself. The text is ASCII on purpose (Windows PowerShell 5.1 reads a BOM-less file as ANSI).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$BookId = '966400017c494fb5b045786f53852c9e'   # The Three Little Pigs (content/dino/three-little-pigs/book.json)
$BookTitle = 'The Three Little Pigs'
$RequestFileName = 'open-book.request'
$TraceFileName = 'window-trace.log'
$FirstPageText = 'Once upon a time'
$PipPageText = 'Pip was in a big hurry'
$ThirdPageText = 'Pop wanted to play too'
$ModeNames = 'Picture only', 'Picture + text', 'Text only'
$TextMode = 'Picture + text'   # the page's words are only in the UI tree in this mode
$MaxLeftPresses = 8
$MaxSetupPresses = 12
$PipLastSentence = 5     # from 0: page 1 holds sentences 0 to 2, the Pip page 3 to 5
$SlowSpacingMs = 1300
$QuickSpacingMs = 300
$KeyDownMs = 60
$LookPauseMs = 40
$EarlyWaitMs = 1500      # how long the just-opened case waits for a state other than 'reading' before its first Left
$AfterLastPressMs = 3000 # the app can be busy for seconds after a read starts, so quick presses may show late
$VkSpace = 0x20; $VkEscape = 0x1B; $VkLeft = 0x25; $VkRight = 0x27

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'Dino Reader is not running' }
    return $w
}

function Get-TraceSince {
    # The trace lines stamped at or after $From that match. By time, not by count: the app trims the trace.
    param($Package, [TimeSpan] $From, [string] $Pattern)
    $path = Join-Path $env:LOCALAPPDATA "Packages\$($Package.PackageFamilyName)\LocalState\$TraceFileName"
    if (-not (Test-Path $path)) { return @() }
    return @(Get-Content $path | Where-Object {
        $_ -match $Pattern -and $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d{3})' -and
        [TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4]) -ge $From
    })
}

function Request-OpenBook {
    # Asks the app to open the book (it leaves an open reading page first) and returns its answer line.
    param($Package)
    $sentAt = (Get-Date).TimeOfDay
    Set-Content -Path (Join-Path $env:LOCALAPPDATA "Packages\$($Package.PackageFamilyName)\LocalState\$RequestFileName") -Value $BookId
    return Wait-Until { Get-TraceSince $Package $sentAt 'HOOK open-book' | Select-Object -Last 1 } 40 'the open-book hook wrote no line (is the package a -p:DinoTestBooks=true build?)'
}

function Unlock-Shelf {
    # The real gate (hold, then the sum), never a bypass.
    Enter-KidsShelf
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryLock' } 15 'the lock is not on the shelf')
    $ring = { Wait-Until { Find-UiaExact (Get-DinoWindow) 'Press and hold for 1 second' } 15 'the gate did not open' }
    $answer = [string](Invoke-GateHold -FindRing $ring -PackageName $PackageName -HoldMs 3500)
    $key = Find-UiaExact (Get-DinoWindow) $answer 'Button'
    if (-not $key) { throw "no answer key $answer on the gate" }
    Invoke-Uia $key
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'LockChip' } 15 'the shelf did not unlock after the gate' | Out-Null
}

function Find-BookCard {
    # The book's card in the All books grid (a card's name starts with the book's title).
    $grid = Find-UiaById (Get-DinoWindow) 'AllBooksGrid'
    if (-not $grid) { return $null }
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, 'StoreCard')
    return $grid.FindAll($script:TreeScope::Descendants, $cond) | Where-Object { $_.Current.Name -like "$BookTitle*" -and -not $_.Current.BoundingRectangle.IsEmpty } | Select-Object -First 1
}

function Get-BookFromStore {
    # dino-onboarding shelves two of the test store's four free books, not always this one.
    Unlock-Shelf
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryStore' } 15 'no Store tab in the rail')
    Invoke-Uia (Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 30 'the Store did not show its All books button')
    Invoke-Uia (Wait-Until { Find-BookCard } 30 "All books has no card named $BookTitle")
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'StoreBookBack' } 15 'the page of the book did not open' | Out-Null
    Invoke-Uia (Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreRowGet' } 15 'the page of the book has no Get button')
    Wait-Until { -not (Find-UiaById (Get-DinoWindow) 'StoreRowGet') } 45 'the book did not reach the shelf' | Out-Null
    Invoke-Uia (Find-UiaVisibleById (Get-DinoWindow) 'StoreBookBack')
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'AllBooksBack' } 15 'the page of the book did not close')
    Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) 'AllBooksBack') } 15 'All books did not close' | Out-Null
}

function Open-Book {
    param($Package)
    $line = Request-OpenBook $Package
    if ($line -match 'HOOK open-book failed no book') {
        Get-BookFromStore
        Enter-KidsShelf
        $line = Request-OpenBook $Package
    }
    if ($line -notmatch 'HOOK open-book ok ') { throw "the book did not open: $line" }
}

function Get-ReadingState {
    # What the play button says: 'reading' (it shows Pause), 'stopped' (it shows Play) or 'loading' (neither).
    $window = Get-DinoWindow
    if (Find-UiaExact $window 'Pause') { return 'reading' }
    if (Find-UiaExact $window 'Play') { return 'stopped' }
    return 'loading'
}

function Get-PageText {
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, 'StoryText')
    $names = foreach ($label in (Get-DinoWindow).FindAll($script:TreeScope::Descendants, $cond)) { try { $label.Current.Name } catch { $null = $_ } }
    return (@($names | Where-Object { $_ }) -join ' ')
}

function Get-Look {
    # The page and the play button now. The UI tree can change under a search, so a look that throws says so instead of ending the case.
    try {
        $text = Get-PageText
        return @{ Text = $text; State = (Get-ReadingState) }
    } catch { return @{ Text = ''; State = "no look: $($_.Exception.Message)" } }
}

function Format-Look {
    param($Look)
    $start = if ($Look.Text) { "'$($Look.Text.Substring(0, [Math]::Min(30, $Look.Text.Length)))'" } else { '(no story text)' }
    return "$start, $($Look.State)"
}

function Wait-Quick {
    # Wait-Until looks only every 500 ms, too slow for a read that moves on by itself.
    param([scriptblock] $Condition, [int] $TimeoutSec, [string] $Failure)
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    while ($watch.Elapsed.TotalSeconds -lt $TimeoutSec) {
        if (& $Condition) { return }
        Start-Sleep -Milliseconds $LookPauseMs
    }
    throw "$Failure (waited $TimeoutSec s; the page shows $(Format-Look (Get-Look)))"
}

function Send-Key {
    param([byte] $Key)
    [NativeKeys]::SetForegroundWindow([IntPtr](Get-DinoWindow).Current.NativeWindowHandle) | Out-Null
    [NativeKeys]::keybd_event($Key, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds $KeyDownMs
    [NativeKeys]::keybd_event($Key, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero)
}

function Test-PipPage {
    $text = Get-PageText
    return ($text -like "*$PipPageText*" -and $text -notlike "*$FirstPageText*")
}

function Suspend-Reading {
    # A book that was just opened starts by itself: wait for that, press Space once, and wait for Play.
    Wait-Quick { (Get-ReadingState) -eq 'reading' } 20 'the book did not start reading when it was opened'
    Send-Key $VkSpace
    Wait-Quick { (Get-ReadingState) -eq 'stopped' } 10 'the book did not pause'
}

function Step-UntilText {
    # Paused: one key at a time until $Text shows. The next press waits for the app's own line and for the page to have had time to change, so the mark never goes further than wanted.
    param($Package, [byte] $Key, [string] $KeyName, [string] $Text)
    for ($press = 0; $press -lt $MaxSetupPresses; $press++) {
        if ((Get-PageText) -like "*$Text*") { return }
        $sentAt = (Get-Date).TimeOfDay
        Send-Key $Key
        Wait-Quick { @(Get-TraceSince $Package $sentAt "Dino keyboard: $KeyName used").Count -gt 0 } 10 "the app did not use the $KeyName key"
        Start-Sleep -Milliseconds 300
    }
    throw "'$Text' did not show after $MaxSetupPresses $KeyName presses while paused; the page shows $(Format-Look (Get-Look))"
}

function Set-PausedOnPipPage {
    # On to page 3 and one step back: the mark is then on the last sentence of the Pip page, wherever the read had got to.
    param($Package)
    Open-Book $Package
    Suspend-Reading
    Step-UntilText $Package $VkRight 'Right' $ThirdPageText
    Step-UntilText $Package $VkLeft 'Left' $PipPageText
    Wait-Quick { Test-PipPage } 5 'the Pip page is not the only page in the UI tree'
}

function Set-ReadingOnPipPage {
    param($Package)
    Set-PausedOnPipPage $Package
    Send-Key $VkSpace
    Wait-Quick { (Get-ReadingState) -eq 'reading' } 10 'the book did not start reading from the Pip page'
}

function Set-JustOpenedOnPipPage {
    param($Package)
    Open-Book $Package
    Wait-Quick { (Get-PageText) -like "*$FirstPageText*" } 20 'the book just opened does not show page 1'   # the page takes no arrow key before its words are up
    for ($i = 0; $i -lt $PipLastSentence; $i++) { Send-Key $VkRight }
    Wait-Quick { Test-PipPage } 10 'the quick Right presses did not get to the Pip page'
}

function Watch-ForFirstPage {
    # Looks at the page until $Until ms on the case's watch; the last look goes into $Entry. True as soon as page 1's words show.
    param($Entry, $Watch, [int] $Until)
    do {
        $Entry.Look = Get-Look
        if ($Entry.Look.Text -like "*$FirstPageText*") { return $true }
        Start-Sleep -Milliseconds $LookPauseMs
    } while ($Watch.ElapsedMilliseconds -lt $Until)
    return $false
}

function Invoke-LeftPresses {
    # Up to $MaxLeftPresses presses, $SpacingMs from one to the next (looks included). Returns the presses and whether page 1 showed.
    param([int] $SpacingMs, [switch] $EarlyFirst)
    $presses = New-Object System.Collections.ArrayList
    $firstState = $null
    if ($EarlyFirst) {
        # The first Left goes out the moment the play button stops saying Pause (a read being started shows neither); none within $EarlyWaitMs and it goes anyway, and the case's line says so.
        $early = [System.Diagnostics.Stopwatch]::StartNew()
        do { $firstState = Get-ReadingState; if ($firstState -ne 'reading') { break }; Start-Sleep -Milliseconds $LookPauseMs } while ($early.ElapsedMilliseconds -lt $EarlyWaitMs)
    }
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    for ($n = 1; $n -le $MaxLeftPresses; $n++) {
        $entry = @{ Number = $n; At = [int]$watch.ElapsedMilliseconds; Look = $null }
        [void]$presses.Add($entry)
        Send-Key $VkLeft
        $lookFor = if ($n -eq $MaxLeftPresses) { [Math]::Max($SpacingMs, $AfterLastPressMs) } else { $SpacingMs }
        if (Watch-ForFirstPage $entry $watch ($entry.At + $lookFor)) { return @{ Shown = $true; Presses = $presses; TookMs = [int]$watch.ElapsedMilliseconds; FirstState = $firstState } }
    }
    return @{ Shown = $false; Presses = $presses; TookMs = [int]$watch.ElapsedMilliseconds; FirstState = $firstState }
}

function Format-Seconds {
    param([int] $Ms)
    return ($Ms / 1000.0).ToString('0.00', [Globalization.CultureInfo]::InvariantCulture) + ' s'
}

function Get-CaseLine {
    # One case: get into its state, press Left, and say what happened. It never throws, so the other cases still run.
    param($Package, $Case)
    try { & $Case.Enter $Package }
    catch { return "FAIL $($Case.Name): the case could not be set up, Left was not tested: $($_.Exception.Message)" }
    $sentAt = (Get-Date).TimeOfDay
    try {
        $before = Get-Look
        $run = if ($Case.EarlyFirst) { Invoke-LeftPresses $Case.SpacingMs -EarlyFirst } else { Invoke-LeftPresses $Case.SpacingMs }
        $used = @(Get-TraceSince $Package $sentAt 'Dino keyboard: Left used').Count
    } catch { return "FAIL $($Case.Name): $($_.Exception.Message)" }
    $facts = "before the first press $(Format-Look $before); the app logged $used of $($run.Presses.Count) Left presses as used"
    if ($Case.EarlyFirst) {
        $facts += if ($run.FirstState -and $run.FirstState -ne 'reading') { "; the first Left was sent while the play button showed '$($run.FirstState)'" }
                  else { "; the state was already 'reading' at the first Left, so the loading state was NOT tested here" }
    }
    if ($run.Shown) { return "PASS $($Case.Name): page 1 showed $(Format-Seconds $run.TookMs) after the first press, at press $($run.Presses.Count); $facts" }
    $list = foreach ($press in $run.Presses) { "  press $($press.Number) at $(Format-Seconds $press.At): $(Format-Look $press.Look)" }
    return (@("FAIL $($Case.Name): page 1 never showed; $facts") + $list) -join [Environment]::NewLine
}

function Get-Mode {
    foreach ($mode in $ModeNames) {
        $cell = Find-UiaByName -Root (Get-DinoWindow) -Name $mode
        if ($cell -and $cell.Current.Name -match 'Selected') { return $mode }
    }
    return $null
}

function Set-Mode {
    param([string] $Mode)
    if ((Get-Mode) -eq $Mode) { return }
    Invoke-Uia (Find-UiaByName -Root (Get-DinoWindow) -Name $Mode)
    Wait-Until { (Get-Mode) -eq $Mode } 10 "the '$Mode' view never reported Selected" | Out-Null
}

function Exit-Book {
    # Puts the view back (it is saved with the book) and leaves for the locked shelf, where dino-launch left the app.
    param([string] $OriginalMode)
    if (-not (Find-UiaById (Get-DinoWindow) 'ReadingTransport')) { return }
    if ($OriginalMode) { Set-Mode $OriginalMode }
    Send-Key $VkEscape
    Wait-Until { -not (Find-UiaById (Get-DinoWindow) 'ReadingTransport') } 10 'Esc did not leave the reading page' | Out-Null
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryLock' } 10 'Esc did not return to the shelf' | Out-Null
}

$Cases = @(
    @{ Name = 'reading, presses 1.3 s apart'; SpacingMs = $SlowSpacingMs; Enter = ${function:Set-ReadingOnPipPage} }
    @{ Name = 'reading, presses 0.3 s apart'; SpacingMs = $QuickSpacingMs; Enter = ${function:Set-ReadingOnPipPage} }
    @{ Name = 'paused, presses 1.3 s apart'; SpacingMs = $SlowSpacingMs; Enter = ${function:Set-PausedOnPipPage} }
    @{ Name = 'just opened, presses 0.3 s apart, first Left while not yet reading'; SpacingMs = $QuickSpacingMs; EarlyFirst = $true; Enter = ${function:Set-JustOpenedOnPipPage} }
)

Invoke-Check -ResultFile $ResultFile -Body {
    $package = Get-InstalledPackage $PackageName
    $originalMode = $null
    $cleanup = ''
    Enter-KidsShelf
    try {
        Open-Book $package
        Wait-Until { Find-UiaById (Get-DinoWindow) 'ReadingTransport' } 20 'FAIL the reading page did not open' | Out-Null
        $originalMode = Get-Mode
        Set-Mode $TextMode
        $lines = foreach ($case in $Cases) { Get-CaseLine $package $case }
    } finally {
        try { Exit-Book $originalMode } catch { $cleanup = "$([Environment]::NewLine)the check could not leave the book: $($_.Exception.Message)" }
    }
    $report = (@($lines) -join [Environment]::NewLine) + $cleanup
    if (@($lines | Where-Object { $_ -like 'FAIL *' }).Count -or $cleanup) { throw ([Environment]::NewLine + $report) }
    $report
}
