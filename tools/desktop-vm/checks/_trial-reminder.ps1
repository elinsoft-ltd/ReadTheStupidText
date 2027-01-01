# Slice 777 part B: shared by the dino-trial-reminder checks (the day-5 notice of the Dino Plus trial on Windows). Dot-sourced after _lib.ps1, with $PackageName in scope; not run.
# The app side is the DINO_TEST_BOOKS package: trial-reminder.request (FullShelfRequest.cs) sets the made-up reminder through the same scheduled toast as the real one, and SingleInstanceHost.cs
# writes one ACTIVATION line for every activation it sees: how Windows started or reached the app, and whether the reminder's tap was recognised.

$ReminderTitle = 'Your Dino Plus trial'
$ReminderHook = 'trial-reminder'   # the app side reads <hook>.request (FullShelfRequest)
$StoreFakeHook = 'store-fake'
$StoreFakeTrialPlans = 'paid=all state=none price=$2.99'   # no member, both plans priced, and the pretend store still offers the trial
$TimelineIds = 'StorePlusTodayText', 'StorePlusReminderText', 'StorePlusLaterText'
$UnderTimelineId = 'StorePlusContinue'   # the button right below the three lines: the focus on it scrolls them into view
$ReminderDueFile = Join-Path $PSScriptRoot 'trial-reminder-due.txt'
$GateText = 'Press and hold for 1 second'
$PlusPageId = 'StorePlusBack'
$ReminderProcess = 'DinoReader.App'
$VkWindows = 0x5B
$VkN = 0x4E
$BannerSettleMs = 700      # a banner slides in: its place is read after it stands still
$CenterAfterSec = 12       # this long after the time with no banner, the notification center is opened and searched
$StartAfterPressSec = 25
$GateAfterPressSec = 30
$PageSec = 15
$ToastSettingSec = 8
$NoticeWindowTitles = @('New notification', 'Notification Center')   # the shell's own window titles on an English Windows, which the test image is
$NoticeProcesses = @('ShellExperienceHost', 'ShellHost')
$PushSettingsKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\PushNotifications'
$PowerShellAppId = '{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\WindowsPowerShell\v1.0\powershell.exe'

function Get-DinoWindow { return (Get-AppWindows $ReminderProcess | Select-Object -First 1) }

function Get-ReminderStateDir { return (Join-Path $env:LOCALAPPDATA "Packages\$((Get-InstalledPackage $PackageName).PackageFamilyName)\LocalState") }

function Get-TraceLinesSince([TimeSpan] $Since, [string] $Pattern) {
    # The app's window-trace.log lines stamped at or after $Since (time of day) that match.
    $trace = Join-Path (Get-ReminderStateDir) 'window-trace.log'
    if (-not (Test-Path $trace)) { return @() }
    return @(Get-Content $trace | Where-Object {
        $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d{3})' -and ([TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4])) -ge $Since -and $_ -match $Pattern
    })
}

function Send-HookRequest([string] $Hook, [string] $Text) {
    # Writes <hook>.request and returns the hook's outcome line; a failed outcome throws.
    $sentAt = (Get-Date).TimeOfDay
    Set-Content -Path (Join-Path (Get-ReminderStateDir) "$Hook.request") -Value $Text
    $line = Wait-Until { Get-TraceLinesSince $sentAt "HOOK $Hook (ok|failed)" | Select-Object -First 1 } 20 "FAIL the $Hook request '$Text' wrote no outcome line (is the package a -p:DinoTestBooks=true build?)"
    if ($line -notmatch "HOOK $Hook ok") { throw "FAIL $line" }
    return ($line -replace "^.*(HOOK $Hook)", '$1')
}

function Send-ReminderRequest([string] $Text) { return (Send-HookRequest $ReminderHook $Text) }

function Get-GuestToastSetting {
    # What Windows says about notices for this user (asked for Windows PowerShell's own entry): Enabled, DisabledForUser, ... or "unknown" with the reason: an entry that never showed a notice has no setting.
    $null = [Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime]
    try { $setting = "$([Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($PowerShellAppId).Setting)" } catch { return "unknown: $($_.Exception.Message)" }
    if ($setting) { return $setting }
    return 'unknown'
}

