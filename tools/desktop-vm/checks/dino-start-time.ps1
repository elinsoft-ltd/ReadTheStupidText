# cold-start
# Slice 764 item 5: how long a Dino Reader start takes, seen from outside, on a Release package with no Debug traces (it works on the unfixed package too, so before and after compare).
# One copy only, never a second start: the first start after the guest booted (COLD), then 3 warm starts (the process is stopped and started again).
# Each start reports, in milliseconds from the start request: the process exists, a window exists, the first page is visible through UI Automation; the steps between them, and the process's CPU time at the first page.
# COLD START: the harness runs the first check before every other one (dino-onboarding-keys), and that check starts the app, which would turn a cold start warm. The `# cold-start` header on the first line makes
# Invoke-DesktopTest.ps1 -Check run this check FIRST, with no check before it, so the app has never run in the guest when this check starts it (the check fails when a Dino process already runs).
# The first page is therefore the first-run language page (AutomationId FirstRunLanguage), the page a new user's first start waits for; the warm starts see the same page because nothing is pressed.
# Item 6: it also reports when the start picture (its own window class, StartPicturePlan.WindowClass) is on screen, and FAILS when the cold start shows none. A warm start may be over between two polls, so there it is only reported.
# The app's own step marks (StartMarks.cs, only in a VM test build) follow each start: milliseconds since the process started, from window-trace.log.
# Run with the processor count under test: Invoke-DesktopTest.ps1 -App dino -Check dino-start-time -Processors 2. Polling: the process every 20 ms, the window and the page as fast as one UI Automation search answers (the longest gap is in the result text).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$ProcessName = 'DinoReader.App'
$FirstPageId = 'FirstRunLanguage'
$WarmStarts = 3
$StartLimitSec = 45
$ProcessPollMs = 20
$UiPollMs = 50
$SettleMs = 2000
$PictureClass = 'DinoStartPicture'   # StartPicturePlan.WindowClass
$StepPrefix = 'Dino start step:'     # StartMarks.Prefix
$FirstStep = 'main'
$LastStep = 'first-layout'
$StepLimitMs = 3000
$TraceFileName = 'window-trace.log'

Add-Win32Members -Name DinoPicture -MemberDefinition '[DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);'

function Wait-DinoGone {
    Wait-Until { -not (Get-Process -Name $ProcessName -ErrorAction SilentlyContinue) } 20 'Dino Reader did not end' | Out-Null
}

function Test-PictureShown {
    $handle = [Win32.Windows]::FindWindow($PictureClass, [NullString]::Value)
    return ($handle -ne [IntPtr]::Zero -and [Win32.DinoPicture]::IsWindowVisible($handle))
}

function Read-LastSteps {
    # The step marks of the newest start in the trace: "main 210, picture-shown 260, ...". Empty when the package writes none (a store build, or one from before item 6).
    param([string] $Path)
    $steps = @()
    foreach ($line in @(Get-Content -Path $Path -ErrorAction SilentlyContinue)) {
        if ($line -notmatch ([regex]::Escape($StepPrefix) + ' (\S+) at=(\d+)')) { continue }
        if ($Matches[1] -eq $FirstStep) { $steps = @() }
        $steps += "$($Matches[1]) $($Matches[2])"
    }
    return ($steps -join ', ')
}

function Wait-Steps {
    # The last mark is written at the first layout, about when the page shows: give it a moment, then report what is there.
    param($Pkg)
    $path = Join-Path $env:LOCALAPPDATA "Packages\$($Pkg.PackageFamilyName)\LocalState\$TraceFileName"
    $clock = [Diagnostics.Stopwatch]::StartNew()
    do {
        $steps = Read-LastSteps $path
        if ($steps -like "*$LastStep *") { return $steps }
        Start-Sleep -Milliseconds $UiPollMs
    } while ($clock.ElapsedMilliseconds -lt $StepLimitMs)
    return $steps
}

