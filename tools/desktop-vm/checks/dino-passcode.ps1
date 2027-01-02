# after: dino-launch
# Slice 826 part B (Windows): "Make a passcode" in English and Persian. The Release test package has no hook dispatcher, so the check writes passcode.request (FullShelfRequest.PasscodeFileName: the hook
# name and its keys, or passcode-state / passcode-clear) into the app data folder and reads the outcome lines in window-trace.log. Opt-in: Invoke-DesktopTest.ps1 -App dino -Check dino-passcode -CopyOut <host folder>.
# Per language: the page opens (English also once with the setup step bar, "Step 5 of 6"), a picture is saved (passcode-<lang>.png next to the result file), two different fours show the mismatch message,
# the same four typed twice and Continue sets the passcode (passcode-state set). English then restarts the app and the passcode is still set. No typed digit may appear in window-trace.log.
# Persian is put on through the Settings tab's Language row (as dino-gate-languages.ps1 does); the app is put back in English at the end and the passcode cleared. Stays under 10 minutes.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$VkSpace = 0x20; $VkEnter = 0x0D; $VkDigit0 = 0x30
$HoldMs = 3600
$RepeatMs = 250
$FirstFour = '1357'; $OtherFour = '2468'
$BackId = 'GrownUpBack'
$HoldRingName = 'Press and hold for 1 second'   # Gate_HoldDescription on the card's ring
$script:Lang = 'en'

function ConvertFrom-Utf8Base64 {
    # The guest's Windows PowerShell reads a file without a byte order mark as ANSI, so this file stays ASCII and carries the translations as base64 of their UTF-8 bytes.
    param([string] $Text)
    return [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($Text))
}

# AppResources / Features/LockWays resx texts: Title = Passcode_Title, Again = Passcode_TitleAgain, Mismatch = Passcode_Mismatch, Continue = Common_Continue, Skip = Passcode_Skip,
# Locked/Unlocked = Lock_LockedA11y/Lock_UnlockedA11y, Language = Language_Title, Native = the language's own name.
$Texts = @{
    en = @{
        Title = 'Make a passcode'; Again = 'Type it once more'; Mismatch = [string]([char]0x0054) + 'he two ' + 'didn' + [char]0x2019 + 't match. Start again.'
        Continue = 'Continue'; Skip = 'Skip the passcode'; Locked = 'Locked. Tap to unlock.'; Unlocked = 'Unlocked. Tap to lock.'; Language = 'Language'; Native = 'English'
    }
    fa = @{
        Title = ConvertFrom-Utf8Base64 '24zaqSDYsdmF2LIg2KjYs9in2LLbjNiv'
        Again = ConvertFrom-Utf8Base64 '24zaqSDYqNin2LEg2K/bjNqv2LEg2KjZhtmI24zYs9uM2K8='
        Mismatch = ConvertFrom-Utf8Base64 '2KfbjNmGINiv2Ygg24zaqduMINmG2KjZiNiv2YbYry4g2KfYsiDYp9mI2YQg2LTYsdmI2Lkg2qnZhtuM2K8u'
        Continue = ConvertFrom-Utf8Base64 '2KfYr9in2YXZhw=='
        Skip = ConvertFrom-Utf8Base64 '2LHYryDaqdix2K/ZhiDYsdmF2LI='
        Locked = ConvertFrom-Utf8Base64 '2YLZgdmE4oCM2LTYr9mHLiDYqNix2KfbjCDYqNin2LIg2qnYsdiv2YYg2KjYstmG24zYry4='
        Unlocked = ConvertFrom-Utf8Base64 '2KjYp9iyLiDYqNix2KfbjCDZgtmB2YQg2qnYsdiv2YYg2KjYstmG24zYry4='
        Language = ConvertFrom-Utf8Base64 '2LLYqNin2YY='
        Native = ConvertFrom-Utf8Base64 '2YHYp9ix2LPbjA=='
    }
}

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

