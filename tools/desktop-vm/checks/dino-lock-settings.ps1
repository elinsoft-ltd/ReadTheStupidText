# after: dino-launch
# Slice 826 part E (Windows): Settings, "Grown-up lock" (the first row of "This computer") and its page, in English and Persian. Written in a cloud session that could not run it: the first run is the PC's.
# The VM has no Windows Hello and the Release test package no hook dispatcher, so the check writes the request files of dino-lock-ways.ps1 (device-unlock.request: the answer a pretend Hello box gives; passcode.request: lock-ways on=... default=... code=set|clear)
# and reads the outcome in window-trace.log. Windows has no usage lines in the trace (they are Debug only), so what is checked is on the screen: the row and its value, the cards, a switch turned on by a match, the last switch disabled, Make a passcode and Skip, "Change passcode" shown only while the passcode is on.
# Opt-in: Invoke-DesktopTest.ps1 -App dino -Check dino-lock-settings -CopyOut <host folder>. Pictures 826e-<screen>-<lang>.png are saved next to the result file, for the comparison with the boards LockSettings, Settings and PassMake. Ends in English with no ways, no passcode and the real box. Under 10 minutes.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$TestPasscode = '1234'      # DinoTestCommands.TestPasscode
$BackId = 'GrownUpBack'
$script:Lang = 'en'

function ConvertFrom-Utf8Base64 {
    # The guest's Windows PowerShell reads a file without a byte order mark as ANSI, so this file stays ASCII and carries the translations as base64 of their UTF-8 bytes.
    param([string] $Text)
    return [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($Text))
}

