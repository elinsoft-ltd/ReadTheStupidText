# after: dino-launch
# The keyboard of the Windows window (Slice 235 part B, mock Batch 46 frames 158 and 160): the grown-up gate passes with the Space bar held and the sum typed then Enter,
# Esc closes a book's options sheet, Space and the arrows work on the reading page (the window title names the book), Esc goes back to the shelf, and the title bar
# changes colour between the kids' shelf (cream) and the grown-ups' corner (ink). Keys are real key events (keybd_event) sent to the focused window.
# The Release VM build shows no Debug.WriteLine, so a key the pages used is proved by the window-trace.log lines "Dino keyboard: <key> used" and the title bar colour by
# "title bar tone <tone>" (DinoKeyboard.cs, DinoWindowFrame.cs).
# Runs before dino-window (which closes the app). Its prerequisite is `# after: dino-launch`, so a single `-Check dino-keyboard` run goes
# dino-onboarding-keys, dino-onboarding, dino-launch, then this check: it starts on the shelf dino-launch leaves, with no book opened and no page turned.
# A full run reaches it after dino-settings, which ends on the kids' shelf.
# The first stage restarts the app many times and looks for the lock row and the selected Books tab (Slice 763). The last stage looks for a paid book's price on the Store tab. It restarts the app before (the Store loads its books once per process) and after,
# so later checks start on a locked shelf with free books.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$HoldRingName = 'Press and hold for 1 second'   # Gate_HoldDescription on the HoldRing
$TraceFileName = 'window-trace.log'
$StoreFakeFileName = 'store-fake.request'
$PaidPrice = '$2.99'
$PaidStoreRequest = "paid=all state=none price=$PaidPrice"   # every test book sold, no subscription
$VkSpace = 0x20; $VkEnter = 0x0D; $VkEscape = 0x1B; $VkLeft = 0x25; $VkRight = 0x27; $VkDigit0 = 0x30; $VkTab = 0x09; $VkUp = 0x26; $VkDown = 0x28
$HoldMs = 3600
$ShortHoldMs = 500
$RestartsForLockRow = 14   # Slice 763: the fault showed in about 1 cold start in 10 on the build just before the fix, so 14 restarts miss it about 23% of the time (0.9^14). With 8 restarts the whole check took about 131 s of the 240 s limit of one check (Invoke-InteractiveScript), measured on the VM 2026-12-29
$LockRowSeconds = 10
$BooksTabSelectedName = 'Books, selected'   # CornerTabs.Restyle: Store_ChipSelected '{0}, selected' on the Books hit (CornerTabBooks); its UIA Name on Windows, verified on the VM 2026-12-29
$RepeatMs = 250   # a held key repeats about every 33 ms on a real keyboard; keybd_event sends one press, so repeat it by hand

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'Dino Reader is not running' }
    return $w
}

function Get-TraceLines {
    param($Package)
    $path = Join-Path $env:LOCALAPPDATA "Packages\$($Package.PackageFamilyName)\LocalState\$TraceFileName"
    if (-not (Test-Path $path)) { return @() }
    return @(Get-Content -Path $path)
}

function Count-Trace {
    param($Package, [string] $Pattern)
    return @(Get-TraceLines $Package | Where-Object { $_ -match $Pattern }).Count
}

function Wait-KeyUsed {
    # Polls window-trace.log for a "Dino keyboard: <Key> used" line beyond the $Before count (so one written after the press), up to $TimeoutSec.
    # Returns the milliseconds since $Watch started, or -1 when no such line arrived. The app's UI thread can be busy for seconds after a read starts (VM run 4: Right came 2.6 s after Space).
    param($Package, [string] $Key, [int] $Before, $Watch, [int] $TimeoutSec = 10)
    while ($Watch.Elapsed.TotalSeconds -lt $TimeoutSec) {
        if ((Count-Trace $Package "Dino keyboard: $Key used") -gt $Before) { return [int]$Watch.ElapsedMilliseconds }
        Start-Sleep -Milliseconds 100
    }
    return -1
}

function Focus-DinoWindow {
    $w = Get-DinoWindow
    [NativeKeys]::SetForegroundWindow([IntPtr]$w.Current.NativeWindowHandle) | Out-Null
    try { $w.SetFocus() } catch { }
    Start-Sleep -Milliseconds 400
}

Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
public static class DinoKeyScan {
  [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint code, uint mapType);
  public const uint VkToScan = 0;
  public const uint ExtendedKey = 1;
  public const uint KeyUp = 2;
}
'@

