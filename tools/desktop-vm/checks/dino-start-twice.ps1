# after: dino-launch
# Slice 764 part A: Dino Reader is one process with one window however often it is started (Platforms\Windows\SingleInstanceHost.cs).
# Stages: (1) two starts one second apart leave one process and one window; (2) a start while the window is minimised brings it back, restored and in front;
# (3) after a normal close the next start opens a window; (4) a start straight after a close (the first process may still be ending) opens a window;
# (5) after a kill the next start opens a window.
# The result text ALWAYS states the process and window counts seen after the double start, also on failure: against the unfixed package this check must fail for that reason (Slice 764 item 1).
# The start picture (item 6, a window of its own class that is no UI Automation Window, so the counts never hold it) must be gone after every stage.
# Counts are polled until stable (unchanged for StableSec, limit CountLimitSec), so a second process that is slow to appear or to end is not missed. Whole check under 240 seconds.
# Leaves Dino running with its locked shelf (a start always locks), like dino-launch does.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$ProcessName = 'DinoReader.App'
$PollMs = 500
$StableSec = 5
$CountLimitSec = 30
$WindowLimitSec = 30
$FrontLimitSec = 15
$PictureClass = 'DinoStartPicture'   # StartPicturePlan.WindowClass
$script:DoubleStartCounts = '(the double start was not reached)'

Add-Win32Members -Name DinoPicture -MemberDefinition '[DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);'

function Test-PictureShown {
    $handle = [Win32.Windows]::FindWindow($PictureClass, [NullString]::Value)
    return ($handle -ne [IntPtr]::Zero -and [Win32.DinoPicture]::IsWindowVisible($handle))
}

function Get-Counts {
    $p = @(Get-Process -Name $ProcessName -ErrorAction SilentlyContinue).Count
    $w = @(Get-AppWindows $ProcessName).Count
    return @{ P = $p; W = $w; Text = "$p process(es), $w window(s)" }
}

function Wait-StableCounts {
    # Polls until the counts have not changed for $StableSec seconds (and at least one window exists), or $CountLimitSec has passed; returns the last counts either way.
    $deadline = (Get-Date).AddSeconds($CountLimitSec)
    $last = Get-Counts
    $since = Get-Date
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds $PollMs
        $now = Get-Counts
        if ($now.Text -ne $last.Text) { $last = $now; $since = Get-Date; continue }
        if ($now.W -ge 1 -and ((Get-Date) - $since).TotalSeconds -ge $StableSec) { return $now }
    }
    return $last
}

function Stop-Dino {
    Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Wait-Until { -not (Get-Process -Name $ProcessName -ErrorAction SilentlyContinue) } 20 'Dino Reader did not end after it was stopped' | Out-Null
}

function Get-DinoWindow {
    return (Get-AppWindows $ProcessName | Select-Object -First 1)
}

function Get-WindowPattern {
    $w = Get-DinoWindow
    if (-not $w) { throw 'Dino Reader has no window' }
    return $w.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern)
}

function Fail {
    param([string] $What)
    throw "FAIL $What. After the double start there were $script:DoubleStartCounts"
}

function Assert-OneOfEach {
    param([string] $Stage, $Counts)
    if ($Counts.P -ne 1 -or $Counts.W -ne 1) { Fail "$Stage left $($Counts.Text), not 1 process and 1 window" }
    if (Test-PictureShown) { Fail "$Stage left the start picture on screen with the app's window up" }
}

function Test-DoubleStart {
    param($Pkg)
    Stop-Dino
    Start-PackagedApp $Pkg
    Start-Sleep -Seconds 1   # fixed-wait: the second start comes one second after the first, as a user's double click does
    Start-PackagedApp $Pkg
    $counts = Wait-StableCounts
    $script:DoubleStartCounts = $counts.Text
    Assert-OneOfEach 'two starts one second apart' $counts
}

function Test-StartWhileMinimised {
    param($Pkg)
    $pattern = Get-WindowPattern
    $pattern.SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Minimized)
    Wait-Until { (Get-WindowPattern).Current.WindowVisualState -eq [System.Windows.Automation.WindowVisualState]::Minimized } 10 'the window did not minimise' | Out-Null
    Start-PackagedApp $Pkg
    $back = { (Get-WindowPattern).Current.WindowVisualState -ne [System.Windows.Automation.WindowVisualState]::Minimized -and (Test-AppInFront $ProcessName) }
    try { Wait-Until $back $FrontLimitSec 'the window did not come back' | Out-Null }
    catch { Fail "a start while the window was minimised did not bring it back restored and in front within $FrontLimitSec s ($((Get-Counts).Text) then)" }
    Assert-OneOfEach 'a start while minimised' (Wait-StableCounts)
}

function Test-StartAfterClose {
    param($Pkg, [bool] $Straight)
    (Get-WindowPattern).Close()
    if (-not $Straight) { Wait-Until { -not (Get-Process -Name $ProcessName -ErrorAction SilentlyContinue) } 30 'Dino Reader did not exit after the window was closed' | Out-Null }
    Start-PackagedApp $Pkg
    $name = if ($Straight) { 'a start straight after a close' } else { 'a start after a normal close' }
    try { Wait-Until { Get-DinoWindow } $WindowLimitSec "no window after $name" | Out-Null }
    catch { Fail "$name opened no window within $WindowLimitSec s ($((Get-Counts).Text) then)" }
    Assert-OneOfEach $name (Wait-StableCounts)
}

function Test-StartAfterKill {
    param($Pkg)
    Stop-Dino
    Start-PackagedApp $Pkg
    try { Wait-Until { Get-DinoWindow } $WindowLimitSec 'no window after a kill' | Out-Null }
    catch { Fail "a start after a kill opened no window within $WindowLimitSec s ($((Get-Counts).Text) then)" }
    Assert-OneOfEach 'a start after a kill' (Wait-StableCounts)
}

Invoke-Check -ResultFile $ResultFile -Body {
    $pkg = Get-InstalledPackage $PackageName
    Test-DoubleStart $pkg
    Test-StartWhileMinimised $pkg
    Test-StartAfterClose $pkg $false
    Test-StartAfterClose $pkg $true
    Test-StartAfterKill $pkg
    "after the double start: $script:DoubleStartCounts; a start while minimised restored the window in front; the next start opened a window after a normal close, straight after a close and after a kill, each with 1 process, 1 window and no start picture left"
}
