# after: dino-launch
# Slice 826 part D (Windows): the grown-up lock opens by the ways that are on, in English and Persian. The VM has no Windows Hello and the Release test package no hook dispatcher, so the check writes two request files into the app data
# folder (FullShelfRequest): device-unlock.request (the answer a pretend Hello box gives) and passcode.request (lock-ways on=... default=... code=set|clear), and reads the outcome in window-trace.log.
# Opt-in: Invoke-DesktopTest.ps1 -App dino -Check dino-lock-ways -CopyOut <host folder>. Pictures 826d-<screen>-<lang>.png are saved next to the result file, for the comparison with the boards LockFace, LockFaceNo, PassEnter and Lock.
# English: Hello asks by itself (the box stays open) and the other ways are offered; it fails; the passcode is typed on the real keyboard, Backspace takes a number back, Enter does not press "Back to my books"; a wrong passcode says so; the fifth
# starts the 30-second wait, which stops the keys and leaves the other ways; "A sum" shows the hold with the other ways under it; "Forgot the passcode?" asks Hello, then Make a passcode, Skip opens the lock. Then the passcode opens it, and
# with no passcode and no Hello the hold and the sum is left. Persian: the same screens and words. Ends in English with no ways, no passcode and the real box. No typed digit may appear in window-trace.log. Under 10 minutes.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$VkEnter = 0x0D; $VkBack = 0x08; $VkDigit0 = 0x30
$TestPasscode = '1234'      # DinoTestCommands.TestPasscode
$WrongPasscode = '9876'
$BackId = 'GrownUpBack'
$CardBackId = 'GateCardBack'
$WrongTriesBeforeWait = 5
$script:Lang = 'en'

function ConvertFrom-Utf8Base64 {
    # The guest's Windows PowerShell reads a file without a byte order mark as ANSI, so this file stays ASCII and carries the translations as base64 of their UTF-8 bytes.
    param([string] $Text)
    return [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($Text))
}

# Gate*.resx: Hello = Gate_UnlockWith with Windows Hello, Failed = Gate_FailedSub, Enter = Gate_EnterPasscode, Wrong = Gate_WrongPasscode; the rest as in dino-passcode.ps1.
$Texts = @{
    en = @{
        Hello = 'Unlock with Windows Hello'; Failed = 'Try again, or unlock another way.'; Enter = 'Enter your passcode'; Wrong = 'Not the right passcode. Try again.'
        Locked = 'Locked. Tap to unlock.'; Unlocked = 'Unlocked. Tap to lock.'; Language = 'Language'; Native = 'English'
    }
    fa = @{
        Hello = ConvertFrom-Utf8Base64 '2KjYp9iyINqp2LHYr9mGINmC2YHZhCDYqNinIFdpbmRvd3MgSGVsbG8='
        Failed = ConvertFrom-Utf8Base64 '2K/ZiNio2KfYsdmHINin2YXYqtit2KfZhiDaqdmG24zYr9iMINuM2Kcg2YLZgdmEINix2Kcg2KzZiNixINiv24zar9ix24wg2KjYp9iyINqp2YbbjNivLg=='
        Enter = ConvertFrom-Utf8Base64 '2LHZhdiyINiu2YjYryDYsdinINmI2KfYsdivINqp2YbbjNiv'
        Wrong = ConvertFrom-Utf8Base64 '2LHZhdiyINiv2LHYs9iqINmG2KjZiNivLiDYr9mI2KjYp9ix2Ycg2KfZhdiq2K3Yp9mGINqp2YbbjNivLg=='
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

function Wait-NoId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) $Id) } $TimeoutSec $Failure | Out-Null
}

function Wait-Name {
    param([string] $Name)
    Wait-Until { Find-UiaExact (Get-DinoWindow) $Name } 10 "FAIL '$Name' is not on the lock" | Out-Null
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
    Start-Sleep -Milliseconds 200
}

function Send-TypedDigits {
    param([string] $Digits)
    foreach ($d in $Digits.ToCharArray()) { Press-Key ([byte]($VkDigit0 + [int][string]$d)) }
}

function Get-LocalStatePath {
    $pkg = Get-InstalledPackage $PackageName
    return Join-Path $env:LOCALAPPDATA "Packages\$($pkg.PackageFamilyName)\LocalState"
}

function Get-TraceText {
    $path = Join-Path (Get-LocalStatePath) 'window-trace.log'
    if (-not (Test-Path $path)) { return '' }
    try { return [IO.File]::ReadAllText($path) } catch { return '' }
}