function Send-KeyEvent {
    # A real keyboard sends the scan code; the arrow keys are extended keys, so they also carry KEYEVENTF_EXTENDEDKEY. Space, Enter, Esc and the digits go as before.
    param([byte] $Vk, [bool] $Up)
    $flags = if ($Up) { [DinoKeyScan]::KeyUp } else { 0 }
    if ($Vk -eq $VkLeft -or $Vk -eq $VkRight -or $Vk -eq $VkUp -or $Vk -eq $VkDown) {
        $scan = [byte][DinoKeyScan]::MapVirtualKey($Vk, [DinoKeyScan]::VkToScan)
        [NativeKeys]::keybd_event($Vk, $scan, ($flags -bor [DinoKeyScan]::ExtendedKey), [UIntPtr]::Zero)
    } else {
        [NativeKeys]::keybd_event($Vk, 0, $flags, [UIntPtr]::Zero)
    }
}

function Press-Key {
    param([byte] $Vk, [int] $DownMs = 120)
    Send-KeyEvent $Vk $false
    Start-Sleep -Milliseconds $DownMs
    Send-KeyEvent $Vk $true
    Start-Sleep -Milliseconds 300
}

function Hold-Key {
    # Key down, then a repeat of the key down every $RepeatMs (what Windows does for a held key), then key up.
    param([byte] $Vk, [int] $HoldForMs)
    $until = (Get-Date).AddMilliseconds($HoldForMs)
    try {
        while ((Get-Date) -lt $until) {
            [NativeKeys]::keybd_event($Vk, 0, 0, [UIntPtr]::Zero)
            Start-Sleep -Milliseconds $RepeatMs
        }
    } finally { [NativeKeys]::keybd_event($Vk, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero) }
    Start-Sleep -Milliseconds 300
}

function Type-Number {
    param([int] $Number)
    foreach ($ch in ([string]$Number).ToCharArray()) { Press-Key ([byte]($VkDigit0 + [int][string]$ch)) }
}

function Invoke-UiaRetry {
    # Slice 531: a UIA FindAll/FindFirst threw "Unrecognized error." once while a dialog was opening (the tree is rebuilt under the search; UIA clients must expect an element to go away mid-walk).
    # Runs $Search up to 5 times with a short pause, then throws the last error; a log line says which search was retried. Used for every tree search in this file.
    param([scriptblock] $Search, [string] $What)
    $lastError = $null
    for ($attempt = 1; $attempt -le 5; $attempt++) {
        try { return (& $Search) }
        catch {
            $lastError = $_
            Write-Host "dino-keyboard: UIA search for $What failed (attempt $attempt of 5): $($_.Exception.Message); retrying"
            Start-Sleep -Milliseconds 400
        }
    }
    throw $lastError
}

function Find-GateSum {
    # The whole walk (FindAll and each element's .Current read) is inside the retry: an element can vanish between the two.
    return Invoke-UiaRetry {
        foreach ($e in (Get-DinoWindow).FindAll($script:TreeScope::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
            if ($e.Current.Name -match 'What is (\d+) plus (\d+)') { return [int]$Matches[1] + [int]$Matches[2] }
        }
        return $null
    } 'the gate sum'
}

function Wait-VisibleId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    return Wait-Until { Invoke-UiaRetry { Find-UiaVisibleById (Get-DinoWindow) $Id } "element $Id" } $TimeoutSec $Failure
}

# Slice 648d: the first id of $Ids that is on screen. The Store tab shows one of four states (home, loading, offline, empty) depending on the network, and this check has no test store, so it waits on any of them.
function Wait-VisibleAnyId {
    param([string[]] $Ids, [int] $TimeoutSec, [string] $Failure)
    return Wait-Until { foreach ($id in $Ids) { $found = Invoke-UiaRetry { Find-UiaVisibleById (Get-DinoWindow) $id } "element $id"; if ($found) { return $found } } } $TimeoutSec $Failure
}

function Open-GateFromShelf {
    Enter-KidsShelf   # a tap on the lock locks an unlocked shelf (Slice 418: the gate opens from the lock)
    $back = Find-UiaById (Get-DinoWindow) 'ReadingBack'
    if ($back) { Invoke-Uia $back }
    Invoke-Uia (Wait-VisibleId 'GalleryLock' 15 'FAIL the lock is not on the shelf')
    $ring = $null
    try { $ring = Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 5 'gate not up' } catch { $ring = $null }
    if (-not $ring) {
        Invoke-Uia (Wait-VisibleId 'GalleryLock' 5 'FAIL the lock vanished before the retry')
        Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 15 'FAIL the gate did not open from the lock' | Out-Null
    }
}

function Ensure-Unlocked {
    # Slice 418: reading does not lock the shelf, but the 30 seconds may have run out while a check was slow; the gate is passed again only then.
    param($Package)
    if (Find-UiaVisibleById (Get-DinoWindow) 'LockChip') { return }
    Test-GateByKeyboard $Package   # opens the gate itself
}

function Open-GateByCtrlL {
    # The gate without the lock row, so that the paid-row stage does not depend on it. The fault that left the row out after a restart is fixed (Slice 763); Test-LockRowAfterRestart is the stage that checks the row, so this stage does not need to.
    Focus-DinoWindow
    Press-Ctrl 0x4C
    Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 10 'FAIL Ctrl+L on the restarted shelf did not open the gate' | Out-Null
}

