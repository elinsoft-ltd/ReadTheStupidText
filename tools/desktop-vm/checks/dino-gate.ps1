# after: dino-launch
# The grown-ups' gate as one centred cream card (Slice 363; the number pad is Slice 774 part B, the addition in digits Slice 803, mock 2026-12-30-store-plus-lock Lock 4a and Question 4b): the card is 440 dp wide and centred in the window on
# the hold and the question step, the hold ring fills while the Space bar is held and empties on letting go, the question ("27 + 48 = ?", named "What is 27 plus 48?") has a number pad with OK off until a digit is typed, a wrong
# typed answer then Enter says "Not quite. Try this one." and asks another question, the right answer clicked on the pad opens the grown-ups' corner, and Esc on the gate goes back to the child's shelf. "Back to my books"
# is on both steps. Keys are real key events (keybd_event) sent to the focused window; screenshots of both steps
# are saved next to the result file for the comparison with the mock. The VM runs at 100% scaling, so UIA's pixels are the app's dp.
# Runs after dino-keyboard (which ends on the kids' shelf); it opens the gate itself from the shelf, so it also runs alone after dino-launch.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$HoldRingName = 'Press and hold for 1 second'   # Gate_HoldDescription on the card's HoldRing (the title is hidden from UIA on the hold step, so the name is the ring's alone)
$CardId = 'GateCard'                               # the card's AutomationId (GatePage.xaml)
$CardWidth = 440
$ShortCardWidth = 470
$ShortBelowHeight = 540
$Tolerance = 14
$NotQuiteText = 'Not quite. Try this one.'         # Gate_NotQuite
$BackText = 'Back to my books'                     # Gate_BackToMyBooks
$VkSpace = 0x20; $VkEnter = 0x0D; $VkEscape = 0x1B; $VkDigit0 = 0x30
$HoldMs = 3600
$ShortHoldMs = 500
$RepeatMs = 250   # a held key repeats about every 33 ms on a real keyboard; keybd_event sends one press, so repeat it by hand
$ScreenshotHold = 'gate-g1-hold.png'
$ScreenshotQuestion = 'gate-g2-question.png'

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
    try { $w.SetFocus() } catch { }
    Start-Sleep -Milliseconds 400
}

