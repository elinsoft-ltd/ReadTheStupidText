# after: dino-trial-reminder-set
# restart-before
# Slice 777 part B: a waiting trial notice still comes after Windows was restarted and Dino Reader was not opened. The harness restarts the guest before this check (the restart-before line above).
#   .\Invoke-DesktopTest.ps1 -App dino -Check dino-trial-reminder-restart -CopyOut <host folder>
# By the docs a notice due while the PC is off for more than 5 minutes is dropped; this restart is far shorter.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"
. "$PSScriptRoot\_trial-reminder.ps1"

$AfterDueSec = 45
$MaxWaitSec = 220   # under the harness limit of 240 s for one check

Invoke-Check -ResultFile $ResultFile -Body {
    $due = [datetime]::Parse((Get-Content $ReminderDueFile -TotalCount 1), [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::RoundtripKind)
    $booted = (Get-CimInstance Win32_OperatingSystem).LastBootUpTime
    if ($booted -lt $due.AddMinutes(-4)) { throw "FAIL Windows was not restarted after the notice was set (up since $($booted.ToString('HH:mm:ss')))" }
    if (@(Get-Process $ReminderProcess -ErrorAction SilentlyContinue).Count -gt 0) { throw 'FAIL Dino Reader is running after the restart; the closed case was not tried' }
    $left = [int]($due - (Get-Date)).TotalSeconds
    $seen = Wait-ReminderToast $due ([math]::Min($MaxWaitSec, [math]::Max(0, $left) + $AfterDueSec))
    $null = Save-ReminderShot 'after-restart'
    if (@(Get-Process $ReminderProcess -ErrorAction SilentlyContinue).Count -gt 0) { throw 'FAIL the notice came, but Dino Reader was running by then' }
    "the notice came as $($seen.Where) after a restart with Dino Reader never opened (seen $($seen.LateSeconds) s after its time; $left s were left when this check began)"
}