function Test-GateByKeyboard {
    param($Package, [switch] $GateIsOpen)
    if (-not $GateIsOpen) { Open-GateFromShelf }
    Focus-DinoWindow

    # Letting go early empties the ring: the sum must not appear.
    $startedBefore = Count-Trace $Package 'Dino keyboard: Space used'
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    Hold-Key $VkSpace $ShortHoldMs
    Start-Sleep -Seconds 1
    if (Find-GateSum) { throw "FAIL the sum appeared after holding the Space bar for only $ShortHoldMs ms (letting go must empty the ring)" }
    $ms = Wait-KeyUsed $Package 'Space' $startedBefore $watch
    if ($ms -lt 0) { throw 'FAIL the Space bar never reached the gate (no "Dino keyboard: Space used" in window-trace.log within 10 s): the key hook is not attached or the window has no focus' }
    $script:GateSpaceMs = $ms

    # Holding it past the app's 1 s hold (HoldTracker.GateHold; $HoldMs is longer on purpose), with key repeats that must not restart the hold, opens the sum.
    Hold-Key $VkSpace $HoldMs
    $answer = [int](Wait-Until { Find-GateSum } 10 'FAIL the sum did not appear after holding the Space bar for 3.6 s')

    # A wrong answer typed then Enter clears the field and shows a new sum; the gate stays.
    Type-Number ($answer + 1)
    Press-Key $VkEnter
    Start-Sleep -Milliseconds 800
    if (Find-UiaVisibleById (Get-DinoWindow) 'LockChip') { throw 'FAIL a wrong typed answer unlocked the shelf' }
    $answer = [int](Wait-Until { Find-GateSum } 5 'FAIL no sum after a wrong answer')

    Type-Number $answer
    Press-Key $VkEnter
    Wait-VisibleId 'LockChip' 15 'FAIL typing the sum then Enter did not unlock the shelf' | Out-Null
}

function Wait-ToneAfter {
    # An earlier check (dino-settings) already put the title bar through both tones, so only a line beyond $Seen proves this check's change.
    param($Package, [string] $Tone, [int] $Seen, [string] $Failure)
    Wait-Until { (Count-Trace $Package "title bar tone $Tone") -gt $Seen } 10 $Failure | Out-Null
}

function Test-SheetEsc {
    param($Package)
    # Slice 420: a cover tap reads the book; the sheet opens from the book's dots button (TileMore).
    $dots = Wait-Until { Find-FirstTileMore (Get-DinoWindow) } 15 'FAIL no dots button (TileMore) on a book of the unlocked shelf'
    Invoke-Uia $dots
    Wait-VisibleId 'BookSheetClose' 10 'FAIL the book options sheet did not open from a tile in the grown-ups corner' | Out-Null
    Focus-DinoWindow
    # "Read now" has the focus when the sheet opens: Enter reads the book (a focused control must be usable), Esc comes back to the corner.
    Press-Key $VkEnter
    Wait-Until { Find-UiaById (Get-DinoWindow) 'ReadingTransport' } 20 'FAIL Enter on the focused "Read now" did not open the book' | Out-Null
    Focus-DinoWindow
    Press-Key $VkEscape
    # Slice 418 decision 6: "Read now" opens the book without locking (GalleryPage.LeaveAndReadAsync), so Esc returns to the same shelf; the gate is passed again only when the 30 seconds ran out meanwhile.
    Wait-VisibleId 'GalleryLock' 10 'FAIL Esc on the reading page did not come back to the shelf' | Out-Null
    Ensure-Unlocked $Package
    $dots = Wait-Until { Find-FirstTileMore (Get-DinoWindow) } 15 'FAIL no dots button (TileMore) on a book after coming back'
    Invoke-Uia $dots   # a tap on the cover would read the book again (Slice 418 decision 6)
    Wait-VisibleId 'BookSheetClose' 10 'FAIL the book options sheet did not open the second time' | Out-Null
    Focus-DinoWindow
    Press-Key $VkEscape
    Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) 'BookSheetClose') } 5 'FAIL Esc did not close the book options sheet' | Out-Null
}

