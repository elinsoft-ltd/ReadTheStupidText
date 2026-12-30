# after: dino-launch
# Slice 769 item A5: the spot of dino-keyboard.ps1 (Test-EscFromGrownUpPage) where LockChip is read after StoryTile shows failed once in two runs, so the slice asks for 20 passes in a row.
# One whole dino-keyboard run takes about 375 s, so this opt-in check (not in the default list) unlocks the shelf once and repeats only that step 20 times in one VM session:
# the Settings tab, SettingsTitle, Esc, StoryTile, then LockChip, waited for exactly as dino-keyboard does (Wait-VisibleId 'LockChip' 5). It prints how many of 20 passed and the time of each LockChip wait, and fails on the first miss.
# The shelf locks again by itself after 30 seconds without a grown-up's touch: before each round the check unlocks it again when LockChip is gone, as dino-keyboard's Ensure-Unlocked does (with the real gate, never a bypass).
# This folder shares no code between checks (each check carries its own Wait-VisibleId and key helpers), so these helpers are a copy of dino-keyboard's, not shared lines; the step itself is the same few lines as dino-keyboard.ps1 Test-EscFromGrownUpPage.
# Run it with: pwsh -NoProfile -File tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check dino-lock-chip-repeat
# The text is ASCII on purpose (Windows PowerShell 5.1 reads a BOM-less file as ANSI).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$Rounds = 20
$HoldRingName = 'Press and hold for 1 second'
$LockChipWaitSec = 5     # the same wait as dino-keyboard.ps1
$VkEscape = 0x1B

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'Dino Reader is not running' }
    return $w
}

function Wait-VisibleId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    return Wait-Until { Find-UiaVisibleById (Get-DinoWindow) $Id } $TimeoutSec $Failure
}

function Focus-DinoWindow {
    $w = Get-DinoWindow
    [NativeKeys]::SetForegroundWindow([IntPtr]$w.Current.NativeWindowHandle) | Out-Null
    try { $w.SetFocus() } catch { $null = $_ }
    Start-Sleep -Milliseconds 400
}

function Press-Escape {
    [NativeKeys]::keybd_event($VkEscape, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 120
    [NativeKeys]::keybd_event($VkEscape, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 300
}

function Unlock-Shelf {
    # The real gate (hold, then the sum), never a bypass.
    Enter-KidsShelf
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryLock' } 15 'the lock is not on the shelf')
    $ring = { Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 15 'the gate did not open' }
    $answer = [string](Invoke-GateHold -FindRing $ring -PackageName $PackageName -HoldMs 3500)
    $key = Find-UiaExact (Get-DinoWindow) $answer 'Button'
    if (-not $key) { throw "no answer key $answer on the gate" }
    Invoke-Uia $key
    Wait-VisibleId 'LockChip' 15 'the shelf did not unlock after the gate' | Out-Null
}

function Ensure-Unlocked {
    if (Find-UiaVisibleById (Get-DinoWindow) 'LockChip') { return }
    Unlock-Shelf
}

function Invoke-Round {
    # The step of dino-keyboard.ps1 Test-EscFromGrownUpPage after the sub-page, from the Settings tab on. Returns the milliseconds the LockChip wait took after StoryTile showed.
    Ensure-Unlocked
    Invoke-Uia (Wait-VisibleId 'GallerySettings' 5 'no Settings tab on the unlocked shelf')
    Wait-VisibleId 'SettingsTitle' 15 'the Settings list did not show' | Out-Null
    Focus-DinoWindow
    Press-Escape
    Wait-VisibleId 'StoryTile' 10 'Esc on the Settings list did not go to the Books tab' | Out-Null
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    Wait-VisibleId 'LockChip' $LockChipWaitSec 'Esc on the Settings list locked the shelf (LockChip not shown within 5 s of StoryTile)' | Out-Null
    return [int]$watch.ElapsedMilliseconds
}

Invoke-Check -ResultFile $ResultFile -Body {
    Enter-KidsShelf
    Unlock-Shelf
    $times = New-Object System.Collections.ArrayList
    for ($round = 1; $round -le $Rounds; $round++) {
        try { [void]$times.Add((Invoke-Round)) }
        catch {
            $waits = ($times | ForEach-Object { "$_ ms" }) -join ', '
            throw "FAIL round $round of ${Rounds}: $($_.Exception.Message); $($times.Count) of $Rounds passed; LockChip waits so far: $waits"
        }
    }
    $list = ($times | ForEach-Object { "$_ ms" }) -join ', '
    "$($times.Count) of $Rounds passed; LockChip wait after StoryTile: $list"
}
