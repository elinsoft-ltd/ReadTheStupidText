# Slice 777 part B: shared by trial-reminder.ps1, trial-reminder-reboot.ps1, trial-reminder-reboot-trial.ps1 and trial-reminder-tap-closed.ps1 (the day-5 notice of the Dino Plus trial). Dot-sourced, not run.
# The alarm is inexact (AlarmManager.setAndAllowWhileIdle): Android may bring it late, by up to about three quarters of the time asked ahead. So each check waits well past the time and
# says how late the notice was; it never fails on lateness alone.
# The caller has $Phone, $App and $package in scope and has dot-sourced common.ps1, _lib.ps1 and _device.ps1.

$script:ReminderNoticeId = 7770          # TrialReminderPlatform.NoticeId on the app side
$script:ReminderChannel = 'trial_reminder'
$script:ReminderTitle = 'Your Dino Plus trial'
$script:ReminderHook = 'trial-reminder'
$script:HookLogTag = 'RTST-TEST'
$script:HookAnswerSeconds = 30
$script:LaunchSeconds = 60
$script:EndProcessSeconds = 40
$script:DownloadSeconds = 150
$script:ShutdownSeconds = 60
$script:BootSeconds = 180
$script:PollSeconds = 2
$script:CleanReadsNeeded = 5           # reads in a row without the download service before the app counts as idle
$script:LogReadSeconds = 10              # one read of the log; right after a restart a read can hang, and the next one answers
$script:AdbSilent = 'Phone not responding over adb'   # how Invoke-Adb's timeout starts (common.ps1)
$script:LogReadFailed = 'The log read failed:'
$script:GateText = 'Press and hold for 1 second'   # the grown-up lock a tap on the notice opens
$script:UiWaitSeconds = 45

# The first node that $Find picks from the screen, within the time; $null when none came.
function Wait-PhoneNode([scriptblock]$Find, [int]$WaitSeconds) {
    $deadline = (Get-Date).AddSeconds($WaitSeconds)
    $screensRead = 0
    $dumpError = ''
    $slotFreed = $false
    while ((Get-Date) -lt $deadline) {
        Assert-WithinBudget 'looking at the phone screen'
        try { $nodes = @(Read-UiNodes (Get-PhoneDumpXml $Phone -Quick)); $screensRead++ }
        catch {
            if ("$_" -notmatch 'UIDUMP-UNAVAILABLE') { throw }   # a moving screen has no dump: look again
            $nodes = @(); $dumpError = "$_"
            if (-not $slotFreed) { Clear-LeftoverDriver; $slotFreed = $true }   # once: a leftover driver is the other reason for no dump
        }
        $node = $nodes | Where-Object $Find | Select-Object -First 1
        if ($node) { return $node }
        Start-Sleep -Seconds 1
    }
    if ($screensRead -eq 0) { throw "The phone screen could not be read once in $WaitSeconds s, so nothing is known about the app: $dumpError" }
    return $null
}

# A real press on the reminder in the notification shade.
function Invoke-NoticeTap {
    Invoke-Adb $Phone @('shell', 'cmd', 'statusbar', 'expand-notifications') | Out-Null
    $row = Wait-PhoneNode { $_.Text -eq $script:ReminderTitle } $script:UiWaitSeconds
    if (-not $row) { throw "The notice is posted but its title '$($script:ReminderTitle)' is not in the notification shade." }
    $at = Get-NodeCentre $row
    Invoke-Adb $Phone @('shell', 'input', 'tap', "$($at.X)", "$($at.Y)") | Out-Null
}

# Whether the tap opened the app: the grown-up lock is on the screen within the time.
function Wait-ReminderLock {
    return [bool](Wait-PhoneNode { "$($_.Text)".StartsWith($script:GateText) -or "$($_.Desc)".StartsWith($script:GateText) } $script:UiWaitSeconds)
}

