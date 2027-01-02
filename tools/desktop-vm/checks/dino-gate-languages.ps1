# after: dino-launch
# The grown-ups' gate in Persian, Arabic and English (Slice 818): the key in the two hint sentences is a bordered cap, which an older build drew away from its word in a right-to-left line.
# For each language in turn: the in-app Language page (corner, Settings tab, Language row) puts the app in it, the shelf is locked, the lock opens the gate, and a picture is saved of the
# hold step and of the question step (gate-<lang>-hold.png, gate-<lang>-question.png, next to the result file). A person compares the pictures; the check itself fails when a gate
# does not open, ask or unlock, when UI Automation does not know a hint by its whole sentence or finds no "Back to my books" button, and when that button stands too far under the hint
# (an older build left an empty block between them). Those last three are collected, so every picture is still taken. Ends on the locked shelf in English.
# The first unlock, before Persian, is in English and takes no picture. Opt-in: Invoke-DesktopTest.ps1 -App dino -Check dino-gate-languages -CopyOut <host folder>.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$VkSpace = 0x20; $VkEnter = 0x0D; $VkDigit0 = 0x30
$HoldMs = 3600
$RepeatMs = 250        # a held key repeats by itself on a real keyboard; keybd_event sends one press, so repeat it by hand
$HintWaitSec = 3
$MaxHintGap = 60       # at 100% scale, from the top of the one-line hint to the top of the button: about 40 when right, about 170 in the build with the empty block
$CardBackId = 'GateCardBack'
$CardId = 'GateCard'   # the ids of GatePage.xaml
$RingId = 'GateCardHoldRing'
$QuestionId = 'GateQuestion'
$BackId = 'GrownUpBack'
$SideLanguageName = 'Svenska'   # the side language dino-onboarding-keys ticks: the one to drop when the app asks which of three story languages goes

function ConvertFrom-Utf8Base64 {
    # The guest's Windows PowerShell reads a file without a byte order mark as ANSI, so this file stays ASCII and carries the translations as base64 of their UTF-8 bytes.
    param([string] $Text)
    return [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($Text))
}

# The exact texts of AppResources.<lang>.resx and Features/Gate.<lang>.resx. Keys: HoldName = Gate_HoldDescription, HoldHint = Gate_HoldCaptionWindows, TypeHint = Gate_TypeEnterWindows,
# Locked/Unlocked = Lock_LockedA11y/Lock_UnlockedA11y, Title = Language_Title, DropText =StoryLanguages_Remove, Native = the language's own name (LanguageNames).
$Texts = @{
    en = @{
        HoldName = 'Press and hold for 1 second'
        HoldHint = 'With the mouse, or hold the Space bar.'
        TypeHint = 'Type it, then Enter'
        Locked   = 'Locked. Tap to unlock.'
        Unlocked = 'Unlocked. Tap to lock.'
        Title    = 'Language'
        DropText ='Remove {0}'
        Native   = 'English'
    }
    fa = @{
        HoldName = ConvertFrom-Utf8Base64 '2KjYsdin24wg27Eg2KvYp9mG24zZhyDZgdi02KfYsSDYr9mH24zYryDZiCDZhtqv2Ycg2K/Yp9ix24zYrw=='
        HoldHint = ConvertFrom-Utf8Base64 '2KjYpyDZhdin2YjYs9iMINuM2Kcg2qnZhNuM2K8g2YHYp9i12YTZhyDYsdinINmG2q/ZhyDYr9in2LHbjNivLg=='
        TypeHint = ConvertFrom-Utf8Base64 '2KLZhiDYsdinINiq2KfbjNm+INqp2YbbjNiv2Iwg2LPZvtizIEVudGVyINix2Kcg2KjYstmG24zYrw=='
        Locked   = ConvertFrom-Utf8Base64 '2YLZgdmE4oCM2LTYr9mHLiDYqNix2KfbjCDYqNin2LIg2qnYsdiv2YYg2KjYstmG24zYry4='
        Unlocked = ConvertFrom-Utf8Base64 '2KjYp9iyLiDYqNix2KfbjCDZgtmB2YQg2qnYsdiv2YYg2KjYstmG24zYry4='
        Title    = ConvertFrom-Utf8Base64 '2LLYqNin2YY='
        DropText =ConvertFrom-Utf8Base64 '2K3YsNmBIHswfQ=='
        Native   = ConvertFrom-Utf8Base64 '2YHYp9ix2LPbjA=='
    }
    ar = @{
        HoldName = ConvertFrom-Utf8Base64 '2KfYtti62Lcg2YXYt9mI2YTYp9mLINmE2YXYr9ipINir2KfZhtmK2Kkg2YjYp9it2K/YqQ=='
        HoldHint = ConvertFrom-Utf8Base64 '2KjYp9mE2YHYo9ix2KnYjCDYo9mIINin2LbYuti3INmF2Lkg2KfZhNin2LPYqtmF2LHYp9ixINi52YTZiSDZhdmB2KrYp9itINin2YTZhdiz2KfZgdipLg=='
        TypeHint = ConvertFrom-Utf8Base64 '2KfZg9iq2KjZhyDYq9mFINin2LbYuti3IEVudGVy'
        Locked   = ConvertFrom-Utf8Base64 '2YXZgtmB2YQuINin2LbYuti3INmE2YTZgdiq2K0u'
        Unlocked = ConvertFrom-Utf8Base64 '2YXZgdiq2YjYrS4g2KfYtti62Lcg2YTZhNmC2YHZhC4='
        Title    = ConvertFrom-Utf8Base64 '2KfZhNmE2LrYqQ=='
        DropText =ConvertFrom-Utf8Base64 '2KXYstin2YTYqSB7MH0='
        Native   = ConvertFrom-Utf8Base64 '2KfZhNi52LHYqNmK2Kk='
    }
}