function Get-TracePath {
    $pkg = Get-InstalledPackage $PackageName
    return Join-Path $env:LOCALAPPDATA "Packages\$($pkg.PackageFamilyName)\LocalState\window-trace.log"
}

function Get-TraceText {
    $path = Get-TracePath
    if (-not (Test-Path $path)) { return '' }
    try { return [IO.File]::ReadAllText($path) } catch { return '' }
}

function Send-PasscodeRequest {
    # Writes the request and waits until the app took (deleted) the file.
    param([string] $Text)
    $pkg = Get-InstalledPackage $PackageName
    $file = Join-Path (Join-Path $env:LOCALAPPDATA "Packages\$($pkg.PackageFamilyName)\LocalState") 'passcode.request'
    Set-Content -Path $file -Value $Text
    Wait-Until { -not (Test-Path $file) } 10 "FAIL the app did not take the passcode request '$Text'" | Out-Null
}

function Wait-TraceLine {
    # A new trace line matching the pattern that was not there before $Before lines.
    param([string] $Pattern, [int] $Before, [int] $Seconds = 15)
    return Wait-Until {
        $lines = @((Get-TraceText) -split "`r?`n")
        $new = $lines | Select-Object -Skip $Before | Where-Object { $_ -match $Pattern } | Select-Object -First 1
        if ($new) { $new }
    } $Seconds "FAIL window-trace.log has no line like '$Pattern'"
}

function Get-TraceCount { return @((Get-TraceText).TrimEnd() -split "`r?`n").Count }

function Read-PasscodeState {
    $before = Get-TraceCount
    Send-PasscodeRequest 'passcode-state'
    $line = Wait-TraceLine 'HOOK passcode-state (set|none)' $before
    if ($line -match 'passcode-state (set|none)') { return $Matches[1] }
    throw "FAIL unreadable state line: $line"
}

function Press-Digits {
    param([string] $Digits)
    foreach ($d in $Digits.ToCharArray()) {
        Invoke-Uia (Wait-VisibleId "PasscodeKey$d" 10 "FAIL no key $d on the passcode pad")
        Start-Sleep -Milliseconds 250
    }
}

function Open-MakePage {
    param([string] $Keys)
    $before = Get-TraceCount
    Send-PasscodeRequest "passcode-make $Keys"
    Wait-TraceLine 'HOOK passcode-make ok' $before | Out-Null
    $t = Wait-VisibleId 'PasscodeTitle' 15 'FAIL the Make a passcode page did not show'
    return $t
}

function Assert-Name {
    param([string] $Id, [string] $Expected)
    $e = Wait-VisibleId $Id 10 "FAIL no $Id on the page"
    if ($e.Current.Name -cne $Expected) { throw "FAIL $Id reads '$($e.Current.Name)', expected '$Expected'" }
}

function Save-PasscodeShot {
    param([string] $Name)
    $r = (Get-DinoWindow).Current.BoundingRectangle
    Move-MouseTo ([int]($r.Right - 12)) ([int]($r.Bottom - 12))
    Start-Sleep -Milliseconds 400   # fixed-wait: a hover fades
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path (Split-Path $script:ResultPath) "$Name.png")
}

function Test-PageInLanguage {
    # One full pass on the page in the current language: the words, the picture, a mismatch, then made.
    param([string] $Lang)
    $t = $Texts[$Lang]
    Open-MakePage '' | Out-Null
    Assert-Name 'PasscodeTitle' $t.Title
    Save-PasscodeShot "passcode-$Lang"
    Press-Digits $FirstFour
    Assert-Name 'PasscodeTitle' $t.Again
    Press-Digits $OtherFour
    Assert-Name 'PasscodeMessage' $t.Mismatch
    Assert-Name 'PasscodeTitle' $t.Title
    Press-Digits $FirstFour
    Press-Digits $FirstFour
    $before = Get-TraceCount
    Invoke-Uia (Wait-VisibleId 'PasscodeContinue' 10 'FAIL no Continue button after the same four twice')
    Wait-TraceLine 'HOOK passcode-make ended made' $before | Out-Null
    if ((Read-PasscodeState) -ne 'set') { throw "FAIL the state after Continue in '$Lang' is not set" }
}