# Pure: the lines of a 'logcat -v epoch' read written at or after $SinceMs (ms since 1970); the boot's log also holds the lines of earlier checks.
function Get-LinesSince([string[]]$Lines, [int64]$SinceMs) {
    return @($Lines | Where-Object { "$_" -match '^\s*(\d+)\.(\d{3})\s' -and ([int64]$Matches[1] * 1000 + [int64]$Matches[2]) -ge $SinceMs })
}

# Pure: what is wrong in the reminder's log lines of one tapped notice, or '' when it was shown once, counted as shown and as opened once each, and never posted again.
# $Counts is how often each is expected: 1 from the setting on, 0 in the log of a later start (a start by Start-ReminderApp empties the log first, so a count in it is a second one).
function Get-TapLogFault([string[]]$Lines, [int]$Counts = 1) {
    $late = @($Lines | Where-Object { "$_" -match '\[TrialReminder\] plan ShowLate' })
    if ($late.Count -gt 0) { return "the app posted the notice again: $($late[0])" }
    foreach ($detail in 'shown', 'opened') {
        $counted = @($Lines | Where-Object { "$_" -match "\[TrialReminder\] count $detail\b" }).Count
        if ($counted -ne $Counts) { return "'count $detail' is in the log $counted times, expected $Counts" }
    }
    return ''
}

function Get-PhoneNowMs {
    $seconds = "$(Invoke-Adb $Phone @('shell', 'date', '+%s'))".Trim()
    if ($seconds -notmatch '^\d+$') { throw "Could not read the phone's clock (date said '$seconds')." }
    return ([int64]$seconds * 1000)
}

# One Debug hook to the live app: the answer line, or a throw that carries what the app said.
function Invoke-ReminderHook([string]$AppPid, [string]$Command, [hashtable]$HookArgs, [string]$Words) {
    $sent = Send-DevHook $Phone $App $Command $HookArgs
    $answer = Wait-LogMatch $Phone $package $AppPid "HOOK $Command ($Words|failed|fault)" $script:HookAnswerSeconds $sent "waiting for $Command"
    if (-not $answer) { throw "The $Command hook did not answer in $($script:HookAnswerSeconds) s." }
    if ($answer.Line -match "HOOK $Command (failed|fault)") { throw "The $Command hook failed: $($answer.Line.Trim())" }
    return $answer.Line.Trim()
}

# Opens the app past its first run and returns the process id. It force-stops first, so it is only for the start and the clean-up of a check, never between the setting and the notice.
function Start-ReminderApp {
    $appPid = Start-DevAppWithHook $Phone $package
    if (-not (Wait-LogMatch $Phone $package $appPid 'HOOK skip-first-run ok' $script:LaunchSeconds 0 'waiting for the app to skip first run')) { throw "The skip-first-run hook did not answer in $($script:LaunchSeconds) s." }
    return $appPid
}

# A clean dev app that may show notices.
function Initialize-ReminderApp {
    & (Join-Path (Join-Path $PSScriptRoot '..') 'reset-dev-app.ps1') -App $App -Level clear -Serial $Phone -AllowEmulator:((Get-DeviceKind $Phone) -eq $script:KindEmulator) | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "The dev app could not be reset (reset-dev-app.ps1 ended $LASTEXITCODE)." }
    Invoke-Adb $Phone @('shell', 'pm', 'grant', $package, 'android.permission.POST_NOTIFICATIONS') | Out-Null
    $appPid = Start-ReminderApp
    Set-DevNoUsageMarker $Phone $package | Out-Host
    return $appPid
}

# Sets the made-up reminder and returns the time it was set for (ms since 1970), as the app itself holds it.
function Set-ReminderAhead([string]$AppPid, [int]$Minutes) {
    Invoke-ReminderHook $AppPid $script:ReminderHook @{ mode = 'set-ahead'; minutes = "$Minutes" } 'ok set-ahead' | Out-Null
    $state = Invoke-ReminderHook $AppPid $script:ReminderHook @{ mode = 'state' } 'ok pending='
    Write-Host "   after set-ahead: $state"
    if ($state -notmatch 'pending=True') { throw "The system holds no waiting reminder right after set-ahead: $state" }
    return (Get-ReminderAtMs $state)
}