function Get-TraceCount { return @((Get-TraceText).TrimEnd() -split "`r?`n").Count }

function Wait-TraceLine {
    # A new trace line with the text that was not there before $Before lines.
    param([string] $Text, [int] $Before, [int] $Seconds = 15)
    Wait-Until {
        @((Get-TraceText) -split "`r?`n") | Select-Object -Skip $Before | Where-Object { $_.Contains($Text) } | Select-Object -First 1
    } $Seconds "FAIL window-trace.log has no new line with '$Text'" | Out-Null
}

function Send-Request {
    # Writes one request file and waits for its outcome line.
    param([string] $File, [string] $Text, [string] $Outcome)
    $before = Get-TraceCount
    Set-Content -Path (Join-Path (Get-LocalStatePath) $File) -Value $Text
    Wait-TraceLine $Outcome $before
}

function Set-Lock {
    param([string] $Box, [string] $On, [string] $Default, [string] $Code)
    Send-Request 'device-unlock.request' $Box "HOOK device-unlock ok $Box"
    Send-Request 'passcode.request' "lock-ways on=$On default=$Default code=$Code" 'HOOK lock-ways saved'
}

function Open-Lock {
    # Taps the shelf's lock until the lock asks by the way with this id (a tap can be lost: once more).
    param([string] $Id)
    Invoke-Uia (Wait-VisibleId 'GalleryLock' 15 'FAIL the lock is not on the shelf')
    try { Wait-VisibleId $Id 6 'not yet' | Out-Null }
    catch {
        Invoke-Uia (Wait-VisibleId 'GalleryLock' 5 'FAIL the lock vanished before the retry')
        Wait-VisibleId $Id 15 "FAIL the lock did not open on $Id" | Out-Null
    }
}

function Save-LockShot {
    param([string] $Name)
    $r = (Get-DinoWindow).Current.BoundingRectangle
    Move-MouseTo ([int]($r.Right - 12)) ([int]($r.Bottom - 12))
    Start-Sleep -Milliseconds 400   # fixed-wait: a hover fades
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path (Split-Path $script:ResultPath) "826d-$Name-$($script:Lang).png")
}

function Assert-Dots {
    # The dots say how many numbers are typed ("2 of 4 numbers typed"), never which.
    param([int] $Typed)
    $name = (Wait-VisibleId 'GatePasscodeDots' 10 'FAIL no dots on the passcode screen').Current.Name
    if ($script:Lang -eq 'en' -and -not $name.StartsWith("$Typed of ")) { throw "FAIL the dots read '$name' after $Typed numbers" }
}

function Test-FaceAndPasscode {
    # The face, the failed face, the passcode, a wrong one and the wait, in the current language; ends on the passcode screen with the wait running.
    $t = $Texts[$script:Lang]
    Set-Lock 'waits' 'face,passcode,sum' 'face' 'set'
    Open-Lock 'GateWayAsk'
    Wait-Name $t.Hello
    foreach ($id in 'GateWay_passcode', 'GateWay_sum') { Wait-VisibleId $id 5 "FAIL $id is not offered" | Out-Null }
    Save-LockShot 'face'
    Invoke-Uia (Wait-VisibleId $CardBackId 5 'FAIL no Back to my books on the lock')
    Wait-NoId $CardBackId 10 'FAIL Back to my books did not close the lock'
    Set-Lock 'notmatched' 'face,passcode,sum' 'face' 'set'
    Open-Lock 'GateFaceAgain'
    Wait-Name $t.Failed
    Save-LockShot 'face-failed'
    Invoke-Uia (Wait-VisibleId 'GateWay_passcode' 5 'FAIL no Passcode button after the failed face')
    Wait-Name $t.Enter
    Save-LockShot 'passcode'
    Focus-DinoWindow
    Send-TypedDigits $WrongPasscode.Substring(0, 3)
    Assert-Dots 3
    Press-Key $VkBack
    Assert-Dots 2
    Press-Key $VkEnter
    Assert-Dots 2   # Enter sends nothing here and does not press Back to my books
    $before = Get-TraceCount
    Send-TypedDigits $WrongPasscode.Substring(2, 2)
    Wait-TraceLine '[Lock] passcode Wrong' $before
    Wait-Name $t.Wrong
    Save-LockShot 'passcode-wrong'
    for ($i = 2; $i -le $WrongTriesBeforeWait; $i++) {
        $before = Get-TraceCount
        Send-TypedDigits $WrongPasscode
        Wait-TraceLine '[Lock] passcode W' $before
    }
    Wait-TraceLine '[Lock] passcode WaitStarted' $before
    Save-LockShot 'passcode-wait'
    Send-TypedDigits '12'
    Assert-Dots 0   # the wait stops the keys
}