function Test-EscFromGrownUpPage {
    # Slice 418: Esc is Android's Back. On a Settings sub-page it goes up to the Settings list first, then from Settings to Books; the shelf stays unlocked all the way (an Esc is a grown-up key).
    param($Package)
    Ensure-Unlocked $Package
    Invoke-Uia (Wait-VisibleId 'GallerySettings' 5 'FAIL no Settings tab on the unlocked shelf')
    Wait-VisibleId 'SettingsTitle' 15 'FAIL the Settings list did not show' | Out-Null
    $row = Wait-Until { Find-UiaByName -Root (Get-DinoWindow) -Name 'Reading speed: ' -ControlType 'Button' } 5 'FAIL no Reading speed row in Settings'
    Invoke-Uia $row
    Wait-VisibleId 'SettingsTitleReadingSpeedPage' 10 'FAIL the Reading speed row did not open its page inside the tab' | Out-Null
    Focus-DinoWindow
    Press-Key $VkEscape
    Wait-VisibleId 'SettingsTitle' 10 'FAIL Esc on a Settings sub-page did not go back to the Settings list' | Out-Null
    Start-Sleep -Milliseconds 300
    if (Find-UiaVisibleById (Get-DinoWindow) 'SettingsTitleReadingSpeedPage') { throw 'FAIL the Reading speed page is still showing after Esc' }
    Wait-VisibleId 'LockChip' 5 'FAIL Esc on a Settings sub-page locked the shelf' | Out-Null   # Slice 769 A5: waited for, not read once; the chip draws a moment after the title
    Press-Key $VkEscape
    Wait-VisibleId 'StoryTile' 10 'FAIL Esc on the Settings list did not go to the Books tab' | Out-Null
    Wait-VisibleId 'LockChip' 5 'FAIL Esc on the Settings list locked the shelf' | Out-Null   # Slice 769 A5: waited for after StoryTile shows, not read once (failed once in two runs)
}

function Press-Ctrl {
    # Ctrl held while a key goes down and up (Slice 325 part A: Ctrl+1/2/3/4 pick the corner's tabs).
    param([byte] $Vk)
    $VkControl = 0x11
    [NativeKeys]::keybd_event($VkControl, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 80
    Press-Key $Vk
    Start-Sleep -Milliseconds 80
    [NativeKeys]::keybd_event($VkControl, 0, [DinoKeyScan]::KeyUp, [UIntPtr]::Zero)
}

function Wait-StorePricesSettled {
    # Slice 633 item 11: waits for the Store tab itself, not a fixed 4 s: no spinner and no row still reading its price (an offline or empty Store has neither, so it settles at once).
    Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) 'StoreLoading') -and -not (Find-UiaVisibleById (Get-DinoWindow) 'StoreRowPricesLoading') } 20 'FAIL the Store tab never finished loading its prices' | Out-Null
}

function Scroll-DinoWindowDown {
    # Mouse wheel over the middle of the window (MOUSEEVENTF_WHEEL 0x0800, one notch = -120), so a row below the first screen comes into view.
    param([int] $Notches = 5)
    $r = (Get-DinoWindow).Current.BoundingRectangle
    [System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2))
    $down = [BitConverter]::ToUInt32([BitConverter]::GetBytes([int]-120), 0)
    1..$Notches | ForEach-Object { [Win32.Mouse]::mouse_event(0x0800, 0, 0, $down, [UIntPtr]::Zero); Start-Sleep -Milliseconds 150 }
}

function Save-StoreTabPictures {
    # The Store tab as it first shows, then scrolled down (the first screen cannot show a paid book's row). It scrolls a notch at a time and looks after each, so the card cannot be jumped past.
    Wait-StorePricesSettled
    $folder = Split-Path $ResultFile
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path $folder 'keyboard-store-tab.png')
    $seen = [bool](Find-StorePaidCard)
    foreach ($notch in 1..5) {
        Scroll-DinoWindowDown 1
        Start-Sleep -Milliseconds 500
        if (-not $seen) { $seen = [bool](Find-StorePaidCard) }
    }
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path $folder 'keyboard-store-tab-scrolled.png')
    Assert-StorePaidRowShown $seen
}

function Get-StoreCards {
    # Every Store card in the window. A card is one element for UI Automation, named by its title, then ", " and its price or state (as dino-store.ps1 reads it); on Windows the price pill inside it has no element of its own.
    return Invoke-UiaRetry {
        $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, 'StoreCard')
        (Get-DinoWindow).FindAll($script:TreeScope::Descendants, $cond)
    } 'the Store cards'
}

function Test-StoreCardInView {
    # A card scrolled away keeps its bounds, so its middle must lie inside the window.
    param($Card)
    $r = $Card.Current.BoundingRectangle
    if ($r.IsEmpty) { return $false }
    return (Get-DinoWindow).Current.BoundingRectangle.Contains($r.X + $r.Width / 2, $r.Y + $r.Height / 2)
}

function Find-StorePaidCard {
    return Invoke-UiaRetry {
        Get-StoreCards | Where-Object { $_.Current.Name.EndsWith(", $PaidPrice") -and (Test-StoreCardInView $_) } | Select-Object -First 1
    } 'a card with a price'
}

function Assert-StorePaidRowShown {
    # Slice 750 L1: a paid book's row must have been on screen at the top or at some place further down (it can scroll out again).
    param([bool] $Seen)
    if ($Seen) { return }
    $names = @(Get-StoreCards | ForEach-Object { $_.Current.Name }) -join '; '
    throw "FAIL no paid row (a StoreCard named '..., $PaidPrice') on the Store tab, at the top or scrolling down -- cards: $names"
}