function Press-Key {
    param([byte] $Vk, [int] $DownMs = 120)
    [NativeKeys]::keybd_event($Vk, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds $DownMs
    [NativeKeys]::keybd_event($Vk, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero)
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

function Save-Shot {
    param([string] $Name)
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path (Split-Path $script:ResultPath) $Name)
}

function Open-Gate {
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
    Focus-DinoWindow
}

function Assert-Pad {
    # The number pad: one key for each digit and OK, which is off (grey) until a digit is typed.
    foreach ($digit in 0..9) {
        if (-not (Find-UiaExact (Get-DinoWindow) ([string]$digit) 'Button')) { throw "FAIL the number pad has no key $digit" }
    }
    $ok = Find-UiaExact (Get-DinoWindow) 'OK' 'Button'
    if (-not $ok) { throw 'FAIL the number pad has no OK key' }
    if ($ok.Current.IsEnabled) { throw 'FAIL OK is on before a digit is typed' }
}

function Assert-BackShown {
    param([string] $Step)
    if (-not (Find-UiaExact (Get-DinoWindow) $BackText 'Button')) { throw "FAIL '$BackText' is not on the $Step step" }
}

function Test-CardShape {
    # G1 to G3: the card is 440 wide (470 in a window under 540 high) and centred in the window.
    param([string] $Step)
    $window = (Get-DinoWindow).Current.BoundingRectangle
    $card = Wait-Until { Find-UiaVisibleById (Get-DinoWindow) $CardId } 5 "FAIL no gate card ($CardId) on the $Step step"
    $r = $card.Current.BoundingRectangle
    # The same size rule as OnboardingLayout.Gate: under 540 high the 470 short card, else the 440 card, never over the window less 24 dp each side.
    $expected = [Math]::Min($(if ($window.Height -lt $ShortBelowHeight) { $ShortCardWidth } else { $CardWidth }), $window.Width - 48)
    if ([Math]::Abs($r.Width - $expected) -gt $Tolerance) { throw "FAIL the gate card on the $Step step is $([int]$r.Width) dp wide, not $([int]$expected) (window $([int]$window.Width) x $([int]$window.Height))" }
    $offset = [Math]::Abs(($r.X + $r.Width / 2) - ($window.X + $window.Width / 2))
    if ($offset -gt $Tolerance) { throw "FAIL the gate card on the $Step step is $([int]$offset) dp off the window's middle (it must be centred)" }
    if ($r.Height -ge $window.Height) { throw "FAIL the gate card on the $Step step is as tall as the window" }
}

function Test-HoldStep {
    Open-Gate
    Test-CardShape 'hold'
    Assert-BackShown 'hold'
    Save-Shot $ScreenshotHold
    # Letting go early empties the ring: the question must not appear.
    Hold-Key $VkSpace $ShortHoldMs
    Start-Sleep -Seconds 1
    if (Find-GateAnswer) { throw "FAIL the question appeared after holding the Space bar for only $ShortHoldMs ms (letting go must empty the ring)" }
    Hold-Key $VkSpace $HoldMs
    return [int](Wait-Until { Find-GateAnswer } 10 'FAIL the question did not appear after holding the Space bar for 3.6 s')
}

function Test-QuestionStep {
    param([int] $Answer)
    Test-CardShape 'question'
    Assert-Pad
    Assert-BackShown 'question'
    Save-Shot $ScreenshotQuestion
    # A wrong answer typed then Enter says so, clears the field (OK is off again) and asks another question; the gate stays.
    Type-Number ($Answer + 1)
    Press-Key $VkEnter
    Wait-Until { Find-UiaExact (Get-DinoWindow) $NotQuiteText } 5 "FAIL a wrong answer did not say '$NotQuiteText'" | Out-Null
    if (Find-UiaVisibleById (Get-DinoWindow) 'LockChip') { throw 'FAIL a wrong typed answer unlocked the shelf' }
    Assert-Pad
    $next = [int](Wait-Until { Find-GateAnswer } 5 'FAIL no question after a wrong answer')
    # The right answer clicked on the pad, then OK.
    Send-GateAnswer $next
    Wait-VisibleId 'LockChip' 15 'FAIL the right answer on the number pad did not unlock the shelf' | Out-Null
}

function Test-EscBack {
    # The shelf is locked by a tap on the lock, then the gate is opened again and Esc must close it onto the locked shelf.
    Enter-KidsShelf
    Open-Gate
    Press-Key $VkEscape
    # The shelf's button is already visible under the modal gate, so wait for the card to vanish first.
    Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) $CardId) } 10 'FAIL the gate card is still showing after Esc' | Out-Null
    Wait-Until { Test-LockedShelfShown (Get-DinoWindow) } 10 'FAIL Esc on the gate did not come back to the locked shelf' | Out-Null
    if (Find-UiaExact (Get-DinoWindow) $HoldRingName) { throw 'FAIL the gate is still showing after Esc' }
}

$script:ResultPath = $ResultFile
Invoke-Check -ResultFile $ResultFile -Body {
    $answer = Test-HoldStep
    Test-QuestionStep $answer
    Test-EscBack
    "gate card: 440 dp (470 dp short card in a window under 540 high) and centred on the hold and question steps; Space hold fills the ring and letting go empties it; the number pad has ten digits and OK is off until one is typed; a wrong typed answer said so and asked another question; the right answer on the pad unlocked the shelf; '$BackText' is on both steps; Esc went back to the locked shelf (screenshots $ScreenshotHold, $ScreenshotQuestion)"
}