function Unlock-Shelf {
    # Through the gate with real keys: hold Space, type the sum, Enter.
    Enter-KidsShelf
    $back = Find-UiaById (Get-DinoWindow) 'ReadingBack'
    if ($back) { Invoke-Uia $back }
    Invoke-Uia (Wait-VisibleId 'GalleryLock' 15 'FAIL the lock is not on the shelf')
    # The Windows card layout names its ring GateCardHoldRing, so it is found by its spoken name, as dino-gate-focus does (the label above it has a full stop: exact lookup only).
    $ring = $null
    try { $ring = Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 5 'gate not up' } catch { $ring = $null }
    if (-not $ring) {   # a tap can be lost: tap once more, as dino-gate does
        Invoke-Uia (Wait-VisibleId 'GalleryLock' 5 'FAIL the lock vanished before the retry')
        Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 15 'FAIL the gate did not open from the lock' | Out-Null
    }
    Focus-DinoWindow
    $until = (Get-Date).AddMilliseconds($HoldMs)
    try {
        while ((Get-Date) -lt $until) { [NativeKeys]::keybd_event($VkSpace, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds $RepeatMs }
    } finally { [NativeKeys]::keybd_event($VkSpace, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero) }
    Start-Sleep -Milliseconds 300
    $q = Wait-VisibleId 'GateQuestion' 10 'FAIL no question after holding the Space bar'
    $numbers = [regex]::Matches((ConvertTo-AsciiDigits $q.Current.Name), '[0-9]+')
    if ($numbers.Count -ne 2) { throw "FAIL the question '$($q.Current.Name)' has not two numbers" }
    $sum = [int]$numbers[0].Value + [int]$numbers[1].Value
    foreach ($digit in ([string]$sum).ToCharArray()) { Press-Key ([byte]($VkDigit0 + [int][string]$digit)) }
    Press-Key $VkEnter
    Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 "FAIL the shelf is not unlocked after typing $sum" | Out-Null
}

function Press-Key {
    param([byte] $Vk)
    [NativeKeys]::keybd_event($Vk, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 120
    [NativeKeys]::keybd_event($Vk, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 300
}

function ConvertTo-AsciiDigits {
    param([string] $Text)
    $chars = foreach ($c in $Text.ToCharArray()) {
        $code = [int]$c
        if ($code -ge 0x06F0 -and $code -le 0x06F9) { [char](0x30 + $code - 0x06F0) }
        elseif ($code -ge 0x0660 -and $code -le 0x0669) { [char](0x30 + $code - 0x0660) }
        else { $c }
    }
    return -join $chars
}

function Find-LanguageRow {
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
    [Win32.Mouse]::mouse_event(0x0800, 0, 0, [uint32]4294967176, [UIntPtr]::Zero)   # one wheel notch down
    return $null
}

function Set-AppLanguage {
    # The corner's Settings tab, the Language row, the language, Back: the app rebuilds its pages in the new language and comes back to the Settings tab, still unlocked.
    param([string] $To)
    $old = $Texts[$script:Lang]; $new = $Texts[$To]
    Focus-DinoWindow
    Invoke-Uia (Wait-VisibleId 'GallerySettings' 5 'FAIL no Settings tab in the rail')
    Wait-VisibleId 'SettingsTitle' 15 'FAIL the Settings list did not show after the Settings tab' | Out-Null
    $rowName = "$($old.Language): $($old.Native)"
    Invoke-Uia (Wait-Until { Find-UiaExact (Get-DinoWindow) $rowName 'Button' } 10 "FAIL Settings has no '$rowName' row")
    Wait-VisibleId $BackId 10 'FAIL the Language page did not open' | Out-Null
    Invoke-Uia (Wait-Until { Find-LanguageRow $new.Native } 15 "FAIL the Language page has no '$($new.Native)' row")
    Invoke-Uia (Wait-VisibleId $BackId 10 'FAIL no Back arrow on the Language page')
    $script:Lang = $To
    $script:LockedLockName = $new.Locked
    $script:UnlockedLockName = $new.Unlocked
    Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 20 "FAIL the corner did not come back in '$To'" | Out-Null
}

function Test-RestartKeeps {
    Get-Process -Name DinoReader.App -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 2   # fixed-wait: the killed process lets go of its files
    Start-PackagedApp (Get-InstalledPackage $PackageName)
    Wait-Until { Get-AppWindows 'DinoReader.App' | Select-Object -First 1 } 60 'FAIL the app did not start again' | Out-Null
    Wait-Until { Get-Process -Name DinoReader.App -ErrorAction SilentlyContinue } 10 'FAIL no process after the restart' | Out-Null
    Start-Sleep -Seconds 5   # fixed-wait: the request watcher starts with the app
    if ((Read-PasscodeState) -ne 'set') { throw 'FAIL the passcode did not survive a restart' }
}

$script:ResultPath = $ResultFile
Invoke-Check -ResultFile $ResultFile -Body {
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    Initialize-NativeWindow
    $notes = New-Object System.Collections.Generic.List[string]
    try {
        Send-PasscodeRequest 'passcode-clear'
        Start-Sleep -Seconds 1   # fixed-wait: the cleared state settles
        # English, with the setup step bar: the bar says "Step 5 of 6", Skip saves nothing.
        Open-MakePage 'where=setup step=5 steps=6' | Out-Null
        Assert-Name 'PasscodeTitle' $Texts.en.Title
        $bar = Wait-Until { Find-UiaExact (Get-DinoWindow) 'Step 5 of 6' } 10 'FAIL the setup step bar does not read "Step 5 of 6"'
        $before = Get-TraceCount
        Invoke-Uia (Wait-VisibleId 'PasscodeSkip' 10 'FAIL no Skip on the page')
        Wait-TraceLine 'HOOK passcode-make ended skipped' $before | Out-Null
        if ((Read-PasscodeState) -ne 'none') { throw 'FAIL Skip saved a passcode' }
        $notes.Add("step bar and Skip ok at $([int]$watch.Elapsed.TotalSeconds) s")
        Test-PageInLanguage 'en'
        $notes.Add("English made at $([int]$watch.Elapsed.TotalSeconds) s")
        Test-RestartKeeps
        $notes.Add('restart keeps it')
        Send-PasscodeRequest 'passcode-clear'
        Unlock-Shelf
        Set-AppLanguage 'fa'
        Test-PageInLanguage 'fa'
        $notes.Add("Persian made at $([int]$watch.Elapsed.TotalSeconds) s")
        Send-PasscodeRequest 'passcode-clear'
        Set-AppLanguage 'en'
        $leaked = Get-TraceText | Select-String -Pattern '1357|2468'
        if ($leaked) { throw "FAIL a typed digit reached window-trace.log: $($leaked.Line)" }
        if ($watch.Elapsed.TotalMinutes -gt 10) { throw 'FAIL the check took over 10 minutes' }
    } catch {
        $seen = try { (Get-VisibleNames (Get-DinoWindow)) -join ' / ' } catch { 'not readable' }
        throw "[$($notes -join ' | ')] in '$($script:Lang)' at $([int]$watch.Elapsed.TotalSeconds) s: $($_.Exception.Message) UI: $seen"
    }
    "Make a passcode works in English and Persian (pictures passcode-en.png, passcode-fa.png): mismatch message, made, state set, restart keeps it, no digit in window-trace.log. $($notes -join '; ')"
}