# Pure: the time in an "at=<round trip time>" line, in ms since 1970.
function Get-ReminderAtMs([string]$Line) {
    if ($Line -notmatch '\bat=(\d{4}-\d\d-\d\dT\S+)') { throw "No reminder time in: $Line" }
    return [DateTimeOffset]::Parse($Matches[1], [Globalization.CultureInfo]::InvariantCulture).ToUnixTimeMilliseconds()
}

# A cleared app downloads its packs in a foreground service, and am kill never ends a process that has one. Waits until it is gone.
# One clean read is not enough: between two downloads the service stops for a moment and then starts again, and am kill then cannot end the process.
function Wait-NoForegroundService {
    $deadline = (Get-Date).AddSeconds($script:DownloadSeconds)
    $clean = 0
    while ((Get-Date) -lt $deadline) {
        Assert-WithinBudget 'waiting for the first downloads to end'
        $services = "$(Invoke-Adb $Phone @('shell', 'dumpsys', 'activity', 'services', $package))"
        $readFailed = $global:LASTEXITCODE -ne 0 -or -not $services.Trim()   # a read that failed says nothing about the service
        if ($readFailed -or $services -match 'isForeground=true') { $clean = 0 } else { $clean++ }
        if ($clean -ge $script:CleanReadsNeeded) { return }
        Start-Sleep -Seconds $script:PollSeconds
    }
    throw "The app's foreground service (its first downloads) was not gone for $($script:CleanReadsNeeded) reads in a row within $($script:DownloadSeconds) s; the notice was not tried with the app closed."
}

# Reads the app's log (and what Android did with its process) from now until Save-SetPhaseLog. It runs beside the check, so nothing waits for a log read between the setting of
# a reminder and a restart, which empties the phone's log. $null when it could not start: the log explains a check and never fails one.
function Start-SetPhaseLog([string]$Program = $script:Adb, [string]$ProgramArguments = "-s $Phone logcat -v epoch -s $($script:HookLogTag):V ActivityManager:I") {
    try {
        $info = New-Object Diagnostics.ProcessStartInfo $Program
        $info.Arguments = $ProgramArguments
        $info.RedirectStandardOutput = $true; $info.UseShellExecute = $false; $info.CreateNoWindow = $true
        $process = [Diagnostics.Process]::Start($info)
        return @{ Process = $process; Text = $process.StandardOutput.ReadToEndAsync() }
    } catch { Write-Host "   WARNING: the log of this check could not be started: $($_.Exception.Message)"; return $null }
}

# Ends the reading and keeps the log in a file, before the clean-up empties the phone's log.
function Save-SetPhaseLog($Log, [string]$Tag, [string]$Directory = (Join-Path (Get-WorktreesRoot) '.phone')) {
    if (-not $Log) { return }
    try {
        if (-not $Log.Process.HasExited) { Stop-HungProcess $Log.Process }
        if (-not $Log.Text.Wait($script:LogReadSeconds * 1000)) { throw 'the log reader did not end' }
        Write-Host "   log of this check: $(Save-NotificationRecord $Log.Text.Result $Directory "$package-$Tag-log")"
    } catch { Write-Host "   WARNING: the log of this check could not be saved: $($_.Exception.Message)" }
}

# A Maestro driver or uiautomator left over from an earlier phone run holds the one UiAutomation slot, so no screen can be read. The library's own rule decides what is ours to stop:
# only those test tools, and only when they run.
function Clear-LeftoverDriver { Stop-AutomationHolders { param($a) Invoke-Adb $Phone $a } | Out-Null }

