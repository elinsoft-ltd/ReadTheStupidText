# after: dino-launch
# Slice 819 item 3: the crash "Window was already deactivated" (an unhandled InvalidOperationException from MAUI's Window.IWindow.Deactivated) seen once in three runs on the grown-ups' gate with Narrator on.
# Steps: open the gate from the locked shelf, Narrator on (after the gate: its window covers Dino and would take the tap on the lock), finish the hold (the mouse holds the ring, as dino-settings does), then take the focus away from the window and give it back many times while the
# gate's question shows: first slowly, each switch proved by which window is in front, then fast, the focus leaving 0 to 80 ms after it came. The fast part is the one that can crash: the loss has to arrive
# while MAUI still handles the activation (it raises Resumed before it calls IWindow.Activated). A run where Windows refused the switches fails, because it proved nothing.
# It fails when the Dino process ends, or when the Application event log has a new error entry naming DinoReader since the check began, and then prints that entry. Narrator is always turned
# off again, also on a failure, and the gate is closed with Esc so the next check starts from the locked shelf.
# It does not depend on the guard being in the build: the PC runs it first on a build without the guard (it must fail there, or say why it could not be made to), then on the build with it (it must pass).
# Opt-in (not in the default list). Run it with: pwsh -NoProfile -File tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check dino-gate-focus
# This folder shares no code between checks, so the small helpers below are copies of dino-gate's.
# The text is ASCII on purpose (Windows PowerShell 5.1 reads a BOM-less file as ANSI).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$HoldRingName = 'Press and hold for 1 second'   # Gate_HoldDescription on the card's HoldRing (the label above it has a full stop: exact lookup only)
$DinoProcess = 'DinoReader.App'
$SlowRounds = 10                                 # focus away and back, each switch proved
$AwayMs = 250
$BackMs = 450
$SwitchTimeoutSec = 5
$FastRounds = 150                                # focus back and away again at once
$FastGapsMs = 0, 5, 10, 20, 40, 80               # how long Dino keeps the focus in a fast round
$FastAwayMs = 60
$CrashSettleSec = 4                              # the event log entry comes a moment after the process ends
$NarratorProcess = 'Narrator'
$NarratorStartSec = 15
$NarratorSettleSec = 8
$NarratorKey = 'HKCU:\Software\Microsoft\Narrator\NoRoam'
$NarratorWelcomeValue = 'WinEnterLaunchEnabled'  # 0 keeps the "Welcome to Narrator" quick start window from opening and taking the focus
$VkEscape = 0x1B
$EventTextLimit = 1500
$ScreenshotNoGate = 'dino-gate-focus-no-gate.png'

function Get-DinoWindow {
    $w = Get-AppWindows $DinoProcess | Select-Object -First 1
    if (-not $w) { throw 'FAIL Dino Reader is not running (the window is gone)' }
    return $w
}

function Focus-DinoWindow {
    $w = Get-DinoWindow
    [NativeKeys]::SetForegroundWindow([IntPtr]$w.Current.NativeWindowHandle) | Out-Null
    try { $w.SetFocus() } catch { Write-Verbose $_.Exception.Message }
}

function Start-Narrator {
    param([datetime] $Since)
    New-Item -Path $NarratorKey -Force | Out-Null
    Set-ItemProperty -Path $NarratorKey -Name $NarratorWelcomeValue -Value 0 -Type DWord
    Start-Process "$env:WINDIR\System32\Narrator.exe"
    Wait-Until { Get-Process -Name $NarratorProcess -ErrorAction SilentlyContinue } $NarratorStartSec 'FAIL Narrator did not start' | Out-Null
    # Its own window opens over Dino a few seconds later and would take the mouse: give it time to come, then put Dino back in front.
    Start-Sleep -Seconds $NarratorSettleSec
    Focus-DinoWindow
    Wait-DinoInFront $true $Since 'after Narrator started'
}

function Stop-Narrator {
    Get-Process -Name $NarratorProcess -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
}

function Save-Shot {
    param([string] $Name)
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path (Split-Path $ResultFile) $Name)
}

function Open-Gate {
    Enter-KidsShelf   # a tap on the lock locks an unlocked shelf (Slice 418: the gate opens from the lock)
    $back = Find-UiaById (Get-DinoWindow) 'ReadingBack'
    if ($back) { Invoke-Uia $back }
    $lock = Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryLock' } 15 'FAIL the lock is not on the shelf'
    Invoke-Uia $lock
    $ring = $null
    try { $ring = Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 5 'gate not up' } catch { $ring = $null }
    if (-not $ring) {   # a tap can be lost: tap once more, as dino-gate does
        $lock = Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryLock' } 5 'FAIL the lock vanished before the retry'
        Invoke-Uia $lock
        try { Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 15 'FAIL the gate did not open from the lock' | Out-Null }
        catch { Save-Shot $ScreenshotNoGate; throw }
    }
    Focus-DinoWindow
}

