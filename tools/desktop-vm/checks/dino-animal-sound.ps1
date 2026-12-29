# after: dino-launch
# Slice 760 item 14: an animal's recording inside a voiced read on the Windows package. Opt-in, not in the default list. Run it with:
#   pwsh -NoProfile -File tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check dino-animal-sound
# It opens The Three Little Pigs, starts the read two sentences before Pip's "Not by the hair of my chinny chin chin!" on page 5 (the pig's recording comes right after those words) and lets the book read on to page 6 with no key pressed.
# WHAT A PASS PROVES: the app copied the pig's recording from the package into its cache folder, the read went past the recording's place on its own, and the file was there the whole time and some seconds later. The app deletes the
# file when the player cannot play it (ReadingSession.Premade.cs, ApplyClipEnded and PlayClip), so a file that stays means the player raised no failure.
# WHAT IT DOES NOT PROVE: that a sound came out (nobody hears it), nor that the player reached the end of the recording: the Release package writes no line that names the clip, so a build that skips the pig's place without playing passes too.
# The VM has no sound device. When the player fails for that reason alone the app deletes the file and this check FAILS; the message then says so. That failure is about the VM, and the check has to run on a PC with a sound device to say anything
# about the app. The rule is not loosened for it.
# No sound pack is needed: with none, each piece of text is shown for a moment instead of spoken, and the animals' recordings are in the package itself. The text is ASCII on purpose (Windows PowerShell 5.1 reads a BOM-less file as ANSI).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$BookId = '966400017c494fb5b045786f53852c9e'   # The Three Little Pigs (content/dino/three-little-pigs/book.json)
$BookTitle = 'The Three Little Pigs'
$RequestFileName = 'open-book.request'
$TraceFileName = 'window-trace.log'
$ClipFolderPattern = 'animal-sounds-*'   # AnimalClipFiles.Folder: animal-sounds-<app version>
$ClipFileName = 'pig.m4a'
$StartSentence = 16     # from 0: "Knock, knock, knock!"; the pig's recording is inside sentence 18
$LeftPresses = 12       # a paused book stops at its first sentence, so more presses than needed do no harm
$ClipPageText = 'He grinned when he saw the straw house'   # only on page 5
$NextPageText = 'the straw house blew away'                # only on page 6
$ReadOnSeconds = 60
$KeepSeconds = 5        # how long after the page turn the file must still be there
$SoundNoteIds = 'ReadingAudioStatus', 'ReadingSoundNote'
$VkSpace = 0x20; $VkLeft = 0x25; $VkRight = 0x27

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'FAIL Dino Reader is not running' }
    return $w
}

function Get-SoundDeviceText {
    $names = @(Get-CimInstance Win32_SoundDevice -ErrorAction SilentlyContinue | ForEach-Object { $_.Name })
    if ($names.Count) { return "sound device: $($names -join ', ')" }
    return 'sound device: none'
}

function Get-ClipFile {
    # The pig's recording in the package's cache, or nothing. The folder is looked for by name: where MAUI puts the cache inside the package's data folder is not this check's business.
    param($Package)
    $root = Join-Path $env:LOCALAPPDATA "Packages\$($Package.PackageFamilyName)"
    foreach ($folder in @(Get-ChildItem $root -Recurse -Directory -Filter $ClipFolderPattern -ErrorAction SilentlyContinue)) {
        $file = Get-Item (Join-Path $folder.FullName $ClipFileName) -ErrorAction SilentlyContinue
        if ($file) { return $file }
    }
    return $null
}

function Request-OpenBook {
    # Asks the app to open the book and returns its answer line. Only a line stamped after the request counts (the app trims the trace, so a line count would hide new lines).
    param($Package)
    $state = Join-Path $env:LOCALAPPDATA "Packages\$($Package.PackageFamilyName)\LocalState"
    $trace = Join-Path $state $TraceFileName
    $sentAt = (Get-Date).TimeOfDay
    Set-Content -Path (Join-Path $state $RequestFileName) -Value $BookId
    return Wait-Until {
        if (-not (Test-Path $trace)) { return $null }
        @(Get-Content $trace) | Where-Object { $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d+) HOOK open-book' -and ([TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4].PadRight(3, '0').Substring(0, 3)) -ge $sentAt) } | Select-Object -Last 1
    } 40 'FAIL the open-book hook wrote no line (is the package a -p:DinoTestBooks=true build?)'
}

function Unlock-Shelf {
    # The real gate (hold, then the sum), never a bypass.
    Enter-KidsShelf
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryLock' } 15 'FAIL the lock is not on the shelf')
    $ring = { Wait-Until { Find-UiaExact (Get-DinoWindow) 'Press and hold for 2 seconds' } 15 'FAIL the gate did not open' }
    $answer = [string](Invoke-GateHold -FindRing $ring -PackageName $PackageName -HoldMs 3500)
    $key = Find-UiaExact (Get-DinoWindow) $answer 'Button'
    if (-not $key) { throw "FAIL no answer key $answer on the gate" }
    Invoke-Uia $key
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'LockChip' } 15 'FAIL the shelf did not unlock after the gate' | Out-Null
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
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryStore' } 15 'FAIL no Store tab in the rail')
    Invoke-Uia (Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 30 'FAIL the Store did not show its All books button')
    Invoke-Uia (Wait-Until { Find-BookCard } 30 "FAIL All books has no card named $BookTitle")
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'StoreBookBack' } 15 'FAIL the page of the book did not open' | Out-Null
    Invoke-Uia (Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreRowGet' } 15 'FAIL the page of the book has no Get button')
    Wait-Until { -not (Find-UiaById (Get-DinoWindow) 'StoreRowGet') } 45 'FAIL the book did not reach the shelf' | Out-Null
    Invoke-Uia (Find-UiaVisibleById (Get-DinoWindow) 'StoreBookBack')
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'AllBooksBack' } 15 'FAIL the page of the book did not close')
    Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) 'AllBooksBack') } 15 'FAIL All books did not close' | Out-Null
}