# Ends the app's process the way the system does for a closed app: home, then am kill. Never am force-stop, which also removes the app's alarms.
function Stop-AppLikeTheSystem {
    Invoke-Adb $Phone @('shell', 'input', 'keyevent', 'KEYCODE_HOME') | Out-Null
    $deadline = (Get-Date).AddSeconds($script:EndProcessSeconds)
    while ((Get-Date) -lt $deadline) {
        Assert-WithinBudget 'ending the app process'
        Invoke-Adb $Phone @('shell', 'am', 'kill', $package) | Out-Null
        if (-not (Get-DevAppPid $Phone $package)) { return }
        Start-Sleep -Seconds $script:PollSeconds
    }
    throw "am kill did not end the app's process in $($script:EndProcessSeconds) s after Home; the notice was not tried with the app closed."
}

function Get-ReminderNotice {
    $records = @(Get-NotificationRecords @(Invoke-Adb $Phone @('shell', 'dumpsys notification --noredact')) $package)
    return ($records | Where-Object { $_.Raw -match "\bid=$($script:ReminderNoticeId)\b" -and $_.Raw -match $script:ReminderChannel } | Select-Object -First 1)
}

# The app's hook-log lines of this boot, whatever process wrote them (the alarm and the boot start their own).
# Throws when the log could not be read (Test-LogReadError tells that from the end of the budget), so "no line" always means the log was read.
function Get-ReminderLog([int]$TimeoutSeconds = 0) {
    $out = @(Invoke-Adb $Phone @('logcat', '-d', '-v', 'epoch', '-s', $script:HookLogTag) $TimeoutSeconds)
    if ($global:LASTEXITCODE -ne 0) { throw "$($script:LogReadFailed) adb logcat ended $($global:LASTEXITCODE): $($out | Select-Object -Last 1)" }
    return @($out | Where-Object { "$_" -match '\[TrialReminder\]' } | ForEach-Object { "$_".Trim() })
}

function Test-LogReadError([string]$Message) { return ($Message.StartsWith($script:AdbSilent) -or $Message.StartsWith($script:LogReadFailed)) }

# For the text of a failure, so a log that cannot be read is said, never thrown over the failure itself.
function Format-ReminderLog {
    try { $lines = @(Get-ReminderLog $script:LogReadSeconds | Select-Object -Last 6) } catch { return "the phone's log could not be read ($($_.Exception.Message))" }
    if ($lines.Count -eq 0) { return 'the app wrote no [TrialReminder] line' }
    return "last lines: $($lines -join ' | ')"
}

# Waits for the notice; @{ Notice; LateSeconds }. LateSeconds is the system's post time against the time asked for.
function Wait-ReminderNotice([int64]$DueMs, [int]$WaitSeconds) {
    $deadline = (Get-Date).AddSeconds($WaitSeconds)
    while ((Get-Date) -lt $deadline) {
        Assert-WithinBudget 'waiting for the reminder notice'
        $notice = Get-ReminderNotice
        if ($notice) {
            $late = [math]::Round(($notice.PostTime - $DueMs) / 1000.0, 1)
            Write-Host "   notice shown: title '$($notice.Title)', text '$($notice.Text)', $late s after its time"
            if ($notice.Title -ne $script:ReminderTitle) { throw "The notice has the title '$($notice.Title)', expected '$($script:ReminderTitle)'." }
            if ($late -lt -2) { throw "The notice came $(-$late) s before its time." }
            return @{ Notice = $notice; LateSeconds = $late }
        }
        Start-Sleep -Seconds $script:PollSeconds
    }
    throw "No notice with id $($script:ReminderNoticeId) on channel $($script:ReminderChannel) in $WaitSeconds s; $(Format-ReminderLog)"
}

# A cable is needed: a wireless connection does not come back after a restart. An emulator restarts over its own line.
function Assert-CanReboot {
    $kind = Get-DeviceKind $Phone
    if ($kind -ne $script:KindUsb -and $kind -ne $script:KindEmulator) { throw "This check restarts the phone and needs it on a USB cable; '$Phone' is connected as '$kind'." }
}