function Get-TaskbarHandle {
    $tray = [Win32.Windows]::FindWindow('Shell_TrayWnd', $null)
    if ($tray -eq [IntPtr]::Zero) { throw 'FAIL the taskbar window was not found, so the focus cannot be taken away' }
    return $tray
}

function Get-DinoCrashEvent {
    param([datetime] $Since)
    return Get-WinEvent -FilterHashtable @{ LogName = 'Application'; StartTime = $Since; Level = 1, 2 } -ErrorAction SilentlyContinue |
        Where-Object { $_.Message -match 'DinoReader' } | Select-Object -First 1
}

function Test-DinoRunning { [bool](Get-Process -Name $DinoProcess -ErrorAction SilentlyContinue) }

function Assert-NoCrash {
    param([datetime] $Since, [string] $Where)
    $running = Test-DinoRunning
    if (-not $running) { Start-Sleep -Seconds $CrashSettleSec }
    $entry = Get-DinoCrashEvent $Since
    if ($entry) {
        $text = [string]$entry.Message
        if ($text.Length -gt $EventTextLimit) { $text = $text.Substring(0, $EventTextLimit) }
        throw "FAIL Dino crashed ($Where): Application log $($entry.ProviderName) id $($entry.Id) at $($entry.TimeCreated.ToString('HH:mm:ss')): $text"
    }
    if (-not $running) { throw "FAIL the Dino process ended ($Where) with no Application log entry naming it" }
}

function Wait-DinoInFront {
    # Waits until Dino is (or is not) the window in front. A crash is reported as a crash, not as a refused switch.
    param([bool] $Expected, [datetime] $Since, [string] $Where)
    $until = (Get-Date).AddSeconds($SwitchTimeoutSec)
    while ((Get-Date) -lt $until) {
        if ((Test-AppInFront $DinoProcess) -eq $Expected) { return }
        Start-Sleep -Milliseconds 50
    }
    Assert-NoCrash $Since $Where
    throw "FAIL Windows did not switch the focus ($Where, Dino in front should be $Expected), so this run proves nothing"
}

function Invoke-SlowRounds {
    param([datetime] $Since, [IntPtr] $Tray)
    foreach ($round in 1..$SlowRounds) {
        [NativeKeys]::SetForegroundWindow($Tray) | Out-Null
        Wait-DinoInFront $false $Since "slow round $round, away"
        Start-Sleep -Milliseconds $AwayMs
        Assert-NoCrash $Since "slow round $round, away"
        Focus-DinoWindow
        Wait-DinoInFront $true $Since "slow round $round, back"
        Start-Sleep -Milliseconds $BackMs
        Assert-NoCrash $Since "slow round $round, back"
    }
}

function Invoke-FastRounds {
    # Returns how many rounds Windows switched both ways. No UI Automation call and no log read between the two switches: either would wait and hide the race.
    param([datetime] $Since, [IntPtr] $Tray)
    $dino = [IntPtr](Get-DinoWindow).Current.NativeWindowHandle
    $switched = 0
    foreach ($round in 1..$FastRounds) {
        $gap = $FastGapsMs[$round % $FastGapsMs.Count]
        $came = [NativeKeys]::SetForegroundWindow($dino)
        if ($gap) { Start-Sleep -Milliseconds $gap }
        $left = [NativeKeys]::SetForegroundWindow($Tray)
        if ($came -and $left) { $switched++ }
        Start-Sleep -Milliseconds $FastAwayMs
        if (-not (Test-DinoRunning)) { Assert-NoCrash $Since "fast round $round, focus kept $gap ms" }
    }
    Start-Sleep -Seconds $CrashSettleSec
    Assert-NoCrash $Since 'after the fast rounds'
    if ($switched -lt $FastRounds / 2) { throw "FAIL Windows refused most fast focus switches (only $switched of $FastRounds done), so this run proves nothing" }
    return $switched
}

function Close-Gate {
    try {
        Focus-DinoWindow
        [NativeKeys]::keybd_event($VkEscape, 0, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 120
        [NativeKeys]::keybd_event($VkEscape, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 400
        Enter-KidsShelf
    } catch { Write-Verbose $_.Exception.Message }
}

Invoke-Check -ResultFile $ResultFile -Body {
    $since = Get-Date
    try {
        Open-Gate
        Start-Narrator $since
        try { $null = Invoke-GateHold -FindRing { Find-UiaExact (Get-DinoWindow) $HoldRingName } -PackageName $PackageName }
        catch { Assert-NoCrash $since 'during the hold'; Save-Shot $ScreenshotNoGate; throw }
        $tray = Get-TaskbarHandle
        Invoke-SlowRounds $since $tray
        $switched = Invoke-FastRounds $since $tray
    } finally {
        Close-Gate   # also after a failure: the next check starts from the locked kids' shelf (a crashed app has no window, and Close-Gate then does nothing)
        Stop-Narrator
    }
    "no crash: Narrator on, gate held, focus taken away and given back $SlowRounds times slowly (each proved) and $switched of $FastRounds times fast, Dino still running and no Application log error naming it since the check began"
}
