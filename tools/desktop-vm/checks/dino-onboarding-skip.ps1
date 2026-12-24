# after: dino-onboarding-keys
# The second route through the first run (Slice 418 decision 2, mock NO5): "Skip this step" (OnboardingSkipStep) on the voice intro ends setup at once and lands on the locked shelf, with no recording and no microphone prompt.
# Slice 701 part A: a clean image has no book when setup ends, so the voice step is passed over and dino-onboarding-keys leaves the app in the unlocked Store. Until setup can hand over a book (part B) this check then only locks the corner
# and proves the locked, empty shelf; its pass message says which of the two routes it took.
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
    $null = Get-InstalledPackage $PackageName   # proves the package is installed before the UI is touched
    Wait-Until { (Find-UiaVisibleById (Get-DinoWindow) 'OnboardingSkipStep') -or (Find-UiaVisibleById (Get-DinoWindow) 'LockChip') } 30 'FAIL neither the voice intro nor the unlocked Store shows (dino-onboarding-keys should have left the app on one of them)' | Out-Null
    $skip = Find-UiaVisibleById (Get-DinoWindow) 'OnboardingSkipStep'
    $route = if ($skip) { 'Skip this step on the voice intro' } else { 'the empty shelf (no voice step): the Store, then a tap on the lock' }
    if ($skip) { Invoke-Uia $skip } else { Enter-KidsShelf }
    Wait-Until { Test-LockedShelfShown (Get-DinoWindow) } 60 "FAIL no locked shelf (the lock without its countdown chip) after $route" | Out-Null
    if (Find-UiaVisibleById (Get-DinoWindow) 'OnboardingHearYourself') { throw 'FAIL "That''s you" showed after Skip this step (no clip was recorded)' }
    Start-Sleep -Seconds 1   # fixed-wait: the shelf finishes laying out before the screenshot
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path (Split-Path $ResultFile) 'onboarding-skip-shelf.png')
    "first run finished through $route; the locked shelf shows, no recording and no microphone prompt"
}