function Show-GuestProbeToast {
    # One throw-away notice under Windows PowerShell's entry, cleared at once: after it Windows has a setting to report for that entry.
    $null = [Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime]
    $null = [Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom.XmlDocument, ContentType = WindowsRuntime]
    $xml = New-Object Windows.Data.Xml.Dom.XmlDocument
    $xml.LoadXml('<toast><visual><binding template="ToastGeneric"><text>Notice test</text></binding></visual><audio silent="true"/></toast>')
    [Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($PowerShellAppId).Show((New-Object Windows.UI.Notifications.ToastNotification $xml))
    Start-Sleep -Seconds 1
    [Windows.UI.Notifications.ToastNotificationManager]::History.Clear($PowerShellAppId)
}

function Enable-GuestToasts {
    # The test image turns every notice off at its first sign-in (autounattend.template.xml, ToastEnabled = 0), so no check is disturbed by one. These checks need them; the VM goes back to its clean state afterwards.
    # Never fails the check by itself: what Windows reports is written down, and the "no notice" failure repeats it.
    if (-not (Test-Path $PushSettingsKey)) { $null = New-Item -Path $PushSettingsKey -Force }
    Set-ItemProperty -Path $PushSettingsKey -Name ToastEnabled -Value 1 -Type DWord
    Get-Service 'WpnUserService_*' -ErrorAction SilentlyContinue | Restart-Service -Force -ErrorAction SilentlyContinue   # the notice service reads the setting again
    try { Show-GuestProbeToast } catch { Write-Host "the throw-away notice failed: $($_.Exception.Message)" }
    try { $null = Wait-Until { (Get-GuestToastSetting) -eq 'Enabled' } $ToastSettingSec 'not reported as on' } catch { Write-Host 'Windows does not report notices as on' }
    Write-Host "notices in the test VM: $(Get-GuestToastSetting)"
}

function Set-ReminderAhead([int] $Minutes) {
    # Returns the time it is due; the system must hold it as waiting.
    Enable-GuestToasts
    $null = Send-ReminderRequest "set-ahead $Minutes"
    $due = (Get-Date).AddMinutes($Minutes)
    $state = Send-ReminderRequest 'state'
    if ($state -notmatch 'pending=True') { throw "FAIL Windows holds no waiting notice right after it was set: $state" }
    return $due
}

function Close-DinoApp {
    # As a person closes it; a process still there after 10 s is ended, so the notice is tried with the app really closed.
    foreach ($p in @(Get-Process $ReminderProcess -ErrorAction SilentlyContinue)) { $null = $p.CloseMainWindow() }
    $deadline = (Get-Date).AddSeconds(10)
    while (@(Get-Process $ReminderProcess -ErrorAction SilentlyContinue).Count -gt 0 -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 500 }
    Get-Process $ReminderProcess -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    $null = Wait-Until { @(Get-Process $ReminderProcess -ErrorAction SilentlyContinue).Count -eq 0 } 10 'FAIL Dino Reader would not close'
}

function Get-NoticeWindows {
    # The banner's and the notification center's own windows, through their handles: like the taskbar, they are not listed under the desktop's RootElement.
    # The window in front counts too when the shell owns it: Win+N puts the center there, whatever its title is.
    $handles = @($NoticeWindowTitles | ForEach-Object { [Win32.Windows]::FindWindow([NullString]::Value, $_) })
    foreach ($process in $NoticeProcesses) { if (Test-AppInFront $process) { $handles += [Win32.ForePid]::GetForegroundWindow() } }
    foreach ($handle in @($handles | Where-Object { $_ -ne [IntPtr]::Zero } | Select-Object -Unique)) {
        try { [System.Windows.Automation.AutomationElement]::FromHandle($handle) } catch { Write-Host "a notice window could not be read: $($_.Exception.Message)" }
    }
}

function Find-ReminderToast {
    # The first visible element of those windows whose name holds the title: the card's name also carries the app and the text, its heading only the title.
    foreach ($window in @(Get-NoticeWindows)) {
        $found = Invoke-UiaSearch -What "'$ReminderTitle' in a notice window" {
            foreach ($e in $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
                try { if ("$($e.Current.Name)".Contains($ReminderTitle) -and -not $e.Current.BoundingRectangle.IsEmpty) { return $e } } catch { continue }   # gone while it was read
            }
            return $null
        }
        if ($found) { return $found }
    }
    return (Find-UiaExact ([System.Windows.Automation.AutomationElement]::RootElement) $ReminderTitle)
}

function Get-NoticeWindowText {
    # For a failure line: the names the notice windows really hold.
    $parts = foreach ($window in @(Get-NoticeWindows)) {
        try {
            $names = @($window.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name } | Where-Object { $_ } | Select-Object -Unique -First 15)
            "$($window.Current.Name): $($names -join ' / ')"
        } catch { "unreadable ($($_.Exception.Message))" }
    }
    if (-not $parts) { return 'no notice window found' }
    return ($parts -join ' | ')
}

function Wait-ReminderToast([datetime] $Due, [int] $TimeoutSec) {
    # The banner, or after $CenterAfterSec without one the entry in the notification center (Win+N). Returns the element, where it was and how late it was seen.
    $deadline = (Get-Date).AddSeconds($TimeoutSec)
    $centerOpened = $false
    while ((Get-Date) -lt $deadline) {
        $toast = Find-ReminderToast
        if ($toast) {
            $where = if ($centerOpened) { 'the notification center' } else { 'a banner' }
            return [pscustomobject]@{ Where = $where; LateSeconds = [math]::Round(((Get-Date) - $Due).TotalSeconds, 0) }
        }
        if (-not $centerOpened -and (Get-Date) -ge $Due.AddSeconds($CenterAfterSec)) {
            [NativeKeys]::Chord([byte[]]($VkWindows, $VkN))
            $centerOpened = $true
        }
        Start-Sleep -Milliseconds 500
    }
    $null = Save-ReminderShot 'no-toast'
    throw "FAIL no '$ReminderTitle' notice, as a banner or in the notification center, $([math]::Round(((Get-Date) - $Due).TotalSeconds, 0)) s after its time; notices in the test VM: $(Get-GuestToastSetting); $(Get-NoticeWindowText)"
}

