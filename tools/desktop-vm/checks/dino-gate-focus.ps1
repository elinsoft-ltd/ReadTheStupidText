# after: dino-launch
# Slice 819 item 3: the crash "Window was already deactivated" (an unhandled InvalidOperationException from MAUI's Window.IWindow.Deactivated) seen once in three runs on the grown-ups' gate with Narrator on.
# Steps: Narrator on, open the gate from the locked shelf, finish the hold (the mouse holds the ring, as dino-settings does), then take the focus away from the window and give it back many times while the
# gate's question shows. It fails when the Dino process ends, or when the Application event log has a new error entry naming DinoReader since the check began, and then prints that entry. Narrator is always turned
# off again, also on a failure, and the gate is closed with Esc so the next check starts from the locked shelf.
# It does not depend on the guard being in the build: the PC runs it first on a build without the guard (it must fail there, or say why it could not be made to), then on the build with it (it must pass).
# Opt-in (not in the default list). Run it with: pwsh -NoProfile -File tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Check dino-gate-focus
# This folder shares no code between checks, so the small helpers below are copies of dino-gate's.
# The text is ASCII on purpose (Windows PowerShell 5.1 reads a BOM-less file as ANSI).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$HoldRingName = 'Press and hold for 1 second'   # Gate_HoldDescription on the card's HoldRing (the label above it has a full stop: exact lookup only)
$Rounds = 40                                     # focus away and back; each round is about 0.7 s
$AwayMs = 250
$BackMs = 450
$NarratorProcess = 'Narrator'
$NarratorStartSec = 15
$NarratorKey = 'HKCU:\Software\Microsoft\Narrator\NoRoam'
$NarratorWelcomeValue = 'WinEnterLaunchEnabled'  # 0 keeps the "Welcome to Narrator" quick start window from opening and taking the focus
$VkEscape = 0x1B
$EventTextLimit = 1500

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'FAIL Dino Reader is not running (the window is gone)' }
    return $w
}

function Focus-DinoWindow {
    $w = Get-DinoWindow
    [NativeKeys]::SetForegroundWindow([IntPtr]$w.Current.NativeWindowHandle) | Out-Null
    try { $w.SetFocus() } catch { Write-Verbose $_.Exception.Message }
}

function Start-Narrator {
    New-Item -Path $NarratorKey -Force | Out-Null
    Set-ItemProperty -Path $NarratorKey -Name $NarratorWelcomeValue -Value 0 -Type DWord
    Start-Process "$env:WINDIR\System32\Narrator.exe"
    Wait-Until { Get-Process -Name $NarratorProcess -ErrorAction SilentlyContinue } $NarratorStartSec 'FAIL Narrator did not start' | Out-Null
}

function Stop-Narrator {
    Get-Process -Name $NarratorProcess -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
}

function Open-Gate {
    Enter-KidsShelf   # a tap on the lock locks an unlocked shelf (Slice 418: the gate opens from the lock)
    $back = Find-UiaById (Get-DinoWindow) 'ReadingBack'
    if ($back) { Invoke-Uia $back }
    $lock = Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryLock' } 15 'FAIL the lock is not on the shelf'
    Invoke-Uia $lock
    Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 15 'FAIL the gate did not open from the lock' | Out-Null
    Focus-DinoWindow
}

function Take-FocusAway {
    $tray = [Win32.Windows]::FindWindow('Shell_TrayWnd', $null)
    if ($tray -eq [IntPtr]::Zero) { throw 'FAIL the taskbar window was not found, so the focus cannot be taken away' }
    [NativeKeys]::SetForegroundWindow($tray) | Out-Null
}

function Get-DinoCrashEvent {
    param([datetime] $Since)
    return Get-WinEvent -FilterHashtable @{ LogName = 'Application'; StartTime = $Since; Level = 1, 2 } -ErrorAction SilentlyContinue |
        Where-Object { $_.Message -match 'DinoReader' } | Select-Object -First 1
}

function Assert-NoCrash {
    param([datetime] $Since, [int] $Round)
    $entry = Get-DinoCrashEvent $Since
    if ($entry) {
        $text = [string]$entry.Message
        if ($text.Length -gt $EventTextLimit) { $text = $text.Substring(0, $EventTextLimit) }
        throw "FAIL Dino crashed (round $Round): Application log $($entry.ProviderName) id $($entry.Id) at $($entry.TimeCreated.ToString('HH:mm:ss')): $text"
    }
    if (-not (Get-Process -Name 'DinoReader.App' -ErrorAction SilentlyContinue)) { throw "FAIL the Dino process ended (round $Round) with no Application log entry naming it" }
}

function Invoke-FocusRounds {
    param([datetime] $Since)
    foreach ($round in 1..$Rounds) {
        Take-FocusAway
        Start-Sleep -Milliseconds $AwayMs
        Assert-NoCrash $Since $round
        Focus-DinoWindow
        Start-Sleep -Milliseconds $BackMs
        Assert-NoCrash $Since $round
    }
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
    Start-Narrator
    try {
        Open-Gate
        $null = Invoke-GateHold -FindRing { Find-UiaExact (Get-DinoWindow) $HoldRingName } -PackageName $PackageName
        Invoke-FocusRounds $since
        Assert-NoCrash $since $Rounds
    } finally {
        Close-Gate   # also after a failure: the next check starts from the locked kids' shelf (a crashed app has no window, and Close-Gate then does nothing)
        Stop-Narrator
    }
    "no crash: Narrator on, gate held, focus taken away and given back $Rounds times, Dino still running and no Application log error naming it since the check began"
}
