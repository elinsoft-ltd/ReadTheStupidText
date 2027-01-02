# after: dino-onboarding-keys
# The end of the first run (Slice 418 decision 2, Slice 701 board i8_O5): Skip (OnboardingSkipStep) on the voice step ends setup at once, with no recording and no microphone prompt.
# Slice 701 part B: dino-onboarding-keys walks through the voice step itself and leaves the app in the unlocked Store (a clean image has no book), so this check then only locks the corner and proves the locked, empty shelf.
# When the app still stands on the voice step it presses Skip there; its pass message says which of the two routes it took.
# It takes the place of dino-onboarding, never follows it: the first run happens once per clean image, so it is not in the default check list; run it alone with -Check dino-onboarding-skip (dino-onboarding-keys runs first).
# Screenshot: <results>\onboarding-skip-shelf.png. The text is ASCII on purpose (Windows PowerShell 5.1 reads a BOM-less file as ANSI).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'Dino Reader is not running (dino-onboarding-keys leaves it running)' }
    return $w
}

Invoke-Check -ResultFile $ResultFile -Body {
    $package = Get-InstalledPackage $PackageName   # proves the package is installed before the UI is touched
    Wait-Until { (Find-UiaVisibleById (Get-DinoWindow) 'OnboardingSkipStep') -or (Test-UnlockedCornerShown (Get-DinoWindow)) } 30 'FAIL neither the voice intro nor the unlocked Store shows (dino-onboarding-keys should have left the app on one of them)' | Out-Null
    $skip = Find-UiaVisibleById (Get-DinoWindow) 'OnboardingSkipStep'
    $route = if ($skip) { 'Skip on the voice step' } else { 'the Store setup ended in, then a tap on the lock' }
    if ($skip) {
        # Slice 701 part E, board win_O5: the voice step is the last of four, and Skip has a row of its own under the record button.
        if (-not (Find-UiaExact (Get-DinoWindow) 'Step 4 of 5')) { throw "FAIL the voice step's bar does not read 'Step 4 of 5'" }   # Slice 826 part F: the lock step follows it
        $record = Find-UiaVisibleById (Get-DinoWindow) 'OnboardingRecord'
        if (-not $record) { throw 'FAIL the voice step has no record button' }
        if ($skip.Current.BoundingRectangle.Top -lt $record.Current.BoundingRectangle.Bottom) { throw 'FAIL Skip is not under the record button on the voice step' }
        Invoke-Uia $skip
        Complete-SetupLockStep { Get-DinoWindow }   # Slice 826 part F: the lock step comes between the voice step and the end of setup
        Wait-Until { (Test-UnlockedCornerShown (Get-DinoWindow)) -or (Test-LockedShelfShown (Get-DinoWindow)) } 60 'FAIL Skip on the voice step did not end setup' | Out-Null
    }
    Assert-NoNotificationsStep (Get-DinoWindow)
    # Slice 701 part E: on the empty shelf setup ends on the tour's first step in the Store. This check is about the end of setup, so the tour is set done here: the corner stays unlocked in the Store and no pop-up stands over the checks after it.
    if (Test-UnlockedCornerShown (Get-DinoWindow)) { Wait-TourTitle { Get-DinoWindow } $TourT1Title 30 | Out-Null }
    Set-TourMode $package 'done'
    Wait-NoTour { Get-DinoWindow }
    if (Test-UnlockedCornerShown (Get-DinoWindow)) { Enter-KidsShelf }   # an empty shelf ends setup in the unlocked Store
    Wait-Until { Test-LockedShelfShown (Get-DinoWindow) } 60 "FAIL no locked shelf (the lock does not read locked) after $route" | Out-Null
    Start-Sleep -Seconds 1   # fixed-wait: the shelf finishes laying out before the screenshot
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path (Split-Path $ResultFile) 'onboarding-skip-shelf.png')
    "first run finished through $route; the locked shelf shows, no recording and no microphone prompt"
}
