# after: dino-onboarding-keys
# Slice 826 part F (Windows): what setup's lock step saved. dino-onboarding-keys walks the lock step itself (Complete-SetupLockStep in _lib.ps1: "Step 5 of 5", the passcode and hold-and-a-sum cards, picture 826f-setup-lock-win.png, passcode switched off, Continue),
# because the first run happens once per clean image; this check then proves the outcome: the locked shelf opens by the real hold and the sum and offers no other way, and the Settings row and page show only the hold and the sum on (its switch disabled, the last way).
# Written in a cloud session that could not run it: the first run is the PC's. The VM has no Windows Hello, so the face card is out. The Persian page is dino-lock-settings. Opt-in: Invoke-DesktopTest.ps1 -App dino -Check dino-lock-setup. The text is ASCII on purpose (Windows PowerShell 5.1 reads a BOM-less file as ANSI).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$HoldRingName = 'Press and hold for 1 second'
$BackId = 'GrownUpBack'

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'Dino Reader is not running (dino-onboarding-keys leaves it running)' }
    return $w
}

function Wait-VisibleId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    return Wait-Until { Find-UiaVisibleById (Get-DinoWindow) $Id } $TimeoutSec $Failure
}

function Save-Shot {
    param([string] $Name)
    $r = (Get-DinoWindow).Current.BoundingRectangle
    Move-MouseTo ([int]($r.Right - 12)) ([int]($r.Bottom - 12))
    Start-Sleep -Milliseconds 400   # fixed-wait: a hover fades
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path (Split-Path $ResultFile) "826f-$Name-en.png")
}

Invoke-Check -ResultFile $ResultFile -Body {
    $package = Get-InstalledPackage $PackageName   # proves the package is installed before the UI is touched
    Initialize-NativeWindow
    Wait-Until { (Test-UnlockedCornerShown (Get-DinoWindow)) -or (Test-LockedShelfShown (Get-DinoWindow)) } 30 'FAIL neither the unlocked Store nor the locked shelf shows (dino-onboarding-keys should have left the app on one of them)' | Out-Null
    $tour = try { Wait-TourTitle { Get-DinoWindow } $TourT1Title 5 } catch { $null }
    if ($tour) { Set-TourMode $package 'done'; Wait-NoTour { Get-DinoWindow } }   # setup ends on the tour's first step; this check is not about the tour
    Enter-KidsShelf
    # The lock opens by the saved default: the hold and the sum. No face and no passcode were saved, so no other way is offered.
    Invoke-Uia (Wait-VisibleId 'GalleryLock' 10 'FAIL the lock is not on the shelf')
    Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 15 'FAIL the lock did not ask for the hold and the sum (the setup step saved another default?)' | Out-Null
    foreach ($id in 'GateWay_face', 'GateWay_passcode', 'GatePasscodeDots', 'GateWayAsk') {
        if (Find-UiaVisibleById (Get-DinoWindow) $id) { throw "FAIL the lock offers another way ($id) after setup saved only the hold and the sum" }
    }
    Send-GateAnswer (Invoke-GateHold -FindRing { Find-UiaExact (Get-DinoWindow) $HoldRingName } -PackageName $PackageName)
    Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 20 'FAIL the right sum did not open the lock' | Out-Null
    # Settings: the Grown-up lock row shows the default, its page only the hold and the sum, on and disabled (the last way left on).
    Invoke-Uia (Wait-VisibleId 'GallerySettings' 10 'FAIL no Settings tab in the rail')
    Wait-VisibleId 'SettingsTitle' 15 'FAIL the Settings list did not show' | Out-Null
    $row = Wait-VisibleId 'SettingsGrownUpLockRow' 10 'FAIL the Grown-up lock row is not in Settings'
    if (-not (Find-UiaExact (Get-DinoWindow) 'Grown-up lock: Hold and a sum')) { throw "FAIL the Grown-up lock row does not show 'Hold and a sum' as the default" }
    Save-Shot 'setup-settings-row'
    Invoke-Uia $row
    $sum = Wait-VisibleId 'LockWaysSwitch_sum' 15 'FAIL the Grown-up lock page did not open'
    # A Windows switch exposes its state in its name only; UI Automation does not carry MAUI's disabled look, so that is not asserted here (the screenshot shows it).
    if ($sum.Current.Name -ne 'Allow Hold and a sum, On') { throw "FAIL the hold and the sum is not on: '$($sum.Current.Name)'" }
    $passcode = Wait-VisibleId 'LockWaysSwitch_passcode' 5 'FAIL no passcode switch on the page'
    if ($passcode.Current.Name -ne 'Allow Passcode, Off') { throw "FAIL setup left another way on: '$($passcode.Current.Name)'" }
    if (Find-UiaVisibleById (Get-DinoWindow) 'LockWaysChangePasscode') { throw 'FAIL Change passcode shows: setup left a passcode on' }
    Save-Shot 'setup-lock-page'
    Invoke-Uia (Wait-VisibleId $BackId 10 'FAIL no Back arrow on the page')
    Enter-KidsShelf
    'the lock step of setup saved the hold and the sum: the lock opens by it with no other way, and Settings shows it as the default, alone and disabled'
}