function Open-Book {
    param($Package)
    Enter-KidsShelf
    $line = Request-OpenBook $Package
    if ($line -match 'HOOK open-book failed no book') {
        Get-BookFromStore
        Enter-KidsShelf
        $line = Request-OpenBook $Package
    }
    if ($line -notmatch 'HOOK open-book ok ') { throw "FAIL $line" }
    Wait-Until { Find-UiaById (Get-DinoWindow) 'ReadingTransport' } 20 'FAIL the reading page did not open' | Out-Null
}

function Get-ReadingState {
    # What the play button says: 'reading' (it shows Pause), 'stopped' (it shows Play) or 'loading'.
    $window = Get-DinoWindow
    if (Find-UiaExact $window 'Pause') { return 'reading' }
    if (Find-UiaExact $window 'Play') { return 'stopped' }
    return 'loading'
}

function Send-Key {
    param([byte] $Key)
    [NativeKeys]::SetForegroundWindow([IntPtr](Get-DinoWindow).Current.NativeWindowHandle) | Out-Null
    [NativeKeys]::Chord($Key)
    Start-Sleep -Milliseconds 50   # two presses stay two
}

function Suspend-Reading {
    # A book that was just opened starts by itself: wait for that, press Space once, and wait for Play.
    Wait-Until { (Get-ReadingState) -eq 'reading' } 20 'FAIL the book did not start reading when it was opened' | Out-Null
    Send-Key $VkSpace
    Wait-Until { (Get-ReadingState) -eq 'stopped' } 10 'FAIL the book did not pause' | Out-Null
}

function Set-PictureTextMode {
    # The page's words are only in the UI tree in this mode.
    $cell = Wait-Until { Find-UiaByName -Root (Get-DinoWindow) -Name 'Picture + text' } 10 'FAIL the reading page has no Picture + text choice'
    if ($cell.Current.Name -notmatch 'Selected') { Invoke-Uia $cell }
}

function Get-PageText {
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, 'StoryText')
    $names = foreach ($label in (Get-DinoWindow).FindAll($script:TreeScope::Descendants, $cond)) { try { $label.Current.Name } catch { $null = $_ } }
    return (@($names) -join ' ')
}

function Set-MarkBeforeClip {
    # A paused book only moves its mark, one sentence a press.
    foreach ($key in (@($VkLeft) * $LeftPresses) + (@($VkRight) * $StartSentence)) { Send-Key $key }
    try { Wait-Until { (Get-PageText) -like "*$ClipPageText*" } 10 'page 5 not shown' | Out-Null }
    catch { throw "FAIL page 5 did not show after moving the mark to sentence $StartSentence; the page says: '$(Get-PageText)'" }
    if ((Get-PageText) -like "*$NextPageText*") { throw 'FAIL the words of page 6 are in the UI tree already on page 5, so this check cannot tell when the read goes on' }
}

function Get-SoundNote {
    foreach ($id in $SoundNoteIds) {
        $note = Find-UiaVisibleById (Get-DinoWindow) $id
        if ($note) { return "; the page says '$($note.Current.Name)'" }
    }
    return ''
}

function Assert-ClipThere {
    param([string] $Path, [string] $When, [string] $Device)
    if (Test-Path -LiteralPath $Path) { return }
    $cause = if ($Device -like '*none') { 'likely because this machine has no sound device, which says nothing about the app' } else { 'this machine has a sound device, so the player could not play the recording' }
    throw "FAIL $ClipFileName was copied and then deleted $When, which the app does when the recording fails to play: $cause ($Device)$(Get-SoundNote)"
}

function Watch-ReadPastClip {
    # Looks at the file all the way from the start of the read to page 6; no key is pressed after the first one.
    param([string] $Path, [string] $Device)
    Send-Key $VkSpace
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    while ((Get-PageText) -notlike "*$NextPageText*") {
        Assert-ClipThere $Path 'before the page turned' $Device
        if ($watch.Elapsed.TotalSeconds -gt $ReadOnSeconds) { throw "FAIL the read did not go on past the pig's place in $ReadOnSeconds s: page 6 never showed, the play button says '$(Get-ReadingState)' ($Device)$(Get-SoundNote)" }
        Start-Sleep -Milliseconds 100
    }
    $turnedAfter = [Math]::Round($watch.Elapsed.TotalSeconds, 1)
    $watch.Restart()
    while ($watch.Elapsed.TotalSeconds -lt $KeepSeconds) {
        Assert-ClipThere $Path 'after the page turned' $Device
        Start-Sleep -Milliseconds 200
    }
    return $turnedAfter
}

Invoke-Check -ResultFile $ResultFile -Body {
    $package = Get-InstalledPackage $PackageName
    $device = Get-SoundDeviceText
    Open-Book $package
    $clip = Wait-Until { Get-ClipFile $package } 20 "FAIL $ClipFileName was never copied: no $ClipFolderPattern folder of the package holds it after the read started ($device)"
    if ($clip.Length -le 0) { throw "FAIL $($clip.FullName) is empty ($device)" }
    Suspend-Reading
    Set-PictureTextMode
    Set-MarkBeforeClip
    $turnedAfter = Watch-ReadPastClip $clip.FullName $device
    "$($clip.Directory.Name)\$($clip.Name), $($clip.Length) bytes, still there $KeepSeconds s after the read went on to page 6 by itself ($turnedAfter s after it started); $device; nobody heard it"
}