function Send-StoreFake {
    # Writes the store-fake request (Testing/StoreFakeHook.cs) and waits for its outcome line in window-trace.log (only lines stamped after the request count), as dino-store.ps1 does.
    param($Package, [string] $Text)
    $state = Join-Path $env:LOCALAPPDATA "Packages\$($Package.PackageFamilyName)\LocalState"
    $sentAt = (Get-Date).TimeOfDay
    Set-Content -Path (Join-Path $state $StoreFakeFileName) -Value $Text
    $line = Wait-Until {
        @(Get-TraceLines $Package) | Where-Object { $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d+) HOOK store-fake (ok|failed)' -and ([TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4].PadRight(3, '0').Substring(0, 3)) -ge $sentAt) } | Select-Object -Last 1
    } 30 'FAIL the store-fake hook wrote no outcome line (is the package a -p:DinoTestBooks=true build?)'
    if ($line -notmatch 'HOOK store-fake ok') { throw "FAIL $line" }
}

function Get-TraceTail {
    param($Package)
    return (Get-TraceLines $Package | Select-Object -Last 25) -join ' | '
}

function Get-ShelfState {
    # What a wait for the shelf saw when it ran out: a picture, and every window's title areas and locks with their names and bounds. Never throws.
    try {
        Save-Screen (Join-Path (Split-Path $ResultFile) 'keyboard-restart.png')
        $windows = @(Get-AppWindows 'DinoReader.App')
        $parts = foreach ($w in $windows) {
            foreach ($id in 'GalleryTitle', 'GalleryLock') {
                $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, $id)
                foreach ($e in $w.FindAll($script:TreeScope::Descendants, $cond)) { "$id '$($e.Current.Name)' [$($e.Current.BoundingRectangle)]" }
            }
        }
        return "$($windows.Count) window(s); $($parts -join '; ')"
    } catch { return "not read: $($_.Exception.Message)" }
}

function Restart-Dino {
    # A new app process: the Store view and the pretend store live only as long as the process. window-trace.log is appended to, but trimmed at a new run's
    # first line (WindowTrace.cs), so no line count taken before a restart is compared after it.
    param($Package)
    Get-Process DinoReader.App -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Milliseconds 1500
    Start-PackagedApp $Package
    try {
        Wait-Until {
            Invoke-UiaRetry {
                $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
                $w -and (Find-UiaVisibleById $w 'GalleryTitle') -and (Find-UiaVisibleById $w 'StoryTile')   # a new process always starts locked
            } 'the shelf after a restart'
        } 30 'FAIL the shelf did not show after a restart' | Out-Null
    } catch { throw "$($_.Exception.Message) -- on screen: $(Get-ShelfState)" }
}

function Restore-KidsShelf {
    # Ends the pretend store with a new process, then leaves the locked shelf with its lock row: the checks after this one open the gate from the lock. The gate is opened by Ctrl+L so that this does not depend on the row; Test-LockRowAfterRestart (the first stage) checks the row after a restart (Slice 763).
    param($Package)
    Restart-Dino $Package
    Open-GateByCtrlL
    Test-GateByKeyboard $Package -GateIsOpen
    Enter-KidsShelf
    Wait-VisibleId 'GalleryLock' 10 'FAIL the locked shelf has no lock after the cleanup restart' | Out-Null
}