$script:Lang = 'en'
$script:Notes = New-Object System.Collections.Generic.List[string]
$script:Faults = New-Object System.Collections.Generic.List[string]   # what is wrong with the hints, thrown together at the end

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
    param([byte] $Vk)
    [NativeKeys]::keybd_event($Vk, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 120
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

function Save-GateShot {
    # The pointer goes to the window's corner first, so no key or button of the card is drawn hovered.
    param([string] $Step)
    $r = (Get-DinoWindow).Current.BoundingRectangle
    Move-MouseTo ([int]($r.Right - 12)) ([int]($r.Bottom - 12))
    Start-Sleep -Milliseconds 400   # fixed-wait: a hover or tooltip fades
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path (Split-Path $script:ResultPath) "gate-$($script:Lang)-$Step.png")
}

function Get-HintGap {
    # From the top of the hint to the top of the button, in px at 100% scale. Measured from the hint's top, not its bottom: the faulty build's hint was itself as tall as the empty block.
    param($HintRect, $ButtonRect, [uint32] $Dpi)
    return [int][math]::Round(($ButtonRect.Top - $HintRect.Top) * 96 / $Dpi)
}

function Test-Hint {
    # The whole hint sentence by its exact name, and the "Back to my books" button close under it. A fault is collected, so every picture is still taken.
    param([string] $Key, [string] $Step)
    $sentence = $Texts[$script:Lang][$Key]
    $where = "$($script:Lang) ${Step}"
    try {
        $hint = Wait-Until { Find-UiaExact (Get-DinoWindow) $sentence } $HintWaitSec "the hint sentence is not in UI Automation by its exact name ($Key)"
        $button = Wait-VisibleId $CardBackId $HintWaitSec "no $CardBackId button under the hint"
        $gap = Get-HintGap $hint.Current.BoundingRectangle $button.Current.BoundingRectangle ([NativeWindow]::Dpi([IntPtr](Get-DinoWindow).Current.NativeWindowHandle))
        if ($gap -le 0 -or $gap -gt $MaxHintGap) { throw "the button is $gap px under the top of the hint, expected 1 to $MaxHintGap" }
        $script:Notes.Add("${where}: hint found by its whole sentence, button $gap px under its top")
    } catch {
        $script:Faults.Add("${where}: $($_.Exception.Message)")
    }
}