function Save-ReminderShot([string] $Name) {
    # Best effort: a picture that cannot be taken never hides the check's own result.
    try { Save-Screen (Join-Path (Split-Path $ResultFile) "trial-reminder-$Name.png") } catch { Write-Host "no picture $Name ($($_.Exception.Message))" }
}

function Invoke-ReminderPress {
    # A real mouse press on the notice; returns the time of day just before it. A banner that has gone by now is pressed in the notification center instead.
    Start-Sleep -Milliseconds $BannerSettleMs
    $toast = Find-ReminderToast
    if (-not $toast) {
        [NativeKeys]::Chord([byte[]]($VkWindows, $VkN))
        $toast = Wait-Until { Find-ReminderToast } 10 'FAIL the notice came but was gone before it could be pressed, and the notification center does not list it'
        Start-Sleep -Milliseconds $BannerSettleMs
        $toast = Find-ReminderToast
    }
    $null = Save-ReminderShot 'before-press'
    $rect = $toast.Current.BoundingRectangle
    $pressedAt = (Get-Date).TimeOfDay
    Click-Screen ([int]($rect.X + $rect.Width / 2)) ([int]($rect.Y + $rect.Height / 2))
    return $pressedAt
}

function Get-ActivationText([TimeSpan] $Since) {
    $lines = @(Get-TraceLinesSince $Since 'ACTIVATION ' | ForEach-Object { $_ -replace '^.*(ACTIVATION )', '$1' })
    if ($lines.Count -eq 0) { return 'the app saw no activation after the press' }
    return ($lines -join ' | ')
}

function Assert-PressOpensPlus([TimeSpan] $PressedAt) {
    # After the press: an app process, the tap recognised, the grown-up lock, and after its right answer the Dino Plus page. Every failure names the activation Windows really sent. Returns that text.
    try { $null = Wait-Until { Get-DinoWindow } $StartAfterPressSec 'no window' }
    catch { $null = Save-ReminderShot 'after-press'; throw "FAIL the press on the notice did not open Dino Reader (process running: $(@(Get-Process $ReminderProcess -ErrorAction SilentlyContinue).Count -gt 0)); $(Get-ActivationText $PressedAt)" }
    try { $null = Wait-Until { Get-TraceLinesSince $PressedAt 'ACTIVATION .*reminder=True' | Select-Object -First 1 } $StartAfterPressSec 'not recognised' }
    catch { $null = Save-ReminderShot 'after-press'; throw "FAIL Dino Reader did not recognise the press as the reminder's; $(Get-ActivationText $PressedAt)" }
    $activation = Get-ActivationText $PressedAt
    $null = Wait-Until { $w = Get-DinoWindow; if ($w) { Find-UiaExact $w $GateText } } $GateAfterPressSec "FAIL the press was recognised but the grown-up lock did not open; $activation"
    Send-GateAnswer (Invoke-GateHold -FindRing { Find-UiaExact (Get-DinoWindow) $GateText } -PackageName $PackageName)
    $null = Wait-Until { $w = Get-DinoWindow; if ($w) { Find-UiaVisibleById $w $PlusPageId } } $PageSec "FAIL the right answer did not open the Dino Plus page; $activation"
    return $activation
}

function Assert-PlusTrialLines {
    # On the open Dino Plus page: the pretend store offers the plans with the trial (only this run of the app knows it, so it is asked for after the press has started it), then the page's three
    # lines must be on screen: today, the reminder on day 5 (only with notices on) and the first payment. Returns what the reminder line says.
    $null = Send-HookRequest $StoreFakeHook $StoreFakeTrialPlans
    try { $null = Wait-Until { Test-PlusTimelineShown } $PageSec 'not shown' }
    catch {
        $null = Save-ReminderShot 'plus-page'
        $window = Get-DinoWindow
        $missing = if ($window) { @($TimelineIds | Where-Object { -not (Find-UiaVisibleById $window $_) }) -join ', ' } else { 'the whole window' }
        throw "FAIL the Dino Plus page does not show the trial's three lines after $PageSec s; missing: $missing; notices in the test VM: $(Get-GuestToastSetting)"
    }
    $null = Save-ReminderShot 'plus-page'
    return (Find-UiaVisibleById (Get-DinoWindow) $TimelineIds[1]).Current.Name
}

function Test-PlusTimelineShown {
    $window = Get-DinoWindow
    if (-not $window) { return $false }
    if (@($TimelineIds | Where-Object { -not (Find-UiaVisibleById $window $_) }).Count -eq 0) { return $true }
    $below = Find-UiaById $window $UnderTimelineId
    if ($below) { try { $below.SetFocus() } catch { Write-Verbose "$UnderTimelineId takes no focus yet" } }
    return $false
}
