# after: dino-launch
# Slice 828 (Windows): the one-time message for people who already have the app. Opt-in (not in the default Dino list); run it with -Check dino-changes-message after dino-launch.
# changes-message.request puts the app in one case (the pretend store, the kept books, the two marks; ChangesMessageHook), then the shelf is unlocked through the real grown-up gate (no bypass) and the page is read by its automation ids:
# the list not live -> nothing; kept free books -> the message with the price and the words "this computer", "Make a backup" lands on the Backup page; a Dino Plus member -> the second version, no price; the next unlock -> nothing (shown once).
# The tour is set done first, since the notifications and tour step stands before the message in the unlock queue. The hook's outcome is read from window-trace.log, which the Release VM build writes.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$HoldRingName = 'Press and hold for 1 second'   # Gate_HoldDescription on the HoldRing
$HoldMs = 3500
$TitleId = 'ChangesMessageTitle'
$script:InPersian = $false
$NothingWaitSec = 8  # longer than the page's own wait for a free shelf (4.8 s) plus its cover wait (3 s)

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'Dino Reader is not running' }
    return $w
}

function Get-DataFile {
    param([string] $Name)
    $pkg = Get-InstalledPackage $PackageName
    return Join-Path (Join-Path $env:LOCALAPPDATA "Packages\$($pkg.PackageFamilyName)\LocalState") $Name
}

function Wait-VisibleId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    return Wait-Until { Find-UiaVisibleById (Get-DinoWindow) $Id } $TimeoutSec $Failure
}

function Get-HookLineCount {
    param([string] $Line)
    $trace = Get-DataFile 'window-trace.log'
    if (-not (Test-Path $trace)) { return 0 }
    return @(Select-String -Path $trace -SimpleMatch $Line).Count
}

function Set-Case {
    # $State is what the message would do in that case; the language and unlock requests have none.
    param([string] $Mode, [string] $State = '')
    $line = "HOOK changes-message ok $Mode" + $(if ($State) { " state=$State" })
    $before = Get-HookLineCount $line
    Set-Content -Path (Get-DataFile 'changes-message.request') -Value $Mode
    Wait-Until { (Get-HookLineCount $line) -gt $before } 30 "FAIL the hook did not answer '$line'" | Out-Null
}

function Open-Shelf {
    Invoke-Uia (Wait-VisibleId 'GalleryLock' 15 'FAIL the lock is not on the shelf')
    $answer = [string](Invoke-GateHold -FindRing { Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 15 'FAIL no hold ring' } -PackageName $PackageName -HoldMs $HoldMs)
    Send-GateAnswer $answer
}

function Assert-NoMessage {
    param([string] $Why)
    Wait-VisibleId 'LockChip' 20 'FAIL the shelf did not unlock' | Out-Null
    Start-Sleep -Seconds $NothingWaitSec   # fixed-wait: a page that must not come is given longer than it would need
    if (Find-UiaVisibleById (Get-DinoWindow) $TitleId) { throw "FAIL the message showed: $Why" }
}

function Assert-Text {
    param([string] $Part, [bool] $Shown)
    $found = @(Get-VisibleNames (Get-DinoWindow) | Where-Object { $_ -like "*$Part*" }).Count -gt 0
    if ($found -ne $Shown) { throw "FAIL '$Part' on the message: expected shown=$Shown" }
}

Invoke-Check -ResultFile $ResultFile -Body {
    $log = @()
    try {
        Set-Content -Path (Get-DataFile 'tour.request') -Value 'done'
        Start-Sleep -Seconds 2   # fixed-wait: the app polls its request files about once a second
        Enter-KidsShelf

        Set-Case 'not-live' 'ListNotLive'
        Open-Shelf
        Assert-NoMessage 'the new free list is not live'
        $log += 'list not live: no message'
        Enter-KidsShelf

        Set-Case 'plus' 'Ready'
        Open-Shelf
        $title = Wait-VisibleId $TitleId 30 'FAIL no message for a Dino Plus member'
        if ($title.Current.Name -cne 'Every new book is yours to read') { throw "FAIL the member's title reads '$($title.Current.Name)'" }
        Assert-Text ([string][char]0xA3) $false
        $log += 'Dino Plus: second version, no price'
        Invoke-Uia (Wait-VisibleId 'ChangesMessageOk' 10 'FAIL no OK on the message')
        Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) $TitleId) } 15 'FAIL OK did not close the message' | Out-Null
        Enter-KidsShelf
        Open-Shelf
        Assert-NoMessage 'it was shown before'
        $log += 'OK closed it, the next unlock has none'
        Enter-KidsShelf

        # Persian, unlocked by the hook (the gate helper reads English only); back to English while still unlocked.
        $script:InPersian = $true
        Set-Case 'lang-fa'
        Wait-VisibleId 'GalleryLock' 20 'FAIL the shelf did not come back in Persian' | Out-Null
        Set-Case 'free' 'Ready'
        Set-Case 'unlock'
        $title = Wait-VisibleId $TitleId 30 'FAIL no message in Persian'
        if ($title.Current.Name -notmatch '[\u0600-\u06FF]') { throw "FAIL the Persian title reads '$($title.Current.Name)'" }
        Assert-Text '1.99' $true
        Invoke-Uia (Wait-VisibleId 'ChangesMessageOk' 10 'FAIL no OK on the Persian message')
        Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) $TitleId) } 15 'FAIL OK did not close the Persian message' | Out-Null
        Set-Case 'lang-en'
        $script:InPersian = $false
        Wait-VisibleId 'GalleryLock' 20 'FAIL the shelf did not come back in English' | Out-Null
        $log += 'Persian: the message with the price'
        Enter-KidsShelf

        Set-Case 'free' 'Ready'
        Open-Shelf
        $title = Wait-VisibleId $TitleId 30 'FAIL no message for a family that keeps old free books'
        if ($title.Current.Name -cne 'Your books stay yours') { throw "FAIL the title reads '$($title.Current.Name)'" }
        Assert-Text '1.99, or read them all' $true
        Assert-Text 'saved on this computer' $true
        $log += 'kept free books: the message with the price'
        Invoke-Uia (Wait-VisibleId 'ChangesMessageBackup' 10 'FAIL no Make a backup on the message')
        Wait-Until { Find-UiaExact (Get-DinoWindow) 'Save a backup' } 20 'FAIL Make a backup did not land on the Backup page' | Out-Null
        $log += 'PASS Make a backup landed on the Backup page'
    } catch {
        $dump = Get-VisibleNames (Get-DinoWindow)
        throw ('[' + ($log -join ' | ') + '] ' + $_.Exception.Message + ' UI: ' + ($dump -join ' / '))
    } finally {
        if ($script:InPersian) { Set-Content -Path (Get-DataFile 'changes-message.request') -Value 'lang-en' }   # the checks that follow read English
    }
    $log -join ' | '
}