function ConvertTo-AsciiDigits {
    # Persian (U+06F0 to U+06F9) and Arabic (U+0660 to U+0669) digits as 0 to 9; everything else unchanged.
    param([string] $Text)
    $chars = foreach ($c in $Text.ToCharArray()) {
        $code = [int]$c
        if ($code -ge 0x06F0 -and $code -le 0x06F9) { [char](0x30 + $code - 0x06F0) }
        elseif ($code -ge 0x0660 -and $code -le 0x0669) { [char](0x30 + $code - 0x0660) }
        else { $c }
    }
    return -join $chars
}

function Get-SumOf {
    # The sum of the two numbers in the question, in whatever language it is asked; nothing when the text does not hold exactly two numbers.
    param([AllowEmptyString()] [AllowNull()] [string] $Text)
    $numbers = [regex]::Matches((ConvertTo-AsciiDigits $Text), '[0-9]+')
    if ($numbers.Count -ne 2) { return $null }
    return [int]$numbers[0].Value + [int]$numbers[1].Value
}

function Find-GateSum {
    $question = Find-UiaVisibleById (Get-DinoWindow) $QuestionId
    if ($question) { return Get-SumOf $question.Current.Name }
    return $null
}

function Find-HoldRing {
    $ring = Find-UiaVisibleById (Get-DinoWindow) $RingId
    if ($ring) { return $ring }
    return Find-UiaExact (Get-DinoWindow) $Texts[$script:Lang].HoldName
}

function Open-Gate {
    Enter-KidsShelf   # locks the shelf when it is unlocked; the gate opens from the lock
    $ring = $null
    Invoke-Uia (Wait-VisibleId 'GalleryLock' 15 'FAIL the lock is not on the shelf')
    try { $ring = Wait-Until { Find-HoldRing } 5 'gate not up' } catch { $ring = $null }
    if (-not $ring) {
        Invoke-Uia (Wait-VisibleId 'GalleryLock' 5 'FAIL the lock vanished before the retry')
        Wait-Until { Find-HoldRing } 15 'FAIL the gate did not open from the lock' | Out-Null
    }
    Focus-DinoWindow
}

function Unlock-Shelf {
    # Through the gate with real keys: hold Space, type the sum with the ordinary digit keys, Enter.
    param([switch] $WithPictures)
    Open-Gate
    if ($WithPictures) { Save-GateShot 'hold'; Test-Hint 'HoldHint' 'hold' }
    Hold-Key $VkSpace $HoldMs
    $sum = [int](Wait-Until { Find-GateSum } 10 'FAIL no question with two numbers after holding the Space bar')
    if ($WithPictures) { Save-GateShot 'question'; Test-Hint 'TypeHint' 'question' }
    foreach ($digit in ([string]$sum).ToCharArray()) { Press-Key ([byte]($VkDigit0 + [int][string]$digit)) }
    Press-Key $VkEnter
    Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) $CardId) } 15 "FAIL the gate is still up after typing $sum and Enter" | Out-Null
    Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 "FAIL the shelf is not unlocked after typing $sum and Enter" | Out-Null
}

function Find-LastByName {
    # The last visible element of that name in the tree: the sheet is drawn over the Language page, which lists the same language names and comes first.
    param([string] $Name)
    $window = Get-DinoWindow
    return Invoke-UiaSearch -What "the sheet's '$Name'" {
        $window.FindAll($script:TreeScope::Descendants, [System.Windows.Automation.Condition]::TrueCondition) |
            Where-Object { $_.Current.Name -ceq $Name -and -not $_.Current.BoundingRectangle.IsEmpty } | Select-Object -Last 1
    }
}

