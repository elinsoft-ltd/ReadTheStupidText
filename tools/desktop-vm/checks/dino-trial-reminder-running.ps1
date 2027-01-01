# after: dino-launch
# Slice 777 part B: the same press as dino-trial-reminder while Dino Reader is already running: the live app (the same process, no second one) shows the grown-up lock and then the Dino Plus page.
#   .\Invoke-DesktopTest.ps1 -App dino -Check dino-trial-reminder-running -CopyOut <host folder>
# A check of its own, since both presses do not fit the 4 minutes of one check. A failure carries the ACTIVATION line the app wrote, or says it saw none.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"
. "$PSScriptRoot\_trial-reminder.ps1"

$MinutesAhead = 1
$ToastWaitSec = 90

Invoke-Check -ResultFile $ResultFile -Body {
    $before = @(Get-Process $ReminderProcess -ErrorAction SilentlyContinue)
    if ($before.Count -ne 1) { throw "FAIL expected one running Dino Reader before the press, found $($before.Count)" }
    $due = Set-ReminderAhead $MinutesAhead
    $seen = Wait-ReminderToast $due $ToastWaitSec
    $activation = Assert-PressOpensPlus (Invoke-ReminderPress)
    $after = @(Get-Process $ReminderProcess -ErrorAction SilentlyContinue)
    if ($after.Count -ne 1 -or $after[0].Id -ne $before[0].Id) { throw "FAIL the press left $($after.Count) Dino Reader processes ($($after.Id -join ', ')), expected only $($before[0].Id); $activation" }
    "the notice came as $($seen.Where) (seen $($seen.LateSeconds) s after its time); the press reached the running app, which opened the lock, then the Dino Plus page; $activation"
}
