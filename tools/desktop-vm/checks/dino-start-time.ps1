# cold-start
# Slice 764 item 5: how long a Dino Reader start takes, seen from outside, on a Release package with no Debug traces (it works on the unfixed package too, so before and after compare).
# One copy only, never a second start: the first start after the guest booted (COLD), then 3 warm starts (the process is stopped and started again).
# Each start reports, in milliseconds from the start request: the process exists, a window exists, the first page is visible through UI Automation; the steps between them, and the process's CPU time at the first page.
# COLD START: the harness runs the first check before every other one (dino-onboarding-keys), and that check starts the app, which would turn a cold start warm. The `# cold-start` header on the first line makes
# Invoke-DesktopTest.ps1 -Check run this check FIRST, with no check before it, so the app has never run in the guest when this check starts it (the check fails when a Dino process already runs).
# The first page is therefore the first-run language page (AutomationId FirstRunLanguage), the page a new user's first start waits for; the warm starts see the same page because nothing is pressed.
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

function Wait-DinoGone {
    Wait-Until { -not (Get-Process -Name $ProcessName -ErrorAction SilentlyContinue) } 20 'Dino Reader did not end' | Out-Null
}

function Measure-Start {
    # One start. Returns the milliseconds at each stage, counted from just before the start request, and the CPU time at the first page.
    param($Pkg, [string] $Label)
    $clock = [Diagnostics.Stopwatch]::StartNew()
    Start-PackagedApp $Pkg
    $m = @{ Label = $Label; ProcessMs = -1; WindowMs = -1; PageMs = -1; CpuMs = -1; MaxGapMs = 0 }
    $lastPoll = $clock.ElapsedMilliseconds
    while ($clock.Elapsed.TotalSeconds -lt $StartLimitSec) {
        $now = $clock.ElapsedMilliseconds
        $m.MaxGapMs = [math]::Max($m.MaxGapMs, $now - $lastPoll)
        $lastPoll = $now
        if ($m.ProcessMs -lt 0) {
            if (Get-Process -Name $ProcessName -ErrorAction SilentlyContinue) { $m.ProcessMs = $clock.ElapsedMilliseconds } else { Start-Sleep -Milliseconds $ProcessPollMs }
            continue
        }
        $window = Get-AppWindows $ProcessName | Select-Object -First 1
        if ($window -and $m.WindowMs -lt 0) { $m.WindowMs = $clock.ElapsedMilliseconds }
        if ($window -and (Find-UiaVisibleById $window $FirstPageId)) {
            $m.PageMs = $clock.ElapsedMilliseconds
            $proc = Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($proc) { $m.CpuMs = [int]$proc.TotalProcessorTime.TotalMilliseconds }
            return $m
        }
        Start-Sleep -Milliseconds $UiPollMs
    }
    return $m
}

function Format-Start {
    param($M)
    if ($M.PageMs -lt 0) { return "$($M.Label): the first page did not show within $StartLimitSec s (process at $($M.ProcessMs) ms, window at $($M.WindowMs) ms)" }
    $winToPage = $M.PageMs - $M.WindowMs
    return "$($M.Label): request to process $($M.ProcessMs) ms, process to window $($M.WindowMs - $M.ProcessMs) ms, window to first page $winToPage ms, total $($M.PageMs) ms, CPU at first page $($M.CpuMs) ms"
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
    $warm = @($runs | Where-Object { $_.Label -ne 'cold' } | ForEach-Object { $_.PageMs } | Sort-Object)
    $median = $warm[[int][math]::Floor($warm.Count / 2)]
    return "$text. Warm median total $median ms."
}