function Test-StorePaidRow {
    # Slice 750 L1: a paid book's card shows its price. The sale is sent before this process opens the Store for the first time: a Store already loaded keeps its free cards.
    param($Package)
    Restart-Dino $Package
    $passed = $false
    try {
        Send-StoreFake $Package $PaidStoreRequest
        Open-GateByCtrlL
        Test-GateByKeyboard $Package -GateIsOpen
        Focus-DinoWindow
        Press-Ctrl 0x33
        # The All books button marks the home (a MAUI Grid's own id is not a safe mark on Windows); it is below the first screen, so not asked to be visible.
        Wait-Until { Invoke-UiaRetry { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 'element StoreAllBooks' } 20 'FAIL Ctrl+3 did not show the Store home (no StoreAllBooks) with the pretend store on' | Out-Null
        Save-StoreTabPictures
        $passed = $true
    } catch {
        throw "$($_.Exception.Message) -- trace before the cleanup restart: $(Get-TraceTail $Package)"
    } finally {
        # After a failed stage the cleanup's own fault is only logged, so it never replaces the stage's error.
        try { Restore-KidsShelf $Package } catch {
            if ($passed) { throw }
            Write-Host "dino-keyboard: the cleanup failed too: $($_.Exception.Message)"
        }
    }
}

function Test-LockRowAfterRestart {
    # Slice 763: after a kill and a start again the locked shelf has its lock row at the rail's foot and the Books tab selected. Nothing opens the gate or unlocks the shelf
    # before the look, because the fault showed only on a process that had not been unlocked. It is the first stage of this check (after dino-launch, so after setup only in a single-check run), and it restarts many times, as the fault came in 1 of 10 to 3 of 8 cold starts.
    param($Package)
    $script:RestartsRun = 0
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    try {
        for ($restart = 1; $restart -le $RestartsForLockRow; $restart++) {
            Restart-Dino $Package
            $script:RestartsRun = $restart
            $where = "restart $restart of $RestartsForLockRow"
            try { Wait-VisibleId 'GalleryLock' $LockRowSeconds "FAIL the lock row is missing from the shelf after $where" | Out-Null }
            catch { throw "$($_.Exception.Message) -- on screen: $(Get-ShelfState)" }
            # the name is read with a UIA retry and up to 3 s of polling: the selected look can land a moment after the row (Slice 769 B1)
            $name = '(no Books tab)'
            $until = (Get-Date).AddSeconds(3)
            do {
                $read = Invoke-UiaRetry { $books = Find-UiaById (Get-DinoWindow) 'CornerTabBooks'; if ($books) { $books.Current.Name } } 'the Books tab name'
                if ($read) { $name = $read }
                if ($name -ceq $BooksTabSelectedName) { break }
                Start-Sleep -Milliseconds 300
            } while ((Get-Date) -lt $until)
            if ($name -cne $BooksTabSelectedName) { throw "FAIL the Books tab is not the selected one after $where (name '$name', wanted '$BooksTabSelectedName') -- on screen: $(Get-ShelfState)" }
        }
    } catch { throw "$($_.Exception.Message) -- $([int]$watch.Elapsed.TotalSeconds) s after the first restart began, $script:RestartsRun restarts passed before it" }
    $script:RestartsSeconds = [int]$watch.Elapsed.TotalSeconds
}

function Test-CornerKeys {
    # Slice 418 (frames WL1, WL2): on the unlocked shelf Ctrl+2, Ctrl+3, Ctrl+4 and Ctrl+1 pick Playlists, Store, Settings and Books (four tabs: DinoKeyMap.ResolveShortcut), which show inside the rail's content area (the lock stays in the rail),
    # and Esc on Books asks to close the app (there is no corner to go back from). Proved by the trace line DinoKeyboard writes for a Ctrl tab key and by what each tab shows.
    param($Package)
    Ensure-Unlocked $Package
    Wait-VisibleId 'CornerTabBooks' 5 'FAIL no Books tab on the shelf' | Out-Null
    foreach ($tab in @(@('CornerPlaylists', 0x32, 'PlaylistsMusicList'), @('CornerStore', 0x33, @('StoreHome', 'StoreLoading', 'StoreOfflineTitle', 'StoreEmpty')), @('CornerSettings', 0x34, 'SettingsTitle'), @('CornerBooks', 0x31, 'StoryTile'))) {
        Focus-DinoWindow
        $before = Count-Trace $Package ("corner tab " + $tab[0])
        Press-Ctrl ([byte]$tab[1])
        Wait-Until { (Count-Trace $Package ("corner tab " + $tab[0])) -gt $before } 10 "FAIL Ctrl+digit did not pick $($tab[0])" | Out-Null
        Wait-VisibleAnyId @($tab[2]) 10 "FAIL $($tab[0]) did not show its content ($($tab[2]))" | Out-Null
        Wait-VisibleId 'GalleryLock' 5 "FAIL the lock left the rail on $($tab[0])" | Out-Null
        if (-not (Test-UnlockedCornerShown (Get-DinoWindow))) { throw "FAIL the shelf locked while Ctrl+digit picked $($tab[0]) (a key is a grown-up tap)" }
    }
    Focus-DinoWindow
    Press-Key $VkEscape
    Wait-Until { Find-CloseQuestion $true } 10 'FAIL Esc on the Books tab did not ask to close the app' | Out-Null
    Press-Key $VkEscape
    Wait-Until { -not (Find-CloseQuestion $false) } 10 'FAIL Esc on the close question did not keep the shelf' | Out-Null
}

function Get-FocusedKey {
    $f = $script:AutomationElement::FocusedElement
    if (-not $f) { return '' }
    $r = $f.Current.BoundingRectangle
    return "$($f.Current.ControlType.ProgrammaticName)|$($f.Current.Name)|$($f.Current.AutomationId)|at $([int]$r.X),$([int]$r.Y)"   # the place too: two rows with one name must not read as one focus
}

function Test-SettingsArrows {
    # Slice 420 item 6: on the Settings tab the Down and Up arrows move the focus from row to row (DinoKeyMap FocusRowDown/FocusRowUp, GalleryPage.Desktop.cs MoveSettingsFocus). Ends on Books again (Ctrl+1).
    param($Package)
    Ensure-Unlocked $Package
    Focus-DinoWindow
    Press-Ctrl 0x34
    Wait-VisibleId 'SettingsTitle' 10 'FAIL Ctrl+4 did not show the Settings list' | Out-Null
    Focus-DinoWindow
    $first = ''
    foreach ($i in 1..12) {   # the first Tabs land on the rail before a Settings row
        Press-Key $VkTab
        $first = Get-FocusedKey
        if ($first -match 'Button\|(Language|Story languages|Reading speed|Animal sounds)') { break }
    }
    if ($first -notmatch 'Button\|(Language|Story languages|Reading speed|Animal sounds)') { throw "FAIL Tab never reached a Settings row (focus '$first')" }
    Press-Key $VkDown
    $second = Get-FocusedKey
    if ($second -eq $first) { throw "FAIL the Down arrow did not move the focus between Settings rows (still '$first')" }
    Press-Key $VkUp
    $third = Get-FocusedKey
    if ($third -ne $first) { throw "FAIL the Up arrow did not return the focus to the first Settings row (before Down '$first', after Down '$second', after Up '$third')" }
    Focus-DinoWindow
    Press-Ctrl 0x31
    Wait-VisibleId 'StoryTile' 10 'FAIL Ctrl+1 did not return to Books after the Settings arrows' | Out-Null
}

function Find-CloseQuestion {
    # Slice 531: the UIA FindAll threw "Unrecognized error." once while the close dialog was opening (the tree is rebuilt under the search; UIA clients must expect an element to go away mid-walk).
    # Retried a few times with a short pause, then the last error is thrown; a log line says which path ran. Returns the element, or $null when the question is not there.
    param([bool] $ExpectOpen)
    return Invoke-UiaRetry { Find-UiaByName (Get-DinoWindow) 'Close Dino: Kids Books & Stories?' } "the close question (expecting open=$ExpectOpen)"
}

function Test-EscOnShelf {
    # Slice 325 part C4 (Slice 418: the one shelf, locked or not): Esc on the shelf asks "Close Dino: Kids Books & Stories?"; Esc on the question is Stay and keeps the shelf.
    Focus-DinoWindow
    Press-Key $VkEscape
    Wait-Until { Find-CloseQuestion $true } 10 'FAIL Esc on the kids'' shelf did not ask to close the app' | Out-Null
    Press-Key $VkEscape
    Wait-Until { -not (Find-CloseQuestion $false) } 10 'FAIL Esc on the close question did not keep the shelf' | Out-Null
    Wait-VisibleId 'GalleryLock' 5 'FAIL the shelf is gone after Stay' | Out-Null
}

function Test-CtrlL {
    # Slice 418 (mock WL1, WL2): Ctrl+L is the lock. On the locked shelf it opens the gate (GateCard); Esc closes it onto the locked shelf; after the gate is passed it locks at once (the corner's lock row reads locked again).
    param($Package)
    $lockTrace = 'Dino keyboard: Ctrl\+L used'
    Enter-KidsShelf
    Focus-DinoWindow
    $before = Count-Trace $Package $lockTrace
    Press-Ctrl 0x4C
    Wait-Until { (Count-Trace $Package $lockTrace) -gt $before } 10 'FAIL Ctrl+L on the locked shelf wrote no "Ctrl+L used" trace line' | Out-Null
    Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 10 'FAIL Ctrl+L on the locked shelf did not open the gate (no hold ring; found at every window width, unlike GateCard)' | Out-Null
    Focus-DinoWindow
    Press-Key $VkEscape
    Wait-Until { -not (Find-UiaExact (Get-DinoWindow) $HoldRingName) } 10 'FAIL Esc did not close the gate Ctrl+L opened' | Out-Null
    Wait-Until { Test-LockedShelfShown (Get-DinoWindow) } 10 'FAIL the shelf is not locked after Esc closed the gate Ctrl+L opened' | Out-Null
    Test-GateByKeyboard $Package
    Focus-DinoWindow
    $before = Count-Trace $Package $lockTrace
    Press-Ctrl 0x4C
    Wait-Until { (Count-Trace $Package $lockTrace) -gt $before } 10 'FAIL Ctrl+L on the unlocked shelf wrote no "Ctrl+L used" trace line (the unlock may have expired first)' | Out-Null
    Wait-Until { Test-LockedShelfShown (Get-DinoWindow) } 10 'FAIL Ctrl+L on the unlocked shelf did not lock it (the corner still reads unlocked)' | Out-Null
    Wait-VisibleId 'GalleryLock' 5 'FAIL the locked shelf is not showing for the reading keys' | Out-Null   # Test-ReadingKeys taps a tile on this locked shelf, the state kids read in
}

function Test-ReadingKeys {
    param($Package)
    Wait-VisibleId 'GalleryLock' 10 'FAIL the shelf is not showing before the reading keys' | Out-Null
    $tile = Wait-Until {
        Invoke-UiaRetry {
            foreach ($e in (Get-DinoWindow).FindAll($script:TreeScope::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
                if ($e.Current.AutomationId -eq 'StoryTile' -and -not $e.Current.BoundingRectangle.IsEmpty) { return $e }
            }
        } 'a story tile'
    } 15 'FAIL no visible story tile on the shelf'
    Invoke-Uia $tile
    Wait-Until { Find-UiaById (Get-DinoWindow) 'ReadingTransport' } 20 'FAIL the reading page did not open' | Out-Null
    Focus-DinoWindow

    $title = (Get-DinoWindow).Current.Name
    if ($title -notmatch ' - ') { throw "FAIL the window title on the reading page is '$title', not '<book> - <app name>'" }

    $script:KeyTimings = @()
    foreach ($key in @(@('Space', $VkSpace), @('Right', $VkRight), @('Left', $VkLeft))) {
        $before = Count-Trace $Package "Dino keyboard: $($key[0]) used"
        $watch = [System.Diagnostics.Stopwatch]::StartNew()
        Press-Key ([byte]$key[1])
        $ms = Wait-KeyUsed $Package $key[0] $before $watch
        if ($ms -lt 0) { throw "FAIL the $($key[0]) key was not used on the reading page within 10 s" }
        $script:KeyTimings += "$($key[0]) $ms ms"
    }
    Press-Key $VkSpace   # pause or stop what the first Space started
    Press-Key $VkEscape
    Wait-Until { -not (Find-UiaById (Get-DinoWindow) 'ReadingTransport') } 10 'FAIL Esc did not leave the reading page' | Out-Null
    Wait-VisibleId 'GalleryLock' 10 'FAIL Esc did not return to the shelf' | Out-Null
    return $title
}

function Invoke-Stage {
    # Slice 420 item 5: one named stage; the result line lists every stage that ran, and a failure names the stage, so a run shows that Ctrl+L and Ctrl+1/2/3/4 ran (not only one PASS line).
    param([string] $Name, [scriptblock] $Body)
    try { & $Body } catch {
        $message = $_.Exception.Message
        $where = "in stage '$Name' (passed before it: $($script:StagesPassed -join '; '))"
        if ($message -like 'CHECK ERROR*') { throw "$message [$where]" }   # a harness fault keeps its marker first, so it is never triaged as an app failure
        throw "FAIL ${where}: $message"
    }
    $script:StagesPassed += $Name
}

Invoke-Check -ResultFile $ResultFile -Body {
    $pkg = Get-InstalledPackage $PackageName
    $script:StagesPassed = @()
    $script:RestartsRun = 0
    $script:RestartsSeconds = 0
    try {
        Invoke-Stage 'lock row and Books tab after restarts' { Test-LockRowAfterRestart $pkg }   # first: it restarts the app and leaves a fresh locked shelf; window-trace.log is trimmed at a new run's first line, so every trace count below is taken after it
        $inkSeen = Count-Trace $pkg 'title bar tone Ink'
        Invoke-Stage 'gate-by-keyboard' { Test-GateByKeyboard $pkg }
        Invoke-Stage 'ink-title-bar' { Wait-ToneAfter $pkg 'Ink' $inkSeen 'FAIL the title bar never took the ink tone in the grown-ups corner' }
        Invoke-Stage 'sheet-esc' { Test-SheetEsc $pkg }
        Invoke-Stage 'esc-from-grown-up-page' { Test-EscFromGrownUpPage $pkg }
        Invoke-Stage 'Ctrl+1/2/3/4 tabs and Esc on Books' { Test-CornerKeys $pkg }
        Invoke-Stage 'Settings Up/Down arrows move the focus between rows' { Test-SettingsArrows $pkg }
        Invoke-Stage 'Esc on the shelf asks to close' { Test-EscOnShelf }
        Invoke-Stage 'Ctrl+L lock and unlock' { Test-CtrlL $pkg }
        $creamSeen = Count-Trace $pkg 'title bar tone Cream'
        $script:ReadingTitle = $null
        Invoke-Stage 'reading-page keys' { $script:ReadingTitle = Test-ReadingKeys $pkg }
        $title = $script:ReadingTitle
        Invoke-Stage 'cream title bar' { Wait-ToneAfter $pkg 'Cream' $creamSeen 'FAIL the title bar never went back to cream on the kids'' pages' }
        Invoke-Stage 'Store tab shows a paid row' { Test-StorePaidRow $pkg }   # last stage that restarts the app; it leaves the locked shelf
        "stages passed: $($script:StagesPassed -join '; '). gate passed with Space held and the sum typed; Esc closed the sheet; Space, Right, Left and Esc worked on the reading page (window title '$title'; trace line after the press: gate Space $script:GateSpaceMs ms, reading page $($script:KeyTimings -join ', ')); title bar went ink in the corner and back to cream; the Store tab showed a paid row; after $script:RestartsRun restarts in $script:RestartsSeconds s the shelf showed its lock row and the selected Books tab"
    } catch {
        throw "$($_.Exception.Message) -- window-trace.log tail: $(Get-TraceTail $pkg)"
    }
}
