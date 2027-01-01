# after: dino-launch
# Slice 777 part B, the first half of the restart check: sets a made-up trial notice 4 minutes ahead (enough to outlast the restart) and closes Dino Reader.
# Run through its second half, which restarts the guest in between: .\Invoke-DesktopTest.ps1 -App dino -Check dino-trial-reminder-restart
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"
. "$PSScriptRoot\_trial-reminder.ps1"

$MinutesAhead = 4

Invoke-Check -ResultFile $ResultFile -Body {
    $due = Set-ReminderAhead $MinutesAhead
    Set-Content -Path $ReminderDueFile -Value $due.ToString('o')
    Close-DinoApp
    "the notice is set for $($due.ToString('HH:mm:ss')) and Dino Reader is closed"
}