function Get-BootCompleted {
    try { return "$(Invoke-Adb $Phone @('shell', 'getprop', 'sys.boot_completed') 10)".Trim() } catch { return '' }   # a phone that is down answers nothing, which is what this reads
}

# Restarts the phone and returns when it says the boot is complete. The app is not opened.
function Restart-PhoneAndWait {
    Invoke-Adb $Phone @('reboot') | Out-Null
    $down = (Get-Date).AddSeconds($script:ShutdownSeconds)
    while ((Get-BootCompleted) -eq '1') {
        Assert-WithinBudget 'waiting for the phone to go down'
        if ((Get-Date) -ge $down) { throw "The phone did not go down in $($script:ShutdownSeconds) s after adb reboot." }
        Start-Sleep -Seconds 1
    }
    $up = (Get-Date).AddSeconds($script:BootSeconds)
    while ((Get-BootCompleted) -ne '1') {
        Assert-WithinBudget 'waiting for the phone to start'
        if ((Get-Date) -ge $up) { throw "The phone did not finish starting in $($script:BootSeconds) s." }
        Start-Sleep -Seconds $script:PollSeconds
    }
    Write-Host '   the phone is back; the app is not opened'
}

# Waits for a [TrialReminder] line of the boot. $null when the log was read and none came: on a phone with a PIN the boot message waits for the first unlock.
# A read that hangs or fails is tried again until the time is up; a log that could never be read is thrown as that, since it says nothing about the app.
function Wait-BootReminderLine([string]$Pattern, [int]$WaitSeconds) {
    $deadline = (Get-Date).AddSeconds($WaitSeconds)
    $finished = 0; $unread = 0; $lastError = ''
    while ((Get-Date) -lt $deadline) {
        Assert-WithinBudget 'waiting for the app to set the reminder again after the restart'
        $left = [int][math]::Ceiling(($deadline - (Get-Date)).TotalSeconds)
        try {
            $line = Get-ReminderLog ([math]::Max(1, [math]::Min($script:LogReadSeconds, $left))) | Where-Object { $_ -match $Pattern } | Select-Object -First 1
            $finished++
            if ($line) { return $line }
        } catch {
            if (-not (Test-LogReadError $_.Exception.Message)) { throw }
            $unread++; $lastError = $_.Exception.Message
            Write-Host "   the phone's log could not be read, trying again: $lastError"
        }
        Start-Sleep -Seconds $script:PollSeconds
    }
    if ($finished -eq 0) { throw "The phone's log could not be read at all in $WaitSeconds s after the restart ($unread tries), so this says nothing about the app; last: $lastError" }
    Write-Host "   no matching line in $WaitSeconds s: the log was read $finished times and could not be read $unread times"
    return $null
}

# Clean-up in a finally: no made-up reminder or pretend trial stays on the phone. Never throws, so the check's own failure is the one reported.
function Clear-Reminder([switch]$PretendTrial) {
    try {
        Invoke-Adb $Phone @('shell', 'cmd', 'statusbar', 'collapse') | Out-Null
        $appPid = Start-ReminderApp
        if ($PretendTrial) {
            Invoke-ReminderHook $appPid 'fake-purchases' @{ mode = 'on' } 'ok on' | Out-Null   # the pretend store is gone with the old process, and only it can take the trial back
            Invoke-ReminderHook $appPid 'fake-subscription' @{ state = 'none' } 'ok' | Out-Null
            Invoke-ReminderHook $appPid 'fake-purchases' @{ mode = 'off' } 'ok off' | Out-Null
        }
        Write-Host "   clean-up: $(Invoke-ReminderHook $appPid $script:ReminderHook @{ mode = 'cancel' } 'ok cancelled')"
    } catch { Write-Host "   WARNING: the reminder could not be cleared: $($_.Exception.Message)" }
}