function Measure-Start {
    # One start. Returns the milliseconds at each stage, counted from just before the start request, and the CPU time at the first page.
    param($Pkg, [string] $Label)
    $clock = [Diagnostics.Stopwatch]::StartNew()
    Start-PackagedApp $Pkg
    $m = @{ Label = $Label; ProcessMs = -1; PictureMs = -1; WindowMs = -1; PageMs = -1; CpuMs = -1; MaxGapMs = 0; Steps = '' }
    $lastPoll = $clock.ElapsedMilliseconds
    while ($clock.Elapsed.TotalSeconds -lt $StartLimitSec) {
        $now = $clock.ElapsedMilliseconds
        $m.MaxGapMs = [math]::Max($m.MaxGapMs, $now - $lastPoll)
        $lastPoll = $now
        if ($m.ProcessMs -lt 0) {
            if (Get-Process -Name $ProcessName -ErrorAction SilentlyContinue) { $m.ProcessMs = $clock.ElapsedMilliseconds } else { Start-Sleep -Milliseconds $ProcessPollMs }
            continue
        }
        if ($m.PictureMs -lt 0 -and (Test-PictureShown)) { $m.PictureMs = $clock.ElapsedMilliseconds }
        $window = Get-AppWindows $ProcessName | Select-Object -First 1
        if ($window -and $m.WindowMs -lt 0) { $m.WindowMs = $clock.ElapsedMilliseconds }
        if ($window -and (Find-UiaVisibleById $window $FirstPageId)) {
            $m.PageMs = $clock.ElapsedMilliseconds
            $proc = Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($proc) { $m.CpuMs = [int]$proc.TotalProcessorTime.TotalMilliseconds }
            $m.Steps = Wait-Steps $Pkg
            return $m
        }
        Start-Sleep -Milliseconds $UiPollMs
    }
    return $m
}

function Format-Start {
    param($M)
    $picture = if ($M.PictureMs -lt 0) { 'start picture not seen' } else { "process to picture $($M.PictureMs - $M.ProcessMs) ms" }
    if ($M.PageMs -lt 0) { return "$($M.Label): the first page did not show within $StartLimitSec s (process at $($M.ProcessMs) ms, $picture, window at $($M.WindowMs) ms)" }
    $winToPage = $M.PageMs - $M.WindowMs
    $steps = if ($M.Steps) { $M.Steps } else { 'none in the trace' }
    return "$($M.Label): request to process $($M.ProcessMs) ms, $picture, process to window $($M.WindowMs - $M.ProcessMs) ms, window to first page $winToPage ms, total $($M.PageMs) ms, CPU at first page $($M.CpuMs) ms, the app's own steps (ms since its process started): $steps"
}

Invoke-Check -ResultFile $ResultFile -Body {
    $pkg = Get-InstalledPackage $PackageName
    if (Get-Process -Name $ProcessName -ErrorAction SilentlyContinue) { throw 'FAIL not a cold start: a Dino process already runs. This check must run first in the guest (header # cold-start; Invoke-DesktopTest.ps1 -Check dino-start-time).' }
    $cpus = (Get-CimInstance Win32_ComputerSystem).NumberOfLogicalProcessors
    $uptimeSec = [int]((Get-Date) - (Get-CimInstance Win32_OperatingSystem).LastBootUpTime).TotalSeconds
    $runs = @()
    $cold = Measure-Start $pkg 'cold'
    $runs += $cold
    for ($i = 1; $i -le $WarmStarts -and $cold.PageMs -ge 0; $i++) {
        Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
        Wait-DinoGone
        Start-Sleep -Milliseconds $SettleMs   # fixed-wait: lets the stopped process's files and the shell settle so a warm start is not measured against its own teardown
        $runs += Measure-Start $pkg "warm $i"
    }
    $lines = @($runs | ForEach-Object { Format-Start $_ })
    $maxGap = ($runs | ForEach-Object { $_.MaxGapMs } | Measure-Object -Maximum).Maximum
    $text = "$cpus logical processor(s), guest up $uptimeSec s at the cold start, longest poll gap $maxGap ms. " + ($lines -join '. ')
    if (@($runs | Where-Object { $_.PageMs -lt 0 }).Count -gt 0) { throw "FAIL $text" }
    if ($cold.PictureMs -lt 0) { throw "FAIL the cold start showed no start picture (no visible window of class $PictureClass). $text" }
    $warm = @($runs | Where-Object { $_.Label -ne 'cold' } | ForEach-Object { $_.PageMs } | Sort-Object)
    $median = $warm[[int][math]::Floor($warm.Count / 2)]
    return "$text. Warm median total $median ms."
}