function Test-SumAndForgot {
    # During the wait: the hold with the other ways under it, then Forgot, the pretend Hello says yes, Make a passcode, Skip: the lock is open.
    Invoke-Uia (Wait-VisibleId 'GateWay_sum' 5 'FAIL no A sum button during the wait')
    Wait-VisibleId 'GateCardHoldRing' 10 'FAIL the hold did not show' | Out-Null
    Wait-VisibleId 'GateWay_face' 5 'FAIL the hold does not offer the other ways' | Out-Null
    Save-LockShot 'hold'
    Invoke-Uia (Wait-VisibleId 'GateWay_passcode' 5 'FAIL no Passcode button on the hold')
    Invoke-Uia (Wait-VisibleId 'GateForgot' 10 'FAIL no Forgot the passcode on the passcode screen')
    Wait-VisibleId 'PasscodeTitle' 15 'FAIL Make a passcode did not open after Hello said yes' | Out-Null
    Save-LockShot 'forgot-new'
    Invoke-Uia (Wait-VisibleId 'PasscodeSkip' 5 'FAIL no Skip on Make a passcode')
    Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 'FAIL the lock did not open after Forgot and Skip' | Out-Null
}

function Test-PasscodeOpens {
    Enter-KidsShelf
    Set-Lock 'waits' 'passcode,sum' 'passcode' 'set'
    Open-Lock 'GatePasscodeDots'
    foreach ($d in $TestPasscode.ToCharArray()) { Invoke-Uia (Wait-VisibleId "PasscodeKey$d" 5 "FAIL no key $d") }
    Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 'FAIL the right passcode did not open the lock' | Out-Null
}

function Test-NobodyLockedOut {
    # Only the passcode is on and there is none. Hello is set up: it asks. It is not: the hold and the sum.
    Enter-KidsShelf
    Set-Lock 'waits' 'passcode' 'passcode' 'clear'
    Open-Lock 'GateWayAsk'
    Invoke-Uia (Wait-VisibleId $CardBackId 5 'FAIL no Back to my books on the lock')
    Wait-NoId $CardBackId 10 'FAIL Back to my books did not close the lock'
    Set-Lock 'nocode' 'passcode' 'passcode' 'clear'
    Open-Lock 'GateCardHoldRing'
    Invoke-Uia (Wait-VisibleId $CardBackId 5 'FAIL no Back to my books on the hold')
    Wait-NoId $CardBackId 10 'FAIL Back to my books did not close the hold'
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
    # From the unlocked shelf: the Settings tab, the Language row, the language, Back (as dino-passcode.ps1).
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

$script:ResultPath = $ResultFile
Invoke-Check -ResultFile $ResultFile -Body {
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    Initialize-NativeWindow
    $notes = New-Object System.Collections.Generic.List[string]
    try {
        Enter-KidsShelf
        Test-FaceAndPasscode
        Test-SumAndForgot
        $notes.Add("English screens at $([int]$watch.Elapsed.TotalSeconds) s")
        Test-PasscodeOpens
        $notes.Add('the passcode opens it')
        Set-AppLanguage 'fa'
        Enter-KidsShelf
        Test-FaceAndPasscode
        Test-SumAndForgot
        $notes.Add("Persian screens at $([int]$watch.Elapsed.TotalSeconds) s")
        Set-AppLanguage 'en'
        Test-NobodyLockedOut
        $notes.Add('nobody is locked out')
        $leaked = Get-TraceText | Select-String -Pattern "$TestPasscode|$WrongPasscode"
        if ($leaked) { throw 'FAIL a typed number reached window-trace.log' }
        if ($watch.Elapsed.TotalMinutes -gt 10) { throw 'FAIL the check took over 10 minutes' }
    } catch {
        $seen = try { (Get-VisibleNames (Get-DinoWindow)) -join ' / ' } catch { 'not readable' }
        throw "[$($notes -join ' | ')] in '$($script:Lang)' at $([int]$watch.Elapsed.TotalSeconds) s: $($_.Exception.Message) UI: $seen"
    } finally {
        try { Set-Lock 'off' 'none' 'sum' 'clear' } catch { }
    }
    "The lock opens by the ways that are on, in English and Persian (pictures 826d-*.png), and nobody is locked out; no number in window-trace.log. $($notes -join '; ')"
}
