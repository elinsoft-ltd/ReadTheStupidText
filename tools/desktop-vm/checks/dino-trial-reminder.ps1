# after: dino-launch
# Slice 777 part B: the day-5 trial notice comes while Dino Reader is closed, and a press on it starts the app at the grown-up lock and then the Dino Plus page. Opt-in (not in the default Dino list):
#   .\Invoke-DesktopTest.ps1 -App dino -Check dino-trial-reminder -CopyOut <host folder>
# Sets a made-up reminder 2 minutes ahead (trial-reminder.request), closes the app, waits for the banner or the notification center's entry, presses it with the mouse.
# Then, with the pretend store offering the trial (store-fake.request), the page must show its three lines: today, the reminder on day 5, the first payment (trial-reminder-plus-page.png).
# The docs name no route for a notice press into a packaged full-trust app without a manifest entry this app does not have, so the press may fail: the message then carries the ACTIVATION line the app
# wrote, or says it saw none. Designed to end inside 4 minutes (the harness limit for one check).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"
. "$PSScriptRoot\_trial-reminder.ps1"

$MinutesAhead = 2
$ToastWaitSec = 150   # the 2 minutes, plus 12 to the notification center and some to spare

Invoke-Check -ResultFile $ResultFile -Body {
    $due = Set-ReminderAhead $MinutesAhead
    Close-DinoApp
    $seen = Wait-ReminderToast $due $ToastWaitSec
    if (@(Get-Process $ReminderProcess -ErrorAction SilentlyContinue).Count -gt 0) { throw 'FAIL Dino Reader was running when the notice came; the closed case was not tried' }
    $activation = Assert-PressOpensPlus (Invoke-ReminderPress)
    $line = Assert-PlusTrialLines
    "the notice came as $($seen.Where) with the app closed (seen $($seen.LateSeconds) s after its time); the press opened the lock, then the Dino Plus page; its reminder line says '$line'; $activation"
}