# Title = LockWays_Title; Language, Native, Locked, Unlocked as in dino-lock-ways.ps1.
$Texts = @{
    en = @{ Title = 'Grown-up lock'; Language = 'Language'; Native = 'English'; Locked = 'Locked. Tap to unlock.'; Unlocked = 'Unlocked. Tap to lock.'; On = 'On'; HelloLine = 'Quick, the way you sign in to this computer'; HelloTitle = 'Windows Hello' }
    fa = @{
        On = ConvertFrom-Utf8Base64 '2LHZiNi02YY='
        HelloLine = ConvertFrom-Utf8Base64 '2LPYsduM2LnYjCDZh9mF2KfZhuKAjNi32YjYsSDaqdmHINmI2KfYsdivINin24zZhiDYsdin24zYp9mG2Ycg2YXbjOKAjNi02YjbjNiv'
        HelloTitle = ([string][char]0x2067 + 'Windows Hello' + [char]0x2069)   # the name in a right-to-left isolate (LockWaysPlan.NameShown)
        Title = ConvertFrom-Utf8Base64 '2YLZgdmEINio2LLYsdqv2LPYp9mE'
        Language = ConvertFrom-Utf8Base64 '2LLYqNin2YY='
        Native = ConvertFrom-Utf8Base64 '2YHYp9ix2LPbjA=='
        Locked = ConvertFrom-Utf8Base64 '2YLZgdmE4oCM2LTYr9mHLiDYqNix2KfbjCDYqNin2LIg2qnYsdiv2YYg2KjYstmG24zYry4='
        Unlocked = ConvertFrom-Utf8Base64 '2KjYp9iyLiDYqNix2KfbjCDZgtmB2YQg2qnYsdiv2YYg2KjYstmG24zYry4='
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

function Wait-Enabled {
    # The element with this id is on the page and its switch is enabled (or not).
    param([string] $Id, [bool] $Enabled, [string] $Failure)
    Wait-Until {
        $e = Find-UiaVisibleById (Get-DinoWindow) $Id
        $e -and ($e.Current.IsEnabled -eq $Enabled)
    } 15 $Failure | Out-Null
}

function Get-SwitchToggleState {
    # The switch's on or off as Windows UI Automation reports it (TogglePattern): 'On', 'Off', or 'none' when the switch has no toggle.
    param([string] $Id)
    $e = Wait-VisibleId $Id 5 "FAIL no switch $Id"
    $pattern = $null
    if (-not $e.TryGetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern, [ref]$pattern)) { return 'none' }
    return [string]$pattern.Current.ToggleState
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
    param([string] $Text, [int] $Before, [int] $Seconds = 15)
    Wait-Until {
        @((Get-TraceText) -split "`r?`n") | Select-Object -Skip $Before | Where-Object { $_.Contains($Text) } | Select-Object -First 1
    } $Seconds "FAIL window-trace.log has no new line with '$Text'" | Out-Null
}

function Send-Request {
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

function Save-Shot {
    param([string] $Name)
    $r = (Get-DinoWindow).Current.BoundingRectangle
    Move-MouseTo ([int]($r.Right - 12)) ([int]($r.Bottom - 12))
    Start-Sleep -Milliseconds 400   # fixed-wait: a hover fades
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path (Split-Path $script:ResultPath) "826e-$Name-$($script:Lang).png")
}

function Click-Id {
    param([string] $Id, [string] $Failure)
    Invoke-Uia (Wait-VisibleId $Id 10 $Failure)
}

function Open-LockPage {
    # From the unlocked shelf: the Settings tab, the Grown-up lock row, its page.
    Focus-DinoWindow
    Click-Id 'GallerySettings' 'FAIL no Settings tab in the rail'
    Wait-VisibleId 'SettingsTitle' 15 'FAIL the Settings list did not show' | Out-Null
    Wait-VisibleId 'SettingsGrownUpLockRow' 10 'FAIL the Grown-up lock row is not in Settings' | Out-Null
    Save-Shot 'settings-row'
    Click-Id 'SettingsGrownUpLockRow' 'FAIL no Grown-up lock row'
    Wait-VisibleId 'LockWaysSwitch_sum' 15 'FAIL the Grown-up lock page did not open' | Out-Null
}

function Unlock-ByPasscode {
    # Unlocks the shelf by the passcode (the ways are set for it), so Settings is reachable.
    Enter-KidsShelf
    Set-Lock 'matched' 'passcode,sum' 'passcode' 'set'
    Click-Id 'GalleryLock' 'FAIL the lock is not on the shelf'
    Wait-VisibleId 'GatePasscodeDots' 15 'FAIL the lock did not ask for the passcode' | Out-Null
    foreach ($d in $TestPasscode.ToCharArray()) { Invoke-Uia (Wait-VisibleId "PasscodeKey$d" 5 "FAIL no key $d") }
    Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 'FAIL the right passcode did not open the lock' | Out-Null
}

function Complete-Setup {
    # When the onboarding checks before this one stopped on the voice step (known intermittent), reach the shelf as dino-onboarding-skip.ps1 does: Skip, the tour set done, the corner locked.
    $skip = Find-UiaVisibleById (Get-DinoWindow) 'OnboardingSkipStep'
    if ($skip) {
        Invoke-Uia $skip
        Wait-Until { (Test-UnlockedCornerShown (Get-DinoWindow)) -or (Test-LockedShelfShown (Get-DinoWindow)) } 60 'FAIL Skip on the voice step did not end setup' | Out-Null
        $script:UsedSkip = $true
    }
    Set-TourMode (Get-InstalledPackage $PackageName) 'done'
    Wait-NoTour { Get-DinoWindow }
    Enter-KidsShelf
}

function Test-OpensBySaved {
    # The ways saved on the page are Windows Hello (default) and the sum: the shelf's lock asks Hello first.
    Enter-KidsShelf
    Send-Request 'device-unlock.request' 'waits' 'HOOK device-unlock ok waits'
    Click-Id 'GalleryLock' 'FAIL the lock is not on the shelf'
    Wait-VisibleId 'GateWayAsk' 15 'FAIL the lock did not ask by the saved default (Windows Hello)' | Out-Null
    Wait-VisibleId 'GateWay_sum' 5 'FAIL the lock does not offer the sum' | Out-Null
    if (Find-UiaVisibleById (Get-DinoWindow) 'GateWay_passcode') { throw 'FAIL the lock offers the skipped passcode' }
    Save-Shot 'lock-saved-default'
    Click-Id 'GateCardBack' 'FAIL no Back to my books on the lock'
    Wait-NoId 'GateCardBack' 10 'FAIL Back to my books did not close the lock'
}

function Test-LockPage {
    # The page in the current language: the cards, the switches, the last switch disabled, Change passcode only while the passcode is on.
    $t = $Texts[$script:Lang]
    Unlock-ByPasscode
    Open-LockPage
    if (-not (Wait-Until { Find-UiaExact (Get-DinoWindow) $t.Title } 10 "FAIL the page has no '$($t.Title)' title")) { throw 'FAIL no title' }
    # A card is a Border, which Windows UI Automation does not expose: its switch stands for it.
    foreach ($id in 'LockWaysSwitch_face', 'LockWaysSwitch_passcode', 'LockWaysSwitch_sum') { Wait-VisibleId $id 5 "FAIL $id is not on the page" | Out-Null }
    Wait-VisibleId 'LockWaysChangePasscode' 5 'FAIL Change passcode is not shown while the passcode is on' | Out-Null
    # Slice 826 part E follow-up: the face card speaks of this computer, never of a phone; its title is the name in a right-to-left isolate on a right-to-left page (a Latin name then sits on the reading side; UI Automation gives the same bounds to both lines, so the side itself is a picture check).
    if (-not (Wait-Until { Find-UiaExact (Get-DinoWindow) $t.HelloLine } 5 "FAIL the Windows Hello card does not say '$($t.HelloLine)'")) { throw 'FAIL no Windows Hello line' }
    if (-not (Wait-Until { Find-UiaExact (Get-DinoWindow) $t.HelloTitle } 5 'FAIL the Windows Hello card title is not drawn for this page direction')) { throw 'FAIL no Windows Hello title' }
    Save-Shot 'lock-ways'
    # The ways start as the passcode and the sum. Passcode off: its switch, then Change passcode goes and the hold and the sum is the last way on, so its switch is disabled.
    Click-Id 'LockWaysSwitch_passcode' 'FAIL no passcode switch'
    Wait-NoId 'LockWaysChangePasscode' 10 'FAIL Change passcode stayed after the passcode was turned off'
    # The switch reports its state to Windows UI Automation (a toggle peer): the last one left on is disabled, and pressing it (a screen reader's Toggle) leaves it on.
    Start-Sleep -Seconds 1
    Save-Shot 'lock-ways-last'
    Wait-Enabled 'LockWaysSwitch_sum' $false 'FAIL the last switch left on is not reported as disabled'
    try { Invoke-Uia (Wait-VisibleId 'LockWaysSwitch_sum' 5 'FAIL no sum switch') } catch { }   # a disabled element may refuse the call
    Start-Sleep -Seconds 2
    if ((Get-SwitchToggleState 'LockWaysSwitch_sum') -ne 'On') { throw 'FAIL pressing the last switch left on turned it off' }
    # Passcode on again: Make a passcode opens, Skip leaves it off.
    Click-Id 'LockWaysSwitch_passcode' 'FAIL no passcode switch'
    Wait-VisibleId 'PasscodeTitle' 15 'FAIL Make a passcode did not open' | Out-Null
    Save-Shot 'passcode-make'
    Click-Id 'PasscodeSkip' 'FAIL no Skip on Make a passcode'
    Wait-VisibleId 'LockWaysSwitch_sum' 10 'FAIL the page did not come back after Skip' | Out-Null
    Wait-NoId 'LockWaysChangePasscode' 5 'FAIL Skip turned the passcode on'
    # Windows Hello on by a match (the pretend box says yes): the sum is no longer the last one.
    Click-Id 'LockWaysSwitch_face' 'FAIL no face switch'
    Wait-Enabled 'LockWaysSwitch_sum' $true 'FAIL the sum stayed disabled after Windows Hello was turned on'
    Click-Id 'LockWaysDefault_face' 'FAIL no Make default on the face card'
    Save-Shot 'lock-ways-default'
    Click-Id $BackId 'FAIL no Back arrow on the page'
    Wait-VisibleId 'SettingsGrownUpLockRow' 10 'FAIL the list did not come back' | Out-Null
    Save-Shot 'settings-row-after'
    $script:Rows += "$($script:Lang): '$((Wait-VisibleId 'SettingsGrownUpLockRow' 5 'FAIL no row').Current.Name)'"
    Test-OpensBySaved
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
    # From the unlocked shelf: the Settings tab, the Language row, the language, Back (as dino-lock-ways.ps1).
    param([string] $To)
    $old = $Texts[$script:Lang]; $new = $Texts[$To]
    Focus-DinoWindow
    Click-Id 'GallerySettings' 'FAIL no Settings tab in the rail'
    Wait-VisibleId 'SettingsTitle' 15 'FAIL the Settings list did not show after the Settings tab' | Out-Null
    $rowName = "$($old.Language): $($old.Native)"
    Invoke-Uia (Wait-Until { Find-UiaExact (Get-DinoWindow) $rowName 'Button' } 10 "FAIL Settings has no '$rowName' row")
    Wait-VisibleId $BackId 10 'FAIL the Language page did not open' | Out-Null
    Invoke-Uia (Wait-Until { Find-LanguageRow $new.Native } 15 "FAIL the Language page has no '$($new.Native)' row")
    Click-Id $BackId 'FAIL no Back arrow on the Language page'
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
    $script:Rows = @(); $script:UsedSkip = $false
    try {
        Complete-Setup
        Test-LockPage
        $notes.Add("English page at $([int]$watch.Elapsed.TotalSeconds) s")
        Enter-KidsShelf
        Unlock-ByPasscode
        Set-AppLanguage 'fa'
        Enter-KidsShelf
        Test-LockPage
        $notes.Add("Persian page at $([int]$watch.Elapsed.TotalSeconds) s")
        Enter-KidsShelf
        Unlock-ByPasscode
        Set-AppLanguage 'en'
        $leaked = Get-TraceText | Select-String -Pattern $TestPasscode
        if ($leaked) { throw 'FAIL a typed number reached window-trace.log' }
        if ($watch.Elapsed.TotalMinutes -gt 10) { throw 'FAIL the check took over 10 minutes' }
    } catch {
        $seen = try { (Get-VisibleNames (Get-DinoWindow)) -join ' / ' } catch { 'not readable' }
        throw "[$($notes -join ' | ')] in '$($script:Lang)' at $([int]$watch.Elapsed.TotalSeconds) s: $($_.Exception.Message) UI: $seen"
    } finally {
        try { Set-Lock 'off' 'none' 'sum' 'clear' } catch { }
    }
    "Settings, Grown-up lock, in English and Persian (pictures 826e-*.png); no number in window-trace.log. $($notes -join '; '). Rows after: $($script:Rows -join ', '). Skip route used: $($script:UsedSkip)"
}