function Skip-DropSheet {
    # A third story language makes the app ask which one goes (the sheet is still in the old language): drop the side language of the onboarding check, else the old app language.
    $old = $Texts[$script:Lang]
    $removeIdle = ($old.DropText -f '').Trim()
    try { Wait-Until { Find-UiaExact (Get-DinoWindow) $removeIdle } 3 'no sheet' | Out-Null } catch { return }
    foreach ($name in @($SideLanguageName, $old.Native)) {
        $row = Find-LastByName $name
        if (-not $row) { continue }
        Invoke-Uia $row
        $removeNow = $old.DropText -f $name
        $button = $null
        try { $button = Wait-Until { Find-UiaExact (Get-DinoWindow) $removeNow } 4 'not picked' } catch { continue }   # that row was the page's own, not the sheet's
        Invoke-Uia $button
        Wait-Until { -not (Find-UiaExact (Get-DinoWindow) $removeNow) } 10 'FAIL the "which language goes" sheet did not close' | Out-Null
        $script:Notes.Add("the app asked which story language goes: dropped $name")
        return
    }
    throw 'FAIL no language could be picked on the "which language goes" sheet'
}

function Find-LanguageRow {
    # The language's row once its middle is inside the window; otherwise the list is scrolled one step down and nothing is returned.
    param([string] $Native)
    $window = Get-DinoWindow
    $r = $window.Current.BoundingRectangle
    $row = Find-UiaExact $window $Native
    if ($row) {
        $b = $row.Current.BoundingRectangle
        $middle = $b.Y + $b.Height / 2
        if ($b.Height -gt 0 -and $middle -gt $r.Y -and $middle -lt ($r.Bottom - 10)) { return $row }
    }
    Move-MouseTo ([int]($r.X + $r.Width / 2)) ([int]($r.Y + $r.Height / 2))
    [Win32.Mouse]::mouse_event(0x0800, 0, 0, [uint32]4294967176, [UIntPtr]::Zero)   # one wheel notch down (-120)
    return $null
}

function Set-AppLanguage {
    # The corner's Settings tab, the Language row, the language, Back: the app rebuilds its pages in the new language and comes back to the Settings tab, still unlocked.
    param([string] $To)
    $old = $Texts[$script:Lang]; $new = $Texts[$To]
    Focus-DinoWindow
    Invoke-Uia (Wait-VisibleId 'GallerySettings' 5 'FAIL no Settings tab in the rail')
    Wait-VisibleId 'SettingsTitle' 15 'FAIL the Settings list did not show after the Settings tab' | Out-Null
    $rowName = "$($old.Title): $($old.Native)"   # Cast_Pair, "{0}: {1}" in all three languages
    Invoke-Uia (Wait-Until { Find-UiaExact (Get-DinoWindow) $rowName 'Button' } 10 "FAIL Settings has no '$rowName' row")
    Wait-VisibleId $BackId 10 'FAIL the Language page did not open' | Out-Null
    Invoke-Uia (Wait-Until { Find-LanguageRow $new.Native } 15 "FAIL the Language page has no '$($new.Native)' row")
    Skip-DropSheet
    Invoke-Uia (Wait-VisibleId $BackId 10 'FAIL no Back arrow on the Language page')
    $script:Lang = $To
    $script:LockedLockName = $new.Locked       # the names the _lib.ps1 lock helpers compare with
    $script:UnlockedLockName = $new.Unlocked
    Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 20 "FAIL the corner did not come back in '$To' after the language change" | Out-Null
}

$script:ResultPath = $ResultFile
Invoke-Check -ResultFile $ResultFile -Body {
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    Initialize-NativeWindow   # for the window's scale
    try {
        Unlock-Shelf
        foreach ($lang in 'fa', 'ar', 'en') {
            Set-AppLanguage $lang
            Unlock-Shelf -WithPictures
            $script:Notes.Add("$lang done at $([int]$watch.Elapsed.TotalSeconds) s")
        }
        Enter-KidsShelf
        if ($script:Faults.Count -gt 0) { throw "FAIL the hints: $($script:Faults -join '; ')" }
    } catch {
        $seen = try { (Get-VisibleNames (Get-DinoWindow)) -join ' / ' } catch { 'not readable' }
        throw "[$($script:Notes -join ' | ')] in '$($script:Lang)' at $([int]$watch.Elapsed.TotalSeconds) s: $($_.Exception.Message) UI: $seen"
    }
    "the gate opened, asked and unlocked in Persian, Arabic and English; the app is back in English on the locked shelf; pictures gate-<fa|ar|en>-hold.png and gate-<fa|ar|en>-question.png. $($script:Notes -join '; ')"
}
